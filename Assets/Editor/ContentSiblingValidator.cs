using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Content SOs carry their look/sound in a sibling asset (SO_GAMEPLAY_PRESENTATION_AUDIT §4):
/// MotifProfile.audio → MotifAudioProfile, MusicalRoleProfile.presentation → MusicalRolePresentation.
/// Validate reports any missing link and any drum clip that no longer fits its motif's phrase (the
/// entry loop is the transport clock). Create makes an empty sibling next to each unlinked asset.
/// </summary>
public static class ContentSiblingValidator
{
    [MenuItem("Tools/Astral Planes/Validate Content Siblings")]
    public static void Validate()
    {
        int motifs = 0, roles = 0, problems = 0;

        foreach (var motif in LoadAll<MotifProfile>())
        {
            motifs++;
            if (motif.audio == null)
            {
                problems++;
                Debug.LogWarning($"[ContentSiblings] Motif '{motif.name}' has no MotifAudioProfile — its drums and bridge sample are silent.", motif);
                continue;
            }
            problems += motif.audio.ValidateClipsAgainst(motif.bpm, motif.stepsPerLoop, motif);
        }

        foreach (var role in LoadAll<MusicalRoleProfile>())
        {
            roles++;
            if (role.presentation != null) continue;
            problems++;
            Debug.LogWarning($"[ContentSiblings] Musical role profile '{role.name}' has no MusicalRolePresentation — it will play preset 0 in magenta.", role);
        }

        string msg = $"[ContentSiblings] Checked {motifs} motifs and {roles} musical role profiles: {problems} problem(s).";
        if (problems == 0) Debug.Log(msg); else Debug.LogWarning(msg);
    }

    [MenuItem("Tools/Astral Planes/Create Missing Content Siblings")]
    public static void CreateMissing()
    {
        int made = 0;
        foreach (var motif in LoadAll<MotifProfile>())
        {
            if (motif.audio != null) continue;
            motif.audio = CreateNextTo<MotifAudioProfile>(motif, " Audio");
            EditorUtility.SetDirty(motif);
            made++;
        }
        foreach (var role in LoadAll<MusicalRoleProfile>())
        {
            if (role.presentation != null) continue;
            role.presentation = CreateNextTo<MusicalRolePresentation>(role, " Presentation");
            EditorUtility.SetDirty(role);
            made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[ContentSiblings] Created {made} sibling asset(s). New ones hold class defaults — fill them in.");
    }

    private static T CreateNextTo<T>(Object owner, string suffix) where T : ScriptableObject
    {
        string ownerPath = AssetDatabase.GetAssetPath(owner);
        string dir = Path.GetDirectoryName(ownerPath);
        string path = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(dir, owner.name + suffix + ".asset"));
        var asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static System.Collections.Generic.IEnumerable<T> LoadAll<T>() where T : Object
    {
        foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (a != null) yield return a;
        }
    }
}
