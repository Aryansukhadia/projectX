using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Story;
using UnityEngine;

namespace ProjectX.Characters
{
    public struct PlayerSpawned
    {
        public PlayableCharacter Player;
    }

    /// <summary>
    /// A controllable hero. It owns no input and no camera: it executes whatever its
    /// <see cref="ICharacterCommandSource"/> says, so the same body can be driven locally, by AI or over a network.
    /// </summary>
    [RequireComponent(typeof(CharacterMotor), typeof(Health), typeof(WeaponLoadout))]
    [RequireComponent(typeof(CombatController))]
    public sealed class PlayableCharacter : MonoBehaviour
    {
        public CharacterDefinition definition;
        public HumanoidRig rig;

        CharacterController controller;
        bool initialised;

        public CharacterDefinition Definition => definition;
        public HumanoidRig Rig => rig;
        public CharacterMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public WeaponLoadout Loadout { get; private set; }
        public CombatController Combat { get; private set; }
        public InsightAbility Insight { get; private set; }
        public Stamina Stamina { get; private set; }
        public ChariotController Chariot { get; private set; }
        public Interactable FocusedInteractable { get; private set; }

        public ICharacterCommandSource CommandSource { get; set; }
        public bool IsMounted => Chariot != null;

        /// <summary>False during dialogue and cutscenes. The character stands still but stays alive.</summary>
        public bool ControlEnabled { get; set; } = true;

        void Awake() => EnsureInit();

        void EnsureInit()
        {
            if (initialised) return;
            initialised = true;
            controller = GetComponent<CharacterController>();
            Motor = GetComponent<CharacterMotor>();
            Health = GetComponent<Health>();
            Loadout = GetComponent<WeaponLoadout>();
            Combat = GetComponent<CombatController>();
            Insight = GetComponent<InsightAbility>();

            Health.team = Team.Pandava;
            Health.Init(definition.maxHealth);
            Stamina = new Stamina(definition.maxStamina, definition.staminaRegen);
            Loadout.Init(definition.weapons, rig);
            Combat.Init(this);
            Motor.Dodged += OnDodged;
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Health.IsDead) return;

            CharacterCommand command = CommandSource != null ? CommandSource.Read() : default;
            if (!ControlEnabled)
            {
                float viewYaw = command.ViewYaw;
                command = default;
                command.ViewYaw = viewYaw;
            }

            Stamina.Tick(dt);
            FocusedInteractable = ControlEnabled ? Interactable.FindBest(this, transform.position) : null;
            if (command.Interact && FocusedInteractable != null)
            {
                FocusedInteractable.Interact(this);
                return;
            }
            if (command.Special && Insight != null) Insight.Activate();

            Combat.Tick(command, dt);
            if (IsMounted)
            {
                Chariot.Drive(command, dt);
                rig.SetLocomotion(0f);
            }
            else
            {
                Motor.Tick(command, definition, Stamina, dt);
                rig.SetLocomotion(Motor.PlanarSpeed / definition.sprintSpeed);
            }
        }

        void OnDodged()
        {
            rig.PlayRoll(definition.dodgeDuration);
            Services.Get<AudioService>().Play(Sfx.Roll, 0.7f);
        }

        void OnDamaged(DamageInfo info, float amount)
        {
            rig.PlayHit();
            rig.Flash(new Color(1f, 0.3f, 0.2f), 0.25f);
            if (!IsMounted) Motor.AddImpulse(info.Direction * info.Knockback);
            Services.Get<AudioService>().Play(Sfx.Hit, 0.8f);
        }

        void OnDied(Health _)
        {
            if (IsMounted) Dismount();
            rig.PlayDeath();
        }

        // ---- chariot ----

        public void Mount(ChariotController chariot)
        {
            if (IsMounted || chariot == null) return;
            Chariot = chariot;
            Motor.Halt();
            controller.enabled = false;
            transform.SetParent(chariot.seat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            chariot.OnMounted(this);
        }

        public void Dismount()
        {
            if (!IsMounted) return;
            var chariot = Chariot;
            Chariot = null;
            transform.SetParent(null, true);
            Vector3 exit = chariot.dismountPoint != null ? chariot.dismountPoint.position : chariot.transform.position;
            transform.SetPositionAndRotation(exit, Quaternion.Euler(0f, chariot.transform.eulerAngles.y, 0f));
            controller.enabled = true;
            chariot.OnDismounted();
        }

        /// <summary>Moves the hero, leaving the chariot first if needed.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            EnsureInit();
            if (IsMounted) Dismount();
            Motor.Teleport(position, rotation);
        }
    }
}
