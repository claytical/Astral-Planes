using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Freezes a run when a player's controller disconnects, until every player has one again and
/// someone chooses Resume.
///
/// Unlike the Paused menu (a soft pause), this really stops the game: timeScale 0 for gameplay, and
/// AudioListener.pause, which also freezes AudioSettings.dspTime, so the transport and everything
/// scheduled on it resume in sync.
///
/// It polls <see cref="LocalPlayer.ControllerLost"/> rather than listening for events, so a
/// controller lost while a scene was loading is caught too. The same controller coming back is
/// re-paired by the Input System; any button on an unused controller hands that one to the player.
/// Lives on GameFlowManager's persistent object (GameFlowManager.QuitFlow).
/// </summary>
[DefaultExecutionOrder(-100)] // before ModalMenu: the press that hands over a controller must not also pick Resume
public class ControllerDisconnectPause : MonoBehaviour
{
    private static ControllerDisconnectPause _instance;

    private bool _frozen;
    private bool _suspended;     // the run is being torn down; ignore it until the next scene
    private bool _resumeChosen;
    private ModalMenuSpec _spec; // our prompt, once shown for this freeze
    private LocalPlayer _promptedFor; // who the prompt is waiting on; null = everyone is back

    private void OnEnable()
    {
        _instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Release();
        if (_instance == this) _instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _suspended = false;

    /// <summary>The run is ending or restarting: unfreeze now, because the teardown needs time to run.</summary>
    public static void CancelForTeardown()
    {
        if (_instance == null) return;
        _instance._suspended = true;
        _instance.Release();
    }

    private void Update()
    {
        var gfm = GameFlowManager.Instance;
        if (_suspended || gfm == null || gfm.CurrentState != GameState.Playing || gfm.MatchEnded)
        {
            Release();
            return;
        }

        var lost = FirstPlayerWithoutController(gfm);
        if (lost != null)
        {
            Freeze();
            var pad = UnusedPadPressedThisFrame(gfm);
            if (pad != null && lost.AdoptController(pad)) lost = FirstPlayerWithoutController(gfm);
        }
        if (!_frozen) return;

        // Another menu (Paused, Options, Out of Fuel) keeps the screen; ours follows when it closes.
        if (ModalMenu.IsOpen && ModalMenu.Current != _spec) return;

        // Everyone is back, and they either chose Resume or just closed that other menu.
        if (lost == null && (_resumeChosen || _spec == null))
        {
            Release();
            return;
        }
        _resumeChosen = false;

        if (_spec == null || ModalMenu.Current != _spec || _promptedFor != lost) ShowPrompt(gfm, lost);
    }

    private void Freeze()
    {
        if (_frozen) return;
        _frozen = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Debug.Log("[INPUT:DISCONNECT] Controller lost; run paused.");
    }

    private void Release()
    {
        if (!_frozen) return;
        _frozen = false;
        Time.timeScale = 1f; // nothing else in the game changes it
        AudioListener.pause = false;

        var spec = _spec;
        _spec = null;
        _promptedFor = null;
        _resumeChosen = false;
        if (spec != null && ModalMenu.Current == spec) ModalMenu.Close();
        Debug.Log("[INPUT:DISCONNECT] Run resumed.");
    }

    private void ShowPrompt(GameFlowManager gfm, LocalPlayer lost)
    {
        string description = "Controller connected. Resume when everyone is ready.";
        if (lost != null)
        {
            var players = gfm.SessionState.Players;
            string who = "Your";
            if (players.Count > 1)
                for (int i = 0; i < players.Count; i++)
                    if (players[i] == lost) who = $"Player {i + 1}'s";
            description = $"{who} controller disconnected. Reconnect it, or press any button on another controller.";
        }

        _promptedFor = lost;
        _spec = new ModalMenuSpec
        {
            title = lost != null ? "Controller Disconnected" : "Controller Connected",
            description = description,
            options = new List<ModalMenuOption>
            {
                // Choosing Resume too early just brings the prompt back.
                new ModalMenuOption("Resume", () => _resumeChosen = true),
                new ModalMenuOption("Quit to Main Menu", () => QuitPrompt.ShowQuitToMainMenu()),
            },
            cancelable = false,
        };
        ModalMenu.Show(_spec);
    }

    private static LocalPlayer FirstPlayerWithoutController(GameFlowManager gfm)
    {
        var players = gfm.SessionState.Players;
        for (int i = 0; i < players.Count; i++)
        {
            var p = players[i];
            if (p != null && !p.IsEliminated && p.ControllerLost) return p;
        }
        return null;
    }

    private static Gamepad UnusedPadPressedThisFrame(GameFlowManager gfm)
    {
        var pads = Gamepad.all;
        for (int i = 0; i < pads.Count; i++)
        {
            var pad = pads[i];
            if (!PadFilter.IsUsable(pad) || IsPaired(gfm, pad)) continue;
            if (TrackSelectionJoinController.JoinButtonPressedThisFrame(pad, backJoins: true) != null) return pad;
        }
        return null;
    }

    private static bool IsPaired(GameFlowManager gfm, Gamepad pad)
    {
        var players = gfm.SessionState.Players;
        for (int i = 0; i < players.Count; i++)
            if (players[i] != null && players[i].OwnsDevice(pad)) return true;
        return false;
    }
}
