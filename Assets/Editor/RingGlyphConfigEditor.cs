using UnityEditor;

// Inspector for both ring glyph config modes (InGameRingGlyphConfig / PlaybackRingGlyphConfig):
// the default inspector plus warnings when the notation-line knobs are set so high the notches
// stop reading as notes. Mode-specific fields live on the subclasses, so no field lists are kept here.
[CustomEditor(typeof(RingGlyphConfig), true)]
public class RingGlyphConfigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawContourWarnings();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        serializedObject.ApplyModifiedProperties();
    }

    void DrawContourWarnings()
    {
        var depth = serializedObject.FindProperty("tugDepthFraction");
        var width = serializedObject.FindProperty("tugHalfWidthRad");
        var segs  = serializedObject.FindProperty("segments");
        if (depth != null && depth.floatValue >= 0.95f)
            EditorGUILayout.HelpBox("tugDepthFraction ≥ 0.95: notches reach the glyph center, and travel dots, tethers and fireworks land there too.", MessageType.Warning);
        if (width != null && width.floatValue >= 1.2f)
            EditorGUILayout.HelpBox("tugHalfWidthRad ≥ 1.2: each notch spans over a third of the ring, so neighboring notes merge and the whole contour collapses inward.", MessageType.Warning);
        if (segs != null && segs.intValue < 128)
            EditorGUILayout.HelpBox("segments < 128: notches will look faceted.", MessageType.Info);
    }
}
