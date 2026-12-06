using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Core
{
    [Serializable]
    public sealed class GameSettings
    {
        public float masterVolume = 0.8f;
        public float musicVolume = 0.6f;
        public float lookSensitivity = 1f;
        public bool invertY;
        public bool subtitles = true;
        /// <summary>Quality level index, or -1 to use the platform default.</summary>
        public int quality = -1;
    }

    /// <summary>Score of one run. The ending is fixed, so this is what the player wins.</summary>
    [Serializable]
    public sealed class RunStats
    {
        public float secondsPlayed;
        public float secondsHeldAtCentre;
        public int warriorsDefeated;
        public int namedWarriorsDefeated;
        public int maharathisDrivenBack;
        public int fateEventsSurvived;
        public int honour;
        public int deaths;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public bool hasRun;
        public string chapterId = "";
        public string sceneName = "";
        public string checkpointId = "";
        public int runSeed;
        public List<string> flags = new();
        public RunStats stats = new();
        public GameSettings settings = new();
        public bool walkthroughSeen;
        public int runsCompleted;
        public int lampsLit;
    }

    public interface ISaveStore
    {
        string Load(string key);
        void Save(string key, string json);
    }

    /// <summary>PlayerPrefs maps to IndexedDB on WebGL, so progress survives a page reload.</summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        public string Load(string key) => PlayerPrefs.GetString(key, string.Empty);

        public void Save(string key, string json)
        {
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
        }
    }

    public sealed class MemorySaveStore : ISaveStore
    {
        readonly Dictionary<string, string> values = new();
        public string Load(string key) => values.TryGetValue(key, out var json) ? json : string.Empty;
        public void Save(string key, string json) => values[key] = json;
    }

    public sealed class SaveSystem
    {
        public const string Key = "projectx.save.v1";

        readonly ISaveStore store;

        public SaveData Data { get; private set; }

        public SaveSystem(ISaveStore store)
        {
            this.store = store;
            Load();
        }

        public void Load()
        {
            SaveData loaded = null;
            var json = store.Load(Key);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    loaded = JsonUtility.FromJson<SaveData>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"Save data could not be read and was reset: {e.Message}");
                }
            }
            Data = loaded ?? new SaveData();
            Data.flags ??= new List<string>();
            Data.stats ??= new RunStats();
            Data.settings ??= new GameSettings();
        }

        public void Save() => store.Save(Key, JsonUtility.ToJson(Data));

        /// <summary>Clears run progress. Settings and lifetime counters are kept.</summary>
        public void StartNewRun(string chapterId, string firstScene, int seed)
        {
            Data.hasRun = true;
            Data.chapterId = chapterId;
            Data.sceneName = firstScene;
            Data.checkpointId = "";
            Data.runSeed = seed;
            Data.flags.Clear();
            Data.stats = new RunStats();
            Save();
        }

        public bool HasFlag(string flag) => Data.flags.Contains(flag);

        public void SetFlag(string flag)
        {
            if (Data.flags.Contains(flag)) return;
            Data.flags.Add(flag);
            Save();
            EventBus.Publish(new StoryFlagSet { Flag = flag });
        }

        public int CountFlags(string prefix)
        {
            int count = 0;
            foreach (var flag in Data.flags)
                if (flag.StartsWith(prefix, StringComparison.Ordinal)) count++;
            return count;
        }

        public void SetCheckpoint(string scene, string checkpointId)
        {
            Data.sceneName = scene;
            Data.checkpointId = checkpointId ?? "";
            Save();
            EventBus.Publish(new CheckpointReached { Scene = scene, Id = Data.checkpointId });
        }
    }
}
