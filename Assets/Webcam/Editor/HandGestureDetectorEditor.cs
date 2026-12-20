using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HandGestureDetector))]
public sealed class HandGestureDetectorEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        if (Application.isPlaying)
        {
            var gestures = (HandGestureDetector)target;
            EditorGUILayout.LabelField("Live gestures", EditorStyles.boldLabel);
            Meter("Pinch", gestures.PinchStrength, gestures.IsPinching);
            Meter("Fist", gestures.FistStrength, gestures.IsFist);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.Toggle("Open palm", gestures.IsOpenPalm);
                EditorGUILayout.Toggle("Wave", gestures.IsWaving);
            }
            EditorGUILayout.Space();
        }
        DrawDefaultInspector();
    }

    private static void Meter(string name, float value, bool active)
    {
        string state = active ? "  (active)" : "";
        EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), value, $"{name}  {value:F2}{state}");
    }
}
