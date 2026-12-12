using UnityEngine;

// Note wave marker pass: after everything else has moved markers this frame, placed notes hide
// and carried tracks' open slots show as dots (solid; inverted at the on-deck note's original step) at their release-velocity preview height.
// Hidden committed markers still ride their note on the wave (top of its resting envelope), so
// everything anchored to a marker — ring preview tethers, ring travel dots, the ascent event —
// starts on the wave rather than on the timeline's bottom edge.
public partial class NoteVisualizer
{
    private void LateUpdate()
    {
        // After vehicles / tethers have touched markers this frame.
        if (_waveActiveThisFrame) ApplyWaveMarkers();
    }

    // Placed notes and slots of uncarried tracks: hidden (placed notes kept on their wave). Open
    // slots of carried tracks: a dot whose height previews the release velocity if committed now.
    private void ApplyWaveMarkers()
    {
        float bottomY = GetBottomWorldY();
        float topY = GetTopWorldY();
        VehicleConfig cfg = GetWaveVehicleConfig();
        PruneWaveOnDeckSteps();

        foreach (var kv in noteMarkers)
        {
            var tf = kv.Value;
            if (tf == null) continue;
            var track = kv.Key.Item1;
            var vnm = tf.GetComponent<VisualNoteMarker>();
            var tag = tf.GetComponent<MarkerTag>();
            bool openSlot = tag != null && tag.isPlaceholder && !tag.isAscending && IsWaveTrackCarried(track);

            if (!openSlot)
            {
                if (vnm != null) vnm.SetWaveHidden(true);
                if (tag != null && !tag.isPlaceholder) SnapMarkerToWaveNote(tf, track, kv.Key.Item2, bottomY, topY);
                continue;
            }

            if (vnm != null)
            {
                vnm.SetWaveHidden(false);
                // Halfway (by default) toward the colour of the note being placed; alpha from the slot colour.
                var tint = Color.Lerp(WaveCfg.placeholderColor, GetWaveColor(track), WaveCfg.placeholderTint01);
                tint.a = WaveCfg.placeholderColor.a;
                // The on-deck note's original step (perfect match): inverted ink dot; the rest solid.
                vnm.SetWaveDot(tint, WaveCfg.placeholderSize, solid: !IsWaveOnDeckStep(track, kv.Key.Item2));
            }

            float vel = PreviewReleaseVelocity(track, kv.Key.Item2, cfg);
            var wp = tf.position;
            // Same frame as the wave: Carrier rises from the lane line, Envelope from the frame
            // bottom, scaled like a full-swell note.
            GetWaveLaneSpan(track, bottomY, topY, out float laneMin, out float laneMax);
            float laneH = laneMax - laneMin;
            bool carrierStyle = WaveCfg.style == NoteWaveStyle.Carrier;
            float baseY = carrierStyle ? (laneMin + laneMax) * 0.5f : laneMin;
            float scaleY = carrierStyle ? laneH * 0.5f : laneH;
            wp.y = baseY + Mathf.Clamp01(vel / 127f) * WaveCfg.playHeight01 * scaleY;
            tf.position = wp;
        }
    }

    // Same gate maths as Vehicle.TryReleaseQueuedNote: distance from the playhead to the slot,
    // through the vehicle's arm-ahead and grace windows.
    private float PreviewReleaseVelocity(InstrumentTrack track, int step, VehicleConfig cfg)
    {
        if (cfg == null || track == null || track.controller == null || _drum == null) return Vehicle.ReleaseVelocityMin;
        if (!track.controller.TryGetRawPlayheadAbsStep(out double rawAbs, out _, out int totalSteps)) return Vehicle.ReleaseVelocityMin;
        int total = Mathf.Max(1, Mathf.Max(totalSteps, track.GetTotalSteps()));
        double fwd = ((step - rawAbs) % total + total) % total;
        double back = total - fwd;
        float armSteps = cfg.EffectiveArmAheadSteps(_drum.Clock.StepSec);
        Vehicle.TryGetReleaseWindowVelocity(fwd, back, armSteps, cfg.manualReleaseGracePeriodSteps, out float vel);
        return vel;
    }

    private static VehicleConfig GetWaveVehicleConfig()
    {
        var vehicles = GameRefs.Vehicles;
        if (vehicles == null) return null;
        for (int i = 0; i < vehicles.Count; i++)
            if (vehicles[i] != null && vehicles[i].Config != null) return vehicles[i].Config;
        return null;
    }
}
