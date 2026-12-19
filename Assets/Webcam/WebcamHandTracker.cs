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
    public bool HasHand { get; private set; }
    public bool IsWaving => Time.realtimeSinceStartup < waveUntil;
    public Vector2 Wrist { get; private set; }
    public HandLandmarkerResult Result { get; private set; }
    private RawImage view;
    private Material gray;
    private HandLandmarker tracker;
    private TextureFramePool pool;
    private float anchor, extreme, lastTurn, waveUntil, lastSeen;
    private int direction, width, height;
    private bool havePosition;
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

    private void OnDisable()
    {
        StopAllCoroutines();
        tracker?.Close(); tracker = null;
        pool?.Dispose(); pool = null;
        if (waveGrayscale && view != null) view.material = gray;
        HasHand = false; havePosition = false; direction = 0;
        waveUntil = 0; timestamp = 0; Result = default;
    }

    private IEnumerator Track()
    {
        if (model == null) { Debug.LogWarning("Assign the hand landmarker model."); yield break; }
        var baseOptions = new BaseOptions(BaseOptions.Delegate.CPU, modelAssetBuffer: model.bytes);
        var options = new HandLandmarkerOptions(baseOptions, runningMode: RunningMode.VIDEO, numHands: 1);
        tracker = HandLandmarker.CreateFromOptions(options, null);
        var result = HandLandmarkerResult.Alloc(1);
        while (enabled)
        {
            var webcam = view.texture as WebCamTexture;
            if (webcam == null || !webcam.isPlaying || webcam.width <= 16)
            {
                HasHand = false; havePosition = false;
                yield return null; continue;
            }
            if (!webcam.didUpdateThisFrame) { yield return null; continue; }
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
                if (HasHand && result.handLandmarks != null && result.handLandmarks.Count > 0 && result.handLandmarks[0].landmarks.Count > 0)
                {
                    var p = result.handLandmarks[0].landmarks[0];
                    Wrist = new Vector2(p.x, p.y);
                    lastSeen = Time.realtimeSinceStartup; DetectWave(p.x);
                }
                else { HasHand = false; if (Time.realtimeSinceStartup - lastSeen > 0.5f) { havePosition = false; direction = 0; lastTurn = 0; } }
            }
            frame.Release();
        }
    }
    private void DetectWave(float x)
    {
        if (!havePosition) { anchor = extreme = x; havePosition = true; return; }
        if (direction == 0) { if (Mathf.Abs(x - anchor) > 0.04f) { direction = x > anchor ? 1 : -1; extreme = x; } return; }
        if ((x - extreme) * direction > 0) extreme = x;
        else if ((extreme - x) * direction > 0.04f)
        {
            direction = -direction; extreme = x;
            var now = Time.realtimeSinceStartup;
            if (lastTurn == 0 || now - lastTurn < 1.5f) waveUntil = now + 0.7f;
            lastTurn = now;
        }
    }
    private void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 200, 30), HasHand ? (IsWaving ? "Hand tracked: waving" : "Hand tracked") : "Searching for hand");
    }

}