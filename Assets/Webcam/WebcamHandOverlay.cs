using UnityEngine;
using UnityEngine.UI;

// One UI mesh for all hands. The webcam material only affects the parent RawImage.
public sealed class WebcamHandOverlay : MaskableGraphic
{
    private static readonly (int from, int to)[] Connections =
    {
        (0, 5), (5, 9), (9, 13), (13, 17), (17, 0), // palm
        (0, 1), (1, 2), (2, 3), (3, 4),            // thumb
        (5, 6), (6, 7), (7, 8),
        (9, 10), (10, 11), (11, 12),
        (13, 14), (14, 15), (15, 16),
        (17, 18), (18, 19), (19, 20)
    };

    private static readonly Color32 LineColor = new Color32(48, 255, 96, 255);
    private static readonly Color32 DotColor = new Color32(255, 36, 36, 255);
    private static readonly Vector2[] Circle = MakeCircle(16);
    private readonly Vector2[] points = new Vector2[21];
    private RawImage view;
    private WebcamHandTracker tracker;

    public static WebcamHandOverlay Create(RawImage view, WebcamHandTracker tracker)
    {
        var child = new GameObject("Hand Landmarks", typeof(RectTransform), typeof(CanvasRenderer));
        child.layer = view.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(view.rectTransform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var overlay = child.AddComponent<WebcamHandOverlay>();
        overlay.raycastTarget = false;
        overlay.view = view;
        overlay.tracker = tracker;
        return overlay;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (tracker == null || !tracker.HasHand || view == null) return;

        var rect = GetPixelAdjustedRect();
        var uv = view.uvRect;
        if (uv.width == 0 || uv.height == 0) return;
        bool mirroredY = view.texture is WebCamTexture webcam && webcam.videoVerticallyMirrored;
        float scale = Mathf.Max(0.65f, Mathf.Min(rect.width, rect.height) / 720f);

        foreach (var hand in tracker.Result.handLandmarks)
        {
            if (hand.landmarks == null || hand.landmarks.Count < points.Length) continue;
            for (int i = 0; i < points.Length; i++)
            {
                var p = hand.landmarks[i];
                points[i] = ToLocal(new Vector2(p.x, p.y), rect, uv, mirroredY);
            }

            foreach (var (from, to) in Connections)
                DrawLine(mesh, points[from], points[to], 1.6f * scale);
            foreach (var point in points)
                DrawDot(mesh, point, 5f * scale);
        }
    }

    // Undo the vertical flip used by ReadTextureOnCPU, then map into the displayed UVs.
    internal static Vector2 ToLocal(Vector2 p, Rect rect, Rect uv, bool mirroredY)
    {
        float v = mirroredY ? p.y : 1f - p.y;
        return new Vector2(rect.x + (p.x - uv.x) / uv.width * rect.width,
                           rect.y + (v - uv.y) / uv.height * rect.height);
    }

    private static void DrawLine(VertexHelper mesh, Vector2 a, Vector2 b, float halfWidth)
    {
        var side = Vector2.Perpendicular(b - a).normalized * halfWidth;
        int start = mesh.currentVertCount;
        mesh.AddVert(a + side, LineColor, Vector2.zero);
        mesh.AddVert(b + side, LineColor, Vector2.zero);
        mesh.AddVert(b - side, LineColor, Vector2.zero);
        mesh.AddVert(a - side, LineColor, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }

    private static void DrawDot(VertexHelper mesh, Vector2 center, float radius)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center, DotColor, Vector2.zero);
        foreach (var offset in Circle)
            mesh.AddVert(center + offset * radius, DotColor, Vector2.zero);
        for (int i = 0; i < Circle.Length; i++)
            mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % Circle.Length);
    }

    private static Vector2[] MakeCircle(int segments)
    {
        var offsets = new Vector2[segments];
        for (int i = 0; i < segments; i++)
        {
            float angle = -2f * Mathf.PI * i / segments;
            offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        return offsets;
    }
}
