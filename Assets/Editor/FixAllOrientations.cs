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
    // Per-character correct childXRotation values (matches CharacterData assets & ARCharacter.cs Awake fix)
    private static readonly Dictionary<string, float> ChildXRotations = new Dictionary<string, float>
    {
        // Group A: glTFast leaves child(0) at -90°X; clearing to 0 makes mesh upright
        { "BlueWhale",   0f },
        { "Crocodile",   0f },
        { "Crow",        0f },
        { "PhoenixBird", 0f },
        { "ToonCat",     0f },
        { "Zombie",      0f },
        // Special cases set by ARCharacter.Awake
        { "Wolf",        90f },
        { "HoverCar",   -90f },
        // Group B: Z-up mesh data needs -90°X to become Y-up
        { "CartoonCar", -90f },
        { "Dragon",     -90f },
        { "SportCar",   -90f },
        { "TRex",       -90f },
    };

    [MenuItem("Tools/AR Adventure/Fix All Character Orientations")]
    public static void FixOrientations()
    {
        int fixed_count = 0;
        int skipped = 0;

        // Find all ARCharacter components in the open scene
        var allAR = Object.FindObjectsOfType<ARCharacter>(true);
        if (allAR.Length == 0)
        {
            Debug.LogWarning("[FixAllOrientations] No ARCharacter components found in open scene. Open ARCharacterWorld.unity first.");
            return;
        }

        foreach (var arc in allAR)
        {
            string charName = arc.characterName;
            if (!ChildXRotations.TryGetValue(charName, out float xRot))
            {
                Debug.LogWarning($"[FixAllOrientations] No entry for character: '{charName}' — skipping.");
                skipped++;
                continue;
            }

            if (arc.transform.childCount == 0)
            {
                Debug.LogWarning($"[FixAllOrientations] {charName} has no children — model may not be assigned.");
                skipped++;
                continue;
            }

            var child0 = arc.transform.GetChild(0);
            Quaternion newRot = Quaternion.Euler(xRot, 0f, 0f);

            if (Quaternion.Angle(child0.localRotation, newRot) > 0.1f)
            {
                Undo.RecordObject(child0, $"Fix orientation: {charName}");
                child0.localRotation = newRot;
                EditorUtility.SetDirty(child0.gameObject);
                Debug.Log($"[FixAllOrientations] ✓ {charName}: child(0).localRotation set to Euler({xRot}, 0, 0)");
                fixed_count++;
            }
            else
            {
                Debug.Log($"[FixAllOrientations] {charName}: already correct — no change needed.");
            }
        }

        Debug.Log($"[FixAllOrientations] Done. Fixed: {fixed_count} | Already correct or skipped: {skipped + (allAR.Length - fixed_count - skipped)}");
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
