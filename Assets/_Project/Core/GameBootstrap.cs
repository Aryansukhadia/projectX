using ProjectX.Combat;
using ProjectX.Daiva;
using ProjectX.Story;
using ProjectX.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectX.Core
{
    /// <summary>
    /// Entry point, placed in the Boot scene. Creates every long-lived service once, registers it in
    /// <see cref="Services"/> and opens the title screen.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public GameConfig config;

        void Awake()
        {
            if (Services.Has<GameManager>())
            {
                Destroy(gameObject);
                return;
            }
            Build(config);
        }

        void Start()
        {
            if (Services.TryGet<GameManager>(out var game) && game.Mode == GameMode.Boot) game.ReturnToTitle();
        }

        public static void Build(GameConfig config)
        {
            var root = new GameObject("[ProjectX]");
            DontDestroyOnLoad(root);

            Services.Register(config);
            Services.Register(config.textTable);
            Services.Register(config.dialogueLibrary);

            var save = new SaveSystem(new PlayerPrefsSaveStore());
            Services.Register(save);

            var input = root.AddComponent<InputRouter>();
            input.Init(config.inputActions);
            Services.Register(input);

            var audio = root.AddComponent<AudioService>();
            Services.Register(audio);

            var loader = root.AddComponent<SceneLoader>();
            Services.Register(loader);

            var ui = UIRoot.Create(root.transform, config);

            var game = root.AddComponent<GameManager>();
            game.Init(config, save, input, loader, audio);
            Services.Register(game);

            var projectiles = root.AddComponent<ProjectileService>();
            projectiles.Init(config.arrowPrefab);
            Services.Register(projectiles);

            Services.Register(new ObjectiveTracker());

            var dialogue = root.AddComponent<DialogueRunner>();
            dialogue.Init(config.dialogueLibrary, game, input);
            Services.Register(dialogue);

            var cutscenes = root.AddComponent<CutsceneDirector>();
            cutscenes.Init(game, input, config.dialogueLibrary);
            Services.Register(cutscenes);

            var daiva = root.AddComponent<DaivaDirector>();
            daiva.Init(game);
            Services.Register(daiva);

            ui.Bind();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Lets a contributor press Play in any act scene. The services are created from the config asset and
        /// a run is started in that scene.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void EditorDirectPlay()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (scene == "Boot" || Services.Has<GameManager>()) return;
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/GameConfig.asset");
            if (config == null || config.startChapter == null) return;
            if (System.Array.IndexOf(config.startChapter.scenes, scene) < 0 && scene != config.titleScene) return;

            Build(config);
            var save = Services.Get<SaveSystem>();
            if (scene != config.titleScene && (!save.Data.hasRun || save.Data.sceneName != scene))
            {
                save.StartNewRun(config.startChapter.id, scene, System.Environment.TickCount);
            }
        }
#endif
    }
}
