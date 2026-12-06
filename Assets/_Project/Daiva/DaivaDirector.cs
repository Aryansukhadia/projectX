using System.Collections;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Story;
using ProjectX.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectX.Daiva
{
    /// <summary>
    /// Rolls a fate event every so often during the field and formation acts and applies its effect.
    /// The roll is seeded from the run, so the same run replays the same fate.
    /// </summary>
    public sealed class DaivaDirector : MonoBehaviour
    {
        const float DustFadeSeconds = 2.5f;
        const float DustMinDensity = 0.035f;

        GameManager game;
        DaivaRoller roller;
        float timer, clock;

        /// <summary>Seed of the current roller, shown in the pause menu so a run can be reproduced.</summary>
        public int Seed { get; private set; }

        public void Init(GameManager gameManager)
        {
            game = gameManager;
            Services.Get<SceneLoader>().SceneLoaded += _ => ResetForScene();
        }

        void ResetForScene()
        {
            // Effects in flight belong to the old scene. Its objects are gone, so only globals need resetting.
            StopAllCoroutines();
            EnemyAI.GlobalSpreadBonus = 0f;
            roller = null;
            clock = 0f;
        }

        void Update()
        {
            if (game == null || !game.GameplayActive) return;
            if (!Services.TryGet<IDaivaContext>(out var context) || context.Act == DaivaAct.None) return;
            var chapter = game.Chapter;
            if (chapter == null || chapter.daivaPool == null || chapter.daivaPool.Length == 0) return;

            if (roller == null)
            {
                Seed = CombineSeed(game.Save.Data.runSeed, SceneManager.GetActiveScene().name);
                roller = new DaivaRoller(Seed, chapter.daivaPool);
                timer = roller.NextDelay(chapter.daivaMinInterval, chapter.daivaMaxInterval);
            }

            float dt = Time.deltaTime;
            clock += dt;
            timer -= dt;
            if (timer > 0f) return;
            timer = roller.NextDelay(chapter.daivaMinInterval, chapter.daivaMaxInterval);

            var player = context.Player;
            if (player == null || player.Health.IsDead) return;
            var query = new DaivaQuery { Act = context.Act, Ring = context.RingIndex, Mounted = player.IsMounted };
            var evt = roller.Roll(query, clock);
            if (evt != null) Trigger(evt);
        }

        /// <summary>Runs one event now.</summary>
        public void Trigger(DaivaEvent evt)
        {
            if (evt == null) return;
            Services.TryGet<IDaivaContext>(out var context);
            StartCoroutine(Run(evt, context));
        }

        IEnumerator Run(DaivaEvent evt, IDaivaContext context)
        {
            EventBus.Publish(new DaivaStarted { Event = evt });
            if (Services.TryGet<AudioService>(out var audio)) audio.Play(evt.sound);
            if (!string.IsNullOrEmpty(evt.dialogueId) && evt.effect != DaivaEffect.LoreEcho &&
                Services.TryGet<DialogueRunner>(out var dialogue))
                dialogue.Narrate(evt.dialogueId);

            var player = context != null ? context.Player : game != null ? game.Player : null;
            var chariot = player != null ? player.Chariot : null;
            bool fogWasOn = RenderSettings.fog;
            float fogBase = RenderSettings.fogDensity;
            float fogPeak = Mathf.Max(fogBase * 4f, DustMinDensity);

            // ---- begin ----
            switch (evt.effect)
            {
                case DaivaEffect.StaminaRegen:
                    if (player != null) player.Stamina.RegenMultiplier = evt.magnitude;
                    break;
                case DaivaEffect.DamageBuff:
                    if (player != null) player.Combat.DamageMultiplier = evt.magnitude;
                    break;
                case DaivaEffect.DustStorm:
                    RenderSettings.fog = true;
                    EnemyAI.GlobalSpreadBonus = evt.magnitude;
                    break;
                case DaivaEffect.ElephantCharge:
                    if (evt.prefab != null && context != null && context.TryGetCrossingPath(out var from, out var to))
                    {
                        var instance = Instantiate(evt.prefab, from, Quaternion.identity);
                        if (instance.TryGetComponent<ChargingElephant>(out var elephant)) elephant.Charge(from, to);
                    }
                    break;
                case DaivaEffect.RotationSurge:
                    EventBus.Publish(new RingRotationSurge { Multiplier = evt.magnitude, Duration = evt.duration });
                    break;
                case DaivaEffect.RevealWeakPoint:
                    RevealWeakPoint(evt, context);
                    break;
                case DaivaEffect.ChariotSlow:
                    if (chariot != null) chariot.SpeedMultiplier = evt.magnitude;
                    break;
                case DaivaEffect.EliteSquad:
                    SpawnSquad(evt, context, player != null ? player.transform.position : Vector3.zero);
                    break;
                case DaivaEffect.Omen:
                    if (evt.prefab != null && player != null)
                    {
                        var flock = Instantiate(evt.prefab, player.transform.position, Quaternion.identity);
                        if (flock.TryGetComponent<OrbitFlock>(out var orbit)) orbit.life = evt.duration;
                        else Destroy(flock, evt.duration);
                    }
                    break;
                case DaivaEffect.LoreEcho:
                    if (evt.prefab != null && context != null && context.TryGetSpawnPoint(4f, 9f, out var spot))
                    {
                        var echo = Instantiate(evt.prefab, spot, Quaternion.identity);
                        if (!string.IsNullOrEmpty(evt.dialogueId) && echo.TryGetComponent<Collectible>(out var collectible))
                            collectible.dialogueId = evt.dialogueId;
                    }
                    break;
            }

            // ---- hold ----
            float elapsed = 0f;
            while (elapsed < evt.duration)
            {
                elapsed += Time.deltaTime;
                if (evt.effect == DaivaEffect.DustStorm)
                {
                    float fade = Mathf.Min(DustFadeSeconds, evt.duration * 0.5f);
                    float k = fade <= 0f ? 1f : Mathf.Clamp01(Mathf.Min(elapsed, evt.duration - elapsed) / fade);
                    RenderSettings.fogDensity = Mathf.Lerp(fogBase, fogPeak, k);
                }
                yield return null;
            }

            // ---- end ----
            switch (evt.effect)
            {
                case DaivaEffect.StaminaRegen:
                    if (player != null) player.Stamina.RegenMultiplier = 1f;
                    break;
                case DaivaEffect.DamageBuff:
                    if (player != null) player.Combat.DamageMultiplier = 1f;
                    break;
                case DaivaEffect.DustStorm:
                    RenderSettings.fogDensity = fogBase;
                    RenderSettings.fog = fogWasOn;
                    EnemyAI.GlobalSpreadBonus = 0f;
                    break;
                case DaivaEffect.ChariotSlow:
                    if (chariot != null) chariot.SpeedMultiplier = 1f;
                    break;
            }

            if (game != null && player != null && !player.Health.IsDead) game.Stats.fateEventsSurvived++;
        }

        static void RevealWeakPoint(DaivaEvent evt, IDaivaContext context)
        {
            var captain = context != null ? context.CurrentCaptain : null;
            if (captain == null || captain.Health.IsDead) return;
            // Wound first: a marked enemy takes extra damage, and this hit must never kill.
            float amount = Mathf.Min(captain.Health.Max * Mathf.Clamp01(evt.magnitude), captain.Health.Current - 1f);
            if (amount > 0f)
                captain.Health.TakeDamage(new DamageInfo
                {
                    Amount = amount, Origin = captain.transform.position, Direction = Vector3.zero,
                    SourceTeam = Team.Neutral, Kind = DamageKind.Scripted
                });
            captain.Mark(evt.duration);
        }

        static void SpawnSquad(DaivaEvent evt, IDaivaContext context, Vector3 lookAt)
        {
            if (context == null || context.Spawner == null || evt.spawnDefinition == null) return;
            for (int i = 0; i < evt.spawnCount; i++)
            {
                if (!context.TryGetSpawnPoint(8f, 14f, out var point)) continue;
                Vector3 facing = lookAt - point;
                facing.y = 0f;
                var rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Quaternion.identity;
                context.Spawner.Spawn(evt.spawnDefinition, point, rotation);
            }
        }

        /// <summary>Mixes the run seed with a hash of the scene name that is the same on every platform.</summary>
        static int CombineSeed(int runSeed, string sceneName)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in sceneName ?? "")
                {
                    hash ^= c;
                    hash *= 16777619;
                }
                return runSeed ^ (int)hash;
            }
        }
    }
}
