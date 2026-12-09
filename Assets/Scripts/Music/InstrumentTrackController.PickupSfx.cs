using UnityEngine;
using Random = UnityEngine.Random;

// SFX: Collection "Pickup Tick" (A2). Clips and levels live on AudioMixConfig.
public partial class InstrumentTrackController
{
    private void EnsurePickupSfxSource()
    {
        if (pickupSfxSource != null) return;

        // Dedicated 2D one-shot source (never touches drum loop sources).
        var go = new GameObject("TrackPickupSFX");
        go.transform.SetParent(transform, worldPositionStays: false);

        pickupSfxSource = go.AddComponent<AudioSource>();
        pickupSfxSource.playOnAwake = false;
        pickupSfxSource.loop = false;
        pickupSfxSource.spatialBlend = 0f; // 2D
        pickupSfxSource.volume = 1f;       // volume scaled per PlayOneShot call
        pickupSfxSource.outputAudioMixerGroup = AudioMixConfig.ResolveEffects(effectsMixerGroup);
    }

    private void PlayPickupTick(InstrumentTrack track)
    {
        if (track == null) return;

        var mix = AudioMixConfig.Instance;
        if (mix == null) return;

        EnsurePickupSfxSource();
        if (pickupSfxSource == null) return;

        var clip = mix.PickupTickFor(track.assignedRole);
        if (clip == null) return; // nothing configured yet

        float prevPitch = pickupSfxSource.pitch;
        if (mix.pickupTickPitchJitter > 0f)
            pickupSfxSource.pitch = 1f + Random.Range(-mix.pickupTickPitchJitter, mix.pickupTickPitchJitter);

        pickupSfxSource.PlayOneShot(clip, mix.pickupTickVolume);
        pickupSfxSource.pitch = prevPitch;
    }

    public void NotifyCollected(InstrumentTrack track)
    {
        PlayPickupTick(track);
    }
}
