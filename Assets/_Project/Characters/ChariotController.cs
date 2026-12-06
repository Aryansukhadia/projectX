using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Story;
using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>
    /// War chariot the hero can mount and drive. Forward and back on the stick drive, left and right steer.
    /// The bow still works while riding, and ramming at speed hurts whatever is in the way.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ChariotController : MonoBehaviour
    {
        const float Gravity = -24f;
        const float RamMinSpeed = 5f;

        static readonly Collider[] Hits = new Collider[16];

        public Transform seat;
        public Transform dismountPoint;
        public Transform[] wheels;
        public GameObject charioteer;
        public GameObject horses;
        public Interactable interactable;

        public float maxSpeed = 14f;
        public float reverseSpeed = 4f;
        public float acceleration = 9f;
        public float braking = 18f;
        public float turnRate = 80f;
        public float ramDamagePerSpeed = 4.5f;

        CharacterController controller;
        float vertical, ramCooldown;

        public PlayableCharacter Rider { get; private set; }
        public float Speed { get; private set; }
        public bool Wrecked { get; private set; }

        /// <summary>World speed scale from fate events.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>When false the rider cannot step down, for scripted rides.</summary>
        public bool AllowDismount { get; set; } = true;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (interactable != null)
            {
                interactable.Condition = player => !Wrecked && (!player.IsMounted || AllowDismount);
                interactable.Interacted += OnInteracted;
            }
            if (charioteer != null) charioteer.SetActive(false);
        }

        void OnInteracted(PlayableCharacter player)
        {
            if (player.IsMounted) player.Dismount();
            else player.Mount(this);
        }

        public void OnMounted(PlayableCharacter rider)
        {
            Rider = rider;
            if (charioteer != null) charioteer.SetActive(true);
            if (interactable != null)
            {
                interactable.promptKey = "prompt.dismount";
                interactable.priority = 5;
                interactable.radius = 6f;
            }
        }

        public void OnDismounted()
        {
            Rider = null;
            if (charioteer != null) charioteer.SetActive(false);
            if (interactable != null)
            {
                interactable.promptKey = "prompt.mount";
                interactable.priority = 0;
                interactable.radius = 3.4f;
            }
        }

        /// <summary>Called by the rider every frame.</summary>
        public void Drive(in CharacterCommand command, float dt)
        {
            if (Wrecked) return;
            float throttle = command.Move.y;
            float steer = command.Move.x;
            float top = maxSpeed * SpeedMultiplier;

            if (throttle > 0.1f) Speed = Mathf.MoveTowards(Speed, top * throttle, acceleration * dt);
            else if (throttle < -0.1f) Speed = Mathf.MoveTowards(Speed, -reverseSpeed, braking * dt);
            else Speed = Mathf.MoveTowards(Speed, 0f, acceleration * 0.6f * dt);
            Speed = Mathf.Min(Speed, top);

            // Steering needs some speed, like a real axle. A slow chariot still turns a little.
            float grip = Mathf.Clamp01(Mathf.Abs(Speed) / 4f) * 0.8f + 0.2f;
            float direction = Speed < -0.1f ? -1f : 1f;
            transform.Rotate(0f, steer * turnRate * grip * direction * dt, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !controller.enabled) return;
            if (Rider == null) Speed = Mathf.MoveTowards(Speed, 0f, braking * dt);

            if (controller.isGrounded && vertical < 0f) vertical = -2f;
            vertical += Gravity * dt;
            Vector3 before = transform.position;
            controller.Move((transform.forward * Speed + Vector3.up * vertical) * dt);

            // Hitting a wall stops the chariot instead of letting it grind along at full speed.
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            float actual = moved.magnitude / dt;
            if (Mathf.Abs(Speed) > 2f && actual < Mathf.Abs(Speed) * 0.4f) Speed *= 0.5f;

            float spin = Speed * dt * 360f / (Mathf.PI * 1.3f);
            if (wheels != null)
                foreach (var wheel in wheels)
                    if (wheel != null) wheel.Rotate(spin, 0f, 0f, Space.Self);

            ramCooldown -= dt;
            if (Speed > RamMinSpeed && ramCooldown <= 0f) Ram();
        }

        void Ram()
        {
            Vector3 centre = transform.position + Vector3.up + transform.forward * 2.6f;
            int count = Physics.OverlapSphereNonAlloc(centre, 1.7f, Hits, Layers.EnemyMask, QueryTriggerInteraction.Ignore);
            bool hitAny = false;
            for (int i = 0; i < count; i++)
            {
                var target = Hits[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || target.team == Team.Pandava) continue;
                Vector3 push = target.transform.position - transform.position;
                push.y = 0f;
                target.TakeDamage(new DamageInfo
                {
                    Amount = Speed * ramDamagePerSpeed, Origin = centre, Direction = push.normalized,
                    Source = Rider != null ? Rider.gameObject : gameObject, SourceTeam = Team.Pandava,
                    Kind = DamageKind.Ram, Heavy = true, Knockback = Speed * 0.9f
                });
                hitAny = true;
            }
            if (!hitAny) return;
            ramCooldown = 0.45f;
            Speed *= 0.72f;
            Services.Get<AudioService>().Play(Sfx.Hit, 1f);
        }

        /// <summary>Kills the horses and throws the rider clear. The wreck stays on the field.</summary>
        public void Wreck()
        {
            if (Wrecked) return;
            Wrecked = true;
            Speed = 0f;
            var rider = Rider;
            if (rider != null) rider.Dismount();
            if (horses != null) horses.transform.localRotation = Quaternion.Euler(0f, 0f, 84f);
            if (charioteer != null) charioteer.SetActive(false);
            transform.rotation *= Quaternion.Euler(0f, 0f, 7f);
            controller.enabled = false;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = wasEnabled;
            Speed = 0f;
        }
    }
}
