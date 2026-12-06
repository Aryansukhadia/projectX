using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>The single objective line and its world marker.</summary>
    public sealed class ObjectiveTracker
    {
        public string Text { get; private set; } = "";
        public Transform Target { get; private set; }

        public void Set(string text, Transform target = null)
        {
            Text = text ?? "";
            Target = target;
            EventBus.Publish(new ObjectiveChanged { Text = Text, Target = target });
        }

        public void Clear() => Set("", null);
    }
}
