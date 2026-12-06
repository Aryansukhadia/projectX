using System.Collections.Generic;
using ProjectX.Combat;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.World
{
    /// <summary>
    /// A maddened war elephant that runs one straight line and tramples whoever is in it, friend or foe.
    /// The hero can roll through it or lead soldiers into its path.
    /// </summary>
    public sealed class ChargingElephant : MonoBehaviour
    {
        static readonly Collider[] Hits = new Collider[24];

        public float speed = 11f;
        public float radius = 2.4f;
        public float playerDamage = 28f;
        public float enemyDamage = 90f;
        public Transform body;

        readonly HashSet<Health> trampled = new();
        Vector3 destination, bodyRest;
        bool charging;

        void Awake()
        {
            if (body != null) bodyRest = body.localPosition;
        }

        /// <summary>Starts the run from one point to another. The elephant removes itself at the end.</summary>
        public void Charge(Vector3 from, Vector3 to)
        {
            transform.position = from;
            destination = to;
            Vector3 heading = to - from;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(heading);
            trampled.Clear();
            charging = true;
            if (Services.TryGet<AudioService>(out var audio)) audio.Play(Sfx.Horn, 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!charging || dt <= 0f) return;

            transform.position = Vector3.MoveTowards(transform.position, destination, speed * dt);
            if (body != null)
                body.localPosition = bodyRest + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.25f);

            Trample();

            if ((transform.position - destination).sqrMagnitude < 0.05f)
            {
                charging = false;
                Destroy(gameObject);
            }
        }

        void Trample()
        {
            Vector3 centre = transform.position + Vector3.up * 1.2f;
            // Triggers are included because the hero's hurtbox is one.
            int count = Physics.OverlapSphereNonAlloc(centre, radius, Hits, Layers.PlayerMask | Layers.EnemyMask,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var target = Hits[i].GetComponentInParent<Health>();
                if (target == null || target.IsDead || !trampled.Add(target)) continue;
                Vector3 push = target.transform.position - transform.position;
                push.y = 0f;
                target.TakeDamage(new DamageInfo
                {
                    Amount = target.team == Team.Pandava ? playerDamage : enemyDamage,
                    Origin = centre,
                    Direction = push.sqrMagnitude > 0.01f ? push.normalized : transform.forward,
                    Source = gameObject, SourceTeam = Team.Neutral, Kind = DamageKind.Ram, Heavy = true,
                    Knockback = 9f
                });
            }
        }
    }
}
