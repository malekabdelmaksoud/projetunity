#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ARAdventure;

/// <summary>
/// Tools > AR Adventure > Fix All Character Orientations
/// Iterates every ImageTarget in the open scene, finds the ARCharacter child,
/// and applies the correct child(0).localRotation based on our per-character
/// analysis of the glTFast import pipeline.
/// </summary>
public static class FixAllOrientations
{
    // All characters should have identity rotation on child(0).
    // The mesh data is already Y-up after glTFast import.

    [MenuItem("Tools/AR Adventure/Fix All Character Orientations")]
    public static void FixOrientations()
    {
        int fixed_count = 0;

        // Find all ARCharacter components in the open scene
        var allAR = Object.FindObjectsOfType<ARCharacter>(true);
        if (allAR.Length == 0)
        {
            Debug.LogWarning("[FixAllOrientations] No ARCharacter components found in open scene.");
            return;
        }

        foreach (var arc in allAR)
        {
            string charName = arc.characterName;

            if (arc.transform.childCount == 0)
            {
                Debug.LogWarning($"[FixAllOrientations] {charName} has no children — model may not be assigned.");
                continue;
            }

            var child0 = arc.transform.GetChild(0);

            // Clear child(0) to identity — mesh data is already Y-up from glTFast
            if (Quaternion.Angle(child0.localRotation, Quaternion.identity) > 0.1f)
            {
                Undo.RecordObject(child0, $"Fix orientation: {charName}");
                child0.localRotation = Quaternion.identity;
                EditorUtility.SetDirty(child0.gameObject);
                Debug.Log($"[FixAllOrientations] ✓ {charName}: child(0) cleared to identity");
                fixed_count++;
            }
            else
            {
                Debug.Log($"[FixAllOrientations] {charName}: already identity.");
            }
        }

        Debug.Log($"[FixAllOrientations] Done. Fixed: {fixed_count} of {allAR.Length}");
    }

    [MenuItem("Tools/AR Adventure/Report Character Rotations")]
    public static void ReportRotations()
    {
        var allAR = Object.FindObjectsOfType<ARCharacter>(true);
        Debug.Log($"[ReportRotations] Found {allAR.Length} ARCharacter components:");
        foreach (var arc in allAR)
        {
            string child0Info = arc.transform.childCount > 0
                ? $"child(0) localEuler = {arc.transform.GetChild(0).localEulerAngles}"
                : "NO CHILDREN";
            string rootInfo = $"root localEuler = {arc.transform.localEulerAngles}";
            Debug.Log($"  • {arc.characterName}: {rootInfo} | {child0Info}");
        }
    }
}
#endif
