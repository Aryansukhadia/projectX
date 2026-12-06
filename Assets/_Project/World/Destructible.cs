using System;
using ProjectX.Combat;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.World
{
    /// <summary>A static thing that can be broken: training dummy, archery target, the outer gate.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class Destructible : MonoBehaviour
    {
        public Transform visual;
        [Tooltip("Tip the visual over when broken. Otherwise it is hidden.")]
        public bool tipOver = true;
        public Collider[] blockers;

        Health health;
        Quaternion restRotation;
        float punch;

        public Health Health => health;
        public bool IsBroken => health != null && health.IsDead;

        public event Action<Destructible> Broken;

        void Awake()
        {
            health = GetComponent<Health>();
            health.Init(health.maxHealth);
            health.Damaged += (_, _) => punch = 1f;
            health.Died += _ => OnBroken();
            if (visual != null) restRotation = visual.localRotation;
        }

        void Update()
        {
            if (punch <= 0f || visual == null || IsBroken) return;
            punch = Mathf.Max(0f, punch - Time.deltaTime * 6f);
            visual.localRotation = restRotation * Quaternion.Euler(-10f * punch, 0f, 0f);
        }

        void OnBroken()
        {
            if (visual != null)
            {
                if (tipOver) visual.localRotation = restRotation * Quaternion.Euler(-88f, 0f, 0f);
                else visual.gameObject.SetActive(false);
            }
            if (blockers != null)
                foreach (var blocker in blockers)
                    if (blocker != null) blocker.enabled = false;
            Services.Get<AudioService>().Play(Sfx.Break, 0.8f);
            Broken?.Invoke(this);
        }

        public void Restore()
        {
            health.Init(health.maxHealth);
            if (visual != null)
            {
                visual.gameObject.SetActive(true);
                visual.localRotation = restRotation;
            }
            if (blockers != null)
                foreach (var blocker in blockers)
                    if (blocker != null) blocker.enabled = true;
        }
    }
}
