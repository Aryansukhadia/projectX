using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Core
{
    public enum MusicMood { Silent, Calm, War, Mourning }

    /// <summary>One-shot sound effects and the background drone.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        readonly Dictionary<Sfx, AudioClip> clips = new();
        AudioSource sfxSource, musicSource;
        float musicVolume = 0.6f;
        float moodGain, moodPitch = 1f, targetGain, targetPitch = 1f;

        void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0f;
        }

        public void ApplySettings(GameSettings settings)
        {
            AudioListener.volume = settings.masterVolume;
            musicVolume = settings.musicVolume;
        }

        public void Play(Sfx sfx, float volume = 1f)
        {
            if (!clips.TryGetValue(sfx, out var clip))
            {
                clip = ProceduralAudio.Create(sfx);
                clips[sfx] = clip;
            }
            sfxSource.PlayOneShot(clip, volume);
        }

        public void SetMood(MusicMood mood)
        {
            switch (mood)
            {
                case MusicMood.Calm: targetGain = 0.55f; targetPitch = 1f; break;
                case MusicMood.War: targetGain = 0.8f; targetPitch = 1.122f; break;
                case MusicMood.Mourning: targetGain = 0.7f; targetPitch = 0.891f; break;
                default: targetGain = 0f; break;
            }
            if (mood != MusicMood.Silent && musicSource.clip == null)
            {
                musicSource.clip = ProceduralAudio.CreateDrone();
                musicSource.Play();
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            moodGain = Mathf.MoveTowards(moodGain, targetGain, dt * 0.5f);
            moodPitch = Mathf.MoveTowards(moodPitch, targetPitch, dt * 0.1f);
            musicSource.volume = moodGain * musicVolume;
            musicSource.pitch = moodPitch;
        }
    }
}
