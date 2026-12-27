using System.Collections.Generic;
using System.Linq;
using InnoEngine.Mathematics;
using InnoEngine.References;
using InnoEngine.Rendering;
using InnoEngine.Scene;

namespace InnoPlugin.VisualNovel.UI.Editor;

/// <summary>
/// Shared design-space geometry of the Scene View designer: reference pixels in world units, Y up.
/// </summary>
internal static class UISceneLayout
{
    internal static IEnumerable<UICanvas> Canvases(ContentReadScope content)
        => content.GetValues<GameScene>()
            .Where(scene => !scene.isDestroyed)
            .SelectMany(scene => scene.GetComponents<UICanvas>())
            .Where(canvas => canvas.isActiveAndEnabled);

    internal static IEnumerable<UIElement> Elements(UICanvas canvas)
    {
        foreach (Transform child in Descendants(canvas.transform))
        {
            if (child.gameObject.GetComponent<UIElement>() is { isDestroyed: false } element && element.isActiveAndEnabled)
            {
                yield return element;
            }
        }
    }

    internal static (Vector2 center, Vector2 size) Rect(
        UICanvas canvas,
        UIElement element
    ) {
        Vector3 origin = canvas.transform.worldPosition;
        Vector4 rect = canvas.GetReferenceRect(element);
        return (new Vector2(origin.x + rect.x, origin.y + rect.y), new Vector2(rect.z, rect.w));
    }

    private static IEnumerable<Transform> Descendants(Transform parent)
    {
        foreach (Transform child in parent.children)
        {
            yield return child;
            foreach (Transform nested in Descendants(child))
            {
                yield return nested;
            }
        }
    }
}
