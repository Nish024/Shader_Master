using System;
using System.Collections;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Unity.Experimental;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class WebcamHandTracker : MonoBehaviour
{
    [SerializeField] private TextAsset model;
    [SerializeField] private bool waveGrayscale;
    [SerializeField, Range(1, 2)] private int maxHands = 1;
    [SerializeField] private bool showHandLandmarks;
    public bool HasHand { get; private set; }
    public bool IsWaving => Time.realtimeSinceStartup < waveUntil;
    public Vector2 Wrist { get; private set; }
    public HandLandmarkerResult Result { get; private set; }
    private RawImage view;
    private WebcamHandOverlay overlay;
    private Material gray;
    private HandLandmarker tracker;
    private TextureFramePool pool;
    private float waveUntil, lastSeen;
    private int width, height;
    private WaveMotion first, second;
    private long timestamp;

    private void OnEnable()
    {
        view = GetComponent<RawImage>();
        gray = view.material;
        if (waveGrayscale) view.material = null;
        StartCoroutine(Track());
    }

    private void Update()
    {
        if (waveGrayscale) view.material = IsWaving ? gray : null;
    }

    private void LateUpdate()
    {
        bool visible = showHandLandmarks && HasHand && view.isActiveAndEnabled;
        if (visible && overlay == null)
            overlay = WebcamHandOverlay.Create(view, this);
        if (overlay != null) overlay.enabled = visible;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (overlay != null) overlay.enabled = false;
        tracker?.Close(); tracker = null;
        pool?.Dispose(); pool = null;
        if (waveGrayscale && view != null) view.material = gray;
        HasHand = false;
        first = second = default;
        waveUntil = 0; timestamp = 0; Result = default;
    }

    private IEnumerator Track()
    {
        if (model == null) { Debug.LogWarning("Assign the hand landmarker model."); yield break; }
        var baseOptions = new BaseOptions(BaseOptions.Delegate.CPU, modelAssetBuffer: model.bytes);
        var options = new HandLandmarkerOptions(baseOptions, runningMode: RunningMode.VIDEO, numHands: maxHands);
        tracker = HandLandmarker.CreateFromOptions(options, null);
        var result = HandLandmarkerResult.Alloc(maxHands);
        while (enabled)
        {
            var webcam = view.texture as WebCamTexture;
            if (webcam == null || !webcam.isPlaying || webcam.width <= 16)
            {
                HasHand = false;
                first = second = default;
                waveUntil = 0;
                yield return null; continue;
            }
            if (!webcam.didUpdateThisFrame)
            {
                if (Time.realtimeSinceStartup - lastSeen > 0.5f) HasHand = false;
                yield return null;
                continue;
            }
            if (pool == null || width != webcam.width || height != webcam.height)
            {
                pool?.Dispose();
                width = webcam.width; height = webcam.height;
                pool = new TextureFramePool(width, height, TextureFormat.RGBA32, 1);
            }
            yield return new WaitForEndOfFrame();
            if (webcam == null || !webcam.isPlaying) continue;
            if (!pool.TryGetTextureFrame(out var frame)) { yield return null; continue; }
            frame.ReadTextureOnCPU(webcam, false, !webcam.videoVerticallyMirrored);
            using (var image = frame.BuildCPUImage())
            {
                timestamp = Math.Max(timestamp + 1, (long)(Time.realtimeSinceStartupAsDouble * 1000));
                HasHand = tracker.TryDetectForVideo(image, timestamp, null, ref result);
                Result = result;
                if (HasHand && result.handLandmarks != null && result.handLandmarks.Count > 0 &&
                    result.handLandmarks[0].landmarks?.Count >= 21)
                {
                    if (overlay != null && overlay.enabled) overlay.SetVerticesDirty();
                    var p = result.handLandmarks[0].landmarks[0];
                    Wrist = new Vector2(p.x, p.y);
                    Vector2? other = null;
                    if (result.handLandmarks.Count > 1 && result.handLandmarks[1].landmarks?.Count >= 21)
                    {
                        var q = result.handLandmarks[1].landmarks[0];
                        other = new Vector2(q.x, q.y);
                    }
                    lastSeen = Time.realtimeSinceStartup;
                    if (WaveMotion.UpdatePair(ref first, ref second, Wrist, other, lastSeen))
                        waveUntil = lastSeen + 0.7f;
                }
                else HasHand = false;
            }
            frame.Release();
        }
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 200, 56), HasHand ? (IsWaving ? "Hand tracked: waving" : "Hand tracked") : "Searching for hand");
        showHandLandmarks = GUI.Toggle(new Rect(24, 37, 176, 24), showHandLandmarks, "Show hand landmarks");
    }

}

// Match by wrist proximity so a change in MediaPipe's list order isn't a wave.
internal struct WaveMotion
{
    private Vector2 wrist;
    private float extreme, lastTurn, lastSeen;
    private int direction;
    private bool tracked;

    private float Distance(Vector2 point, float now) =>
        tracked && now - lastSeen <= 0.5f ? Vector2.Distance(wrist, point) : 1.5f;

    public static bool UpdatePair(ref WaveMotion a, ref WaveMotion b, Vector2 p, Vector2? q, float now)
    {
        float direct = a.Distance(p, now);
        float swapped = b.Distance(p, now);
        if (q.HasValue)
        {
            direct += b.Distance(q.Value, now);
            swapped += a.Distance(q.Value, now);
        }
        if (swapped < direct) (a, b) = (b, a);
        bool waved = a.Sample(p, now);
        if (q.HasValue) waved |= b.Sample(q.Value, now);
        return waved;
    }

    private bool Sample(Vector2 point, float now)
    {
        if (Distance(point, now) > 0.30f)
        {
            direction = 0;
            extreme = point.x;
            lastTurn = 0;
        }
        tracked = true;
        wrist = point;
        lastSeen = now;
        float delta = point.x - extreme;
        if (direction != 0 && delta * direction > 0)
        {
            extreme = point.x;
            return false;
        }
        if (Mathf.Abs(delta) <= 0.04f) return false;

        bool reversal = direction != 0;
        direction = delta > 0 ? 1 : -1;
        extreme = point.x;
        if (!reversal) return false;
        bool wave = lastTurn == 0 || now - lastTurn < 1.5f;
        lastTurn = now;
        return wave;
    }
}
