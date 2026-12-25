using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class LocalPlayer
{
    public AudioClip clickFx;
    public float friction = 0.5f;

    private Vector2 _virtualStick;      // desired travel direction fed to Vehicle.Move, radius ≤ 1

    [Header("Mouse (fly toward cursor)")]
    [Tooltip("World-unit radius around the cursor inside which the ship stops steering and coasts.")]
    [SerializeField] private float mouseArriveRadius = 0.25f;
    [Tooltip("Seconds of travel added to the arrive radius: radius = max(mouseArriveRadius, speed × this). " +
             "Lets a fast (boosting) ship let go before it overshoots the cursor.")]
    [SerializeField] private float mouseArriveSpeedScale = 0.05f;
    [Tooltip("After arriving, steering resumes only once the cursor is this many arrive-radii away (hysteresis).")]
    [SerializeField] private float mouseRearmMultiplier = 1.4f;
    [Tooltip("Star snap: a cursor within this many grid cells of a Star steers straight at the Star " +
             "(no arrive stop), so pointing at a Star actually reaches it. 0 = off.")]
    [SerializeField] private float mouseStarSnapCells = 1.5f;
    [Tooltip("Once snapped, the cursor must move this many × the snap radius away to let go (hysteresis).")]
    [SerializeField] private float mouseStarReleaseMultiplier = 1.5f;
    [Tooltip("Screen pixels of mouse travel (with no steering keys held) that hand steering to the cursor. " +
             "Pressing WASD / arrows hands it back to the keys.")]
    [SerializeField] private float mouseEngagePixels = 12f;
    private bool _mouseArrived;
    private bool _mouseStarSnapped;
    // Keyboard & mouse is one hybrid style: the last device steered with wins. Keys pressed →
    // steer by keys (cursor ignored until it moves again). Mouse moved → fly to the cursor.
    // Starts on keys for every new vehicle, so a cursor parked somewhere can't drag the ship.
    private bool _kbmMouseSteering;
    private float _mouseEngageAccum;
    private Vehicle _kbmSteerPlane;
    private StarPool _starPool;

    private InputAction _turnAction;        // Keyboard: A/Left = -1, D/Right = +1 (screen X)
    private InputAction _driveAction;       // Keyboard: S/Down = -1, W/Up = +1 (screen Y)
    private InputAction _thrustAction;      // Keyboard: Shift; Mouse: left click — boost
    private bool _kbmThrustHeld;            // KBM boost currently on (TurnOnBoost sent)
    private bool _padThrustHeld;            // gamepad boost currently on (TurnOnBoost sent)
    private Vehicle _padThrustPlane;        // plane _padThrustHeld refers to (reset when it changes)

    // Gamepad trigger hysteresis for the polled boost (no Hold interaction: boost engages at once).
    private const float PadThrustOnThreshold  = 0.2f;
    private const float PadThrustOffThreshold = 0.1f;

    // ---- Device / scheme queries -----------------------------------------------------------

    /// <summary>True when this player is the keyboard &amp; mouse player (paired to a Keyboard).</summary>
    public bool IsKbmPlayer => _playerInput != null && _playerInput.devices.Any(d => d is Keyboard);

    /// <summary>What the keyboard &amp; mouse player is steering with right now (last device used).
    /// Only meaningful when <see cref="IsKbmPlayer"/>.</summary>
    public KbmScheme ActiveKbmScheme => _kbmMouseSteering ? KbmScheme.Mouse : KbmScheme.Keyboard;

    private Keyboard PairedKeyboard =>
        _playerInput != null ? _playerInput.devices.OfType<Keyboard>().FirstOrDefault() : null;

    private Mouse PairedMouse =>
        _playerInput != null ? _playerInput.devices.OfType<Mouse>().FirstOrDefault() : null;

    private void BindKbmInput()
    {
        if (_playerInput == null) return;
        _turnAction   = _playerInput.actions.FindAction("Play/Turn", throwIfNotFound: false);
        _driveAction  = _playerInput.actions.FindAction("Play/Drive", throwIfNotFound: false);
        _thrustAction = _playerInput.actions.FindAction("Play/Thrust", throwIfNotFound: false);
    }

    // Raw key steering vector (screen direction), read from this player's own keyboard so it
    // also works before the Play map is active (tutorial gates).
    private Vector2 ReadKbmKeys()
    {
        var kb = PairedKeyboard;
        if (kb == null) return Vector2.zero;
        float x = 0f, y = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  y -= 1f;
        return new Vector2(x, y);
    }

    // Last-device-wins: keys take steering back at once; the mouse takes it after a small amount
    // of travel so a nudged desk doesn't steal it. Per frame (Update), since mouse delta is per frame.
    private void TickKbmSteeringSource()
    {
        if (!IsKbmPlayer) return;
        if (_kbmSteerPlane != plane)
        {
            _kbmSteerPlane = plane;
            _kbmMouseSteering = false;
            _mouseEngageAccum = 0f;
            _mouseArrived = false;
            _mouseStarSnapped = false;
        }

        if (ReadKbmKeys().sqrMagnitude > 0f)
        {
            _kbmMouseSteering = false;
            _mouseEngageAccum = 0f;
            return;
        }
        if (_kbmMouseSteering) return;

        var mouse = PairedMouse;
        if (mouse == null) return;
        _mouseEngageAccum += mouse.delta.ReadValue().magnitude;
        if (_mouseEngageAccum >= mouseEngagePixels)
        {
            _kbmMouseSteering = true;
            _mouseArrived = false;
            _mouseStarSnapped = false;
        }
    }

    // ---- Tutorial getters ------------------------------------------------------------------

    public Vector2 GetMoveInput()
    {
        if (IsKbmPlayer) return GetKbmMoveIntent();

        // During gameplay, _virtualStick is maintained by FixedUpdate.
        // During the tutorial (before the vehicle exists) the Play action map isn't active,
        // so we read the device state directly instead.
        if (plane != null) return _virtualStick;

        if (_playerInput != null)
        {
            foreach (var device in _playerInput.devices)
            {
                if (device is Gamepad gp)
                    return Vector2.ClampMagnitude(gp.leftStick.ReadValue(), 1f);
            }
        }
        return Vector2.zero;
    }

    // Steering *intent* for the keyboard player (tutorial gates / live highlight), not the
    // raw travel direction: WASD/arrow screen direction if held, else the cursor's steering.
    private Vector2 GetKbmMoveIntent()
    {
        Vector2 keys = ReadKbmKeys();
        if (keys.sqrMagnitude > 0f) return Vector2.ClampMagnitude(keys, 1f);
        if (plane != null) return _kbmMouseSteering ? _virtualStick : Vector2.zero;
        var mouse = PairedMouse;
        return mouse != null ? Vector2.ClampMagnitude(mouse.delta.ReadValue() * 0.1f, 1f) : Vector2.zero;
    }

    public float GetThrustInput()
    {
        // Thrust is in the Play map. Read this player's own devices directly during the tutorial.
        if (_playerInput != null)
        {
            foreach (var device in _playerInput.devices)
            {
                if (device is Gamepad gp)
                    return gp.rightTrigger.ReadValue();
            }
        }

        if (IsKbmPlayer)
        {
            var mouse = PairedMouse;
            var kb = PairedKeyboard;
            bool held = (mouse != null && mouse.leftButton.isPressed)
                        || (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed));
            return held ? 1f : 0f;
        }
        return 0f;
    }

    public bool GetChooseInput() => _confirmAction?.IsPressed() ?? false;

    /// <summary>Play-map ReleaseNote held — the control sandbox's hold-to-skip.</summary>
    public bool IsReleaseHeld() => _releaseAction?.IsPressed() ?? false;

    // ---- Steering --------------------------------------------------------------------------

    private void FixedUpdate()
    {
        if (plane == null) return;

        if (IsKbmPlayer)
        {
            if (_kbmMouseSteering) SteerTowardCursor();
            else SteerKeyboardDirect();
        }
        else
        {
            // Gamepad: absolute-direction steering from the stick. (Previously a centred stick
            // had no activeControl and fell into the keyboard decay path — no longer.)
            Vector2 raw = (_moveAction != null) ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            _virtualStick = Vector2.ClampMagnitude(raw, 1f);
        }

        if (!_inputLocked && !ModalMenu.IsOpen) plane.Move(_virtualStick * friction);
    }

    // Key steering: direct, like the gamepad stick. WASD / arrows pick a screen
    // direction (8-way; diagonals normalised so they aren't faster). Shift boosts (see Update);
    // with no keys held, Vehicle boosts along the last direction steered. The nose faces velocity
    // exactly as it does for a gamepad.
    private void SteerKeyboardDirect()
    {
        float x = (_turnAction != null && _turnAction.enabled) ? Mathf.Clamp(_turnAction.ReadValue<float>(), -1f, 1f) : 0f;
        float y = (_driveAction != null && _driveAction.enabled) ? Mathf.Clamp(_driveAction.ReadValue<float>(), -1f, 1f) : 0f;
        Vector2 v = new Vector2(x, y);
        _virtualStick = v.sqrMagnitude > 0.0001f ? v.normalized : Vector2.zero;
    }

    // Mouse half of the hybrid KBM style (last device used wins): fly toward the cursor as drawn on screen (Camera.main, orthographic in
    // GeneratedTrack — also correct during CameraZoomDirector spotlights).
    //
    // Star snap: with the cursor on (or near) a live Star, steer at the Star itself and never
    // "arrive", so pointing at a swimming Star chases it into contact instead of parking short
    // while its shy drift opens the gap. Hysteresis keeps the snap from flickering at the edge.
    //
    // Arriving (no Star): the input goes to zero inside an arrive radius that grows with speed, so
    // a fast (boosting) ship lets go before it reaches the cursor instead of overshooting it. It
    // then stays "arrived" until the cursor is more than mouseRearmMultiplier × that radius away,
    // which stops the 180° flip-flop around a parked cursor.
    private void SteerTowardCursor()
    {
        var mouse = PairedMouse;
        var cam = Camera.main;
        if (mouse == null || cam == null) { _virtualStick = Vector2.zero; return; }

        Vector3 screen = mouse.position.ReadValue();
        screen.z = Mathf.Abs(cam.transform.position.z - plane.transform.position.z);
        Vector2 world = cam.ScreenToWorldPoint(screen);
        Vector2 shipPos = plane.transform.position;

        if (TryGetSnapStar(world, out Vector2 starPos))
        {
            _mouseArrived = false;
            Vector2 toStar = starPos - shipPos;
            float d = toStar.magnitude;
            _virtualStick = d > 0.0001f ? toStar / d : Vector2.zero;
            return;
        }

        Vector2 to = world - shipPos;
        float speed = plane.rb != null ? plane.rb.linearVelocity.magnitude : 0f;
        float arrive = Mathf.Max(mouseArriveRadius, speed * mouseArriveSpeedScale);
        float dist = to.magnitude;

        if (_mouseArrived) _mouseArrived = dist <= arrive * mouseRearmMultiplier;
        else _mouseArrived = dist <= arrive;

        _virtualStick = _mouseArrived ? Vector2.zero : to / Mathf.Max(dist, 0.0001f);
    }

    private bool TryGetSnapStar(Vector2 cursorWorld, out Vector2 starPos)
    {
        starPos = default;
        if (mouseStarSnapCells <= 0f) { _mouseStarSnapped = false; return false; }

        if (_starPool == null) _starPool = FindAnyObjectByType<StarPool>();
        if (_starPool == null) { _mouseStarSnapped = false; return false; }

        var drum = GameRefs.Drums;
        float cell = drum != null ? Mathf.Max(0.01f, drum.GetCellWorldSize()) : 1f;
        float radius = mouseStarSnapCells * cell * (_mouseStarSnapped ? Mathf.Max(1f, mouseStarReleaseMultiplier) : 1f);

        _mouseStarSnapped = _starPool.TryGetNearestStar(cursorWorld, radius, out starPos);
        return _mouseStarSnapped;
    }

    private void Update()
    {
        if (plane == null) return;

        TickKbmSteeringSource();

        // Keyboard/mouse boost (Shift or left click). Polled with IsPressed so the Thrust action's
        // gamepad-oriented Hold interaction doesn't delay or swallow key presses. The action only
        // sees this player's paired devices under its scheme's binding mask.
        if (IsKbmPlayer && _thrustAction != null)
        {
            bool held = _thrustAction.enabled && _thrustAction.IsPressed()
                        && !_inputLocked && !ModalMenu.ShouldSuppressInput;
            // Left click or Shift; both boost immediately.
            if (held && !_kbmThrustHeld) plane.TurnOnBoost(1f);
            else if (!held && _kbmThrustHeld) plane.TurnOffBoost();
            _kbmThrustHeld = held;
        }
        else if (!IsKbmPlayer)
        {
            TickPadThrust();
        }
    }

    // Gamepad boost is level-triggered: the trigger is read every frame and the boost state is
    // reconciled to it, so a missed release event (device disable/enable, map switch, Steam Input
    // fallback) can no longer leave the ship boosting on its own (playtest 12-20, Steam Deck).
    private void TickPadThrust()
    {
        if (_padThrustPlane != plane)
        {
            _padThrustPlane = plane;
            _padThrustHeld = false;
        }

        float v = ReadPadThrust();
        bool allowed = !_inputLocked && !ModalMenu.ShouldSuppressInput;
        bool held = allowed && (_padThrustHeld ? v > PadThrustOffThreshold : v >= PadThrustOnThreshold);

        if (held)
        {
            // Called every frame while held: idempotent apart from refreshing the analog burn
            // multiplier, and it re-engages boost once the tank has fuel again.
            plane.TurnOnBoost(v);
        }
        else if (_padThrustHeld || plane.boosting || plane.BoostRequested)
        {
            if (!_padThrustHeld && GameFlowManager.VerboseLogging)
                Debug.Log($"[INPUT:THRUST] {name}: boost was on with the trigger released (v={v:F2}); turning it off.");
            plane.TurnOffBoost();
        }
        _padThrustHeld = held;
    }

    private float ReadPadThrust()
    {
        // Play map off (selection, continue window): no boost, same as the old event path.
        if (_thrustAction != null)
            return _thrustAction.enabled ? Mathf.Clamp01(_thrustAction.ReadValue<float>()) : 0f;
        if (_playerInput != null)
            foreach (var device in _playerInput.devices)
                if (device is Gamepad gp) return gp.rightTrigger.ReadValue();
        return 0f;
    }

    // PlayerInput (SendMessages) callback. Boost is polled in Update for every device now
    // (TickPadThrust / the KBM branch); kept so SendMessages has a receiver.
    public void OnThrust(InputValue value) { }

    // PlayerInput (SendMessages) callbacks for Turn/Drive, which are polled in Update instead.
    public void OnTurn(InputValue value) { }
    public void OnDrive(InputValue value) { }

    public void OnQuit(InputValue value)
    {
        // In the "Play" action map, Quit shares its binding with Choose (both on
        // <Gamepad>/buttonSouth, and Quit also on the generic */{Submit} composite that a UI
        // Button click routes through) — so a single press/click fires this in parallel with
        // HandleConfirm. Guard it the same way so it doesn't quit out from under the Living
        // Score publish-consent prompt on the same press that answers it.
        if (LivingScorePanel.ShouldSuppressConfirm) return;
        if (ModalMenu.ShouldSuppressInput) return;

        // Competitive match end: MatchResultsPanel handles "any button -> main menu" itself.
        if (GameFlowManager.Instance.MatchEnded) return;

        if (GameFlowManager.Instance.CurrentState == GameState.GameOver)
        {
            if (!RunHandicap.PromptToKeep(QuitFromGameOver)) QuitFromGameOver();
        }
    }

    private void QuitFromGameOver()
    {
        GameFlowManager.Instance.QuitToSelection();
        Destroy(gameObject);
    }

    // Selection Next/Previous (D-pad / arrow Left-Right) cycle ship and Groove Style. (The game
    // mode is chosen on the title menu now — StartIntent — so there is no mode cycling here.)
    // The Options menu is reachable in ship select, and its value rows use the same Left/Right,
    // so while any modal is open (or on the frame it opened/closed) these must do nothing.
    public void OnNext(InputValue value)
    {
        if (!value.isPressed) return;
        if (ModalMenu.ShouldSuppressInput) return;
        if (_isReady) return; // confirmed: no ship navigation (or nav sfx) while the tutorial runs
        _sfxSource?.PlayOneShot(clickFx);

        if (_selection != null)
        {
            _selection.Navigate(+1);
            NotifySelectionNavigatedOnce();
        }

    }

    public void OnPrevious(InputValue value)
    {
        if (!value.isPressed) return;
        if (ModalMenu.ShouldSuppressInput) return;
        if (_isReady) return; // confirmed: no ship navigation (or nav sfx) while the tutorial runs
        _sfxSource?.PlayOneShot(clickFx);

        if (_selection != null)
        {
            _selection.Navigate(-1);
            NotifySelectionNavigatedOnce();
        }

    }
}
