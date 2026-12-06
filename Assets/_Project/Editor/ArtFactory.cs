using UnityEditor;
using UnityEngine;

namespace ProjectX.EditorTools
{
    /// <summary>Creates the shared material palette and the procedural meshes.</summary>
    internal static class ArtFactory
    {
        public static void BuildMaterials()
        {
            Gen.EnsureFolder(Gen.MaterialDir);
            Gen.Materials.Clear();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("[ProjectX] URP Lit shader was not found. Is the Universal RP package installed?");
                return;
            }

            // Ground and structures
            Lit(lit, "GroundCamp", 0.74f, 0.63f, 0.44f);
            Lit(lit, "GroundField", 0.62f, 0.50f, 0.36f);
            Lit(lit, "GroundVyuha", 0.42f, 0.33f, 0.27f);
            Lit(lit, "Road", 0.52f, 0.43f, 0.31f);
            Lit(lit, "Wood", 0.42f, 0.28f, 0.16f);
            Lit(lit, "WoodDark", 0.25f, 0.16f, 0.10f);
            Lit(lit, "Stone", 0.50f, 0.50f, 0.48f);
            Lit(lit, "Straw", 0.82f, 0.70f, 0.36f);
            Lit(lit, "Tent", 0.90f, 0.85f, 0.72f);
            Lit(lit, "TentRoyal", 0.62f, 0.13f, 0.16f);
            Lit(lit, "Water", 0.20f, 0.42f, 0.55f, 0.8f);
            Lit(lit, "WallMaroon", 0.36f, 0.08f, 0.11f);
            Lit(lit, "ShellBronze", 0.66f, 0.47f, 0.20f, 0.35f);
            Lit(lit, "TargetRed", 0.80f, 0.14f, 0.12f);
            Lit(lit, "White", 0.93f, 0.92f, 0.88f);

            // Characters
            Lit(lit, "Skin", 0.78f, 0.56f, 0.40f);
            Lit(lit, "Saffron", 0.96f, 0.63f, 0.14f);
            Lit(lit, "Gold", 0.91f, 0.76f, 0.35f, 0.4f);
            Lit(lit, "PandavaBlue", 0.16f, 0.30f, 0.52f);
            Lit(lit, "Rose", 0.80f, 0.36f, 0.46f);
            Lit(lit, "Maroon", 0.45f, 0.10f, 0.14f);
            Lit(lit, "Iron", 0.36f, 0.36f, 0.40f, 0.3f);
            Lit(lit, "Black", 0.10f, 0.09f, 0.10f);
            Lit(lit, "Purple", 0.34f, 0.16f, 0.42f);
            Lit(lit, "HorseBrown", 0.40f, 0.26f, 0.15f);
            Lit(lit, "HorseWhite", 0.88f, 0.86f, 0.80f);
            Lit(lit, "Elephant", 0.42f, 0.42f, 0.44f);
            Lit(lit, "Ivory", 0.93f, 0.90f, 0.78f);
            Lit(lit, "Arrow", 0.30f, 0.20f, 0.12f);

            // Glowing markers
            Emissive(lit, "LockedRed", new Color(0.7f, 0.08f, 0.06f), new Color(1.6f, 0.15f, 0.1f));
            Emissive(lit, "OpenGold", new Color(0.95f, 0.78f, 0.3f), new Color(2.4f, 1.7f, 0.5f));
            Emissive(lit, "Lotus", new Color(1f, 0.78f, 0.88f), new Color(2.2f, 1.2f, 1.7f));
            Emissive(lit, "Fire", new Color(1f, 0.55f, 0.1f), new Color(3f, 1.3f, 0.2f));

            Sky("SkyDawn", new Color(0.95f, 0.72f, 0.52f), new Color(0.55f, 0.45f, 0.36f), 1.1f, 1.25f);
            Sky("SkyNoon", new Color(0.62f, 0.66f, 0.70f), new Color(0.50f, 0.42f, 0.32f), 0.9f, 1.15f);
            Sky("SkyDust", new Color(0.72f, 0.52f, 0.36f), new Color(0.36f, 0.27f, 0.22f), 1.5f, 0.95f);
            Sky("SkyDusk", new Color(0.70f, 0.34f, 0.24f), new Color(0.24f, 0.17f, 0.16f), 1.9f, 0.8f);
        }

        static Material LoadMaterial(string name, Shader shader)
        {
            string path = $"{Gen.MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader) material.shader = shader;
            EditorUtility.SetDirty(material);
            Gen.Materials[name] = material;
            return material;
        }

        static Material Lit(Shader shader, string name, float r, float g, float b, float smoothness = 0.08f)
        {
            var material = LoadMaterial(name, shader);
            material.SetColor("_BaseColor", new Color(r, g, b));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.enableInstancing = true;
            return material;
        }

        static void Emissive(Shader shader, string name, Color colour, Color emission)
        {
            var material = Lit(shader, name, colour.r, colour.g, colour.b);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        static void Sky(string name, Color tint, Color ground, float atmosphere, float exposure)
        {
            var shader = Shader.Find("Skybox/Procedural");
            if (shader == null)
            {
                Debug.LogError("[ProjectX] Skybox/Procedural shader was not found.");
                return;
            }
            var material = LoadMaterial(name, shader);
            material.SetColor("_SkyTint", tint);
            material.SetColor("_GroundColor", ground);
            material.SetFloat("_AtmosphereThickness", atmosphere);
            material.SetFloat("_Exposure", exposure);
            material.SetFloat("_SunSize", 0.05f);
        }

        public static void BuildMeshes()
        {
            Gen.EnsureFolder(Gen.MeshDir);
            Gen.Meshes.Clear();

            Save(MeshFactory.Cone("Tent", 1f, 1f, 10));
            Save(MeshFactory.RingWall("Wall_Outer", VyuhaLayout.OuterRadius, VyuhaLayout.WallThickness, 5f,
                VyuhaLayout.EntranceAngle, VyuhaLayout.ArcDegrees(VyuhaLayout.EntranceWidth, VyuhaLayout.OuterRadius)));
            for (int i = 0; i < VyuhaLayout.Radii.Length; i++)
            {
                float radius = VyuhaLayout.Radii[i];
                Save(MeshFactory.RingWall($"Wall_{i + 1}", radius, VyuhaLayout.WallThickness, VyuhaLayout.WallHeight,
                    VyuhaLayout.GateAngles[i], VyuhaLayout.GateArc(i)));
                // The shell sits just outside the wall, on the side the hero approaches from.
                Save(MeshFactory.PicketShell($"Shell_{i + 1}", radius + 1.1f, 0.5f, VyuhaLayout.WallHeight - 0.5f,
                    VyuhaLayout.GapCount(i), VyuhaLayout.ShellGapArc(i), VyuhaLayout.ShellGapAngle(i)));
            }
            Save(MeshFactory.RingWall("Wall_Arena", VyuhaLayout.ArenaRadius + 0.6f, VyuhaLayout.WallThickness, 5f, 0f, 0f));
            Save(MeshFactory.RingWall("Wall_ArenaOuter", VyuhaLayout.ArenaRadius + 12f, VyuhaLayout.WallThickness, 6.5f, 0f, 0f));
        }

        static void Save(Mesh built)
        {
            string path = $"{Gen.MeshDir}/{built.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                string name = built.name;
                existing.Clear();
                EditorUtility.CopySerialized(built, existing);
                existing.name = name;
                Object.DestroyImmediate(built);
                EditorUtility.SetDirty(existing);
                Gen.Meshes[name] = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(built, path);
                Gen.Meshes[built.name] = built;
            }
        }
    }
}
