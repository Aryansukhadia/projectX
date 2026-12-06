using System;
using UnityEngine;

namespace ProjectX.Combat
{
    public enum Team { Neutral, Pandava, Kaurava }

    public enum DamageKind { Melee, Arrow, Ram, Scripted }

    public struct DamageInfo
    {
        public float Amount;
        public Vector3 Origin;
        /// <summary>Direction the blow travels, from attacker to target.</summary>
        public Vector3 Direction;
        public GameObject Source;
        public Team SourceTeam;
        public DamageKind Kind;
        public bool Heavy;
        public float Knockback;
    }

    /// <summary>Hit points for anything that can be struck: characters, training dummies, the outer gate.</summary>
    public sealed class Health : MonoBehaviour
    {
        public Team team = Team.Neutral;
        public float maxHealth = 100f;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public bool IsDead { get; private set; }
        public float Fraction => maxHealth > 0f ? Current / maxHealth : 0f;

        /// <summary>Ignores all damage, for dodge frames and cutscenes.</summary>
        public bool Invulnerable { get; set; }

        /// <summary>Takes damage but never drops below one hit point. Used for scripted endings.</summary>
        public bool Undying { get; set; }

        public float DamageTakenMultiplier { get; set; } = 1f;

        /// <summary>Lets the owner reduce a hit, for blocking. Returns the amount to apply.</summary>
        public Func<DamageInfo, float> DamageFilter { get; set; }

        public event Action<DamageInfo, float> Damaged;
        public event Action<Health> Died;

        void Awake()
        {
            if (Current <= 0f && !IsDead) Current = maxHealth;
        }

        public void Init(float max)
        {
            maxHealth = max;
            Current = max;
            IsDead = false;
            Invulnerable = false;
            Undying = false;
            DamageTakenMultiplier = 1f;
        }

        public void SetMax(float max, bool refill)
        {
            maxHealth = max;
            Current = refill ? max : Mathf.Min(Current, max);
        }

        /// <summary>Applies a hit. Returns the damage dealt after filters.</summary>
        public float TakeDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable || info.Amount <= 0f) return 0f;
            float amount = DamageFilter != null ? DamageFilter(info) : info.Amount;
            amount *= DamageTakenMultiplier;
            if (amount <= 0f) return 0f;

            Current -= amount;
            if (Undying && Current < 1f) Current = 1f;
            Damaged?.Invoke(info, amount);
            if (Current <= 0f)
            {
                Current = 0f;
                IsDead = true;
                Died?.Invoke(this);
            }
            return amount;
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }
    }
}
