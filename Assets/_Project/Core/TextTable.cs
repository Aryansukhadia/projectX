using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Core
{
    /// <summary>Key to string table for short UI text. One asset per language.</summary>
    [CreateAssetMenu(menuName = "ProjectX/Text Table", fileName = "TextTable")]
    public sealed class TextTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            [TextArea] public string text;
        }

        public List<Entry> entries = new();

        Dictionary<string, string> lookup;

        public bool TryGet(string key, out string text)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, string>(entries.Count);
                foreach (var entry in entries) lookup[entry.key] = entry.text;
            }
            return lookup.TryGetValue(key, out text);
        }

        void OnEnable() => lookup = null;
    }

    /// <summary>Static shortcut for the active <see cref="TextTable"/>.</summary>
    public static class Loc
    {
        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (Services.TryGet<TextTable>(out var table) && table.TryGet(key, out var text)) return text;
            return key;
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);
    }
}
