using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.World
{
    public enum WorldLabelStyle { Name, Enemy, Captain, Lore }

    /// <summary>Text drawn by the HUD above an object: an NPC's name, a named warrior, a weak point.</summary>
    public sealed class WorldLabel : MonoBehaviour
    {
        public static readonly List<WorldLabel> Active = new();

        public string text;
        public WorldLabelStyle style = WorldLabelStyle.Name;
        public float height = 2.3f;
        public float maxDistance = 30f;

        public Vector3 Position => transform.position + Vector3.up * height;

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);
    }
}
