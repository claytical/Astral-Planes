using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// The title menu in Main.unity (docs/audits/OPTIONS_MENU_DESIGN.md §11). It replaces "Press a button to
/// start" with:
///  • START: before the tutorial is done. Solo or co-op, then join screen, control sandbox and
///    the tutorial motif.
///  • CONTINUE: once it is done. Opens the motif carousel; the pick goes to the join screen.
///    Solo goes straight to the motif; multiplayer runs the sandbox first.
///  • VERSUS: only while 2+ input devices are connected. Survival or Score, then the carousel (or
///    the first motif after the tutorial if it isn't done), join screen (2+ players), sandbox,
///    then the motif.
///  • OPTIONS: the two-pane OptionsScreen, with DATA.
///  • WISHLIST (ASTRAL_DEMO builds only): the full game's store page (SteamStore).
///  • QUIT: the Quit? prompt, so controller and Steam Deck players can exit without a keyboard.
///
/// Created automatically whenever Main loads, so the scene needs no new wiring. Rows reuse
/// ModalMenu's row template and fonts (MenuKit). Input is raw-polled from any pad and the keyboard
/// through MenuNav. An Escape tap still opens the Quit prompt (GlobalEscapeQuitListener).
/// </summary>
public sealed class MainMenu : MonoBehaviour
{
    public const string SceneName = "Main";
    const string TrackSelectionScene = "TrackSelection";
    const float RowWidth = 620f;
    // Five rows (with Wishlist) must fit below the title at 16:9: 5×76 + 4×12 = 428 px of the
    // 540 px below screen centre on the 1920×1080 reference canvas.
    const float RowHeight = 76f;
    const float RowSpacing = 12f;
    const float ColumnTopY = 0f;

    static MainMenu _instance;
    /// <summary>The title menu is on screen (not the carousel or Options).</summary>
    public static bool IsShowing => _instance != null && _instance._showing;

    enum Item { StartOrContinue, Versus, Options, Wishlist, Quit }

    readonly MenuNav _nav = new MenuNav { spaceConfirms = true };
    readonly List<Item> _items = new List<Item>
    {
        Item.StartOrContinue, Item.Versus, Item.Options,
#if ASTRAL_DEMO
        Item.Wishlist,
#endif
        Item.Quit,
    };
    readonly List<ModalMenuButton> _rows = new List<ModalMenuButton>();
    readonly List<CanvasGroup> _rowGroups = new List<CanvasGroup>();
    CanvasGroup _group;
    PhaseLibraryCarousel _carousel;
    int _selected;
    bool _showing;
    bool _launching;
    int _shownFrame = -1;
    bool _tutorialComplete;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName || _instance != null) return;
        var canvas = MenuKit.CreateCanvas("MainMenu", 400, out var group);
        SceneManager.MoveGameObjectToScene(canvas.gameObject, scene); // dies with Main
        _instance = canvas.gameObject.AddComponent<MainMenu>();
        _instance._group = group;
    }

    void Start()
    {
        _carousel = FindAnyObjectByType<PhaseLibraryCarousel>();
        // Read from disk, not the carousel: its Start may not have run yet this frame.
        _tutorialComplete = StartIntent.TutorialComplete;
        Build();

        // Versus → New Motif: the players are still joined and StartIntent is still Versus + mode.
        // Skip the title and open the carousel; its confirm goes straight back into the game.
        if (VersusRematch.PendingCarousel)
        {
            PhaseLibraryStartConfig.Consume();
            Show(false);
            _launching = true;
            StartCoroutine(OpenRematchCarouselNextFrame());
            return;
        }

        // Back on the title screen: whatever was chosen last session no longer applies.
        StartIntent.Clear();
        PhaseLibraryStartConfig.Consume();
        Show(true);
    }

    // A frame later: the carousel builds its entries in its own Start, which may run after ours.
    System.Collections.IEnumerator OpenRematchCarouselNextFrame()
    {
        yield return null;
        OpenRematchCarousel();
    }

    void OpenRematchCarousel()
    {
        void BackToTitle()
        {
            GameFlowManager.Instance?.CancelRematchToTitle();
            _launching = false;
            Show(true);
        }

        if (_carousel != null && _carousel.Engage(BackToTitle))
        {
            _launching = false;
            return;
        }
        // Nothing to pick: replay the match's motif instead of stranding the players here.
        Debug.LogWarning("[MainMenu] Rematch carousel couldn't open; retrying the last motif.");
        var gfm = GameFlowManager.Instance;
        if (gfm != null && VersusRematch.RequestCapturedStart()) gfm.BeginRematchFromCarousel();
        else BackToTitle();
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    // ---------------------------------------------------------------- build

    void Build()
    {
        if (ModalMenu.Prefab == null) { Debug.LogWarning("[MainMenu] Resources/UI/ModalMenu prefab missing; no title menu."); return; }
        var column = MenuKit.Column(transform, "Rows", new Vector2(0.5f, 0.5f), new Vector2(0f, ColumnTopY), RowWidth, RowSpacing);
        foreach (var item in _items)
        {
            var row = MenuKit.Row(column, item.ToString(), new Vector2(RowWidth, RowHeight), TextAlignmentOptions.Center);
            if (row == null) continue;
            row.SetLabel(Label(item));
            _rows.Add(row);
            _rowGroups.Add(row.gameObject.AddComponent<CanvasGroup>());
        }
    }

    string Label(Item item) => item switch
    {
        Item.StartOrContinue => _tutorialComplete ? "Continue" : "Start",
        Item.Versus => "Versus",
        Item.Wishlist => "Wishlist",
        Item.Quit => "Quit",
        _ => "Options",
    };

    void Show(bool show)
    {
        _showing = show;
        if (_group != null) _group.alpha = show ? 1f : 0f;
        if (show)
        {
            _shownFrame = Time.frameCount;
            _nav.RequireRelease();
            if (!Enabled(_items[_selected])) _selected = 0;
            Refresh();
        }
        IntroTitleFader.SetVisible(show);
    }

    // ---------------------------------------------------------------- state

    bool Enabled(Item item) => item != Item.Versus || VersusAvailable;

    /// <summary>2+ devices that could each join: usable gamepads (PadFilter — the join screen's rule;
    /// natives disabled under Steam Input don't count) plus the keyboard.</summary>
    static bool VersusAvailable
    {
        get
        {
            int count = PadFilter.UsableCount();
            if (Keyboard.current != null) count++;
            return count >= StartIntent.VersusMinPlayers;
        }
    }

    void Refresh()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            bool enabled = Enabled(_items[i]);
            _rows[i].SetSelected(i == _selected && enabled);
            _rowGroups[i].alpha = enabled ? 1f : 0.3f;
        }
    }

    // ---------------------------------------------------------------- input

    void Update()
    {
        if (!_showing || _launching || _rows.Count == 0) return;

        // Devices come and go: VERSUS may light up or go dark while the menu is open.
        if (!Enabled(_items[_selected])) Step(+1);
        Refresh();

        if (ModalMenu.ShouldSuppressInput || LivingScorePanel.ShouldSuppressConfirm) { _nav.RequireRelease(); return; }
        if (Time.frameCount == _shownFrame) return;

        var f = _nav.Poll();
        if (f.vertical != 0) { Step(f.vertical); Refresh(); return; }
        if (f.confirm) Choose(_items[_selected]);
    }

    void Step(int dir)
    {
        for (int n = 0; n < _items.Count; n++)
        {
            _selected = (_selected + dir + _items.Count) % _items.Count;
            if (Enabled(_items[_selected])) return;
        }
    }

    void Choose(Item item)
    {
        switch (item)
        {
            case Item.StartOrContinue:
                if (_tutorialComplete) { StartIntent.Set(StartKind.Continue); FadeTitleThen(OpenCarousel); }
                else { StartIntent.Set(StartKind.Start); FadeTitleThen(GoToJoinScreen); }
                break;
            case Item.Versus:
                ShowVersusChoice();
                break;
            case Item.Options:
                Show(false);
                OptionsMenu.OpenFromMainMenu(() => Show(true));
                if (!OptionsScreen.IsOpen) Show(true); // couldn't open (prefab missing)
                break;
            case Item.Wishlist:
                SteamStore.OpenFullGameStorePage();
                break;
            case Item.Quit:
                QuitPrompt.Show();
                break;
        }
    }

    void ShowVersusChoice()
    {
        ModalMenu.Show(new ModalMenuSpec
        {
            title = "Versus",
            options = new List<ModalMenuOption>
            {
                new ModalMenuOption("Survival", () => StartVersus(GameMode.CompetitiveElimination),
                    "Last ship standing wins"),
                new ModalMenuOption("Score", () => StartVersus(GameMode.CompetitiveMotif),
                    "Highest score wins when the motif is completed"),
            },
            keepOpen = () => VersusAvailable,
        });
    }

    void StartVersus(GameMode mode)
    {
        StartIntent.Set(StartKind.Versus, mode);
        if (_tutorialComplete) { FadeTitleThen(OpenCarousel); return; }

        // Tutorial not done: the carousel only offers the tutorial, which isn't a versus arena.
        // Start on the first motif after it.
        if (!RequestFirstMotifAfterTutorial())
            Debug.LogWarning("[MainMenu] No phase 1 motif in the PhaseLibrary; VERSUS falls back to the default start.");
        FadeTitleThen(GoToJoinScreen);
    }

    // Leaving the title: hide the rows and block input, fade the title out, and only then bring
    // up what comes next (carousel or join screen).
    void FadeTitleThen(System.Action next)
    {
        _launching = true;
        _showing = false;
        if (_group != null) _group.alpha = 0f;
        IntroTitleFader.FadeOut(() => { if (this != null) next(); });
    }

    bool RequestFirstMotifAfterTutorial()
    {
        var lib = _carousel != null ? _carousel.Library : null;
        var phases = lib != null ? lib.phases : null;
        if (phases == null || phases.Count < 2) return false;
        var phase = phases[1];
        if (phase?.motifs == null || phase.motifs.Count == 0 || phase.motifs[0] == null) return false;
        PhaseLibraryStartConfig.RequestStart(phase.phaseId, 1, 0, phase.motifs[0].motifId);
        return true;
    }

    // Runs after the title has faded out (FadeTitleThen), so the menu is already hidden.
    void OpenCarousel()
    {
        if (_carousel == null || !_carousel.Engage(() => { StartIntent.Clear(); Show(true); }))
        {
            // Nothing to pick (shouldn't happen once the tutorial is done): go on with the default start.
            GoToJoinScreen();
            return;
        }
        _launching = false; // the carousel has the screen; backing out re-shows the menu
    }

    void GoToJoinScreen()
    {
        _launching = true;
        ControlTutorialDirector.Instance?.HidePrimary();
        GameFlowManager.Instance?.StartShipSelectionPhase();
        SceneManager.LoadScene(TrackSelectionScene);
    }
}
