using UnityEngine;

[CreateAssetMenu(
    fileName = "RoleMotifNoteSetConfig",
    menuName = "Astral Planes/Music/Motif/Role Motif NoteSet Config")]
public class RoleMotifNoteSetConfig : ScriptableObject
{
    [Header("Identity")]
    public string id;
    public MusicalRoleProfile roleProfile;
    public MusicalRole role => roleProfile != null ? roleProfile.role : MusicalRole.None;

    [Header("Authored Riff")]
    public RiffAsset riff;
    
    // Node lifetime moved to MotifProfile.captureWindow (seconds tiers, 2026-12-13); the old
    // mineNodeExpireAfterLoops key left in note set assets is ignored.

    [Header("Note Ascension")]
    [Tooltip("How many drum loops collected notes take to rise to the ascension line (before the per-extra-bin bonus). 0 = use InstrumentTrackConfig.defaultAscendLoops.")]
    [Min(0)]
    public int ascendLoops = 0;
}