using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Daiva;
using ProjectX.Story;
using ProjectX.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectX.EditorTools
{
    /// <summary>Lays out and wires the six greybox scenes.</summary>
    internal static partial class SceneFactory
    {
        public static readonly string[] SceneNames = { "Boot", "Title", "Act1_Camp", "Act2_Field", "Act3_Vyuha", "Act4_Centre" };

        public static string PathOf(string scene) => $"{Gen.SceneDir}/{scene}.unity";

        public static void BuildAll()
        {
            Gen.EnsureFolder(Gen.SceneDir);
            BuildBoot();
            BuildTitle();
            BuildCamp();
            BuildField();
            BuildVyuha();
            BuildCentre();
        }

        // ---- shared helpers ----

        struct Mood
        {
            public string sky;
            public Color fog, sun, ambientSky, ambientEquator, ambientGround;
            public float fogDensity, sunIntensity;
            public Vector3 sunEuler;
        }

        static readonly Mood Dawn = new Mood
        {
            sky = "SkyDawn", fog = new Color(0.86f, 0.70f, 0.55f), fogDensity = 0.004f,
            sun = new Color(1f, 0.86f, 0.68f), sunIntensity = 1.25f, sunEuler = new Vector3(28f, 125f, 0f),
            ambientSky = new Color(0.62f, 0.58f, 0.60f), ambientEquator = new Color(0.52f, 0.44f, 0.38f),
            ambientGround = new Color(0.30f, 0.25f, 0.20f)
        };

        static readonly Mood Noon = new Mood
        {
            sky = "SkyNoon", fog = new Color(0.72f, 0.64f, 0.52f), fogDensity = 0.006f,
            sun = new Color(1f, 0.94f, 0.82f), sunIntensity = 1.4f, sunEuler = new Vector3(52f, 150f, 0f),
            ambientSky = new Color(0.60f, 0.60f, 0.62f), ambientEquator = new Color(0.50f, 0.45f, 0.38f),
            ambientGround = new Color(0.30f, 0.25f, 0.20f)
        };

        static readonly Mood Dust = new Mood
        {
            sky = "SkyDust", fog = new Color(0.60f, 0.45f, 0.33f), fogDensity = 0.011f,
            sun = new Color(1f, 0.80f, 0.60f), sunIntensity = 1.2f, sunEuler = new Vector3(40f, 200f, 0f),
            ambientSky = new Color(0.55f, 0.46f, 0.42f), ambientEquator = new Color(0.46f, 0.36f, 0.30f),
            ambientGround = new Color(0.26f, 0.20f, 0.17f)
        };

        static readonly Mood Dusk = new Mood
        {
            sky = "SkyDusk", fog = new Color(0.48f, 0.27f, 0.22f), fogDensity = 0.013f,
            sun = new Color(1f, 0.62f, 0.42f), sunIntensity = 1.1f, sunEuler = new Vector3(18f, 250f, 0f),
            ambientSky = new Color(0.50f, 0.38f, 0.40f), ambientEquator = new Color(0.42f, 0.30f, 0.27f),
            ambientGround = new Color(0.22f, 0.16f, 0.15f)
        };

        static void NewScene(Mood mood)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = Gen.Mat(mood.sky);
            // Fog is on in every scene so the fog shader variants are kept in the build for the dust storm.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = mood.fog;
            RenderSettings.fogDensity = mood.fogDensity;
            // Three-colour ambient needs no baked probes, so scenes look the same in the editor and in a build.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = mood.ambientSky;
            RenderSettings.ambientEquatorColor = mood.ambientEquator;
            RenderSettings.ambientGroundColor = mood.ambientGround;

            var sun = Gen.Go("Sun", null, Vector3.zero, mood.sunEuler).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = mood.sun;
            sun.intensity = mood.sunIntensity;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }

        static void SaveScene(string name)
        {
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, PathOf(name));
        }

        static Transform Group(string name) => new GameObject(name).transform;

        static void Ground(Transform parent, Vector3 centre, Vector2 size, string material) =>
            Gen.Prim(PrimitiveType.Cube, "Ground", parent, new Vector3(centre.x, -0.5f, centre.z),
                new Vector3(size.x, 1f, size.y), material, default, true);

        /// <summary>Invisible wall that keeps the hero inside the playable area.</summary>
        static void Boundary(Transform parent, Vector3 centre, Vector3 size)
        {
            var go = Gen.Go("Boundary", parent, centre);
            go.AddComponent<BoxCollider>().size = size;
        }

        static void Banner(Transform parent, Vector3 position, string material, float height = 5f, float yaw = 0f)
        {
            var root = Gen.Go("Banner", parent, position, new Vector3(0f, yaw, 0f));
            Gen.Prim(PrimitiveType.Cylinder, "Pole", root.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.09f, height * 0.5f, 0.09f), "WoodDark");
            Gen.Prim(PrimitiveType.Cube, "Flag", root.transform, new Vector3(0f, height - 0.55f, 0.7f), new Vector3(0.04f, 0.8f, 1.3f), material);
        }

        static void Tent(Transform parent, Vector3 position, float radius, float height, string material)
        {
            var tent = Gen.MeshObject("Tent", parent, "Tent", material, false, position);
            tent.transform.localScale = new Vector3(radius, height, radius);
            var box = tent.AddComponent<BoxCollider>();
            // Collider in the unit-cone space of the mesh: roughly the lower half of the tent.
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(1.1f, 0.6f, 1.1f);
        }

        static Interactable Npc(Transform parent, string label, string nameKey, string idleDialogue, Vector3 position,
            float yaw, Look look)
        {
            var go = Gen.Go(label, parent, position, new Vector3(0f, yaw, 0f));
            PrefabFactory.BuildHumanoid(go.transform, look);
            var interactable = go.AddComponent<Interactable>();
            interactable.promptKey = "prompt.talk";
            interactable.subjectKey = nameKey;
            interactable.idleDialogueId = idleDialogue;
            interactable.radius = 2.8f;
            var worldLabel = go.AddComponent<WorldLabel>();
            worldLabel.text = label;
            worldLabel.style = WorldLabelStyle.Name;
            worldLabel.height = 2.35f;
            worldLabel.maxDistance = 28f;
            return interactable;
        }

        static Checkpoint MakeCheckpoint(Transform parent, string id, Vector3 position, Quaternion facing, bool altar)
        {
            var go = Gen.Go("Checkpoint_" + id, parent, position);
            go.transform.rotation = facing;
            var checkpoint = go.AddComponent<Checkpoint>();
            GameObject lit;
            if (altar)
            {
                Gen.Prim(PrimitiveType.Cube, "Altar", go.transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.6f, 0.6f, 1.6f), "Stone", default, true);
                lit = Gen.Go("Flame", go.transform, new Vector3(0f, 0.9f, 0f));
                Gen.Prim(PrimitiveType.Sphere, "Fire", lit.transform, Vector3.zero, new Vector3(0.7f, 0.9f, 0.7f), "Fire");
            }
            else
            {
                Gen.Prim(PrimitiveType.Cylinder, "Pole", go.transform, new Vector3(0f, 3f, 0f), new Vector3(0.12f, 3f, 0.12f), "WoodDark");
                Gen.Prim(PrimitiveType.Cube, "Flag", go.transform, new Vector3(0f, 5.3f, 0.8f), new Vector3(0.05f, 1f, 1.5f), "Saffron");
                lit = Gen.Go("Flame", go.transform, new Vector3(0f, 6.2f, 0f));
                Gen.Prim(PrimitiveType.Sphere, "Fire", lit.transform, Vector3.zero, Vector3.one * 0.5f, "Fire");
            }
            var glow = Gen.Go("Glow", lit.transform, new Vector3(0f, 0.4f, 0f)).AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.62f, 0.25f);
            glow.range = 9f;
            glow.intensity = 3f;
            glow.shadows = LightShadows.None;
            lit.SetActive(false);

            // The respawn point is beside the marker so the hero does not spawn inside it.
            var spawn = Gen.Go("Spawn", go.transform, new Vector3(2.2f, 0.1f, 0f));
            checkpoint.id = id;
            checkpoint.spawnPoint = spawn.transform;
            checkpoint.radius = 3.5f;
            checkpoint.litVisual = lit;
            return checkpoint;
        }

        static Collectible Echo(Transform parent, string flag, string dialogueId, Vector3 position)
        {
            var go = Gen.Go("Echo_" + flag, parent, position);
            var collectible = go.AddComponent<Collectible>();
            collectible.flag = flag;
            collectible.dialogueId = dialogueId;
            collectible.honour = 20;
            collectible.toastKey = "toast.echo";
            collectible.radius = 1.8f;
            collectible.visual = PrefabFactory.BuildLotus(go.transform, true).transform;
            return collectible;
        }

        static Destructible Breakable(Transform parent, string name, Vector3 position, float yaw, float health, Team team,
            Vector3 colliderCentre, Vector3 colliderSize, bool tipOver, out Transform visual)
        {
            var go = Gen.Go(name, parent, position, new Vector3(0f, yaw, 0f));
            go.layer = Layers.Enemy;
            var box = go.AddComponent<BoxCollider>();
            box.center = colliderCentre;
            box.size = colliderSize;
            var destructible = go.AddComponent<Destructible>();
            var hp = go.GetComponent<Health>();
            hp.team = team;
            hp.maxHealth = health;
            visual = Gen.Go("Visual", go.transform, Vector3.zero).transform;
            destructible.visual = visual;
            destructible.tipOver = tipOver;
            destructible.blockers = new Collider[] { box };
            return destructible;
        }

        static ChariotController PlaceChariot(Vector3 position, float yaw)
        {
            var chariot = (ChariotController)PrefabUtility.InstantiatePrefab(PrefabFactory.Chariot);
            chariot.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return chariot;
        }

        static EnemyGroup G(EnemyDefinition definition, int count) => new EnemyGroup { definition = definition, count = count };

        static void BrokenChariot(Transform parent, Vector3 position, float yaw)
        {
            var root = Gen.Go("Wreck", parent, position, new Vector3(0f, yaw, 8f));
            Gen.Prim(PrimitiveType.Cube, "Bed", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.15f, 1.9f), "WoodDark", new Vector3(0f, 0f, 14f));
            Gen.Prim(PrimitiveType.Cylinder, "Wheel", root.transform, new Vector3(1.2f, 0.12f, 0.4f), new Vector3(1.3f, 0.05f, 1.3f), "Wood");
            Gen.Prim(PrimitiveType.Cube, "Pole", root.transform, new Vector3(0.2f, 0.3f, 1.9f), new Vector3(0.1f, 0.1f, 2.4f), "WoodDark", new Vector3(-8f, 20f, 0f));
        }

        // ---- Boot ----

        static void BuildBoot()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = Gen.Go("BootCamera", null, Vector3.zero).AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.106f, 0.078f, 0.086f);
            cam.cullingMask = 0;
            cam.gameObject.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData();
            var boot = Gen.Go("GameBootstrap", null, Vector3.zero).AddComponent<GameBootstrap>();
            boot.config = DataFactory.Config;
            SaveScene("Boot");
        }

        // ---- Title ----

        static void BuildTitle()
        {
            NewScene(Dawn);
            var world = Group("Formation");
            Ground(world, Vector3.zero, new Vector2(700f, 700f), "GroundVyuha");
            BuildFormationVisual(world, Vector3.zero, true);
            Gen.Prim(PrimitiveType.Cylinder, "Dais", world, new Vector3(0f, 0.3f, 0f), new Vector3(6f, 0.3f, 6f), "Stone");
            Banner(world, Vector3.zero, "Maroon", 14f);

            var pivot = Gen.Go("CameraPivot", null, Vector3.zero);
            var camPosition = new Vector3(0f, 62f, -150f);
            var camGo = Gen.Go("TitleCamera", pivot.transform, camPosition);
            camGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 4f, 0f) - camPosition);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.farClipPlane = 900f;
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData();

            var director = Gen.Go("TitleDirector", null, Vector3.zero).AddComponent<TitleDirector>();
            director.cameraPivot = pivot.transform;
            director.spinSpeed = 4f;
            SaveScene("Title");
        }

        /// <summary>The seven walls and their shells as scenery, with no gameplay components.</summary>
        static void BuildFormationVisual(Transform parent, Vector3 centre, bool shells)
        {
            Gen.MeshObject("OuterWall", parent, "Wall_Outer", "WallMaroon", false, centre);
            for (int i = 0; i < VyuhaLayout.Radii.Length; i++)
            {
                Gen.MeshObject($"Wall_{i + 1}", parent, $"Wall_{i + 1}", "WallMaroon", false, centre);
                if (shells) Gen.MeshObject($"Shell_{i + 1}", parent, $"Shell_{i + 1}", "ShellBronze", false, centre);
            }
        }

        // ---- Act 1: the camp ----

        static void BuildCamp()
        {
            NewScene(Dawn);
            var env = Group("Environment");
            Ground(env, Vector3.zero, new Vector2(150f, 170f), "GroundCamp");
            Gen.Prim(PrimitiveType.Cube, "Lane", env, new Vector3(0f, 0.01f, 20f), new Vector3(7f, 0.02f, 120f), "Road");
            Gen.Prim(PrimitiveType.Cube, "PracticeGround", env, new Vector3(28f, 0.01f, 2f), new Vector3(30f, 0.02f, 24f), "Road");

            // Palisade, with the north gate at x in [-5, 5].
            Gen.Prim(PrimitiveType.Cube, "PalisadeS", env, new Vector3(0f, 1.6f, -45f), new Vector3(90.6f, 3.2f, 0.6f), "Wood", default, true);
            Gen.Prim(PrimitiveType.Cube, "PalisadeW", env, new Vector3(-45f, 1.6f, 0f), new Vector3(0.6f, 3.2f, 90.6f), "Wood", default, true);
            Gen.Prim(PrimitiveType.Cube, "PalisadeE", env, new Vector3(45f, 1.6f, 0f), new Vector3(0.6f, 3.2f, 90.6f), "Wood", default, true);
            Gen.Prim(PrimitiveType.Cube, "PalisadeNW", env, new Vector3(-25f, 1.6f, 45f), new Vector3(40f, 3.2f, 0.6f), "Wood", default, true);
            Gen.Prim(PrimitiveType.Cube, "PalisadeNE", env, new Vector3(25f, 1.6f, 45f), new Vector3(40f, 3.2f, 0.6f), "Wood", default, true);
            Gen.Prim(PrimitiveType.Cube, "GatePostL", env, new Vector3(-5.3f, 2.6f, 45f), new Vector3(0.7f, 5.2f, 0.9f), "WoodDark");
            Gen.Prim(PrimitiveType.Cube, "GatePostR", env, new Vector3(5.3f, 2.6f, 45f), new Vector3(0.7f, 5.2f, 0.9f), "WoodDark");
            var gateBarrier = Gen.Prim(PrimitiveType.Cube, "CampGateBarrier", env, new Vector3(0f, 1.6f, 45f), new Vector3(10f, 3.2f, 0.5f), "WoodDark", default, true);

            // Outside the gate: a corridor to the exit, closed on all sides.
            Boundary(env, new Vector3(-9f, 3f, 62f), new Vector3(1f, 8f, 34f));
            Boundary(env, new Vector3(9f, 3f, 62f), new Vector3(1f, 8f, 34f));
            Boundary(env, new Vector3(0f, 3f, 79f), new Vector3(20f, 8f, 1f));
            Banner(env, new Vector3(-6f, 0f, 58f), "Saffron", 6f);
            Banner(env, new Vector3(6f, 0f, 58f), "Saffron", 6f);

            // Tents. The west side is kept clear for the chariot course.
            Tent(env, new Vector3(0f, 0f, 19f), 6.5f, 7.5f, "TentRoyal");
            Vector3[] tents =
            {
                new(-30f, 0f, -32f), new(-17f, 0f, -37f), new(-38f, 0f, -22f), new(22f, 0f, -36f), new(31f, 0f, -33f),
                new(-12f, 0f, 36f), new(13f, 0f, 37f), new(28f, 0f, 36f), new(38f, 0f, 28f), new(-9f, 0f, -14f)
            };
            foreach (var p in tents) Tent(env, p, 3.4f, 4.2f, "Tent");
            Tent(env, new Vector3(16f, 0f, -24f), 3.8f, 4.6f, "White");
            for (int i = 0; i < 5; i++)
            {
                Banner(env, new Vector3(-4.6f, 0f, -30f + i * 14f), "Saffron");
                Banner(env, new Vector3(4.6f, 0f, -30f + i * 14f), "PandavaBlue");
            }

            // Pond in the south-east corner and a rock mound by the practice ground. Both hide an echo.
            Gen.Prim(PrimitiveType.Cylinder, "Pond", env, new Vector3(37f, 0.02f, -37f), new Vector3(9f, 0.02f, 9f), "Water");
            Gen.Prim(PrimitiveType.Cube, "RockLow", env, new Vector3(36f, 0.5f, 18f), new Vector3(3f, 1f, 3.4f), "Stone", new Vector3(0f, 12f, 0f), true);
            Gen.Prim(PrimitiveType.Cube, "RockHigh", env, new Vector3(39.5f, 1f, 18f), new Vector3(3.4f, 2f, 3.6f), "Stone", new Vector3(0f, -8f, 0f), true);

            var story = Group("Story");
            var spawn = Gen.Go("PlayerSpawn", story, new Vector3(0f, 0.1f, -33f));
            MakeCheckpoint(story, "altar", new Vector3(4.5f, 0f, -27f), Quaternion.identity, true);

            var yudhishthira = Npc(story, "Yudhishthira", "name.yudhishthira", "idle.yudhishthira", new Vector3(0f, 0f, 10f), 180f,
                Look.Of("White", "Gold", "Gold", true));
            var bhima = Npc(story, "Bhima", "name.bhima", "idle.bhima", new Vector3(16f, 0f, 2f), 270f,
                Look.Of("PandavaBlue", "Saffron", "Gold").With(scale: 1.25f));
            var sumitra = Npc(story, "Sumitra", "name.sumitra", "idle.sumitra", new Vector3(-19f, 0f, 5f), 90f, PrefabFactory.Charioteer);
            var uttara = Npc(story, "Uttara", "name.uttara", "idle.uttara", new Vector3(13f, 0f, -19f), 320f,
                Look.Of("Rose", "Rose", "Gold").With(scale: 0.95f));

            // Training dummies
            Vector3[] dummySpots = { new(23f, 0f, 7f), new(27f, 0f, 3f), new(23f, 0f, -1f) };
            var dummies = new Destructible[dummySpots.Length];
            for (int i = 0; i < dummySpots.Length; i++)
            {
                dummies[i] = Breakable(story, "Dummy_" + (i + 1), dummySpots[i], 270f, 45f, Team.Neutral,
                    new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 1.9f, 0.8f), true, out var v);
                Gen.Prim(PrimitiveType.Cylinder, "Post", v, new Vector3(0f, 0.9f, 0f), new Vector3(0.14f, 0.9f, 0.14f), "Wood");
                Gen.Prim(PrimitiveType.Cube, "Torso", v, new Vector3(0f, 1.25f, 0f), new Vector3(0.6f, 0.7f, 0.35f), "Straw");
                Gen.Prim(PrimitiveType.Cube, "Arms", v, new Vector3(0f, 1.4f, 0f), new Vector3(1.4f, 0.12f, 0.12f), "Wood");
                Gen.Prim(PrimitiveType.Sphere, "Head", v, new Vector3(0f, 1.85f, 0f), Vector3.one * 0.36f, "Straw");
            }

            // Archery targets against the east palisade, facing west.
            float[] targetZ = { -6f, -1f, 4f };
            var targets = new Destructible[targetZ.Length];
            for (int i = 0; i < targetZ.Length; i++)
            {
                targets[i] = Breakable(story, "Target_" + (i + 1), new Vector3(41f, 0f, targetZ[i]), 0f, 20f, Team.Neutral,
                    new Vector3(0f, 1.4f, 0f), new Vector3(0.4f, 1.5f, 1.5f), true, out var v);
                Gen.Prim(PrimitiveType.Cylinder, "Board", v, new Vector3(0f, 1.4f, 0f), new Vector3(1.5f, 0.06f, 1.5f), "TargetRed", new Vector3(0f, 0f, 90f));
                Gen.Prim(PrimitiveType.Cylinder, "Bull", v, new Vector3(-0.05f, 1.4f, 0f), new Vector3(0.6f, 0.05f, 0.6f), "White", new Vector3(0f, 0f, 90f));
                Gen.Prim(PrimitiveType.Cube, "Stand", v, new Vector3(0.2f, 0.7f, 0f), new Vector3(0.12f, 1.4f, 0.12f), "Wood");
            }
            var targetsMarker = Gen.Go("TargetsMarker", story, new Vector3(32f, 0f, -1f));

            // Chariot course: north, a wide left turn, back south.
            var chariot = PlaceChariot(new Vector3(-25f, 0.1f, 6f), 0f);
            Vector3[] flagSpots = { new(-25f, 0f, 28f), new(-38f, 0f, 14f), new(-31f, 0f, -8f) };
            var flagGates = new Transform[flagSpots.Length];
            for (int i = 0; i < flagSpots.Length; i++)
            {
                var gate = Gen.Go("FlagGate_" + (i + 1), story, flagSpots[i]);
                Banner(gate.transform, new Vector3(-3.5f, 0f, 0f), "Saffron", 4.5f);
                Banner(gate.transform, new Vector3(3.5f, 0f, 0f), "Saffron", 4.5f);
                flagGates[i] = gate.transform;
            }

            Echo(story, "echo.1", "echo.1", new Vector3(0f, 1f, 28.5f));
            Echo(story, "echo.2", "echo.2", new Vector3(41f, 1f, -41f));
            Echo(story, "echo.3", "echo.3", new Vector3(39.5f, 3f, 18f));

            var exit = Gen.Go("ExitZone", story, new Vector3(0f, 0f, 66f));

            var director = Gen.Go("Act1Director", null, Vector3.zero).AddComponent<Act1CampDirector>();
            director.defaultSpawn = spawn.transform;
            director.mood = MusicMood.Calm;
            director.daivaAct = DaivaAct.None;
            director.nextScene = "Act2_Field";
            director.yudhishthira = yudhishthira;
            director.bhima = bhima;
            director.sumitra = sumitra;
            director.uttara = uttara;
            director.dummies = dummies;
            director.targets = targets;
            director.targetsMarker = targetsMarker.transform;
            director.chariot = chariot;
            director.flagGates = flagGates;
            director.campGateBarrier = gateBarrier;
            director.exitZone = exit.transform;
            SaveScene("Act1_Camp");
        }
    }
}
