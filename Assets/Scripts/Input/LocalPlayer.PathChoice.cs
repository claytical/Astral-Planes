using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scripted sequences take this player's steering and boost away while they move the ship
/// themselves (path-choice redirect and entry, record close-up, match end).
///
/// Locks are held per owner: input comes back only when every owner has released, and one
/// system's unlock can't release another's (or leave it dangling). Owners are the keys in
/// <see cref="InputLockOwner"/>. With verbose logging, every change logs [INPUT:LOCK].
/// </summary>
public static class InputLockOwner
{
    /// <summary>Path choice locks; path entry releases it, for every player.</summary>
    public const string PathFlow = "PathFlow";
    public const string RecordCloseUp = "RecordCloseUp";
    public const string MatchEnd = "MatchEnd";
}

public partial class LocalPlayer
{
    private readonly HashSet<string> _inputLocks = new();

    private bool _inputLocked => _inputLocks.Count > 0;

    public void SetInputLocked(string owner, bool locked)
    {
        bool changed = locked ? _inputLocks.Add(owner) : _inputLocks.Remove(owner);
        if (changed && GameFlowManager.VerboseLogging)
            Debug.Log($"[INPUT:LOCK] {name}: {(locked ? "+" : "-")}{owner} → [{string.Join(", ", _inputLocks)}]");
    }

    /// <summary>Drops every lock: a new ship or a reset player starts with full control.</summary>
    private void ClearInputLocks()
    {
        if (_inputLocks.Count == 0) return;
        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[INPUT:LOCK] {name}: cleared [{string.Join(", ", _inputLocks)}]");
        _inputLocks.Clear();
    }
}
