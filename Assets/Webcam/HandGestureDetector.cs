using System.Collections.Generic;
using Landmark = Mediapipe.Tasks.Components.Containers.Landmark;
using Landmarks = Mediapipe.Tasks.Components.Containers.Landmarks;
using UnityEngine;
using UnityEngine.Events;

// Consume the last completed camera sample before regular Update() effect scripts run.
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(WebcamHandTracker))]
public sealed class HandGestureDetector : MonoBehaviour
{
    [Header("Sensitivity")]
    [Tooltip("Thumb-to-index gap as a fraction of palm width. Higher values make a pinch easier.")]
    [SerializeField, Range(0.1f, 0.65f)] private float pinchThreshold = 0.32f;
    [Tooltip("Minimum curl of each of the four fingers to recognize a fist.")]
    [SerializeField, Range(0.45f, 0.95f)] private float fistThreshold = 0.60f;
    [SerializeField] private bool showGestureStatus = true;

    [Header("Effect switches (true on start, false on release)")]
    public UnityEvent<bool> onPinchChanged = new UnityEvent<bool>();
    public UnityEvent<bool> onFistChanged = new UnityEvent<bool>();
    public UnityEvent<bool> onOpenPalmChanged = new UnityEvent<bool>();
    public UnityEvent<bool> onWaveChanged = new UnityEvent<bool>();

    public bool IsPinching => pinch.active;
    public int PinchCount { get; private set; }
    public bool PinchStarted => pinch.started;
    public bool PinchReleased => pinch.released;
    public bool IsFist => fist.active;
    public bool FistStarted => fist.started;
    public bool FistReleased => fist.released;
    public bool IsOpenPalm => palm.active;
    public bool OpenPalmStarted => palm.started;
    public bool OpenPalmReleased => palm.released;
    public bool IsWaving => wave.active;
    public bool WaveStarted => wave.started;
    public bool WaveReleased => wave.released;

    public float PinchStrength { get; private set; }
    public float FistStrength { get; private set; }

    private WebcamHandTracker tracker;
    private GestureSwitch pinch, fist, palm, wave;

    private void Awake() => tracker = GetComponent<WebcamHandTracker>();

    private void Update()
    {
        var hands = tracker.HasHand ? tracker.Result.handWorldLandmarks : null;
        Evaluate(hands, tracker.IsWaving);
    }

    private void OnDisable()
    {
        Evaluate(null, false);
        pinch = fist = palm = wave = default;
    }

    // Midpoints in the same normalized camera coordinates as the hand landmarks.
    // The two results have no fixed left/right order.
    public bool TryGetPinchPair(out Vector2 a, out Vector2 b)
    {
        a = b = default;
        if (PinchCount != 2 || !tracker.HasHand) return false;
        var hands = tracker.Result.handLandmarks;
        if (hands == null || hands.Count != 2) return false;
        return TryMidpoint(hands[0], out a) && TryMidpoint(hands[1], out b);
    }

    private static bool TryMidpoint(Mediapipe.Tasks.Components.Containers.NormalizedLandmarks hand,
                                    out Vector2 midpoint)
    {
        midpoint = default;
        if (hand.landmarks == null || hand.landmarks.Count < 21) return false;
        var thumb = hand.landmarks[4];
        var index = hand.landmarks[8];
        midpoint = new Vector2(thumb.x + index.x, thumb.y + index.y) * 0.5f;
        return true;
    }

    // Evaluate each hand independently. An effect remains active until the last
    // matching hand releases, even when MediaPipe changes the detection order.
    internal void Evaluate(List<Landmarks> hands, bool waving)
    {
        int tight = 0, held = 0;
        bool closed = false, open = false;
        PinchStrength = FistStrength = 0f;
        if (hands != null)
        {
            foreach (var hand in hands)
            {
                if (!HandPoseMetrics.TryMeasure(hand.landmarks, out var pose)) continue;
                bool isFist = pose.minCurl >= fistThreshold - (IsFist ? 0.10f : 0f);
                closed |= isFist;
                FistStrength = Mathf.Max(FistStrength, pose.meanCurl);

                // A fist often places the thumb next to the index finger too.
                if (isFist) continue;
                bool isPinch = pose.gap <= pinchThreshold + (IsPinching ? 0.12f : 0f);
                if (pose.gap <= pinchThreshold) tight++;
                if (isPinch) held++;
                PinchStrength = Mathf.Max(PinchStrength, Mathf.InverseLerp(1f, pinchThreshold, pose.gap));
                open |= !isPinch && pose.maxCurl <= (IsOpenPalm ? 0.28f : 0.18f)
                                 && pose.gap >= (IsOpenPalm ? 0.46f : 0.56f);
            }
        }

        // A loose hold can sustain a pinch, but cannot start a second one.
        PinchCount = Mathf.Max(tight, Mathf.Min(PinchCount, held));
        pinch.Set(PinchCount > 0);
        fist.Set(closed);
        palm.Set(open);
        wave.Set(waving);
        pinch.Notify(onPinchChanged);
        fist.Notify(onFistChanged);
        palm.Notify(onOpenPalmChanged);
        wave.Notify(onWaveChanged);
    }

    private struct GestureSwitch
    {
        public bool active, started, released;

        public void Set(bool next)
        {
            started = next && !active;
            released = !next && active;
            active = next;
        }

        public void Notify(UnityEvent<bool> changed)
        {
            if (started || released) changed.Invoke(active);
        }
    }

    private void OnGUI()
    {
        if (!showGestureStatus) return;
        GUI.Box(new Rect(10, 70, 200, 104), "Gestures");
        GUI.Label(new Rect(24, 94, 100, 22), PinchCount == 2 ? "Pinch  •  both" : IsPinching ? "Pinch  •  one" : "Pinch");
        GUI.Label(new Rect(24, 117, 170, 22), IsFist ? "Fist  •  active" : "Fist");
        GUI.Label(new Rect(24, 141, 88, 22), IsOpenPalm ? "Palm  •  on" : "Palm  •  off");
        GUI.Label(new Rect(114, 141, 88, 22), IsWaving ? "Wave  •  on" : "Wave  •  off");
        DrawMeter(99, PinchStrength);
        DrawMeter(122, FistStrength);
    }

    private static void DrawMeter(float y, float strength)
    {
        var previous = GUI.color;
        GUI.color = new Color(0, 0, 0, 0.45f);
        GUI.DrawTexture(new Rect(124, y, 70, 8), Texture2D.whiteTexture);
        GUI.color = new Color(0.25f, 1f, 0.48f);
        if (strength > 0) GUI.DrawTexture(new Rect(124, y, 70 * strength, 8), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}

// MediaPipe world landmarks use the same units on all three axes, independent
// of the preview's aspect ratio, horizontal flip and screen resolution.
internal struct HandPoseMetrics
{
    public float gap, minCurl, maxCurl, meanCurl;

    public static bool TryMeasure(List<Landmark> hand, out HandPoseMetrics pose)
    {
        pose = default;
        if (hand == null || hand.Count < 21) return false;
        Vector3 Point(int i) => new Vector3(hand[i].x, hand[i].y, hand[i].z);

        float palmWidth = Vector3.Distance(Point(5), Point(17));
        if (palmWidth < 0.0001f) return false;
        pose.gap = Vector3.Distance(Point(4), Point(8)) / palmWidth;
        pose.minCurl = 1f;
        Vector3 wrist = Point(0);
        for (int tip = 8; tip <= 20; tip += 4)
        {
            Vector3 joint = Point(tip - 2);
            Vector3 middle = Point(tip - 1);
            Vector3 end = Point(tip);
            float length = Vector3.Distance(joint, middle) + Vector3.Distance(middle, end);
            if (length < 0.0001f) return false;

            // Extended tips reach farther from the wrist than their middle joint.
            // Divide by finger length so a short pinky counts as much as an index.
            float reach = (Vector3.Distance(end, wrist) - Vector3.Distance(joint, wrist)) / length;
            float curl = Mathf.InverseLerp(0.9f, -0.5f, reach);
            pose.minCurl = Mathf.Min(pose.minCurl, curl);
            pose.maxCurl = Mathf.Max(pose.maxCurl, curl);
            pose.meanCurl += curl * 0.25f;
        }
        return true;
    }
}
