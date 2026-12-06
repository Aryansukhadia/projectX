using System;
using ProjectX.Core;
using ProjectX.Story;
using UnityEngine;

namespace ProjectX.World
{
    /// <summary>
    /// Something picked up by walking into it: a womb-memory lotus, a fallen banner, a lore echo.
    /// A flag makes it a one-time find that stays collected across reloads.
    /// </summary>
    public sealed class Collectible : MonoBehaviour
    {
        [Tooltip("Story flag set on pickup, for example 'echo.1'. Leave empty for a find that is not remembered.")]
        public string flag;
        [Tooltip("Optional narration played on pickup.")]
        public string dialogueId;
        public int honour = 10;
        [Tooltip("Text table key. {0} is how many finds of the same kind the player has.")]
        public string toastKey;
        public float radius = 1.8f;
        public Transform visual;

        Vector3 visualRest;
        bool collected;

        public event Action<Collectible> Collected;

        void Start()
        {
            if (visual != null) visualRest = visual.localPosition;
            if (!string.IsNullOrEmpty(flag) && Services.TryGet<SaveSystem>(out var save) && save.HasFlag(flag))
                gameObject.SetActive(false);
        }

        void Update()
        {
            if (collected) return;
            if (visual != null)
            {
                visual.localPosition = visualRest + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.15f);
                visual.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            }

            if (!Services.TryGet<GameManager>(out var game)) return;
            var player = game.Player;
            if (player == null || player.Health.IsDead) return;
            if ((player.transform.position - transform.position).sqrMagnitude > radius * radius) return;
            Collect(game);
        }

        void Collect(GameManager game)
        {
            collected = true;
            int count = 1;
            if (!string.IsNullOrEmpty(flag))
            {
                game.Save.SetFlag(flag);
                // Finds of one kind share a prefix: "echo.1", "echo.2" count under "echo.".
                int dot = flag.LastIndexOf('.');
                if (dot >= 0) count = game.Save.CountFlags(flag.Substring(0, dot + 1));
            }
            if (!string.IsNullOrEmpty(dialogueId) && Services.TryGet<DialogueRunner>(out var dialogue))
                dialogue.Narrate(dialogueId);
            game.AddHonour(honour);
            if (Services.TryGet<AudioService>(out var audio)) audio.Play(Sfx.Lotus, 0.9f);
            if (!string.IsNullOrEmpty(toastKey))
                EventBus.Publish(new ToastEvent { Text = Loc.T(toastKey, count), Seconds = 4f });
            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
