using UnityEngine;

namespace ProjectX.Combat
{
    public enum EnemyKind { Melee, Archer, Heavy }

    [CreateAssetMenu(menuName = "ProjectX/Enemy", fileName = "Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string id;
        [Tooltip("Shown above named warriors and ring captains.")]
        public string displayName;
        public EnemyKind kind;
        public EnemyAI prefab;
        public bool named;

        [Header("Stats")]
        public float maxHealth = 40f;
        public float moveSpeed = 3.6f;
        public float damage = 10f;
        public float attackRange = 1.9f;
        public float attackCooldown = 1.6f;
        [Tooltip("Seconds of warning before the blow lands.")]
        public float windup = 0.45f;
        public float knockback = 3f;
        public float aggroRange = 22f;
        public int honour = 5;

        [Header("Archer")]
        public float preferredRange = 14f;
        public float arrowSpeed = 26f;
        [Tooltip("Aim error in degrees.")]
        public float spread = 3.5f;
    }
}
