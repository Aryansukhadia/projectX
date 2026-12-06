using System;
using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>Ground movement for a hero: walk, sprint, jump and dodge roll on a CharacterController.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        const float GroundAcceleration = 45f;
        const float AirAcceleration = 12f;
        const float TurnSpeed = 720f;
        const float Gravity = -24f;

        CharacterController controller;
        Vector3 horizontal, impulse, dodgeDirection;
        float vertical, dodgeTimer, dodgeDuration;

        public bool IsGrounded { get; private set; }
        public bool IsDodging => dodgeTimer > 0f;
        public bool IsSprinting { get; private set; }
        public float PlanarSpeed => horizontal.magnitude;

        /// <summary>World speed scale from outside effects such as fate events.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Speed scale from the character's own action: striking, aiming or blocking.</summary>
        public float ActionMoveScale { get; set; } = 1f;

        /// <summary>When set, the body turns to this yaw instead of the movement direction.</summary>
        public float? FaceYaw { get; set; }

        public event Action Dodged;

        void Awake() => controller = GetComponent<CharacterController>();

        public void Tick(in CharacterCommand command, CharacterDefinition definition, Stamina stamina, float dt)
        {
            if (!controller.enabled) return;
            IsGrounded = controller.isGrounded;

            Vector3 wish = Quaternion.Euler(0f, command.ViewYaw, 0f) * new Vector3(command.Move.x, 0f, command.Move.y);
            wish = Vector3.ClampMagnitude(wish, 1f);

            if (IsDodging)
            {
                dodgeTimer -= dt;
                float k = 1f - Mathf.Clamp01(dodgeTimer / dodgeDuration);
                horizontal = dodgeDirection * (definition.dodgeSpeed * Mathf.Lerp(1f, 0.45f, k));
                IsSprinting = false;
            }
            else
            {
                if (command.Dodge && IsGrounded && stamina.TryUse(definition.dodgeCost))
                {
                    dodgeDirection = wish.sqrMagnitude > 0.04f ? wish.normalized : transform.forward;
                    dodgeDuration = definition.dodgeDuration;
                    dodgeTimer = dodgeDuration;
                    transform.rotation = Quaternion.LookRotation(dodgeDirection);
                    Dodged?.Invoke();
                }

                IsSprinting = command.Sprint && wish.sqrMagnitude > 0.25f && ActionMoveScale >= 1f &&
                              stamina.Drain(definition.sprintCostPerSecond * dt);
                float speed = (IsSprinting ? definition.sprintSpeed : definition.walkSpeed) * SpeedMultiplier * ActionMoveScale;
                float acceleration = IsGrounded ? GroundAcceleration : AirAcceleration;
                horizontal = Vector3.MoveTowards(horizontal, wish * speed, acceleration * dt);

                if (command.Jump && IsGrounded && ActionMoveScale >= 1f)
                    vertical = Mathf.Sqrt(2f * -Gravity * definition.jumpHeight);
            }

            if (!IsDodging)
            {
                if (FaceYaw.HasValue)
                    TurnTowards(Quaternion.Euler(0f, FaceYaw.Value, 0f), dt * 2f);
                else if (horizontal.sqrMagnitude > 0.3f)
                    TurnTowards(Quaternion.LookRotation(horizontal), dt);
            }

            if (IsGrounded && vertical < 0f) vertical = -2f;
            vertical += Gravity * dt;
            impulse = Vector3.Lerp(impulse, Vector3.zero, 6f * dt);
            controller.Move((horizontal + impulse + Vector3.up * vertical) * dt);
        }

        void TurnTowards(Quaternion target, float dt) =>
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, TurnSpeed * dt);

        public void AddImpulse(Vector3 velocity)
        {
            velocity.y = 0f;
            impulse += velocity;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = wasEnabled;
            horizontal = impulse = Vector3.zero;
            vertical = 0f;
            dodgeTimer = 0f;
        }

        public void Halt()
        {
            horizontal = impulse = Vector3.zero;
            dodgeTimer = 0f;
        }
    }
}
