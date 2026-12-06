using System;
using System.Collections;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Daiva;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>
    /// Base for the script that runs one act. It spawns the hero and the camera, then plays the act as a
    /// coroutine. Progress is stored as story flags, so a reload resumes at the first step not yet done.
    /// </summary>
    public abstract class ActDirector : MonoBehaviour, IDaivaContext
    {
        public Transform defaultSpawn;
        public MusicMood mood = MusicMood.Calm;
        public DaivaAct daivaAct = DaivaAct.None;
        public string nextScene;

        protected GameManager Game;
        protected SaveSystem Save;
        protected InputRouter Input;
        protected AudioService Audio;
        protected DialogueRunner Dialogue;
        protected ObjectiveTracker Objectives;
        protected CutsceneDirector Cutscenes;
        protected CameraRig Rig;
        /// <summary>Where the hero was placed: a checkpoint's spawn point or the default spawn.</summary>
        protected Transform SpawnPoint;
        protected string SceneName;

        CameraMode lastCameraMode = CameraMode.Follow;

        public PlayableCharacter Player { get; private set; }
        public EnemySpawner Spawner { get; private set; }

        // ---- IDaivaContext ----

        public DaivaAct Act => daivaAct;
        public virtual int RingIndex => 0;
        public virtual EnemyAI CurrentCaptain => null;

        public virtual bool TryGetSpawnPoint(float minDistance, float maxDistance, out Vector3 point)
        {
            point = default;
            if (Player == null) return false;
            float angle = UnityEngine.Random.Range(0f, 360f);
            float distance = UnityEngine.Random.Range(minDistance, maxDistance);
            Vector3 origin = Player.transform.position;
            point = origin + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
            point.y = origin.y;
            return true;
        }

        public virtual bool TryGetCrossingPath(out Vector3 from, out Vector3 to)
        {
            from = to = default;
            if (Player == null) return false;
            // Across the hero's path, a few steps ahead of them.
            Transform hero = Player.transform;
            Vector3 centre = hero.position + hero.forward * 3f;
            Vector3 side = hero.right * 38f;
            if (UnityEngine.Random.value < 0.5f) side = -side;
            from = centre - side;
            to = centre + side;
            return true;
        }

        // ---- lifecycle ----

        IEnumerator Start()
        {
            Game = Services.Get<GameManager>();
            Save = Game.Save;
            Input = Services.Get<InputRouter>();
            Audio = Services.Get<AudioService>();
            Dialogue = Services.Get<DialogueRunner>();
            Objectives = Services.Get<ObjectiveTracker>();
            Cutscenes = Services.Get<CutsceneDirector>();
            SceneName = gameObject.scene.name;

            SpawnPoint = defaultSpawn != null ? defaultSpawn : transform;
            if (Save.Data.sceneName == SceneName)
            {
                var checkpoint = FindCheckpoint(Save.Data.checkpointId);
                if (checkpoint != null && checkpoint.spawnPoint != null) SpawnPoint = checkpoint.spawnPoint;
            }
            else
            {
                // Started straight in this scene (editor play, or a new act).
                Save.SetCheckpoint(SceneName, "");
            }

            Rig = Instantiate(Game.Config.cameraRigPrefab);
            Rig.Init(Input);
            Services.Register<CameraRig>(Rig);

            Player = Instantiate(Game.Chapter.character.prefab, SpawnPoint.position, SpawnPoint.rotation);
            var localInput = Player.gameObject.AddComponent<LocalPlayerInput>();
            localInput.Init(Input, Rig);
            Player.CommandSource = localInput;
            Rig.SetTarget(Player.transform, true);
            Rig.SetMode(CameraMode.Follow);
            Game.RegisterPlayer(Player);
            if (Save.HasFlag("keepsake.uttara")) Player.Health.SetMax(Player.Health.Max + 15f, true);

            Spawner = new EnemySpawner(transform);
            Services.Register<IDaivaContext>(this);
            Audio.SetMood(mood);
            Objectives.Clear();
            Game.SetMode(GameMode.Playing);

            yield return null;
            yield return RunAct();
        }

        protected virtual void Update()
        {
            if (Rig == null || Player == null || Rig.InCutscene) return;
            CameraMode wanted = Player.IsMounted ? CameraMode.Chariot
                : Player.Combat.IsAiming ? CameraMode.Aim
                : CameraMode.Follow;
            if (wanted == lastCameraMode) return;
            lastCameraMode = wanted;
            Rig.SetMode(wanted);
        }

        protected virtual void OnDestroy()
        {
            Services.Unregister<IDaivaContext>(this);
            if (Rig != null) Services.Unregister<CameraRig>(Rig);
        }

        protected abstract IEnumerator RunAct();

        // ---- helpers for the act scripts ----

        protected Checkpoint FindCheckpoint(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var checkpoint in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
                if (checkpoint.id == id) return checkpoint;
            return null;
        }

        protected Coroutine Say(string dialogueId) => Dialogue.Play(dialogueId);

        protected void Narrate(string dialogueId) => Dialogue.Narrate(dialogueId);

        protected void Objective(string key, Transform target = null, params object[] args) =>
            Objectives.Set(Format(key, args), target);

        protected void Toast(string key, float seconds = 5f, params object[] args) =>
            EventBus.Publish(new ToastEvent { Text = Format(key, args), Seconds = seconds });

        static string Format(string key, object[] args) =>
            args == null || args.Length == 0 ? Loc.T(key) : Loc.T(key, args);

        protected bool Flag(string flag) => Save.HasFlag(flag);

        protected void SetFlag(string flag) => Save.SetFlag(flag);

        /// <summary>Name of the control for a button on the device in use.</summary>
        protected string Hint(GameButton button) => Input.Hint(button);

        protected IEnumerator WaitForInteract(Interactable interactable)
        {
            bool done = false;
            Action<PlayableCharacter> handler = _ => done = true;
            interactable.Interacted += handler;
            while (!done) yield return null;
            interactable.Interacted -= handler;
        }

        protected IEnumerator WaitUntilNear(Transform target, float radius)
        {
            while (!IsNear(target.position, radius)) yield return null;
        }

        protected bool IsNear(Vector3 position, float radius)
        {
            if (Player == null) return false;
            Vector3 offset = Player.transform.position - position;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }

        /// <summary>Parks the coroutine while the hero is dead. The scene reload ends it.</summary>
        protected IEnumerator WhileDead()
        {
            while (Player == null || Player.Health.IsDead) yield return null;
        }

        /// <summary>Point on a circle around the scene origin. Angle in degrees, x = cos, z = sin.</summary>
        protected static Vector3 Polar(float angle, float radius)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(radians) * radius, 0f, Mathf.Sin(radians) * radius);
        }

        protected static float PolarAngle(Vector3 position) => Mathf.Atan2(position.z, position.x) * Mathf.Rad2Deg;

        protected static float PolarRadius(Vector3 position) => new Vector2(position.x, position.z).magnitude;
    }
}
