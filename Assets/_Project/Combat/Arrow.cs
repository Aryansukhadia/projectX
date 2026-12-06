using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Combat
{
    /// <summary>Pooled arrow. Moves by ray steps so fast shots cannot tunnel through thin targets.</summary>
    public sealed class Arrow : MonoBehaviour
    {
        const float GravityScale = 0.35f;
        const float MaxLife = 4f;
        const float StuckLife = 2.5f;

        Vector3 velocity;
        float damage, life, knockback;
        Team team;
        GameObject source;
        bool stuck;
        ProjectileService owner;
        int mask;

        public void Launch(ProjectileService service, Vector3 velocity, float damage, Team team, GameObject source,
            float knockback)
        {
            owner = service;
            this.velocity = velocity;
            this.damage = damage;
            this.team = team;
            this.source = source;
            this.knockback = knockback;
            life = MaxLife;
            stuck = false;
            mask = Layers.EnvironmentMask | (team == Team.Pandava ? Layers.EnemyMask : Layers.PlayerMask);
            if (team == Team.Neutral) mask |= Layers.EnemyMask | Layers.PlayerMask;
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f)
            {
                owner.Release(this);
                return;
            }
            if (stuck) return;

            velocity += Physics.gravity * (GravityScale * dt);
            Vector3 step = velocity * dt;
            float distance = step.magnitude;
            if (distance < 0.0001f) return;
            Vector3 direction = step / distance;

            if (Physics.SphereCast(transform.position, 0.12f, direction, out var hit, distance, mask,
                    QueryTriggerInteraction.Collide))
            {
                transform.position = hit.point;
                var health = hit.collider.GetComponentInParent<Health>();
                if (health != null)
                {
                    if (health.team == team && team != Team.Neutral)
                    {
                        // Friendly body in the way: pass through.
                        transform.position += step;
                        return;
                    }
                    health.TakeDamage(new DamageInfo
                    {
                        Amount = damage, Origin = transform.position, Direction = direction, Source = source,
                        SourceTeam = team, Kind = DamageKind.Arrow, Knockback = knockback
                    });
                    Services.Get<AudioService>().Play(Sfx.ArrowHit, 0.6f);
                    owner.Release(this);
                    return;
                }
                stuck = true;
                life = StuckLife;
                return;
            }

            transform.position += step;
            transform.rotation = Quaternion.LookRotation(velocity);
        }
    }

    /// <summary>Fires and recycles arrows for every archer on the field.</summary>
    public sealed class ProjectileService : MonoBehaviour
    {
        ObjectPool<Arrow> pool;

        public void Init(Arrow arrowPrefab)
        {
            pool = new ObjectPool<Arrow>(arrowPrefab);
            Services.Get<SceneLoader>().SceneLoaded += _ => pool.Clear();
        }

        public void Fire(Vector3 origin, Vector3 velocity, float damage, Team team, GameObject source, float knockback = 2f)
        {
            if (velocity.sqrMagnitude < 0.01f) return;
            var arrow = pool.Get(origin, Quaternion.LookRotation(velocity));
            arrow.Launch(this, velocity, damage, team, source, knockback);
        }

        public void Release(Arrow arrow) => pool.Release(arrow);
    }
}
