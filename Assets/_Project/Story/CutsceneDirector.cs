using System;
using System.Collections;
using System.Collections.Generic;
using ProjectX.Characters;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Story
{
    [Serializable]
    public struct CutsceneShot
    {
        public Vector3 from;
        public Vector3 to;
        public Vector3 lookAt;
        [Tooltip("Minimum length. The shot also stays until its lines have been read.")]
        public float seconds;
        public string dialogueId;
    }

    public struct CutsceneStateChanged
    {
        public bool Active;
    }

    /// <summary>
    /// Plays short camera moves with subtitles. This is the code-driven stand-in for Timeline:
    /// a shot is a camera path and a dialogue id, so later cutscenes can be authored as data.
    /// </summary>
    public sealed class CutsceneDirector : MonoBehaviour
    {
        GameManager game;
        InputRouter input;
        DialogueLibrary library;

        public bool IsPlaying { get; private set; }

        public event Action<DialogueLine> LineShown;
        public event Action LineHidden;

        public void Init(GameManager gameManager, InputRouter inputRouter, DialogueLibrary dialogueLibrary)
        {
            game = gameManager;
            input = inputRouter;
            library = dialogueLibrary;
            Services.Get<SceneLoader>().SceneLoaded += _ =>
            {
                StopAllCoroutines();
                IsPlaying = false;
            };
        }

        public Coroutine Play(IList<CutsceneShot> shots) => StartCoroutine(PlayRoutine(shots));

        IEnumerator PlayRoutine(IList<CutsceneShot> shots)
        {
            if (!Services.TryGet<CameraRig>(out var rig) || shots == null || shots.Count == 0) yield break;
            while (IsPlaying) yield return null;

            IsPlaying = true;
            var player = game.Player;
            bool wasInvulnerable = player != null && player.Health.Invulnerable;
            if (player != null)
            {
                player.Health.Invulnerable = true;
                player.ControlEnabled = false;
            }
            game.SetMode(GameMode.Cutscene);
            EventBus.Publish(new CutsceneStateChanged { Active = true });

            for (int s = 0; s < shots.Count; s++)
            {
                var shot = shots[s];
                var dialogue = string.IsNullOrEmpty(shot.dialogueId) ? null : library.Find(shot.dialogueId);
                int lineCount = dialogue != null ? dialogue.lines.Count : 0;
                float total = 0f;
                for (int i = 0; i < lineCount; i++) total += DialogueRunner.ReadingTime(dialogue.lines[i].text);
                total = Mathf.Max(total, shot.seconds, 0.5f);

                if (s == 0) rig.BeginCutscene(shot.from, shot.lookAt);
                float elapsed = 0f, lineEnd = 0f;
                int lineIndex = -1;
                while (elapsed < total)
                {
                    if (!game.Paused)
                    {
                        if (lineIndex < lineCount - 1 && elapsed >= lineEnd)
                        {
                            lineIndex++;
                            lineEnd = elapsed + DialogueRunner.ReadingTime(dialogue.lines[lineIndex].text);
                            LineShown?.Invoke(dialogue.lines[lineIndex]);
                        }
                        // Skip to the end of the current line.
                        if (elapsed > 0.4f && input.SubmitPressed)
                            elapsed = lineIndex < lineCount - 1 ? lineEnd : total;
                        elapsed += Time.unscaledDeltaTime;
                        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / total));
                        rig.MoveCutscene(Vector3.Lerp(shot.from, shot.to, k), shot.lookAt);
                    }
                    yield return null;
                }
                LineHidden?.Invoke();
            }

            rig.EndCutscene();
            EventBus.Publish(new CutsceneStateChanged { Active = false });
            if (player != null)
            {
                player.Health.Invulnerable = wasInvulnerable;
                player.ControlEnabled = true;
            }
            if (game.Mode == GameMode.Cutscene) game.SetMode(GameMode.Playing);
            IsPlaying = false;
        }
    }
}
