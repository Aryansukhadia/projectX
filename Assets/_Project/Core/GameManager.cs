using System;
using System.Collections;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Story;
using UnityEngine;

namespace ProjectX.Core
{
    /// <summary>Owns game mode, pause, the active run and the link between acts.</summary>
    public sealed class GameManager : MonoBehaviour
    {
        InputRouter input;
        SceneLoader loader;
        AudioService audioService;
        float lockedFor;
        bool clickedSinceLockRequest;
        bool restarting;
        float lastPauseChange;

        public GameConfig Config { get; private set; }
        public SaveSystem Save { get; private set; }
        public GameMode Mode { get; private set; } = GameMode.Boot;
        public bool Paused { get; private set; }
        public PlayableCharacter Player { get; private set; }
        public ChapterDefinition Chapter { get; private set; }
        public RunStats Stats => Save.Data.stats;

        public bool GameplayActive => Mode == GameMode.Playing && !Paused;
        public bool InRun => Mode == GameMode.Playing || Mode == GameMode.Dialogue || Mode == GameMode.Cutscene;
        public bool CanContinue => Save.Data.hasRun && !string.IsNullOrEmpty(Save.Data.sceneName);

        public void Init(GameConfig config, SaveSystem save, InputRouter inputRouter, SceneLoader sceneLoader,
            AudioService audio)
        {
            Config = config;
            Save = save;
            input = inputRouter;
            loader = sceneLoader;
            audioService = audio;
            Chapter = config.FindChapter(save.Data.chapterId);
            input.PausePressed += OnPausePressed;
            EventBus.Subscribe<InputSchemeChanged>(OnSchemeChanged);
            EventBus.Subscribe<EnemyDefeated>(OnEnemyDefeated);
            EventBus.Subscribe<MaharathiDrivenBack>(OnMaharathiDrivenBack);
            ApplySettings();
            ApplyState();
        }

        void OnDestroy()
        {
            if (input != null) input.PausePressed -= OnPausePressed;
            EventBus.Unsubscribe<InputSchemeChanged>(OnSchemeChanged);
            EventBus.Unsubscribe<EnemyDefeated>(OnEnemyDefeated);
            EventBus.Unsubscribe<MaharathiDrivenBack>(OnMaharathiDrivenBack);
        }

        void OnEnemyDefeated(EnemyDefeated evt)
        {
            Stats.warriorsDefeated++;
            if (evt.Definition.named) Stats.namedWarriorsDefeated++;
            AddHonour(evt.Definition.honour * (evt.Captain && !evt.Definition.named ? 3 : 1));
        }

        void OnMaharathiDrivenBack(MaharathiDrivenBack evt)
        {
            Stats.maharathisDrivenBack++;
            AddHonour(evt.Warrior.honour);
        }

        void Update()
        {
            if (Mode == GameMode.Playing && !Paused) Stats.secondsPlayed += Time.deltaTime;

            // The browser frees the pointer on Escape without sending the key to the page. Treat that as pause.
            // A lock that was never really held does not count: browsers refuse the lock until the first click.
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) clickedSinceLockRequest = true;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                // Unity can report a requested lock as held. Only a lock that followed a click is real.
                if (clickedSinceLockRequest) lockedFor += Time.unscaledDeltaTime;
            }
            else
            {
                bool lostRealLock = lockedFor > 0.5f;
                lockedFor = 0f;
                if (WantsCursorLock)
                {
                    if (lostRealLock) SetPaused(true);
                    else
                    {
                        // Ask again. The browser grants it on the player's next click.
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                }
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Mode == GameMode.Playing && !Application.isEditor) SetPaused(true);
        }

        // ---- state ----

        public void SetMode(GameMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            if (!InRun) Paused = false;
            ApplyState();
        }

        public void SetPaused(bool paused)
        {
            if (paused && !InRun) return;
            if (Paused == paused) return;
            Paused = paused;
            lastPauseChange = Time.unscaledTime;
            ApplyState();
        }

        void OnPausePressed()
        {
            // Escape can arrive right after the pointer-lock pause above. Do not let it undo that pause.
            if (InRun && Time.unscaledTime - lastPauseChange > 0.3f) SetPaused(!Paused);
        }

        void OnSchemeChanged(InputSchemeChanged _) => ApplyCursor();

        bool WantsCursorLock => InRun && !Paused && input.Scheme == InputScheme.KeyboardMouse;

        void ApplyState()
        {
            Time.timeScale = Paused ? 0f : 1f;
            input.GameplayEnabled = GameplayActive;
            ApplyCursor();
            EventBus.Publish(new GameStateChanged { Mode = Mode, Paused = Paused });
        }

        void ApplyCursor()
        {
            bool wantLock = WantsCursorLock;
            Cursor.lockState = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !wantLock;
            lockedFor = 0f;
            clickedSinceLockRequest = false;
        }

        public void ApplySettings()
        {
            var settings = Save.Data.settings;
            audioService.ApplySettings(settings);
            input.Sensitivity = settings.lookSensitivity;
            input.InvertY = settings.invertY;
            if (settings.quality >= 0 && settings.quality < QualitySettings.names.Length &&
                QualitySettings.GetQualityLevel() != settings.quality)
                QualitySettings.SetQualityLevel(settings.quality, true);
        }

        // ---- run flow ----

        public void NewGame()
        {
            Chapter = Config.startChapter;
            int seed = Config.daivaSeed != 0 ? Config.daivaSeed : Environment.TickCount;
            Save.StartNewRun(Chapter.id, Chapter.scenes[0], seed);
            LoadScene(Chapter.scenes[0]);
        }

        public void Continue()
        {
            Chapter = Config.FindChapter(Save.Data.chapterId);
            LoadScene(Save.Data.sceneName);
        }

        /// <summary>Saves the start of another act as the checkpoint and loads it.</summary>
        public void GoToScene(string sceneName, string checkpointId = "")
        {
            Save.SetCheckpoint(sceneName, checkpointId);
            LoadScene(sceneName);
        }

        public void RestartFromCheckpoint() => LoadScene(Save.Data.sceneName);

        public void ReturnToTitle() => LoadScene(Config.titleScene);

        /// <summary>Marks the run as finished so the title screen offers a new one.</summary>
        public void CompleteRun()
        {
            Save.Data.runsCompleted++;
            Save.Data.hasRun = false;
            Save.Save();
        }

        void LoadScene(string sceneName)
        {
            SetPaused(false);
            Player = null;
            restarting = false;
            loader.Load(sceneName);
        }

        // ---- player ----

        public void RegisterPlayer(PlayableCharacter player)
        {
            Player = player;
            player.Health.Died += _ => OnPlayerDied();
            EventBus.Publish(new PlayerSpawned { Player = player });
        }

        void OnPlayerDied()
        {
            if (restarting) return;
            restarting = true;
            EventBus.Publish(new PlayerDied());
            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            yield return new WaitForSecondsRealtime(2f);
            Stats.deaths++;
            Save.Save();
            RestartFromCheckpoint();
        }

        public void AddHonour(int amount)
        {
            if (amount == 0) return;
            Stats.honour += amount;
            EventBus.Publish(new HonourChanged { Total = Stats.honour, Delta = amount });
        }
    }
}
