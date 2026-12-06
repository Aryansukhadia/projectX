using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Daiva
{
    public enum DaivaAct { None, Field, Vyuha }

    public enum DaivaEffect
    {
        StaminaRegen, DamageBuff, DustStorm, ElephantCharge, RotationSurge, RevealWeakPoint, ChariotSlow, EliteSquad,
        Omen, LoreEcho
    }

    public enum DaivaIcon { Conch, Bow, Dust, Elephant, Wheel, Eye, Axle, Banner, Vulture, Lotus }

    /// <summary>What the roller needs to know about the moment to decide which events may strike.</summary>
    public struct DaivaQuery
    {
        public DaivaAct Act;
        public int Ring;
        public bool Mounted;
    }

    /// <summary>Raised when a fate event begins. The HUD banner listens.</summary>
    public struct DaivaStarted
    {
        public DaivaEvent Event;
    }

    /// <summary>The act that is running, as the fate system sees it. Implemented by the act directors.</summary>
    public interface IDaivaContext
    {
        DaivaAct Act { get; }
        int RingIndex { get; }
        PlayableCharacter Player { get; }
        EnemySpawner Spawner { get; }
        EnemyAI CurrentCaptain { get; }
        bool TryGetSpawnPoint(float minDistance, float maxDistance, out Vector3 point);
        bool TryGetCrossingPath(out Vector3 from, out Vector3 to);
    }

    /// <summary>
    /// One random battlefield event. Everything is data: a new asset that reuses an existing
    /// <see cref="DaivaEffect"/> needs no code.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectX/Daiva Event", fileName = "DaivaEvent")]
    public sealed class DaivaEvent : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string line;
        public DaivaIcon icon;
        public Sfx sound;

        [Header("Chance")]
        public float weight = 1f;
        [Tooltip("Seconds before this event can strike again.")]
        public float cooldown = 120f;
        public float duration = 15f;

        [Header("Conditions")]
        public bool inField;
        public bool inVyuha;
        public int minRing = 0;
        public int maxRing = 99;
        public bool requiresMounted;

        [Header("Effect")]
        public DaivaEffect effect;
        [Tooltip("Meaning depends on the effect: a multiplier, degrees of aim error, or a fraction of health.")]
        public float magnitude = 1f;
        [Tooltip("Elephant, vulture flock or lore echo prefab.")]
        public GameObject prefab;
        public EnemyDefinition spawnDefinition;
        public int spawnCount;
        [Tooltip("Optional narration.")]
        public string dialogueId;

        public bool Matches(in DaivaQuery query)
        {
            switch (query.Act)
            {
                case DaivaAct.Field:
                    if (!inField) return false;
                    break;
                case DaivaAct.Vyuha:
                    if (!inVyuha) return false;
                    if (query.Ring < minRing || query.Ring > maxRing) return false;
                    break;
                default:
                    return false;
            }
            return !requiresMounted || query.Mounted;
        }
    }
}
