using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class SuperNode : MonoBehaviour
{
    [SerializeField] public  DrumTrack     drumTrack;

    [Header("Track Nodes")]
    [SerializeField] private GameObject trackNodePrefab;
    [SerializeField] private float      spawnRadius = 1f;

    public System.Action OnResolved;

    private GameFlowManager _gfm;
    // Lazy: GameFlowManager may not exist yet in Awake. Unity null check (not ??=), so a destroyed one re-resolves.
    private GameFlowManager Gfm => _gfm != null ? _gfm : (_gfm = GameFlowManager.Instance);
    private bool            _resolvedFired;
    private float           _difficulty01;
    private int             _pendingChaseCount;
    // True unless any shard resolves uncaught (expired). Vacuously true with zero shards.
    private bool            _allShardsCaught = true;
    public  bool            AllShardsCaught => _allShardsCaught;

    private void Awake()
    {

        if (drumTrack == null)
        {
            drumTrack = Gfm != null ? Gfm.ResolveDrumTrack() : FindAnyObjectByType<DrumTrack>();
        }
    }

    public void Initialize(SoloVoice sv, DrumTrack drum,
                           InstrumentTrack initiatingTrack,
                           List<InstrumentTrack> shardTracks,
                           ChordProgressionProfile alternateProgression,
                           float difficulty01)
    {
        drumTrack     = drum;
        _difficulty01 = difficulty01;

        SpawnAllTrackNodes(shardTracks);

        if (_pendingChaseCount == 0)
        {
            FireResolvedOnce();
            Despawn();
        }
    }

    private void SpawnAllTrackNodes(List<InstrumentTrack> tracks)
    {
        if (trackNodePrefab == null || tracks == null || tracks.Count == 0) return;

        int count = tracks.Count;
        for (int i = 0; i < count; i++)
        {
            float angle = 2f * Mathf.PI * i / count;
            Vector2 offset   = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spawnRadius;
            Vector2 spawnPos = (Vector2)transform.position + offset;

            var go = Instantiate(trackNodePrefab, spawnPos, Quaternion.identity);
            var node = go.GetComponent<SuperNodeTrackNode>();
            if (node == null)
            {
                Debug.LogError("[SuperNode] trackNodePrefab missing SuperNodeTrackNode component.");
                Destroy(go);
                continue;
            }

            _pendingChaseCount++;
            node.Setup(tracks[i], _difficulty01, drumTrack, count);
            node.OnResolved = OnTrackNodeResolved;
        }
    }

    private void OnTrackNodeResolved(bool wasCaught)
    {
        if (!wasCaught) _allShardsCaught = false;
        _pendingChaseCount--;
        if (_pendingChaseCount <= 0)
        {
            FireResolvedOnce();
            Despawn();
        }
    }

    private void Despawn()
    {
        var explode = GetComponent<Explode>();
        if (explode != null) explode.Permanent();
        else Destroy(gameObject);
    }

    private void FireResolvedOnce()
    {
        if (_resolvedFired) return;
        _resolvedFired = true;
        Gfm?.controller?.UpdateVisualizer();
        OnResolved?.Invoke();
    }
}
