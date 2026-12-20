using UnityEngine;
using UnityEngine.UI;

// A full-size child of the webcam RawImage. Keep all measurements in canvas
// units so the outline stays square on a widescreen or portrait camera.
public sealed class WebcamPinchSquare : MaskableGraphic
{
    [SerializeField] private RawImage view;
    [SerializeField] private HandGestureDetector gestures;
    [SerializeField, Range(1f, 10f)] private float lineWidth = 3f;
    [SerializeField, Range(0f, 1f)] private float fillOpacity = 0.12f;
    [Tooltip("Leave at zero to keep both corners exactly on the tracked pinches.")]
    [SerializeField, Range(0f, 0.15f)] private float smoothingSeconds;
    [Tooltip("Assign a webcam material to keep the last square on release. Leave empty for a temporary outline.")]
    [SerializeField] private Material grayscaleOnRelease;

    private Placement placement;
    private WebcamSquareGrayscale region;
    private SquareFrame frame;

    protected override void OnDisable()
    {
        ClearSquare();
        base.OnDisable();
    }

    public void ClearSquare()
    {
        placement = default;
        if (region != null) region.enabled = false;
        SetVerticesDirty();
    }

    private void OnGUI()
    {
        if (placement.placed && GUI.Button(new Rect(10, 180, 200, 30), "Clear square"))
            ClearSquare();
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        if (view == null || !view.isActiveAndEnabled || gestures == null ||
            view.uvRect.width == 0 || view.uvRect.height == 0)
        {
            if (placement.visible) ClearSquare();
            return;
        }

        if (gestures.TryGetPinchPair(out var a, out var b))
        {
            if (region != null) region.enabled = false;
            bool mirroredY = view.texture is WebCamTexture webcam && webcam.videoVerticallyMirrored;
            var unit = new Rect(0, 0, 1, 1);
            a = WebcamHandOverlay.ToLocal(a, unit, view.uvRect, mirroredY);
            b = WebcamHandOverlay.ToLocal(b, unit, view.uvRect, mirroredY);
            float blend = smoothingSeconds > 0f ? 1f - Mathf.Exp(-Time.unscaledDeltaTime / smoothingSeconds) : 1f;
            placement.Drag(a, b, blend);
            SetVerticesDirty();
            return;
        }

        if (placement.dragging)
        {
            placement.Release(grayscaleOnRelease != null && FrameFor(GetPixelAdjustedRect()).side >= 1f);
            SetVerticesDirty();
        }
        if (!placement.placed) return;

        if (region == null)
            region = WebcamSquareGrayscale.Create(this, grayscaleOnRelease);
        region.texture = view.texture;
        region.uvRect = view.uvRect;
        region.enabled = view.texture != null;
    }

    // Store preview-relative points so the outline and grayscale area resize together.
    internal struct Placement
    {
        private Vector2 cornerA, cornerB;
        public bool dragging { get; private set; }
        public bool placed { get; private set; }
        public bool visible => dragging || placed;

        public void Drag(Vector2 a, Vector2 b, float blend)
        {
            if (dragging && blend < 1f)
            {
                if (Vector2.Dot(b - a, cornerB - cornerA) < 0f) (a, b) = (b, a);
                a = Vector2.Lerp(cornerA, a, blend);
                b = Vector2.Lerp(cornerB, b, blend);
            }
            cornerA = a;
            cornerB = b;
            dragging = true;
            placed = false;
        }

        public void Release(bool keep)
        {
            if (!dragging) return;
            dragging = false;
            placed = keep;
        }

        public SquareFrame FrameFor(Rect bounds) => new SquareFrame(
            bounds.min + Vector2.Scale(cornerA, bounds.size),
            bounds.min + Vector2.Scale(cornerB, bounds.size));
    }

    internal SquareFrame FrameFor(Rect bounds) => placement.FrameFor(bounds);

    internal readonly struct SquareFrame
    {
        private readonly Vector2 origin, right, up;
        public readonly float side;

        public SquareFrame(Vector2 a, Vector2 b)
        {
            // Use screen coordinates after the preview flip. The two pinches
            // define the diagonal, so neither corner has to slide along an edge.
            if (a.x > b.x || (a.x == b.x && a.y > b.y)) (a, b) = (b, a);
            origin = a;
            var diagonal = b - a;
            var edge = (diagonal - Vector2.Perpendicular(diagonal)) * 0.5f;
            side = edge.magnitude;
            right = edge.normalized;
            up = Vector2.Perpendicular(right);
        }

        public Vector2 ToCanvas(float x, float y) => origin + right * x + up * y;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!placement.visible) return;
        frame = FrameFor(GetPixelAdjustedRect());
        if (frame.side < 1f) return;

        var square = new Rect(0f, 0f, frame.side, frame.side);
        float scale = Mathf.Max(0.65f, Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) / 720f);
        float stroke = Mathf.Min(lineWidth * scale, square.width * 0.20f);
        if (placement.dragging)
        {
            Color fill = color;
            fill.a *= fillOpacity;
            Quad(mesh, square, fill);
        }
        // A dark inner edge keeps the outline readable against a bright wall.
        Border(mesh, square, stroke * 1.5f, new Color(0.01f, 0.06f, 0.12f, 0.55f * color.a));
        Border(mesh, square, stroke, color);

        float tab = stroke * 2.5f;
        Color highlight = new Color(1f, 1f, 1f, color.a);
        Quad(mesh, new Rect(square.xMin, square.yMin, tab, tab), highlight);
        Quad(mesh, new Rect(square.xMax - tab, square.yMin, tab, tab), highlight);
        Quad(mesh, new Rect(square.xMin, square.yMax - tab, tab, tab), highlight);
        Quad(mesh, new Rect(square.xMax - tab, square.yMax - tab, tab, tab), highlight);
    }

    private void Border(VertexHelper mesh, Rect r, float w, Color32 tint)
    {
        Quad(mesh, new Rect(r.xMin, r.yMin, r.width, w), tint);
        Quad(mesh, new Rect(r.xMin, r.yMax - w, r.width, w), tint);
        Quad(mesh, new Rect(r.xMin, r.yMin + w, w, r.height - 2 * w), tint);
        Quad(mesh, new Rect(r.xMax - w, r.yMin + w, w, r.height - 2 * w), tint);
    }

    private void Quad(VertexHelper mesh, Rect r, Color32 tint)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(frame.ToCanvas(r.xMin, r.yMin), tint, Vector2.zero);
        mesh.AddVert(frame.ToCanvas(r.xMin, r.yMax), tint, Vector2.zero);
        mesh.AddVert(frame.ToCanvas(r.xMax, r.yMax), tint, Vector2.zero);
        mesh.AddVert(frame.ToCanvas(r.xMax, r.yMin), tint, Vector2.zero);
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }
}
