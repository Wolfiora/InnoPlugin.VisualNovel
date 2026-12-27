using InnoPlugin.VisualNovel.Stage;
using System;
using System.Linq;
using InnoEditor.Rendering.Assets;
using InnoEditor.Rendering.Shaders;
using InnoEngine.Assets;
using InnoEngine.Graphs;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage.Editor;

/// <summary>
/// Creates the complete premultiplied Stage material shader from source-local stage functions.
/// </summary>
[ShaderGraphTemplate(StageIDs.SHADER_TEMPLATE, "Stage / Premultiplied Transition")]
public sealed class StageShaderTemplate : ShaderGraphTemplate
{
    private const string VERTEX_PATH = "Shaders/StageVertex.ishadersource";
    private const string FRAGMENT_PATH = "Shaders/StageFragment.ishadersource";
    private const string FUNCTION_NAME = "Evaluate";
    private static readonly Guid VERTEX_ID = new("e3af4611-ee16-45ad-a429-311aed78900c");
    private static readonly Guid FRAGMENT_ID = new("a88292a2-28d7-4afc-a9ae-baafc549471a");

    /// <inheritdoc/>
    public override GraphDocument Create(
        SerializationRegistry serialization,
        SerializationContext context
    ) {
        ArgumentNullException.ThrowIfNull(serialization);
        // Shader source functions are authoring-only Assets that the isolated template host cannot load,
        // so the graph refers to them by the persistent identities recorded in their committed metadata.
        var vertex = new StageFunction(
            VERTEX_ID,
            AssetPath.Project(VERTEX_PATH).WithCallerSource()
        );
        var fragment = new StageFunction(
            FRAGMENT_ID,
            AssetPath.Project(FRAGMENT_PATH).WithCallerSource()
        );
        ArgumentNullException.ThrowIfNull(serialization);

        var pass = new ShaderPassDefinition(
            "Premultiplied",
            ShaderProgramKind.Raster,
            renderState: new ShaderRenderState
            {
                cull = ShaderCullMode.None,
                depthCompare = ShaderCompareFunction.Always,
                depthWrite = false,
                blend = RenderBlendState.premultiplied,
                colorWriteMask = 15
            }
        );
        var definition = new ShaderDefinition(
            "Stage",
            [
                new ShaderPropertyDefinition(
                    new ShaderPropertyID("s_stageTexture"),
                    "Stage Texture",
                    ShaderPropertyType.Texture2D,
                    ShaderStage.Fragment,
                    default,
                    bindingOwner: ShaderPropertyBindingOwner.RenderPass
                ),
                new ShaderPropertyDefinition(
                    new ShaderPropertyID("s_stageSecondary"),
                    "Stage Secondary Texture",
                    ShaderPropertyType.Texture2D,
                    ShaderStage.Fragment,
                    default,
                    bindingOwner: ShaderPropertyBindingOwner.RenderPass
                ),
                new ShaderPropertyDefinition(
                    new ShaderPropertyID("s_stageMask"),
                    "Stage Mask Texture",
                    ShaderPropertyType.Texture2D,
                    ShaderStage.Fragment,
                    default,
                    bindingOwner: ShaderPropertyBindingOwner.RenderPass
                )
            ],
            [],
            [pass],
            techniques:
            [
                new ShaderTechniqueDefinition(
                    new ShaderTechniqueID("default"),
                    StageIDs.materialContract,
                    [new ShaderTechniquePass(StageIDs.premultipliedRole, pass.name)]
                )
            ]
        );
        var document = new ShaderGraphDocument();
        GraphDocument graph = document.Create(definition, serialization, context);

        GraphNodeRecord vertexOutput = StageOutput(
            "Vertex",
            ShaderStage.Vertex,
            [
                new ShaderGraphOutput
                {
                    id = "position",
                    kind = ShaderIrOutputKind.ClipPosition
                },
                new ShaderGraphOutput
                {
                    id = "uv",
                    kind = ShaderIrOutputKind.Varying,
                    semantic = "texcoord",
                    location = 0
                },
                new ShaderGraphOutput
                {
                    id = "color",
                    kind = ShaderIrOutputKind.Varying,
                    semantic = "color",
                    location = 0
                },
                new ShaderGraphOutput
                {
                    id = "effect",
                    kind = ShaderIrOutputKind.Varying,
                    semantic = "texcoord",
                    location = 1
                },
                new ShaderGraphOutput
                {
                    id = "wipe",
                    kind = ShaderIrOutputKind.Varying,
                    semantic = "texcoord",
                    location = 2
                }
            ]
        );
        GraphNodeRecord vertexCall = Source("Vertex.function", ShaderStage.Vertex, vertex, vertexOutput);
        Connect(
            Input("Vertex.a_position", "float3", ShaderStage.Vertex, ShaderIrInputKind.VertexAttribute, "position"),
            "value",
            vertexCall,
            "input.a_position"
        );
        Connect(
            Input("Vertex.a_texcoord0", "float2", ShaderStage.Vertex, ShaderIrInputKind.VertexAttribute, "texcoord", 0),
            "value",
            vertexCall,
            "input.a_texcoord0"
        );
        Connect(
            Input("Vertex.a_color0", "float4", ShaderStage.Vertex, ShaderIrInputKind.VertexAttribute, "color", 0),
            "value",
            vertexCall,
            "input.a_color0"
        );
        Connect(
            Input("Vertex.a_texcoord1", "float4", ShaderStage.Vertex, ShaderIrInputKind.VertexAttribute, "texcoord", 1),
            "value",
            vertexCall,
            "input.a_texcoord1"
        );
        Connect(
            Input("Vertex.a_texcoord2", "float4", ShaderStage.Vertex, ShaderIrInputKind.VertexAttribute, "texcoord", 2),
            "value",
            vertexCall,
            "input.a_texcoord2"
        );
        Connect(
            Input("Vertex.viewProjection", "float4x4", ShaderStage.Vertex, ShaderIrInputKind.Builtin, "view-projection"),
            "value",
            vertexCall,
            "input.viewProjection"
        );
        Connect(vertexCall, "output.position", vertexOutput, "position");
        Connect(vertexCall, "output.uv", vertexOutput, "uv");
        Connect(vertexCall, "output.color", vertexOutput, "color");
        Connect(vertexCall, "output.effect", vertexOutput, "effect");
        Connect(vertexCall, "output.wipe", vertexOutput, "wipe");

        GraphNodeRecord fragmentOutput = StageOutput(
            "Fragment",
            ShaderStage.Fragment,
            [new ShaderGraphOutput { id = "color", kind = ShaderIrOutputKind.Color }]
        );
        GraphNodeRecord fragmentCall = Source("Fragment.function", ShaderStage.Fragment, fragment, fragmentOutput);
        Connect(
            Input("Fragment.uv", "float2", ShaderStage.Fragment, ShaderIrInputKind.Varying, "texcoord", 0),
            "value",
            fragmentCall,
            "input.uv"
        );
        Connect(
            Input("Fragment.color", "float4", ShaderStage.Fragment, ShaderIrInputKind.Varying, "color", 0),
            "value",
            fragmentCall,
            "input.vertexColor"
        );
        Connect(
            Input("Fragment.effect", "float4", ShaderStage.Fragment, ShaderIrInputKind.Varying, "texcoord", 1),
            "value",
            fragmentCall,
            "input.effect"
        );
        Connect(
            Input("Fragment.wipe", "float4", ShaderStage.Fragment, ShaderIrInputKind.Varying, "texcoord", 2),
            "value",
            fragmentCall,
            "input.wipe"
        );
        Connect(
            Input("Fragment.s_stageTexture", "sampled-texture2d", ShaderStage.Fragment, ShaderIrInputKind.SampledTexture, location: 0),
            "value",
            fragmentCall,
            "input.s_stageTexture"
        );
        Connect(
            Input("Fragment.s_stageSecondary", "sampled-texture2d", ShaderStage.Fragment, ShaderIrInputKind.SampledTexture, location: 1),
            "value",
            fragmentCall,
            "input.s_stageSecondary"
        );
        Connect(
            Input("Fragment.s_stageMask", "sampled-texture2d", ShaderStage.Fragment, ShaderIrInputKind.SampledTexture, location: 2),
            "value",
            fragmentCall,
            "input.s_stageMask"
        );
        Connect(fragmentCall, "output.color", fragmentOutput, "color");

        return new ShaderGraphPrograms().Bind(
            graph,
            pass.name,
            [vertexOutput.id, fragmentOutput.id],
            serialization,
            context
        );

        GraphNodeRecord StageOutput(
            string id,
            ShaderStage stage,
            ShaderGraphOutput[] outputs
        ) {
            GraphNodeRecord node = Node(id, ShaderGraphDocument.OUTPUT_DEFINITION_ID, null);
            Set(node, ShaderGraphDocument.SETTINGS_KEY, new ShaderGraphStageSettings
            {
                stage = stage,
                outputs = outputs
            });
            return node;
        }

        GraphNodeRecord Input(
            string id,
            string type,
            ShaderStage stage,
            ShaderIrInputKind kind,
            string semantic = "",
            int location = 0
        ) {
            string stageID = stage.ToString();
            GraphNodeRecord node = Node(id, "inno.shader.stage-input", stageID);
            Set(node, ShaderGraphDocument.SETTINGS_KEY, new ShaderGraphInputSettings
            {
                id = id[(id.IndexOf('.') + 1)..],
                type = new ShaderGraphType { id = type },
                kind = kind,
                semantic = semantic,
                location = location
            });
            return node;
        }

        GraphNodeRecord Source(
            string id,
            ShaderStage stage,
            StageFunction function,
            GraphNodeRecord output
        ) {
            GraphNodeRecord node = Node(id, "inno.shader.source", output.id.value);
            Set(node, ShaderGraphDocument.STAGE_KEY, stage.ToString());
            Set(node, "sourceId", function.id);
            Set(node, "sourcePath", function.path.ToString());
            Set(node, "function", FUNCTION_NAME);
            return node;
        }

        GraphNodeRecord Node(
            string id,
            string definitionID,
            string? stage
        ) {
            var node = new GraphNodeRecord(new GraphNodeID(id), definitionID)
            {
                position = new GraphPosition(80f + (graph.nodes.Count % 4) * 300f, 80f + (graph.nodes.Count / 4) * 220f)
            };
            graph.AddNode(node);
            if (!string.IsNullOrWhiteSpace(stage))
            {
                Set(node, ShaderGraphDocument.STAGE_KEY, stage);
            }
            return node;
        }

        void Set<T>(
            GraphNodeRecord node,
            string key,
            T value
        ) => node.SetValue(key, document.Encode(value, serialization, context));

        void Connect(
            GraphNodeRecord source,
            string output,
            GraphNodeRecord target,
            string input
        ) => graph.AddEdge(
            new GraphEdgeRecord(
                new GraphEdgeID($"{source.id.value}.{output}->{target.id.value}.{input}"),
                new GraphEndpoint(source.id, new GraphPortID(output)),
                new GraphEndpoint(target.id, new GraphPortID(input))
            )
        );
    }

    private readonly record struct StageFunction(
        Guid id,
        AssetPath path
    );
}
