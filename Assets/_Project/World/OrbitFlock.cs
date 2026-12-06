using ProjectX.Core;
using UnityEngine;

namespace ProjectX.World
{
    /// <summary>Vultures circling over the hero for a while. An omen, with no effect on play.</summary>
    public sealed class OrbitFlock : MonoBehaviour
    {
        public Transform[] birds;
        public float radius = 9f;
        public float height = 14f;
        [Tooltip("Degrees per second.")]
        public float speed = 40f;
        public float life = 14f;

        float age;

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= life)
            {
                Destroy(gameObject);
                return;
            }

            if (Services.TryGet<GameManager>(out var game) && game.Player != null)
                transform.position = Vector3.Lerp(transform.position, game.Player.transform.position,
                    1f - Mathf.Exp(-2f * dt));

            if (birds == null || birds.Length == 0) return;
            // Rise in at the start and drift away at the end instead of popping.
            float lift = Mathf.Clamp01(age / 2f) * Mathf.Clamp01((life - age) / 2f);
            for (int i = 0; i < birds.Length; i++)
            {
                var bird = birds[i];
                if (bird == null) continue;
                float angle = (age * speed + i * 360f / birds.Length) * Mathf.Deg2Rad;
                float ring = radius * (0.75f + 0.25f * Mathf.Sin(i * 1.7f));
                Vector3 offset = new Vector3(Mathf.Cos(angle) * ring, height * Mathf.Lerp(1.6f, 1f, lift) + i % 3,
                    Mathf.Sin(angle) * ring);
                bird.position = transform.position + offset;
                // Face along the direction of travel around the circle.
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                bird.rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, -20f);
            }
        }
    }
}
