using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectX.EditorTools
{
    /// <summary>Shared paths and small helpers for the project generator.</summary>
    internal static class Gen
    {
        public const string Root = "Assets/_Project";
        public const string MaterialDir = Root + "/Art/Materials";
        public const string MeshDir = Root + "/Art/Meshes";
        public const string PrefabDir = Root + "/Art/Prefabs";
        public const string DataDir = Root + "/Data";
        public const string SceneDir = Root + "/Scenes";

        public static readonly Dictionary<string, Material> Materials = new();
        public static readonly Dictionary<string, Mesh> Meshes = new();

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        /// <summary>Loads the asset at a path or creates it, so GUIDs stay stable across rebuilds.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static Material Mat(string name)
        {
            if (Materials.TryGetValue(name, out var material)) return material;
            Debug.LogError($"[ProjectX] Material '{name}' is not defined in ArtFactory.");
            return null;
        }

        public static Mesh GetMesh(string name)
        {
            if (Meshes.TryGetValue(name, out var mesh)) return mesh;
            Debug.LogError($"[ProjectX] Mesh '{name}' is not defined in ArtFactory.");
            return null;
        }

        public static GameObject Go(string name, Transform parent, Vector3 localPosition, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        /// <summary>Unity primitive with a shared material. The collider is removed unless asked for.</summary>
        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 scale, string material, Vector3 euler = default, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(material);
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        public static GameObject MeshObject(string name, Transform parent, string mesh, string material, bool collider,
            Vector3 localPosition = default)
        {
            var go = Go(name, parent, localPosition);
            var shared = GetMesh(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = shared;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(material);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = shared;
            return go;
        }

        /// <summary>Ring convention: angle in degrees maps to (cos, 0, sin) * radius.</summary>
        public static Vector3 Polar(float degrees, float radius, float y = 0f)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad) * radius, y, Mathf.Sin(rad) * radius);
        }

        public static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Sets a serialized property by path and logs an error if it does not exist.</summary>
        public static void SetSerialized(Object target, params (string path, object value)[] pairs)
        {
            var so = new SerializedObject(target);
            foreach (var (path, value) in pairs)
            {
                var p = so.FindProperty(path);
                if (p == null)
                {
                    Debug.LogError($"[ProjectX] {target.GetType().Name} has no serialized property '{path}'.");
                    continue;
                }
                switch (value)
                {
                    case bool b: p.boolValue = b; break;
                    case int i: p.intValue = i; break;
                    case float f: p.floatValue = f; break;
                    case string s: p.stringValue = s; break;
                    case Object o: p.objectReferenceValue = o; break;
                    default: Debug.LogError($"[ProjectX] Unsupported value for '{path}'."); break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }

    /// <summary>Shape of the Chakravyuha shared by the mesh, scene and title generators.</summary>
    internal static class VyuhaLayout
    {
        public const float OuterRadius = 84f;
        public const float EntranceAngle = 270f;
        public const float EntranceWidth = 10f;
        public const float GateWidth = 6f;
        public const float WallThickness = 1.2f;
        public const float WallHeight = 4f;
        public const float ArenaRadius = 26f;

        /// <summary>Gate walls from the outermost (ring 1) to the innermost (ring 6).</summary>
        public static readonly float[] Radii = { 73f, 62f, 51f, 40f, 29f, 18f };
        public static readonly float[] GateAngles = { 320f, 265f, 315f, 270f, 310f, 270f };
        /// <summary>Seconds between two openings of a gate.</summary>
        public static readonly float[] Periods = { 12f, 12f, 11f, 11f, 10f, 10f };

        public static float ArcDegrees(float metres, float radius) => metres / radius * Mathf.Rad2Deg;
        public static float GateArc(int i) => ArcDegrees(GateWidth, Radii[i]);
        /// <summary>Gap in the rotating shell. Wider than the gate so the gate is fully clear for a while.</summary>
        public static float ShellGapArc(int i) => GateArc(i) * 2.2f;
        public static int GapCount(int i) => Mathf.Max(2, Mathf.RoundToInt(360f / (GateArc(i) * 4f)));
        public static float Spacing(int i) => 360f / GapCount(i);
        public static float OpenHalfWindow(int i) => (ShellGapArc(i) - GateArc(i)) * 0.5f;
        /// <summary>First gap starts half a spacing away from the gate, so no gate is open at load.</summary>
        public static float ShellGapAngle(int i) => GateAngles[i] + Spacing(i) * 0.5f;
        public static float RotationSpeed(int i) => Spacing(i) / Periods[i] * (i % 2 == 0 ? 1f : -1f);
    }
}
