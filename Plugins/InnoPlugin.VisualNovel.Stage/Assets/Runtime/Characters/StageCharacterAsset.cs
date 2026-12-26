using System;
using System.Collections.Generic;
using InnoEditor.Annotations;
using InnoEngine.Assets;
using InnoEngine.Mathematics;
using InnoEngine.Reflection;
using InnoEngine.Rendering;
using InnoEngine.Serialization;

namespace InnoPlugin.VisualNovel.Stage;

/// <summary>
/// Defines a character: its display name, named expression images, dialogue avatar crop and stage placement.
/// </summary>
/// <remarks>
/// Scripts reference the character and an expression name rather than image files, so portraits can be replaced
/// without touching the story.
/// </remarks>
[StableTypeID("3f6a1b7c-9d24-4c58-a1e3-5b7f0d2c6e05")]
[Icon(IconIDs.SPRITE)]
public sealed class StageCharacterAsset : AssetObject
{
    private StageExpression[] m_expressions = [];
    private Rect m_avatarCrop = new(0.25f, 0.55f, 0.5f, 0.4f);

    /// <summary>
    /// Gets or sets the name shown to the player, such as on a dialogue name plate.
    /// </summary>
    [SerializableProperty]
    [Header("Identity", "How the character is presented to the player.")]
    public string displayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the accent color associated with the character, such as its name plate color.
    /// </summary>
    [SerializableProperty]
    public Color nameColor { get; set; } = Color.WHITE;

    /// <summary>
    /// Gets or sets the named expression images.
    /// </summary>
    [SerializableProperty]
    [Header("Expressions", "Named portrait images. Scripts select them by name.")]
    public StageExpression[] expressions
    {
        get => m_expressions;
        set => m_expressions = value is null ? [] : [.. value];
    }

    /// <summary>
    /// Gets or sets the expression shown when none is requested or the requested one does not exist.
    /// </summary>
    [SerializableProperty]
    public string defaultExpression { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the normalized pivot of portrait images; (0.5, 0) places the feet on the anchor.
    /// </summary>
    [SerializableProperty]
    [Header("Stage Placement", "How portraits are sized and anchored on the stage.")]
    public Vector2 pivot { get; set; } = new(0.5f, 0f);

    /// <summary>
    /// Gets or sets the portrait pixels per world unit. Zero uses the project setting.
    /// </summary>
    [SerializableProperty]
    [Tooltip("Portrait pixels per world unit. 0 uses the Stage project setting.")]
    public float pixelsPerUnit
    {
        get;
        set => field = float.IsFinite(value) && value > 0f ? value : 0f;
    }

    /// <summary>
    /// Gets or sets the offset in world units added to every anchor position for this character.
    /// </summary>
    [SerializableProperty]
    public Vector2 anchorOffset { get; set; }

    /// <summary>
    /// Gets or sets the normalized rectangle of the portrait used as the dialogue avatar, measured from the
    /// bottom-left corner of the image.
    /// </summary>
    [SerializableProperty]
    [Header("Avatar", "The portrait region used for dialogue avatars and thumbnails.")]
    public Rect avatarCrop
    {
        get => m_avatarCrop;
        set
        {
            float x = Math.Clamp(Finite(value.x), 0f, 1f);
            float y = Math.Clamp(Finite(value.y), 0f, 1f);
            m_avatarCrop = new Rect(
                x,
                y,
                Math.Clamp(Finite(value.width), 0.01f, 1f - x < 0.01f ? 0.01f : 1f - x),
                Math.Clamp(Finite(value.height), 0.01f, 1f - y < 0.01f ? 0.01f : 1f - y)
            );
        }
    }

    /// <summary>
    /// Gets the display name, falling back to the asset name when no display name is set.
    /// </summary>
    public string resolvedDisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;

    /// <summary>
    /// Gets the names of every expression in declaration order.
    /// </summary>
    public IReadOnlyList<string> expressionNames
    {
        get
        {
            var names = new string[m_expressions.Length];
            for (int index = 0; index < names.Length; index++)
            {
                names[index] = m_expressions[index].name ?? string.Empty;
            }
            return names;
        }
    }

    /// <summary>
    /// Finds an expression by name, ignoring case.
    /// </summary>
    /// <param name="expressionName">
    /// The expression name to find.
    /// </param>
    /// <param name="expression">
    /// Receives the expression when this method returns <see langword="true"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the character declares the expression; otherwise <see langword="false"/>.
    /// </returns>
    public bool TryGetExpression(
        string? expressionName,
        out StageExpression expression
    ) {
        if (!string.IsNullOrWhiteSpace(expressionName))
        {
            foreach (StageExpression candidate in m_expressions)
            {
                if (string.Equals(candidate.name, expressionName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    expression = candidate;
                    return true;
                }
            }
        }
        expression = default;
        return false;
    }

    /// <summary>
    /// Resolves the image for an expression, falling back to the default expression and then the first expression.
    /// </summary>
    /// <param name="expressionName">
    /// The requested expression name; may be empty.
    /// </param>
    /// <returns>
    /// The portrait texture, or <see langword="null"/> when the character has no usable expression.
    /// </returns>
    public TextureAsset? ResolveTexture(string? expressionName)
    {
        if (TryGetExpression(expressionName, out StageExpression requested) && requested.texture is not null)
        {
            return requested.texture;
        }
        if (TryGetExpression(defaultExpression, out StageExpression fallback) && fallback.texture is not null)
        {
            return fallback.texture;
        }
        foreach (StageExpression candidate in m_expressions)
        {
            if (candidate.texture is not null)
            {
                return candidate.texture;
            }
        }
        return null;
    }

    /// <summary>
    /// Adds an expression or replaces the image of an existing expression with the same name.
    /// </summary>
    /// <param name="expressionName">
    /// The expression name.
    /// </param>
    /// <param name="texture">
    /// The portrait image.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="expressionName"/> is empty or consists only of white space.
    /// </exception>
    public void SetExpression(
        string expressionName,
        TextureAsset? texture
    ) {
        ArgumentException.ThrowIfNullOrWhiteSpace(expressionName);
        string trimmed = expressionName.Trim();
        for (int index = 0; index < m_expressions.Length; index++)
        {
            if (string.Equals(m_expressions[index].name, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                m_expressions[index] = new StageExpression(m_expressions[index].name, texture);
                return;
            }
        }
        m_expressions = [.. m_expressions, new StageExpression(trimmed, texture)];
        if (string.IsNullOrWhiteSpace(defaultExpression))
        {
            defaultExpression = trimmed;
        }
    }

    /// <summary>
    /// Removes an expression by name.
    /// </summary>
    /// <param name="expressionName">
    /// The expression name.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when an expression was removed; otherwise <see langword="false"/>.
    /// </returns>
    public bool RemoveExpression(string expressionName)
    {
        var remaining = new List<StageExpression>(m_expressions.Length);
        foreach (StageExpression candidate in m_expressions)
        {
            if (!string.Equals(candidate.name, expressionName?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                remaining.Add(candidate);
            }
        }
        if (remaining.Count == m_expressions.Length)
        {
            return false;
        }
        m_expressions = [.. remaining];
        if (!TryGetExpression(defaultExpression, out _))
        {
            defaultExpression = m_expressions.Length > 0 ? m_expressions[0].name : string.Empty;
        }
        return true;
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}
