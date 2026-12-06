using System;
using System.Collections.Generic;
using ProjectX.Characters;
using ProjectX.Core;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.Combat
{
    public struct EnemyDefeated
    {
        public EnemyAI Enemy;
        public EnemyDefinition Definition;
        public bool Captain;
    }

    /// <summary>
    /// Kaurava soldier. A small state machine: wait, close in, warn, strike, recover.
    /// Steers straight at the hero with separation from other soldiers, which is enough inside ring corridors.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class EnemyAI : MonoBehaviour
    {
        enum State { Idle, Engage, Windup, Recover, Stagger, Dead }

        public static readonly List<EnemyAI> Active = new();

        /// <summary>Extra aim error in degrees for every archer. Raised by the dust storm.</summary>
        public static float GlobalSpreadBonus;

        const float Gravity = -24f;
        const float SeparationRadius = 1.25f;
        const float MarkedDamageMultiplier = 1.5f;

        public HumanoidRig rig;
        public WorldLabel label;

        CharacterController controller;
        Health health;
        State state;
        float timer, cooldown, vertical, markedUntil, strafeSign = 1f, strafeTimer;
        Vector3 knock;
        Action<EnemyAI> release;

        public EnemyDefinition Definition { get; private set; }
        public bool IsCaptain { get; private set; }
        public Health Health => health;
        public bool IsMarked => Time.time < markedUntil;

        public event Action<EnemyAI> Defeated;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            health.team = Team.Kaurava;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        void OnDisable() => Active.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active.Clear();
            GlobalSpreadBonus = 0f;
        }

        /// <summary>Prepares a fresh or pooled soldier.</summary>
        public void Spawn(EnemyDefinition definition, bool captain, Action<EnemyAI> releaseToPool)
        {
            Definition = definition;
            IsCaptain = captain;
            release = releaseToPool;
            Defeated = null;
            health.Init(definition.maxHealth * (captain && !definition.named ? 1.6f : 1f));
            state = State.Idle;
            cooldown = UnityEngine.Random.Range(0.3f, definition.attackCooldown);
            knock = Vector3.zero;
            vertical = 0f;
            markedUntil = 0f;
            controller.enabled = true;
            rig.ResetPose();
            RefreshLabel();
            if (!Active.Contains(this)) Active.Add(this);
        }

        public void Mark(float seconds)
        {
            markedUntil = Time.time + seconds;
            health.DamageTakenMultiplier = MarkedDamageMultiplier;
            RefreshLabel();
        }

        void RefreshLabel()
        {
            if (label == null) return;
            bool show = IsCaptain || Definition.named;
            label.enabled = show;
            if (!show) return;
            label.text = Definition.named ? Definition.displayName : Loc.T("label.captain");
            label.style = IsMarked ? WorldLabelStyle.Captain : WorldLabelStyle.Enemy;
            label.maxDistance = IsMarked ? 200f : 40f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || state == State.Dead) return;

            if (markedUntil > 0f && !IsMarked)
            {
                markedUntil = 0f;
                health.DamageTakenMultiplier = 1f;
                RefreshLabel();
            }

            PlayableCharacter player = Services.TryGet<GameManager>(out var game) ? game.Player : null;
            Vector3 move = Vector3.zero;
            cooldown -= dt;

            if (player == null || player.Health.IsDead)
            {
                rig.Windup = 0f;
                state = State.Idle;
            }
            else
            {
                Vector3 to = player.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                Vector3 direction = distance > 0.01f ? to / distance : transform.forward;

                switch (state)
                {
                    case State.Idle:
                        if (distance < Definition.aggroRange) state = State.Engage;
                        break;
                    case State.Engage:
                        move = Definition.kind == EnemyKind.Archer
                            ? ArcherMove(direction, distance, dt)
                            : MeleeMove(direction, distance);
                        Face(direction, dt);
                        if (cooldown <= 0f && InStrikeRange(distance))
                        {
                            state = State.Windup;
                            timer = Definition.windup;
                        }
                        break;
                    case State.Windup:
                        timer -= dt;
                        Face(direction, dt);
                        rig.Windup = 1f - Mathf.Clamp01(timer / Definition.windup);
                        if (timer <= 0f)
                        {
                            rig.Windup = 0f;
                            Strike(player, direction, distance);
                            state = State.Recover;
                            timer = 0.35f;
                            cooldown = Definition.attackCooldown * UnityEngine.Random.Range(0.85f, 1.25f);
                        }
                        break;
                    case State.Recover:
                    case State.Stagger:
                        timer -= dt;
                        if (timer <= 0f) state = State.Engage;
                        break;
                }
            }

            move += Separation();
            if (controller.isGrounded && vertical < 0f) vertical = -2f;
            vertical += Gravity * dt;
            knock = Vector3.Lerp(knock, Vector3.zero, 7f * dt);
            controller.Move((move + knock + Vector3.up * vertical) * dt);
            rig.SetLocomotion(move.magnitude / Mathf.Max(0.1f, Definition.moveSpeed));
        }

        bool InStrikeRange(float distance) =>
            Definition.kind == EnemyKind.Archer
                ? distance < Definition.aggroRange + 6f
                : distance <= Definition.attackRange;

        Vector3 MeleeMove(Vector3 direction, float distance) =>
            distance > Definition.attackRange * 0.8f ? direction * Definition.moveSpeed : Vector3.zero;

        Vector3 ArcherMove(Vector3 direction, float distance, float dt)
        {
            strafeTimer -= dt;
            if (strafeTimer <= 0f)
            {
                strafeTimer = UnityEngine.Random.Range(1.2f, 2.8f);
                strafeSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            }
            if (distance > Definition.preferredRange + 3f) return direction * Definition.moveSpeed;
            if (distance < Definition.preferredRange - 5f) return -direction * (Definition.moveSpeed * 0.7f);
            return Vector3.Cross(Vector3.up, direction) * (strafeSign * Definition.moveSpeed * 0.4f);
        }

        Vector3 Separation()
        {
            Vector3 push = Vector3.zero;
            Vector3 position = transform.position;
            foreach (var other in Active)
            {
                if (other == this) continue;
                Vector3 away = position - other.transform.position;
                away.y = 0f;
                float sqr = away.sqrMagnitude;
                if (sqr > SeparationRadius * SeparationRadius || sqr < 0.0001f) continue;
                float distance = Mathf.Sqrt(sqr);
                push += away / distance * ((SeparationRadius - distance) * 3f);
            }
            return push;
        }

        void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 540f * dt);
        }

        void Strike(PlayableCharacter player, Vector3 direction, float distance)
        {
            var audio = Services.Get<AudioService>();
            if (Definition.kind == EnemyKind.Archer)
            {
                Vector3 origin = transform.position + Vector3.up * 1.45f + direction * 0.6f;
                Vector3 aim = player.transform.position + Vector3.up * 1.1f;
                Vector3 shot = (aim - origin).normalized;
                // Lift the shot a little to cover arrow drop over distance.
                shot = (shot + Vector3.up * (distance * 0.0026f)).normalized;
                float spread = Definition.spread + GlobalSpreadBonus;
                shot = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0f) * shot;
                Services.Get<ProjectileService>().Fire(origin, shot * Definition.arrowSpeed, Definition.damage,
                    Team.Kaurava, gameObject, Definition.knockback);
                audio.Play(Sfx.ArrowLoose, 0.35f);
                return;
            }

            rig.PlayAttack(0.3f, Definition.kind == EnemyKind.Heavy);
            audio.Play(Sfx.Swing, 0.5f);
            if (distance > Definition.attackRange + 0.7f) return;
            player.Health.TakeDamage(new DamageInfo
            {
                Amount = Definition.damage, Origin = transform.position, Direction = direction, Source = gameObject,
                SourceTeam = Team.Kaurava, Kind = DamageKind.Melee, Heavy = Definition.kind == EnemyKind.Heavy,
                Knockback = Definition.knockback
            });
        }

        void OnDamaged(DamageInfo info, float amount)
        {
            rig.Flash(Color.white, 0.15f);
            rig.PlayHit();
            knock += info.Direction * info.Knockback;
            if (info.Source != null && info.Source.TryGetComponent<CombatController>(out var attacker))
                attacker.ReportDamage(amount);
            // Heavy troops shrug off light hits. Everyone else loses their footing for a moment.
            if (state != State.Dead && (Definition.kind != EnemyKind.Heavy || info.Heavy))
            {
                rig.Windup = 0f;
                state = State.Stagger;
                timer = info.Heavy ? 0.5f : 0.22f;
            }
        }

        void OnDied(Health _)
        {
            state = State.Dead;
            rig.Windup = 0f;
            rig.PlayDeath();
            controller.enabled = false;
            Active.Remove(this);
            if (label != null) label.enabled = false;
            EventBus.Publish(new EnemyDefeated { Enemy = this, Definition = Definition, Captain = IsCaptain });
            Defeated?.Invoke(this);
            Invoke(nameof(Despawn), 2.5f);
        }

        /// <summary>Removes a living soldier without a death, for troops left behind in an earlier ring.</summary>
        public void Dismiss()
        {
            CancelInvoke();
            state = State.Dead;
            Active.Remove(this);
            Despawn();
        }

        void Despawn()
        {
            if (release != null) release(this);
            else gameObject.SetActive(false);
        }
    }
}
