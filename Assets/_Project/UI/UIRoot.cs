using System;
using System.Collections;
using ProjectX.Core;
using ProjectX.Story;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>
    /// Owns the single UI Toolkit document and every screen in it. Screens are plain classes that build
    /// their elements in code and are styled by ProjectX.uss. This class decides which screen is visible
    /// for the current game mode.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour, ILoadingView
    {
        UIDocument document;
        VisualElement root, tint;
        LoadingCover cover;
        Hud hud;
        TitleScreen title;
        WalkthroughScreen walkthrough;
        PauseMenu pause;
        ResultsScreen results;
        TouchControls touch;

        GameManager game;
        InputRouter input;
        Color tintFrom, tintTo, tintNow;
        float tintTimer, tintDuration;
        bool bound;

        /// <summary>
        /// Creates the UI under a parent. The object is built inactive so the document gets its panel
        /// settings before it enables.
        /// </summary>
        public static UIRoot Create(Transform parent, GameConfig config)
        {
            var host = new GameObject("UI");
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            var uiDocument = host.AddComponent<UIDocument>();
            uiDocument.panelSettings = config.panelSettings;
            var ui = host.AddComponent<UIRoot>();
            ui.document = uiDocument;
            host.SetActive(true);
            ui.Setup(config);
            Services.Register<ILoadingView>(ui);
            Services.Register(ui);
            return ui;
        }

        void Setup(GameConfig config)
        {
            root = document.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("UI could not start: GameConfig.panelSettings is missing.");
                root = new VisualElement();
            }
            if (config.styleSheet != null) root.styleSheets.Add(config.styleSheet);
            root.AddToClassList("px-root");
            root.pickingMode = PickingMode.Ignore;
            // The cover exists from the start so the first scene load can already fade.
            cover = new LoadingCover(root);
        }

        /// <summary>Builds the screens once every service is registered.</summary>
        public void Bind()
        {
            if (bound) return;
            bound = true;
            game = Services.Get<GameManager>();
            input = Services.Get<InputRouter>();
            var save = Services.Get<SaveSystem>();

            // Back to front.
            hud = new Hud(root, game, input, save);
            touch = new TouchControls(root, input);
            tint = Ui.Layer("px-tint", root);
            Ui.Show(tint, false);
            results = new ResultsScreen(root, game, save);
            title = new TitleScreen(root, game);
            pause = new PauseMenu(root, game, input, save);
            walkthrough = new WalkthroughScreen(root, input, save);
            cover.Root.BringToFront();

            title.WalkthroughRequested = ShowWalkthrough;
            pause.WalkthroughRequested = ShowWalkthrough;
            walkthrough.Closed += Refresh;

            EventBus.Subscribe<GameStateChanged>(OnStateChanged);
            EventBus.Subscribe<InputSchemeChanged>(OnSchemeChanged);
            EventBus.Subscribe<ScreenTint>(OnTint);
            Refresh();
        }

        void OnDestroy()
        {
            if (!bound) return;
            EventBus.Unsubscribe<GameStateChanged>(OnStateChanged);
            EventBus.Unsubscribe<InputSchemeChanged>(OnSchemeChanged);
            EventBus.Unsubscribe<ScreenTint>(OnTint);
        }

        void ShowWalkthrough(Action done)
        {
            walkthrough.Show(done);
            Refresh();
        }

        void OnStateChanged(GameStateChanged evt)
        {
            if (evt.Mode == GameMode.Title || evt.Mode == GameMode.Loading) ClearTint();
            Refresh();
        }

        void OnSchemeChanged(InputSchemeChanged evt)
        {
            hud.OnSchemeChanged();
            pause.OnSchemeChanged();
            walkthrough.OnSchemeChanged();
            Refresh();
        }

        /// <summary>Shows the screens that fit the current mode. Safe to call at any time.</summary>
        void Refresh()
        {
            if (!bound) return;
            GameMode mode = game.Mode;
            bool paused = game.Paused;
            bool inRun = game.InRun;
            bool walking = walkthrough.Visible;

            hud.SetState(mode, paused);
            title.SetVisible(mode == GameMode.Title && !walking);
            pause.SetVisible(inRun && paused && !walking);
            results.SetVisible(mode == GameMode.Results);
            touch.SetVisible(mode == GameMode.Playing && !paused && input.Scheme == InputScheme.Touch);
        }

        void Update()
        {
            if (!bound) return;
            float dt = Time.unscaledDeltaTime;
            hud.Tick(dt);
            if (tintTimer > 0f)
            {
                tintTimer -= dt;
                float k = tintDuration <= 0f ? 1f : 1f - Mathf.Clamp01(tintTimer / tintDuration);
                ApplyTint(Color.Lerp(tintFrom, tintTo, k));
            }
        }

        // ---- colour wash ----

        void OnTint(ScreenTint evt)
        {
            tintFrom = tintNow;
            // Fade from a clear version of the target colour, not from black.
            if (tintFrom.a <= 0.001f) tintFrom = new Color(evt.Color.r, evt.Color.g, evt.Color.b, 0f);
            tintTo = evt.Color;
            tintDuration = Mathf.Max(0f, evt.Seconds);
            tintTimer = tintDuration;
            if (tintDuration <= 0f) ApplyTint(tintTo);
        }

        void ApplyTint(Color color)
        {
            tintNow = color;
            tint.style.backgroundColor = color;
            Ui.Show(tint, color.a > 0.001f);
        }

        void ClearTint()
        {
            tintTimer = 0f;
            ApplyTint(Color.clear);
        }

        // ---- ILoadingView ----

        public IEnumerator Cover(float seconds) => cover.Cover(seconds);
        public IEnumerator Reveal(float seconds) => cover.Reveal(seconds);
        public void SetProgress(float progress01) => cover.SetProgress(progress01);
    }
}
