using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>Backdrop for the title screen: a slow turn around the formation.</summary>
    public sealed class TitleDirector : MonoBehaviour
    {
        public Transform cameraPivot;
        public float spinSpeed = 4f;

        void Start()
        {
            if (Services.TryGet<GameManager>(out var game)) game.SetMode(GameMode.Title);
            if (Services.TryGet<AudioService>(out var audio)) audio.SetMood(MusicMood.Calm);
            if (Services.TryGet<ObjectiveTracker>(out var objectives)) objectives.Clear();
        }

        void Update()
        {
            if (cameraPivot != null) cameraPivot.Rotate(0f, spinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }
    }
}
