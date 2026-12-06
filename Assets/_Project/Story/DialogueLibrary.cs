using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>Index of every dialogue, looked up by id.</summary>
    [CreateAssetMenu(menuName = "ProjectX/Dialogue Library", fileName = "DialogueLibrary")]
    public sealed class DialogueLibrary : ScriptableObject
    {
        public List<DialogueDefinition> dialogues = new();

        Dictionary<string, DialogueDefinition> lookup;

        public DialogueDefinition Find(string id)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, DialogueDefinition>(dialogues.Count);
                foreach (var dialogue in dialogues)
                    if (dialogue != null) lookup[dialogue.id] = dialogue;
            }
            return lookup.TryGetValue(id, out var found) ? found : null;
        }

        void OnEnable() => lookup = null;
    }
}
