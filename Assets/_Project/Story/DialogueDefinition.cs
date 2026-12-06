using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Story
{
    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        [TextArea(2, 5)] public string text;
    }

    /// <summary>A conversation or a piece of narration. All story text lives in these assets.</summary>
    [CreateAssetMenu(menuName = "ProjectX/Dialogue", fileName = "Dialogue")]
    public sealed class DialogueDefinition : ScriptableObject
    {
        public string id;
        public List<DialogueLine> lines = new();
    }
}
