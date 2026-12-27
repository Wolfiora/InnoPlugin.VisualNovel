using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using InnoEngine.Assets;
using InnoEngine.Diagnostics;
using InnoEngine.Mathematics;
using InnoEngine.Rendering;

using AssetsApi = InnoEngine.Assets.Assets;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Encodes a stage frame: sorted textured quads with transition coverage, followed by external view content.
/// </summary>
[RenderPipelineExtension(StageIDs.PIPELINE)]
public sealed class StageRenderPipeline : RenderPipeline
{
    private const int VERTEX_STRIDE = 56;
    private const int VERTICES_PER_QUAD = 6;
    private const string DIAGNOSTIC_SOURCE = StageIDs.PIPELINE;

    private static readonly RenderVertexLayout VERTEX_LAYOUT = new(
        [
            new RenderVertexAttribute(RenderVertexSemantic.Position, RenderVertexFormat.Float3, 0),
            new RenderVertexAttribute(RenderVertexSemantic.TextureCoordinate0, RenderVertexFormat.Float2, 12),
            new RenderVertexAttribute(RenderVertexSemantic.Color0, RenderVertexFormat.UInt8Normalized4, 20),
            new RenderVertexAttribute(RenderVertexSemantic.TextureCoordinate1, RenderVertexFormat.Float4, 24),
            new RenderVertexAttribute(RenderVertexSemantic.TextureCoordinate2, RenderVertexFormat.Float4, 40)
        ],
        VERTEX_STRIDE
    );

    private static readonly RenderBufferUploadDescriptor VERTEX_UPLOAD = new(
        VERTEX_STRIDE,
        RenderBufferUsage.Vertex,
        VERTEX_LAYOUT
    );

    private static readonly RenderTextureDescriptor WHITE_TEXTURE = new(
        1,
        1,
        RenderTextureFormat.RGBA8,
        RenderTextureUsage.Sampled
    );

    private static readonly IReadOnlyList<RenderTextureSubresourceData> WHITE_DATA =
    [
        new RenderTextureSubresourceData(0, 0, [byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue])
    ];

    private static readonly RenderPersistentResourceID WHITE_ID = new("innoplugin.visualnovel.stage.white");
    private static readonly RenderPhaseID PHASE = new("innoplugin.visualnovel.stage.main");
    private static readonly RenderBindingID PRIMARY_BINDING = new("s_stageTexture");
    private static readonly RenderBindingID SECONDARY_BINDING = new("s_stageSecondary");
    private static readonly RenderBindingID MASK_BINDING = new("s_stageMask");

    private readonly HashSet<RenderPersistentResourceID> m_dynamicTextures = [];
    private MaterialAsset? m_material;
    private IRenderResourceService? m_resources;

    /// <inheritdoc/>
    public override void Build(RenderPipelineContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.request.data.TryGet(StageIDs.frameChannel, out StageFrame? frame) || frame is null)
        {
            context.diagnostics.Publish(
                new Diagnostic(
                    "STAGE_FRAME_MISSING",
                    "The stage pipeline request does not contain a stage frame.",
                    DiagnosticSeverity.Error,
                    DIAGNOSTIC_SOURCE
                )
            );
            return;
        }

        m_resources = context.resourceService;
        var draws = new List<PreparedQuad>(frame.quads.Count);
        if (frame.quads.Count > 0 && TryResolveMaterial(context, out RenderMaterialPass? material) && material is not null)
        {
            PersistentTextureHandle white = context.resourceService.AcquireTexture(
                WHITE_ID,
                revision: 1,
                WHITE_TEXTURE,
                WHITE_DATA,
                "Stage white texture"
            );
            foreach (StageQuad quad in frame.quads)
            {
                if (!TryResolveTexture(context, quad.image, out PersistentTextureHandle primary))
                {
                    continue;
                }
                PersistentTextureHandle secondary = primary;
                if (quad.secondaryImage.hasTexture && !TryResolveTexture(context, quad.secondaryImage, out secondary))
                {
                    secondary = primary;
                }
                PersistentTextureHandle mask = white;
                if (quad.mask is { isMissing: false } maskAsset)
                {
                    context.resourceService.PrewarmTexture(maskAsset);
                    if (!context.resourceService.TryResolveTexture(maskAsset, out mask))
                    {
                        mask = white;
                    }
                }
                RenderBufferSlice vertices = context.uploads.UploadBuffer(VERTEX_UPLOAD, Encode(quad), "Stage quad vertices");
                draws.Add(new PreparedQuad(material, vertices, primary, secondary, mask));
            }
        }

        var external = new List<IPreparedViewDrawable>(frame.viewContent.Count);
        foreach (ViewContentItem item in frame.viewContent)
        {
            if (item.drawable.TryPrepare(context, frame.view, out IPreparedViewDrawable? prepared) && prepared is not null)
            {
                external.Add(prepared);
            }
        }

        var data = new PassData(draws, external, context.request.viewport);
        RasterPassBuilder pass = context.graph.AddRasterPass(
            "Stage",
            PHASE,
            data,
            static (
                passData,
                passContext
            ) => Execute(passData, passContext.commands)
        );
        pass.SetViewTransform(frame.view.viewMatrix.ToColumnMajorArray(), frame.view.projectionMatrix.ToColumnMajorArray());
        bool clear = frame.clearTarget && !context.preservePresentationTarget;
        var clearColor = new RenderClearColor(frame.clearColor.r, frame.clearColor.g, frame.clearColor.b, frame.clearColor.a);
        if (context.outputTexture.isValid)
        {
            pass.UseColorAttachment(
                context.outputTexture,
                0,
                clear ? RenderLoadAction.Clear : RenderLoadAction.Load,
                RenderStoreAction.Store,
                clearColor
            );
            context.graph.MarkOutput(context.outputTexture);
        }
        else
        {
            if (clear)
            {
                pass.ClearPresentationTarget(clearColor);
            }
            pass.HasSideEffect();
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && m_resources is not null)
        {
            foreach (RenderPersistentResourceID id in m_dynamicTextures)
            {
                try
                {
                    m_resources.Release(id);
                }
                catch (ObjectDisposedException)
                {
                    // The resource service retired first and already released every persistent resource.
                }
            }
        }
        m_dynamicTextures.Clear();
        m_material = null;
        m_resources = null;
    }

    private bool TryResolveMaterial(
        RenderPipelineContext context,
        out RenderMaterialPass? material
    ) {
        material = null;
        m_material ??= AssetsApi.Load<MaterialAsset>(AssetPath.Project(StageIDs.DEFAULT_MATERIAL_PATH).WithCallerSource());
        if (m_material is null || m_material.isMissing)
        {
            context.diagnostics.Publish(
                new Diagnostic(
                    "STAGE_MATERIAL_MISSING",
                    "The Stage plugin material 'Materials/Stage.imaterial' is unavailable.",
                    DiagnosticSeverity.Error,
                    DIAGNOSTIC_SOURCE
                )
            );
            m_material = null;
            return false;
        }
        context.resourceService.PrewarmMaterial(m_material);
        return context.resourceService.TryResolveGraphicsMaterial(
            m_material,
            StageIDs.materialContract,
            StageIDs.premultipliedRole,
            VERTEX_LAYOUT,
            overrides: null,
            out material
        );
    }

    private bool TryResolveTexture(
        RenderPipelineContext context,
        StageImage image,
        out PersistentTextureHandle texture
    ) {
        if (image.dynamicTexture is { isReady: true } dynamic)
        {
            var id = new RenderPersistentResourceID(dynamic.resourceID);
            m_dynamicTextures.Add(id);
            texture = context.resourceService.AcquireTexture(
                id,
                dynamic.revision,
                new RenderTextureDescriptor(dynamic.width, dynamic.height, RenderTextureFormat.RGBA8Srgb, RenderTextureUsage.Sampled),
                [new RenderTextureSubresourceData(0, 0, dynamic.pixels)],
                "Stage dynamic texture"
            );
            return true;
        }
        if (image.texture is { isMissing: false } asset)
        {
            context.resourceService.PrewarmTexture(asset);
            return context.resourceService.TryResolveTexture(asset, out texture);
        }
        texture = default;
        return false;
    }

    private static byte[] Encode(StageQuad quad)
    {
        var bytes = new byte[VERTEX_STRIDE * VERTICES_PER_QUAD];
        Vector4 region = quad.image.hasRegion ? quad.image.region : new Vector4(0f, 0f, 1f, 1f);
        float left = quad.flipX ? region.z : region.x;
        float right = quad.flipX ? region.x : region.z;
        float top = quad.flipY ? region.w : region.y;
        float bottom = quad.flipY ? region.y : region.w;

        // The shader evaluates a wipe in texture coordinates, so a sub-region rescales the wipe line to its own extent.
        float spanX = region.z - region.x;
        float spanY = region.w - region.y;
        var wipe = new Vector3(
            quad.wipe.x / spanX,
            quad.wipe.y / spanY,
            quad.wipe.z - quad.wipe.x * region.x / spanX - quad.wipe.y * region.y / spanY
        );
        (byte r, byte g, byte b, byte a) = quad.color.ToBytes();
        uint color = r | (uint)g << 8 | (uint)b << 16 | (uint)a << 24;

        Write(0, quad.bottomLeft, left, bottom);
        Write(1, quad.bottomRight, right, bottom);
        Write(2, quad.topRight, right, top);
        Write(3, quad.bottomLeft, left, bottom);
        Write(4, quad.topRight, right, top);
        Write(5, quad.topLeft, left, top);
        return bytes;

        void Write(
            int index,
            Vector3 position,
            float u,
            float v
        ) {
            Span<byte> target = bytes.AsSpan(index * VERTEX_STRIDE, VERTEX_STRIDE);
            BinaryPrimitives.WriteSingleLittleEndian(target, position.x);
            BinaryPrimitives.WriteSingleLittleEndian(target[4..], position.y);
            BinaryPrimitives.WriteSingleLittleEndian(target[8..], position.z);
            BinaryPrimitives.WriteSingleLittleEndian(target[12..], u);
            BinaryPrimitives.WriteSingleLittleEndian(target[16..], v);
            BinaryPrimitives.WriteUInt32LittleEndian(target[20..], color);
            BinaryPrimitives.WriteSingleLittleEndian(target[24..], quad.coverageProgress);
            BinaryPrimitives.WriteSingleLittleEndian(target[28..], quad.softness);
            BinaryPrimitives.WriteSingleLittleEndian(target[32..], quad.crossFade);
            BinaryPrimitives.WriteSingleLittleEndian(target[36..], (float)quad.coverageMode);
            BinaryPrimitives.WriteSingleLittleEndian(target[40..], wipe.x);
            BinaryPrimitives.WriteSingleLittleEndian(target[44..], wipe.y);
            BinaryPrimitives.WriteSingleLittleEndian(target[48..], wipe.z);
            BinaryPrimitives.WriteSingleLittleEndian(target[52..], 0f);
        }
    }

    private static void Execute(
        PassData data,
        RenderCommandEncoder commands
    ) {
        RenderViewport viewport = data.viewport;
        commands.SetViewport(viewport.x, viewport.y, viewport.width, viewport.height);
        foreach (PreparedQuad quad in data.quads)
        {
            quad.material.Bind(commands);
            commands.SetStencil(RenderStencilState.disabled);
            Bind(quad.material, commands, PRIMARY_BINDING, quad.primary);
            Bind(quad.material, commands, SECONDARY_BINDING, quad.secondary);
            Bind(quad.material, commands, MASK_BINDING, quad.mask);
            commands.BindVertexBuffer(quad.vertices);
            commands.Draw(VERTICES_PER_QUAD);
        }
        foreach (IPreparedViewDrawable drawable in data.external)
        {
            drawable.Encode(commands);
        }
    }

    private static void Bind(
        RenderMaterialPass material,
        RenderCommandEncoder commands,
        RenderBindingID binding,
        PersistentTextureHandle texture
    ) {
        if (material.UsesBinding(binding, RenderShaderBindingKind.Texture))
        {
            commands.BindTexture(binding, texture, RenderSamplerState.linearClamp);
        }
    }

    private sealed record PassData(
        IReadOnlyList<PreparedQuad> quads,
        IReadOnlyList<IPreparedViewDrawable> external,
        RenderViewport viewport
    );

    private readonly record struct PreparedQuad(
        RenderMaterialPass material,
        RenderBufferSlice vertices,
        PersistentTextureHandle primary,
        PersistentTextureHandle secondary,
        PersistentTextureHandle mask
    );
}
