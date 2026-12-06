using ProjectX.Combat;
using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>
    /// Placeholder body built from primitives and animated in code. It stands in for a skinned humanoid:
    /// swap this component for an Animator-driven one and keep the same public methods.
    /// </summary>
    public sealed class HumanoidRig : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Header("Joints")]
        public Transform body;
        public Transform torso;
        public Transform armLeft;
        public Transform armRight;
        public Transform legLeft;
        public Transform legRight;

        [Header("Weapon visuals")]
        public GameObject bow;
        public GameObject sword;
        public GameObject shield;
        public GameObject wheel;

        public Renderer[] renderers;

        MaterialPropertyBlock block;
        Color[] baseColors;
        Vector3 bodyRestPosition;
        float phase, speed01;
        float attackTimer, attackDuration;
        bool attackHeavy;
        float rollTimer, rollDuration;
        float hitTimer, flashTimer, flashDuration;
        Color flashColor;
        float deathTime;
        bool dead;

        public bool Aiming { get; set; }
        public float Draw { get; set; }
        public bool Blocking { get; set; }
        /// <summary>0 to 1 raise of the striking arm, used by enemies to telegraph a blow.</summary>
        public float Windup { get; set; }

        void Awake()
        {
            if (body != null) bodyRestPosition = body.localPosition;
        }

        public void SetLocomotion(float normalisedSpeed) => speed01 = Mathf.Clamp01(normalisedSpeed);

        public void PlayAttack(float duration, bool heavy)
        {
            attackDuration = Mathf.Max(0.05f, duration);
            attackTimer = attackDuration;
            attackHeavy = heavy;
        }

        public void PlayRoll(float duration)
        {
            rollDuration = Mathf.Max(0.05f, duration);
            rollTimer = rollDuration;
        }

        public void PlayHit() => hitTimer = 0.2f;

        public void PlayDeath()
        {
            dead = true;
            deathTime = 0f;
        }

        /// <summary>Stands the body back up, for pooled enemies and scripted recoveries.</summary>
        public void ResetPose()
        {
            dead = false;
            attackTimer = rollTimer = hitTimer = 0f;
            Windup = 0f;
            Aiming = Blocking = false;
            if (body != null)
            {
                body.localPosition = bodyRestPosition;
                body.localRotation = Quaternion.identity;
            }
            ClearFlash();
        }

        public void SetWeaponVisible(WeaponType type, bool visible)
        {
            GameObject target = type switch
            {
                WeaponType.Bow => bow,
                WeaponType.Sword => sword,
                WeaponType.Shield => shield,
                WeaponType.Wheel => wheel,
                _ => null
            };
            if (target != null) target.SetActive(visible);
        }

        public void Flash(Color color, float seconds)
        {
            flashColor = color;
            flashDuration = flashTimer = seconds;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateFlash(dt);
            if (body == null) return;

            if (dead)
            {
                deathTime += dt * 2.2f;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(deathTime));
                body.localRotation = Quaternion.Euler(-86f * k, 0f, 0f);
                body.localPosition = bodyRestPosition + Vector3.down * (bodyRestPosition.y - 0.25f) * k;
                return;
            }

            if (speed01 > 0.05f) phase += dt * Mathf.Lerp(5f, 12f, speed01);
            float swing = Mathf.Sin(phase) * 40f * speed01;
            Quaternion legL = Quaternion.Euler(swing, 0f, 0f);
            Quaternion legR = Quaternion.Euler(-swing, 0f, 0f);
            Quaternion armL = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
            Quaternion armR = Quaternion.Euler(swing * 0.7f, 0f, 0f);
            Quaternion torsoRotation = Quaternion.identity;
            Quaternion bodyRotation = Quaternion.identity;
            Vector3 bodyPosition = bodyRestPosition + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * 0.05f * speed01);

            if (Aiming)
            {
                armL = Quaternion.Euler(-90f, 0f, 0f);
                armR = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 0f, -35f * Draw);
                torsoRotation = Quaternion.Euler(0f, 18f, 0f);
            }
            else if (Blocking)
            {
                armL = Quaternion.Euler(-75f, 30f, 0f);
            }

            if (Windup > 0f) armR = Quaternion.Euler(-160f * Windup, 0f, 0f);

            if (attackTimer > 0f)
            {
                attackTimer -= dt;
                float k = 1f - Mathf.Clamp01(attackTimer / attackDuration);
                float angle = k < 0.35f
                    ? Mathf.Lerp(0f, -160f, k / 0.35f)
                    : Mathf.Lerp(-160f, 35f, Mathf.Clamp01((k - 0.35f) / 0.3f));
                armR = Quaternion.Euler(angle, 0f, attackHeavy ? -25f : 0f);
                torsoRotation = Quaternion.Euler(0f, Mathf.Sin(k * Mathf.PI) * (attackHeavy ? -40f : -22f), 0f);
            }

            if (rollTimer > 0f)
            {
                rollTimer -= dt;
                float k = 1f - Mathf.Clamp01(rollTimer / rollDuration);
                bodyRotation = Quaternion.Euler(360f * k, 0f, 0f);
                bodyPosition = bodyRestPosition + Vector3.down * (Mathf.Sin(k * Mathf.PI) * 0.35f);
            }
            else if (hitTimer > 0f)
            {
                hitTimer -= dt;
                bodyRotation = Quaternion.Euler(-14f * (hitTimer / 0.2f), 0f, 0f);
            }

            body.localPosition = bodyPosition;
            body.localRotation = bodyRotation;
            if (torso != null) torso.localRotation = torsoRotation;
            if (legLeft != null) legLeft.localRotation = legL;
            if (legRight != null) legRight.localRotation = legR;
            if (armLeft != null) armLeft.localRotation = armL;
            if (armRight != null) armRight.localRotation = armR;
        }

        void UpdateFlash(float dt)
        {
            if (flashTimer <= 0f) return;
            flashTimer -= dt;
            if (flashTimer <= 0f)
            {
                ClearFlash();
                return;
            }
            EnsureColors();
            float k = flashTimer / flashDuration;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                block.SetColor(BaseColor, Color.Lerp(baseColors[i], flashColor, k));
                renderers[i].SetPropertyBlock(block);
            }
        }

        void ClearFlash()
        {
            flashTimer = 0f;
            if (renderers == null) return;
            foreach (var r in renderers)
                if (r != null) r.SetPropertyBlock(null);
        }

        void EnsureColors()
        {
            if (baseColors != null) return;
            block = new MaterialPropertyBlock();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                baseColors[i] = material != null && material.HasProperty(BaseColor) ? material.GetColor(BaseColor) : Color.white;
            }
        }
    }
}
