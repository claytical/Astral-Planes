using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class LocalPlayer
{
    public AudioClip confirmFx;

    private bool _isReady;
    private bool _isInContinueWindow;
    private bool _isRespawning;

    public bool IsReady
    {
        get => _isReady;
        set => _isReady = value;
    }

    /// <summary>Competitive modes: permanently out after dying (no continue window, no respawn).</summary>
    public bool IsEliminated { get; private set; }

    public bool IsInContinueWindow => _isInContinueWindow;
    public bool IsRespawning => _isRespawning;

    [SerializeField] private ContinueCountdown continueCountdownPrefab;
    private ContinueCountdown _continueCountdown;
    private const float ContinueWindowSeconds = 30f;

    private void HandleConfirm()
    {
        // Selection/Choose and Play/Choose are bound to buttonSouth (buttonEast = A on a native
        // Switch Pro; Steam Input's semantic pad already reports Choose as south — see
        // PadSemantics / AstralPlanes.inputactions). ModalMenu / OptionsScreen / MainMenu raw-poll
        // the same press (MenuNav), so a confirm meant for an open menu must not also fall through
        // to whatever this action drives here (ship-select, restart, etc.) — same guard role as
        // LivingScorePanel.ShouldSuppressConfirm. ShouldSuppressInput (not just IsOpen) also covers
        // the frame the menu just closed on this exact press.
        if (ModalMenu.ShouldSuppressInput) return;

        if (_isReady ||GameFlowManager.Instance == null) return;

        switch (GameFlowManager.Instance.CurrentState)
        {
            case GameState.Selection:
                _sfxSource?.PlayOneShot(confirmFx);
                // Stage 1 (vehicle) only advances to the groove-style stage; stage 2 readies up.
                if (_selection != null && _selection.Stage == PlayerSelect.SelectStage.Vehicle)
                {
                    _selection.AdvanceStage();
                    break;
                }
                playerVehicle = _selection.GetChosenPlane();
                _shipName = _selection.GetCurrentShipName();
                ConfirmPlacementMethod(_selection.CurrentPlacementMethod);
                _selection.Confirm();
                SetColor();
                _isReady = true;
                if (ControlTutorialDirector.Instance != null)
                    ControlTutorialDirector.Instance.Mini_Clear(this);
                GameFlowManager.Instance.CheckAllPlayersReady();
                break;

            case GameState.Playing:
                if (_isInContinueWindow)
                {
                    _isInContinueWindow = false;
                    if (_continueCountdown != null)
                    {
                        Destroy(_continueCountdown.gameObject);
                        _continueCountdown = null;
                    }
                    _isRespawning = true;
                    CreatePlayerSelect();
                }
                else if (_isRespawning)
                {
                    if (_selection != null && _selection.Stage == PlayerSelect.SelectStage.Vehicle && _selection.GetChosenPlane() != null)
                    {
                        _sfxSource?.PlayOneShot(confirmFx);
                        _selection.AdvanceStage();
                        break;
                    }
                    playerVehicle = _selection.GetChosenPlane();
                    if (_selection != null) _shipName = _selection.GetCurrentShipName();
                    if (_selection != null) ConfirmPlacementMethod(_selection.CurrentPlacementMethod);
                    if (playerVehicle == null)
                    {
                        // No vehicle left to claim (hangar exhausted, or lost the
                        // race for the last one against another player's continue).
                        // End this gamepad's run instead of launching with nothing.
                        _isRespawning = false;
                        if (_selection != null)
                        {
                            Destroy(_selection.gameObject);
                            _selection = null;
                        }
                        GameFlowManager.Instance?.CheckAllPlayersOutOfEnergy();
                        break;
                    }

                    _sfxSource?.PlayOneShot(confirmFx);
                    _selection.Confirm();
                    SetColor();
                    _isRespawning = false;
                    _isReady = true;
                    Launch();
                }
                break;

            case GameState.GameOver:
                // While the Living Score publish-consent prompt is open, this same raw
                // Choose/South press is the one reliable, controller-agnostic "confirm" in the
                // game (the EventSystem's own Submit routing doesn't reach it — see
                // LivingScorePanel.ConfirmCurrentSelection) — so drive the prompt's currently
                // selected button from it directly instead of restarting the run out from under it.
                if (LivingScorePanel.IsAwaitingChoice)
                {
                    LivingScorePanel.ConfirmCurrentSelection();
                    break;
                }
                if (LivingScorePanel.ShouldSuppressConfirm) break;
                _sfxSource?.PlayOneShot(confirmFx);
                if (!RunHandicap.PromptToKeep(Restart)) Restart();
                break;
        }
    }

    public void ResetReady()
    {
        ClearInputLocks();
        IsEliminated = false;
        _isReady = false;
        _isInContinueWindow = false;
        _isRespawning = false;
    }

    /// <summary>
    /// Versus rematch (Retry / New Motif): keep this player, its ship choice, colour and groove
    /// style, and drop everything from the match that ended, so the next track setup's Launch()
    /// spawns a fresh ship. Stays ready (_isReady), so no ship select.
    /// </summary>
    public void PrepareForRematch()
    {
        // The ship is a child of this DontDestroyOnLoad object, so it would survive the reload.
        if (plane != null) Destroy(plane.gameObject);
        plane = null;
        _launched = false;
        _launchStarted = false;
        IsEliminated = false;
        _isInContinueWindow = false;
        _isRespawning = false;
        if (_continueCountdown != null)
        {
            Destroy(_continueCountdown.gameObject);
            _continueCountdown = null;
        }
        _dustKeepClearActive = false; // the dust it referred to goes with the old scene
        ClearInputLocks();
        _isReady = true;
        var tracking = GetComponent<PlayerStatsTracking>();
        if (tracking != null) tracking.ResetCompetitive();
    }

    /// <summary>The ship prefab this player confirmed (a rematch re-claims it in the Hangar).</summary>
    public GameObject PlayerVehiclePrefab => playerVehicle;

    /// <summary>New Motif: the carousel (Main) polls pads itself, so this player's actions must
    /// stay quiet there. Re-activated before the rematch loads; LaunchWhenReady then picks Play.</summary>
    public void SetRematchInputActive(bool active)
    {
        if (_playerInput == null) return;
        if (active) _playerInput.ActivateInput();
        else _playerInput.DeactivateInput();
    }

    public void OnVehicleDied()
    {
        _isReady = false;
        Hangar.Instance?.MarkVehiclePermanentlyUsed(playerVehicle);
        plane = null;
        _launched = false;
        _launchStarted = false;

        if (GameRefs.Session?.IsCompetitive == true)
        {
            IsEliminated = true;
            return;
        }

        // Fully chained ?. — SessionState/Players being null (not just Instance) must not throw
        // here: this runs synchronously on whatever call stack killed the vehicle, which can be
        // a bomb's Detonate() drain loop, and an unguarded NRE there would abort cleanup.
        int playerCount = GameRefs.Session?.Players?.Count ?? 1;
        bool isMultiplayer = playerCount >= 2;
        bool vehiclesAvailable = Hangar.Instance?.HasAvailableVehicles() ?? false;

        if (isMultiplayer && vehiclesAvailable)
            StartCoroutine(ContinueWindowRoutine());
    }

    private IEnumerator ContinueWindowRoutine()
    {
        _isInContinueWindow = true;
        _playerInput.SwitchCurrentActionMap("Selection");

        if (continueCountdownPrefab != null && _ui != null)
        {
            _continueCountdown = Instantiate(continueCountdownPrefab, _ui.transform);
            var rect = _continueCountdown.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            _continueCountdown.Show(ContinueWindowSeconds);
        }

        float remaining = ContinueWindowSeconds;
        while (_isInContinueWindow && remaining > 0f)
        {
            remaining -= Time.deltaTime;
            _continueCountdown?.UpdateCountdown(remaining);
            yield return null;
        }

        if (_isInContinueWindow) // timer expired — player chose not to continue
        {
            _isInContinueWindow = false;
            if (_continueCountdown != null)
            {
                Destroy(_continueCountdown.gameObject);
                _continueCountdown = null;
            }
            GameFlowManager.Instance?.CheckAllPlayersOutOfEnergy();
        }
    }

    private void Restart()
    {
        _isReady = false;

        if (_selection != null)
        {
            Destroy(_selection.gameObject);
        }

        GetComponent<PlayerInput>().SwitchCurrentActionMap("Selection");
        Destroy(gameObject);
        GameFlowManager.Instance.QuitToSelection();
    }
}
