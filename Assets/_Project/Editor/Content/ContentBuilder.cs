using System.Collections.Generic;

namespace ProjectX.EditorTools.Content
{
    /// <summary>
    /// Collects the English source text. The project bootstrap turns it into the TextTable and Dialogue
    /// assets, so all story text ends up in data assets that can be translated.
    /// </summary>
    public sealed class ContentBuilder
    {
        public readonly List<(string key, string text)> Texts = new();
        public readonly List<(string id, (string speaker, string text)[] lines)> Dialogues = new();

        /// <summary>Short UI string: objective, prompt, toast, label.</summary>
        public void Text(string key, string text) => Texts.Add((key, text));

        /// <summary>A conversation or narration, played by DialogueRunner or CutsceneDirector.</summary>
        public void Dialogue(string id, params (string speaker, string text)[] lines) => Dialogues.Add((id, lines));
    }

    /// <summary>Text used by the core character and combat code.</summary>
    public static class CoreContent
    {
        public static void Fill(ContentBuilder b)
        {
            b.Text("prompt.interact", "Act");
            b.Text("prompt.talk", "Talk to {0}");
            b.Text("prompt.mount", "Mount the chariot");
            b.Text("prompt.dismount", "Step down from the chariot");
            b.Text("insight.locked", "You reach for a memory, but nothing comes. Find the lotus echoes in the camp.");
            b.Text("insight.active", "Insight: the captain's weak point is marked.");
            b.Text("insight.nothing", "Insight finds no captain nearby.");
            b.Text("label.captain", "Ring Captain");
            b.Text("label.drivenBack", "{0} (driven back)");
        }
    }
}
