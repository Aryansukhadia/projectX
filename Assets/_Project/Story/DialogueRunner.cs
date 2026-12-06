using System;
using System.Collections;
using System.Collections.Generic;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>
    /// Plays story text. <see cref="Play"/> stops the action until the player reads through a conversation.
    /// <see cref="Narrate"/> shows subtitles over live gameplay.
    /// </summary>
    public sealed class DialogueRunner : MonoBehaviour
    {
        const float MinLineTime = 0.3f;

        readonly Queue<DialogueLine> narration = new();
        DialogueLibrary library;
        GameManager game;
        InputRouter input;
        bool advanceRequested;
        float narrationTimer;
        bool narrationVisible;

        public bool IsPlaying { get; private set; }

        /// <summary>Raised with the line to show. The flag is true for a conversation that waits for input.</summary>
        public event Action<DialogueLine, bool> LineShown;
        public event Action LineHidden;

        public void Init(DialogueLibrary dialogueLibrary, GameManager gameManager, InputRouter inputRouter)
        {
            library = dialogueLibrary;
            game = gameManager;
            input = inputRouter;
            Services.Get<SceneLoader>().SceneLoaded += _ => Clear();
        }

        /// <summary>Blocking conversation. Yield the returned coroutine to wait for it.</summary>
        public Coroutine Play(string id) => StartCoroutine(PlayRoutine(id));

        /// <summary>Non-blocking subtitles.</summary>
        public void Narrate(string id)
        {
            var dialogue = library.Find(id);
            if (dialogue == null)
            {
                Debug.LogWarning($"Dialogue '{id}' was not found.");
                return;
            }
            foreach (var line in dialogue.lines) narration.Enqueue(line);
        }

        /// <summary>Advance request from a tap on the dialogue box.</summary>
        public void Advance() => advanceRequested = true;

        public void Clear()
        {
            StopAllCoroutines();
            narration.Clear();
            narrationVisible = false;
            IsPlaying = false;
            LineHidden?.Invoke();
        }

        IEnumerator PlayRoutine(string id)
        {
            var dialogue = library.Find(id);
            if (dialogue == null)
            {
                Debug.LogWarning($"Dialogue '{id}' was not found.");
                yield break;
            }
            while (IsPlaying) yield return null;

            IsPlaying = true;
            narration.Clear();
            narrationVisible = false;
            GameMode previous = game.Mode;
            bool ownsMode = previous == GameMode.Playing;
            if (ownsMode) game.SetMode(GameMode.Dialogue);
            var player = game.Player;
            bool wasInvulnerable = player != null && player.Health.Invulnerable;
            if (player != null)
            {
                player.Health.Invulnerable = true;
                player.ControlEnabled = false;
            }

            foreach (var line in dialogue.lines)
            {
                LineShown?.Invoke(line, true);
                advanceRequested = false;
                float shown = 0f;
                while (true)
                {
                    yield return null;
                    if (game.Paused) continue;
                    shown += Time.unscaledDeltaTime;
                    if (shown >= MinLineTime && (advanceRequested || input.SubmitPressed)) break;
                }
                Services.Get<AudioService>().Play(Sfx.UiClick, 0.4f);
            }

            LineHidden?.Invoke();
            if (player != null)
            {
                player.Health.Invulnerable = wasInvulnerable;
                player.ControlEnabled = true;
            }
            if (ownsMode && game.Mode == GameMode.Dialogue) game.SetMode(GameMode.Playing);
            IsPlaying = false;
        }

        void Update()
        {
            if (IsPlaying || game == null || game.Paused) return;
            if (narrationVisible)
            {
                narrationTimer -= Time.deltaTime;
                if (narrationTimer > 0f) return;
                narrationVisible = false;
                if (narration.Count == 0) LineHidden?.Invoke();
            }
            if (narration.Count == 0) return;
            var line = narration.Dequeue();
            narrationTimer = ReadingTime(line.text);
            narrationVisible = true;
            LineShown?.Invoke(line, false);
        }

        public static float ReadingTime(string text) =>
            Mathf.Clamp(1.6f + (text?.Length ?? 0) * 0.05f, 2.6f, 8f);
    }
}
