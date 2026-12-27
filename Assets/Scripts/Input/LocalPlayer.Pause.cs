using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gamepad Select (Play/Pause) opens the Options menu in its in-run, soft-pause form
/// (<see cref="OptionsMenu"/>). Keyboard players pause with an Escape tap instead
/// (GlobalEscapeQuitListener), so Play/Pause has no keyboard binding.
/// Each player subscribes through their own PlayerInput, so the press always comes from a device
/// that player owns (the Steam Deck's duplicate raw-HID gamepad never joins a player).
/// </summary>
public partial class LocalPlayer
{
    private InputAction _pauseAction;
    private System.Action<InputAction.CallbackContext> _onPauseStarted;

    private void BindPauseAction()
    {
        _pauseAction = _playerInput.actions.FindAction("Play/Pause", throwIfNotFound: false);
        if (_pauseAction == null) return;
        _onPauseStarted = ctx => OptionsMenu.Toggle(this);
        _pauseAction.started += _onPauseStarted;
    }

    private void UnbindPauseAction()
    {
        if (_pauseAction != null && _onPauseStarted != null)
            _pauseAction.started -= _onPauseStarted;
    }

    /// <summary>This player's own gamepad, used to drive the Options menu in a run.</summary>
    public Gamepad PrimaryGamepad() =>
        _playerInput != null ? _playerInput.devices.OfType<Gamepad>().FirstOrDefault() : null;

    /// <summary>This player's gamepad disconnected and nothing has replaced it
    /// (<see cref="ControllerDisconnectPause"/>). Never true for a keyboard player.</summary>
    public bool ControllerLost
    {
        get
        {
            if (_playerInput == null || !_playerInput.user.valid) return false;
            foreach (var d in _playerInput.devices)
            {
                if (d is Keyboard) return false;
                // Steam Input pads are parked on disconnect, not removed, so they stay paired.
                if (d is Gamepad pad) return SteamInputManager.IsParked(pad);
            }
            foreach (var d in _playerInput.user.lostDevices)
                if (d is Gamepad) return true;
            return false;
        }
    }

    public bool OwnsDevice(InputDevice device)
    {
        if (_playerInput == null) return false;
        foreach (var d in _playerInput.devices)
            if (d == device) return true;
        return false;
    }

    /// <summary>Replaces this player's lost controller with another one.</summary>
    public bool AdoptController(Gamepad pad)
    {
        if (_playerInput == null || !_playerInput.SwitchCurrentControlScheme(pad)) return false;
        Debug.Log($"[INPUT:DISCONNECT] {name} now uses {pad.name} (id={pad.deviceId}).");
        return true;
    }
}
