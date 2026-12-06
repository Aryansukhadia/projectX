using ProjectX.Characters;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Combat
{
    /// <summary>
    /// A hero's attacks: light and heavy melee with whatever is in hand, the bow, and the shield.
    /// The moveset shrinks as the <see cref="WeaponLoadout"/> loses weapons.
    /// </summary>
    public sealed class CombatController : MonoBehaviour
    {
        const float HeavyHoldTime = 0.32f;
        const float BlockDamageScale = 0.15f;
        const float BlockStaminaCost = 8f;
        const float DodgeInvulnerableFraction = 0.75f;

        static readonly Collider[] Hits = new Collider[32];

        PlayableCharacter owner;
        Health health;
        float attackTimer, attackDuration, hitTime, heldTime, cooldown, dodgeTimer;
        bool hitDone, attackHeavy, drawing, attackQueuedHeavy;
        WeaponDefinition attackWeapon;

        public bool IsAttacking => attackTimer > 0f;
        public bool IsAiming { get; private set; }
        public bool IsBlocking { get; private set; }
        public float Draw01 { get; private set; }

        /// <summary>Outgoing damage scale from buffs.</summary>
        public float DamageMultiplier { get; set; } = 1f;

        /// <summary>Total damage dealt, used by the finale to end a phase early.</summary>
        public float DamageDealt { get; private set; }

        public void Init(PlayableCharacter character)
        {
            owner = character;
            health = character.Health;
            health.DamageFilter = FilterDamage;
            character.Motor.Dodged += () => dodgeTimer = character.Definition.dodgeDuration * DodgeInvulnerableFraction;
        }

        public void Tick(in CharacterCommand command, float dt)
        {
            var loadout = owner.Loadout;
            var motor = owner.Motor;
            var rig = owner.Rig;
            bool mounted = owner.IsMounted;
            cooldown -= dt;
            dodgeTimer -= dt;

            // ---- bow ----
            var bow = loadout.Has(WeaponType.Bow) ? loadout.Get(WeaponType.Bow) : null;
            bool wantAim = bow != null && !IsAttacking && !motor.IsDodging &&
                           (command.Aim || (mounted && (command.AttackHeld || drawing)));
            if (wantAim)
            {
                IsAiming = true;
                if (command.AttackHeld)
                {
                    drawing = true;
                    Draw01 = Mathf.Min(1f, Draw01 + dt / bow.drawTime);
                }
                else if (drawing)
                {
                    Loose(bow, command);
                }
            }
            else
            {
                if (drawing && bow != null && !command.AttackHeld && !motor.IsDodging) Loose(bow, command);
                IsAiming = false;
                drawing = false;
                Draw01 = 0f;
            }

            // ---- melee ----
            if (!mounted && !IsAiming && !motor.IsDodging)
            {
                if (command.AttackHeld) heldTime += dt;
                else heldTime = 0f;

                if (!IsAttacking && cooldown <= 0f)
                {
                    if (command.AttackPressed) StartAttack(false, command.ViewYaw);
                    else if (attackQueuedHeavy && command.AttackHeld) StartAttack(true, command.ViewYaw);
                    attackQueuedHeavy = false;
                }
            }
            else
            {
                heldTime = 0f;
                attackQueuedHeavy = false;
            }

            if (IsAttacking)
            {
                attackTimer -= dt;
                if (!hitDone && attackDuration - attackTimer >= hitTime)
                {
                    hitDone = true;
                    Strike();
                }
                if (attackTimer <= 0f)
                {
                    // Still holding after a light swing: follow with a heavy one.
                    attackQueuedHeavy = !attackHeavy && command.AttackHeld && heldTime >= HeavyHoldTime;
                    cooldown = attackQueuedHeavy ? 0f : 0.08f;
                }
            }

            // ---- shield ----
            IsBlocking = command.Block && loadout.Has(WeaponType.Shield) && !IsAttacking && !IsAiming && !mounted &&
                         !motor.IsDodging;

            rig.Aiming = IsAiming;
            rig.Draw = Draw01;
            rig.Blocking = IsBlocking;
            motor.ActionMoveScale = IsAttacking ? 0.25f : IsAiming ? 0.55f : IsBlocking ? 0.45f : 1f;
            motor.FaceYaw = IsAttacking || IsAiming || IsBlocking ? command.ViewYaw : null;
        }

        void StartAttack(bool heavy, float viewYaw)
        {
            attackWeapon = owner.Loadout.ActiveMelee;
            if (attackWeapon == null) return;
            float cost = attackWeapon.staminaCost * (heavy ? 2.5f : 1f);
            if (!owner.Stamina.TryUse(cost))
            {
                if (!heavy) return;
                heavy = false;
                if (!owner.Stamina.TryUse(attackWeapon.staminaCost)) return;
            }
            attackHeavy = heavy;
            attackDuration = heavy ? attackWeapon.heavyDuration : attackWeapon.lightDuration;
            attackTimer = attackDuration;
            hitTime = attackDuration * 0.45f;
            hitDone = false;
            transform.rotation = Quaternion.Euler(0f, viewYaw, 0f);
            owner.Rig.PlayAttack(attackDuration, heavy);
            Services.Get<AudioService>().Play(Sfx.Swing, heavy ? 1f : 0.7f);
        }

        void Strike()
        {
            var weapon = attackWeapon;
            Vector3 origin = transform.position + Vector3.up;
            Vector3 forward = transform.forward;
            float reach = weapon.range * (attackHeavy ? 1.15f : 1f);
            float halfArc = weapon.arc * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(origin + forward * (reach * 0.5f), reach * 0.5f + 0.9f, Hits,
                Layers.EnemyMask, QueryTriggerInteraction.Ignore);
            Health lastHit = null;
            bool landed = false;
            for (int i = 0; i < count; i++)
            {
                var target = Hits[i].GetComponentInParent<Health>();
                if (target == null || target == lastHit || target.team == Team.Pandava || target.IsDead) continue;
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > reach + 0.8f) continue;
                if (distance > 0.9f && Vector3.Angle(forward, to) > halfArc) continue;
                lastHit = target;
                Vector3 direction = distance > 0.01f ? to / distance : forward;
                float dealt = target.TakeDamage(new DamageInfo
                {
                    Amount = weapon.damage * (attackHeavy ? weapon.heavyMultiplier : 1f) * DamageMultiplier,
                    Origin = origin, Direction = direction, Source = gameObject, SourceTeam = Team.Pandava,
                    Kind = DamageKind.Melee, Heavy = attackHeavy,
                    Knockback = weapon.knockback * (attackHeavy ? 1.8f : 1f)
                });
                landed |= dealt > 0f;
            }
            if (landed) Services.Get<AudioService>().Play(Sfx.Hit, attackHeavy ? 1f : 0.7f);
        }

        void Loose(WeaponDefinition bow, in CharacterCommand command)
        {
            float draw = Mathf.Max(0.25f, Draw01);
            drawing = false;
            Draw01 = 0f;
            Vector3 origin = transform.position + Vector3.up * 1.45f;
            Vector3 viewForward = Quaternion.Euler(0f, command.ViewYaw, 0f) * Vector3.forward;
            Vector3 direction = command.HasAimPoint ? (command.AimPoint - origin).normalized : viewForward;
            // A point behind the bow would send the arrow backwards. Fall back to the view direction.
            if (Vector3.Dot(direction, viewForward) < 0.2f) direction = viewForward;
            origin += direction * 0.7f;
            float speed = Mathf.Lerp(bow.minArrowSpeed, bow.maxArrowSpeed, draw);
            float damage = bow.damage * Mathf.Lerp(0.4f, 1f, draw) * DamageMultiplier;
            Services.Get<ProjectileService>().Fire(origin, direction * speed, damage, Team.Pandava, gameObject,
                bow.knockback);
            Services.Get<AudioService>().Play(Sfx.ArrowLoose, 0.8f);
        }

        /// <summary>Counts damage toward <see cref="DamageDealt"/>. Called by the enemy that was hit.</summary>
        public void ReportDamage(float amount) => DamageDealt += amount;

        float FilterDamage(DamageInfo info)
        {
            if (dodgeTimer > 0f && info.Kind != DamageKind.Scripted) return 0f;
            if (IsBlocking && info.Kind != DamageKind.Scripted &&
                Vector3.Dot(transform.forward, -info.Direction) > 0.1f && owner.Stamina.TryUse(BlockStaminaCost))
            {
                Services.Get<AudioService>().Play(Sfx.ArrowHit, 0.9f);
                return info.Amount * BlockDamageScale;
            }
            return info.Amount;
        }
    }
}
