using ProjectX.Combat;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>
    /// Garbha Smriti: what Abhimanyu heard in the womb. Each echo found in the camp makes this last longer.
    /// While active, ring captains and named warriors are marked and take extra damage.
    /// </summary>
    public sealed class InsightAbility : MonoBehaviour
    {
        public const string EchoFlagPrefix = "echo.";
        public float cooldown = 24f;
        public float baseDuration = 4f;
        public float durationPerEcho = 3f;

        float readyAt, activeUntil;

        public int Echoes => Services.TryGet<SaveSystem>(out var save) ? save.CountFlags(EchoFlagPrefix) : 0;
        public bool IsActive => Time.time < activeUntil;
        public float Cooldown01 => cooldown <= 0f ? 0f : Mathf.Clamp01((readyAt - Time.time) / cooldown);
        public bool Unlocked => Echoes > 0;

        public void Activate()
        {
            int echoes = Echoes;
            if (echoes == 0)
            {
                EventBus.Publish(new ToastEvent { Text = Loc.T("insight.locked"), Seconds = 3f });
                return;
            }
            if (Time.time < readyAt) return;

            float duration = baseDuration + durationPerEcho * echoes;
            activeUntil = Time.time + duration;
            readyAt = Time.time + cooldown;
            int marked = 0;
            foreach (var enemy in EnemyAI.Active)
            {
                if (!enemy.IsCaptain && !enemy.Definition.named) continue;
                enemy.Mark(duration);
                marked++;
            }
            Services.Get<AudioService>().Play(Sfx.Lotus, 0.8f);
            EventBus.Publish(new InsightActivated { Duration = duration });
            EventBus.Publish(new ToastEvent
            {
                Text = Loc.T(marked > 0 ? "insight.active" : "insight.nothing"), Seconds = 3f
            });
        }
    }

    public struct InsightActivated
    {
        public float Duration;
    }
}
