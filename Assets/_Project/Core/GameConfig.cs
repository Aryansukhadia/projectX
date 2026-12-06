using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProjectX.Core
{
    /// <summary>Root data asset. The Boot scene holds the only reference to it.</summary>
    [CreateAssetMenu(menuName = "ProjectX/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Story")]
        public ChapterDefinition startChapter;
        public ChapterDefinition[] chapters;
        public DialogueLibrary dialogueLibrary;
        public TextTable textTable;

        [Header("Scenes")]
        public string titleScene = "Title";

        [Header("Input and UI")]
        public InputActionAsset inputActions;
        public PanelSettings panelSettings;
        public StyleSheet styleSheet;

        [Header("Shared prefabs")]
        public CameraRig cameraRigPrefab;
        public Arrow arrowPrefab;

        [Header("Fate")]
        [Tooltip("0 picks a new seed for every run. Any other value replays the same sequence of fate events.")]
        public int daivaSeed;

        public ChapterDefinition FindChapter(string id)
        {
            if (chapters != null)
                foreach (var chapter in chapters)
                    if (chapter != null && chapter.id == id) return chapter;
            return startChapter;
        }
    }
}
