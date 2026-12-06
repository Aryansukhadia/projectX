using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>
    /// One frame of intent for a character. Local input, AI and (later) the network all produce this,
    /// so the gameplay code never reads a device or a camera directly.
    /// </summary>
    public struct CharacterCommand
    {
        public Vector2 Move;
        /// <summary>World yaw in degrees that "forward" on the stick maps to.</summary>
        public float ViewYaw;
        public bool HasAimPoint;
        public Vector3 AimPoint;
        public bool Sprint;
        public bool Jump;
        public bool Dodge;
        public bool AttackPressed;
        public bool AttackHeld;
        public bool Aim;
        public bool Block;
        public bool Interact;
        public bool Special;
    }

    public interface ICharacterCommandSource
    {
        CharacterCommand Read();
    }

    /// <summary>Regenerating pool spent on sprinting, dodging, heavy strikes and blocking.</summary>
    public sealed class Stamina
    {
        const float RegenDelay = 0.8f;
        float delay;

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float RegenPerSecond { get; set; }
        public float RegenMultiplier { get; set; } = 1f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        public Stamina(float max, float regenPerSecond)
        {
            Max = max;
            Current = max;
            RegenPerSecond = regenPerSecond;
        }

        public bool TryUse(float amount)
        {
            if (Current < amount) return false;
            Current -= amount;
            delay = RegenDelay;
            return true;
        }

        /// <summary>Continuous drain. Returns false when the pool is empty.</summary>
        public bool Drain(float amount)
        {
            if (Current <= 0f) return false;
            Current = Mathf.Max(0f, Current - amount);
            delay = RegenDelay * 0.5f;
            return true;
        }

        public void Refill() => Current = Max;

        public void Tick(float dt)
        {
            if (delay > 0f)
            {
                delay -= dt;
                return;
            }
            Current = Mathf.Min(Max, Current + RegenPerSecond * RegenMultiplier * dt);
        }
    }
}
