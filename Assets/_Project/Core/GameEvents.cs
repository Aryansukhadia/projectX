using UnityEngine;

namespace ProjectX.Core
{
    public enum GameMode { Boot, Title, Loading, Playing, Dialogue, Cutscene, Results }

    public enum InputScheme { KeyboardMouse, Gamepad, Touch }

    public struct GameStateChanged
    {
        public GameMode Mode;
        public bool Paused;
    }

    public struct InputSchemeChanged
    {
        public InputScheme Scheme;
    }

    public struct ObjectiveChanged
    {
        public string Text;
        public Transform Target;
    }

    /// <summary>Short hint shown in the HUD, for lesson prompts and pickups.</summary>
    public struct ToastEvent
    {
        public string Text;
        public float Seconds;
    }

    public struct HonourChanged
    {
        public int Total;
        public int Delta;
    }

    public struct CheckpointReached
    {
        public string Scene;
        public string Id;
    }

    public struct StoryFlagSet
    {
        public string Flag;
    }

    /// <summary>A conch blast heard across the field. Marks the moment a ring gate aligns.</summary>
    public struct ConchBlast
    {
        public Vector3 Position;
        public int RingIndex;
    }

    public struct RingRotationSurge
    {
        public float Multiplier;
        public float Duration;
    }

    public struct RingChanged
    {
        public int Ring;
        public int RingCount;
    }

    public struct PlayerDied { }

    /// <summary>Full-screen colour wash, for the ending and heavy story beats. Alpha 0 clears it.</summary>
    public struct ScreenTint
    {
        public Color Color;
        public float Seconds;
    }
}
