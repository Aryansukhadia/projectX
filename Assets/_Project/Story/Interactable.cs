using System;
using System.Collections.Generic;
using ProjectX.Characters;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>
    /// Something the player can act on with the context button: talk, mount, pick up, rescue.
    /// Found by distance, so no trigger colliders are needed.
    /// </summary>
    public sealed class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> Active = new();

        [Tooltip("Text table key for the prompt, for example 'prompt.talk'.")]
        public string promptKey = "prompt.interact";
        [Tooltip("Optional name inserted into the prompt.")]
        public string subjectKey;
        public float radius = 2.6f;
        [Tooltip("Dialogue played when nothing else is listening, so an NPC always answers.")]
        public string idleDialogueId;
        public int priority;

        /// <summary>Extra rule that decides if the prompt is offered.</summary>
        public Func<PlayableCharacter, bool> Condition { get; set; }

        public event Action<PlayableCharacter> Interacted;

        public string Prompt =>
            string.IsNullOrEmpty(subjectKey) ? Loc.T(promptKey) : Loc.T(promptKey, Loc.T(subjectKey));

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public bool CanInteract(PlayableCharacter player)
        {
            if (!isActiveAndEnabled) return false;
            if (Condition != null && !Condition(player)) return false;
            return Interacted != null || !string.IsNullOrEmpty(idleDialogueId);
        }

        public void Interact(PlayableCharacter player)
        {
            if (Interacted != null)
            {
                Interacted.Invoke(player);
                return;
            }
            if (!string.IsNullOrEmpty(idleDialogueId) && Services.TryGet<DialogueRunner>(out var dialogue))
                dialogue.Play(idleDialogueId);
        }

        /// <summary>The best interactable in reach of a point, or null.</summary>
        public static Interactable FindBest(PlayableCharacter player, Vector3 position)
        {
            Interactable best = null;
            float bestScore = float.MaxValue;
            foreach (var candidate in Active)
            {
                float distance = Vector3.Distance(position, candidate.transform.position);
                if (distance > candidate.radius || !candidate.CanInteract(player)) continue;
                float score = distance - candidate.priority * 100f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }
    }
}
