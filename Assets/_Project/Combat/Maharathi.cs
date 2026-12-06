using System;
using System.Collections;
using ProjectX.Characters;
using ProjectX.Core;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.Combat
{
    public struct MaharathiDrivenBack
    {
        public Maharathi Warrior;
    }

    /// <summary>
    /// One of the great chariot warriors who ring the centre. He cannot be killed in this chapter: enough
    /// damage drives him back for a while, which earns honour. Each one also performs a scripted strike that
    /// takes something from Abhimanyu.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class Maharathi : MonoBehaviour
    {
        public string id;
        public string displayName;
        public HumanoidRig rig;
        public WorldLabel label;
        public float maxHealth = 160f;
        public float volleyInterval = 3.4f;
        public float arrowDamage = 9f;
        public float arrowSpeed = 30f;
        public float spread = 3f;
        public float drivenBackSeconds = 12f;
        public int honour = 40;

        Health health;
        float cooldown, drivenBackTimer, windup;
        bool scripted;

        /// <summary>When true he looses arrows at the hero.</summary>
        public bool Engaged { get; set; }
        public bool IsDrivenBack => drivenBackTimer > 0f;

        void Awake()
        {
            health = GetComponent<Health>();
            health.team = Team.Kaurava;
            health.Init(maxHealth);
            health.Undying = true;
            health.Damaged += OnDamaged;
            if (label != null) label.text = displayName;
            cooldown = UnityEngine.Random.Range(1f, volleyInterval);
        }

        void OnDamaged(DamageInfo info, float amount)
        {
            rig.Flash(Color.white, 0.15f);
            if (info.Source != null && info.Source.TryGetComponent<CombatController>(out var attacker))
                attacker.ReportDamage(amount);
            if (health.Current > 1.5f || IsDrivenBack) return;

            drivenBackTimer = drivenBackSeconds;
            health.Invulnerable = true;
            rig.Aiming = false;
            rig.PlayHit();
            if (label != null) label.text = Loc.T("label.drivenBack", displayName);
            EventBus.Publish(new MaharathiDrivenBack { Warrior = this });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || scripted) return;

            if (IsDrivenBack)
            {
                drivenBackTimer -= dt;
                if (drivenBackTimer <= 0f)
                {
                    health.Init(maxHealth);
                    health.Undying = true;
                    if (label != null) label.text = displayName;
                }
                return;
            }

            var player = Services.TryGet<GameManager>(out var game) ? game.Player : null;
            if (!Engaged || player == null || player.Health.IsDead)
            {
                rig.Aiming = false;
                return;
            }

            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 240f * dt);

            cooldown -= dt;
            if (cooldown > 0.6f)
            {
                rig.Aiming = false;
                return;
            }
            rig.Aiming = true;
            windup = 1f - Mathf.Clamp01(cooldown / 0.6f);
            rig.Draw = windup;
            if (cooldown > 0f) return;

            cooldown = volleyInterval * UnityEngine.Random.Range(0.8f, 1.3f);
            Vector3 origin = transform.position + Vector3.up * 2.2f + transform.forward * 0.8f;
            Vector3 aim = player.transform.position + Vector3.up * 1.1f;
            Vector3 shot = (aim - origin).normalized;
            float error = spread + EnemyAI.GlobalSpreadBonus;
            shot = Quaternion.Euler(UnityEngine.Random.Range(-error, error), UnityEngine.Random.Range(-error, error), 0f) * shot;
            Services.Get<ProjectileService>().Fire(origin, shot * arrowSpeed, arrowDamage, Team.Kaurava, gameObject);
            Services.Get<AudioService>().Play(Sfx.ArrowLoose, 0.4f);
        }

        /// <summary>A single shot that always lands. Used for the story strikes of the finale.</summary>
        public IEnumerator ScriptedShot(Transform target, Action onImpact)
        {
            scripted = true;
            rig.Aiming = true;
            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                rig.Draw = Mathf.Clamp01(t / 0.9f);
                Vector3 to = target.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 400f * Time.deltaTime);
                yield return null;
            }
            rig.Flash(new Color(1f, 0.85f, 0.3f), 0.4f);
            Vector3 origin = transform.position + Vector3.up * 2.2f + transform.forward * 0.8f;
            Vector3 aim = target.position + Vector3.up * 1.1f;
            float distance = Vector3.Distance(origin, aim);
            const float speed = 70f;
            // The arrow is only for show. The effect is applied by the callback so it can never miss.
            Services.Get<ProjectileService>().Fire(origin, (aim - origin).normalized * speed, 0f, Team.Neutral, gameObject);
            Services.Get<AudioService>().Play(Sfx.ArrowLoose, 1f);
            yield return new WaitForSeconds(distance / speed);
            onImpact?.Invoke();
            rig.Aiming = false;
            scripted = false;
        }
    }
}
