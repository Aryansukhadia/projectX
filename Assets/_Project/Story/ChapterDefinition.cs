using ProjectX.Characters;
using ProjectX.Daiva;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>
    /// One playable chapter: who you play, which scenes it runs through and which fate events can strike.
    /// A new front of the battle is a new asset of this type, not new core code.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectX/Chapter", fileName = "Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string summary;
        public CharacterDefinition character;
        [Tooltip("Scene names in play order. Each must be in the build list.")]
        public string[] scenes;

        [Header("Fate")]
        public DaivaEvent[] daivaPool;
        public float daivaMinInterval = 45f;
        public float daivaMaxInterval = 90f;
    }
}
