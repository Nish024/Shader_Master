using UnityEngine;
using UnityEngine.UI;

// Draw the same live texture as the parent, with the existing grayscale material.
// Only the four vertices of the released square are sent to this draw call.
public sealed class WebcamSquareGrayscale : RawImage
{
    private WebcamPinchSquare outline;

    internal static WebcamSquareGrayscale Create(WebcamPinchSquare outline, Material grayscale)
    {
        var go = new GameObject("Live grayscale region", typeof(RectTransform), typeof(CanvasRenderer));
        go.layer = outline.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(outline.rectTransform.parent, false);
        rect.SetSiblingIndex(outline.rectTransform.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var image = go.AddComponent<WebcamSquareGrayscale>();
        image.outline = outline;
        image.raycastTarget = false;
        image.material = grayscale;
        return image;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var bounds = GetPixelAdjustedRect();
        if (outline == null || texture == null || bounds.width <= 0 || bounds.height <= 0) return;
        var square = outline.FrameFor(bounds);
        if (square.side < 1f) return;

        AddCorner(mesh, square.ToCanvas(0, 0), bounds);
        AddCorner(mesh, square.ToCanvas(0, square.side), bounds);
        AddCorner(mesh, square.ToCanvas(square.side, square.side), bounds);
        AddCorner(mesh, square.ToCanvas(square.side, 0), bounds);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }

    private void AddCorner(VertexHelper mesh, Vector2 point, Rect bounds)
    {
        mesh.AddVert(point, Color.white, CameraUV(point, bounds, uvRect));
    }

    // Sample at the original webcam position even if the square is rotated
    // or the preview's horizontal UV width is negative.
    internal static Vector2 CameraUV(Vector2 point, Rect bounds, Rect uv) => new Vector2(
        uv.x + (point.x - bounds.x) / bounds.width * uv.width,
        uv.y + (point.y - bounds.y) / bounds.height * uv.height);
}
