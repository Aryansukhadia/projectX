using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Story;
using ProjectX.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectX.EditorTools
{
    /// <summary>How a placeholder humanoid is dressed.</summary>
    internal struct Look
    {
        public string skin, cloth, armor, accent, weapon;
        public bool bow, sword, shield, wheel, crown;
        public float scale;

        public static Look Of(string cloth, string armor, string accent, bool crown = false) => new Look
        {
            skin = "Skin", cloth = cloth, armor = armor, accent = accent, weapon = "Iron", crown = crown, scale = 1f
        };

        public Look With(bool bow = false, bool sword = false, bool shield = false, bool wheel = false, float scale = 1f,
            string weapon = null)
        {
            var look = this;
            look.bow = bow; look.sword = sword; look.shield = shield; look.wheel = wheel; look.scale = scale;
            if (weapon != null) look.weapon = weapon;
            return look;
        }
    }

    /// <summary>Builds the greybox prefabs from primitives.</summary>
    internal static class PrefabFactory
    {
        public static PlayableCharacter Player;
        public static CameraRig CameraRig;
        public static Arrow Arrow;
        public static ChariotController Chariot;
        public static GameObject Elephant, VultureFlock, LoreEcho;

        public static readonly Look Abhimanyu = Look.Of("Saffron", "Gold", "Gold", true);
        public static readonly Look PandavaSoldier = Look.Of("PandavaBlue", "Saffron", "Iron");
        public static readonly Look Charioteer = Look.Of("White", "PandavaBlue", "Saffron");
        public static readonly Look KauravaSoldier = Look.Of("Maroon", "Iron", "Iron");

        // ---- humanoid ----

        public static HumanoidRig BuildHumanoid(Transform parent, Look look, string name = "Rig")
        {
            var rigGo = Gen.Go(name, parent, Vector3.zero);
            rigGo.transform.localScale = Vector3.one * (look.scale <= 0f ? 1f : look.scale);
            var rig = rigGo.AddComponent<HumanoidRig>();

            var body = Gen.Go("Body", rigGo.transform, new Vector3(0f, 0.95f, 0f));
            var torso = Gen.Go("Torso", body.transform, new Vector3(0f, 0.05f, 0f));
            Gen.Prim(PrimitiveType.Cube, "Chest", torso.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 0.28f), look.armor);
            Gen.Prim(PrimitiveType.Sphere, "Head", torso.transform, new Vector3(0f, 0.8f, 0f), Vector3.one * 0.32f, look.skin);
            Gen.Prim(PrimitiveType.Cylinder, "Headgear", torso.transform, new Vector3(0f, look.crown ? 1f : 0.95f, 0f),
                look.crown ? new Vector3(0.24f, 0.07f, 0.24f) : new Vector3(0.3f, 0.03f, 0.3f), look.accent);
            Gen.Prim(PrimitiveType.Cube, "Hips", body.transform, new Vector3(0f, -0.05f, 0f), new Vector3(0.46f, 0.26f, 0.3f), look.cloth);

            var armL = Gen.Go("ArmL", torso.transform, new Vector3(-0.33f, 0.55f, 0f));
            var armR = Gen.Go("ArmR", torso.transform, new Vector3(0.33f, 0.55f, 0f));
            Gen.Prim(PrimitiveType.Capsule, "Arm", armL.transform, new Vector3(0f, -0.3f, 0f), new Vector3(0.13f, 0.3f, 0.13f), look.skin);
            Gen.Prim(PrimitiveType.Capsule, "Arm", armR.transform, new Vector3(0f, -0.3f, 0f), new Vector3(0.13f, 0.3f, 0.13f), look.skin);
            var legL = Gen.Go("LegL", body.transform, new Vector3(-0.13f, -0.1f, 0f));
            var legR = Gen.Go("LegR", body.transform, new Vector3(0.13f, -0.1f, 0f));
            Gen.Prim(PrimitiveType.Capsule, "Leg", legL.transform, new Vector3(0f, -0.42f, 0f), new Vector3(0.16f, 0.43f, 0.16f), look.cloth);
            Gen.Prim(PrimitiveType.Capsule, "Leg", legR.transform, new Vector3(0f, -0.42f, 0f), new Vector3(0.16f, 0.43f, 0.16f), look.cloth);

            // The arm hangs along its local -Y. Raised forward (X rotation of -90) its local Z points up,
            // so a bow laid along local Z stands upright when the character aims.
            if (look.bow)
                rig.bow = Gen.Prim(PrimitiveType.Cube, "Bow", armL.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.04f, 0.04f, 1.25f), "Wood");
            if (look.sword)
                rig.sword = Gen.Prim(PrimitiveType.Cube, "Sword", armR.transform, new Vector3(0f, -0.6f, 0.45f), new Vector3(0.07f, 0.04f, 0.95f), look.weapon);
            if (look.shield)
                rig.shield = Gen.Prim(PrimitiveType.Cylinder, "Shield", armL.transform, new Vector3(-0.1f, -0.42f, 0.05f), new Vector3(0.62f, 0.03f, 0.62f), look.accent, new Vector3(0f, 0f, 45f));
            if (look.wheel)
            {
                rig.wheel = Gen.Prim(PrimitiveType.Cylinder, "Wheel", armR.transform, new Vector3(0f, -0.95f, 0f), new Vector3(1.15f, 0.05f, 1.15f), "Wood", new Vector3(0f, 0f, 90f));
                rig.wheel.SetActive(false);
            }

            rig.body = body.transform;
            rig.torso = torso.transform;
            rig.armLeft = armL.transform;
            rig.armRight = armR.transform;
            rig.legLeft = legL.transform;
            rig.legRight = legR.transform;
            rig.renderers = rigGo.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        // ---- skinned character models ----

        const string CharacterDir = "Assets/_Project/Art/Characters";

        /// <summary>
        /// Builds a character from its skinned model in Art/Characters/&lt;name&gt; when one exists, and from
        /// primitives otherwise. The model has no animation clips: HumanoidRig drives its bones in code.
        /// </summary>
        public static HumanoidRig BuildCharacter(Transform parent, Look look, string modelName)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterDir}/{modelName}/{modelName}.fbx");
            if (model == null) return BuildHumanoid(parent, look);

            var material = CharacterMaterial(modelName);
            var rigGo = Gen.Go("Rig", parent, Vector3.zero);
            rigGo.transform.localScale = Vector3.one * (look.scale <= 0f ? 1f : look.scale);
            var rig = rigGo.AddComponent<HumanoidRig>();
            // The body pivot sits at hip height so the roll and the fall turn around the hips.
            var body = Gen.Go("Body", rigGo.transform, new Vector3(0f, 0.95f, 0f));
            var instance = Object.Instantiate(model, body.transform);
            instance.name = "Model";
            instance.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            instance.transform.localRotation = Quaternion.identity;
            var animator = instance.GetComponent<Animator>();
            if (animator != null) Object.DestroyImmediate(animator);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;

            Transform Bone(string name) => FindDeep(instance.transform, name);
            rig.body = body.transform;
            rig.torso = Bone("Spine");
            rig.armLeft = Bone("LeftUpperArm");
            rig.armRight = Bone("RightUpperArm");
            rig.legLeft = Bone("LeftUpperLeg");
            rig.legRight = Bone("RightUpperLeg");
            // The model stands in a T-pose. These bring the arms down to the sides.
            rig.armLeftRestEuler = new Vector3(0f, 0f, 78f);
            rig.armRightRestEuler = new Vector3(0f, 0f, -78f);

            var leftHand = Bone("LeftHand");
            var rightHand = Bone("RightHand");
            var props = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterDir}/{modelName}/{modelName}_Props.fbx");
            GameObject Prop(string propName, Transform hand)
            {
                if (props == null || hand == null) return null;
                var source = FindDeep(props.transform, propName);
                if (source == null) return null;
                var prop = Object.Instantiate(source.gameObject);
                prop.name = propName;
                // Props are modelled upright. Laid along the character's forward axis in the T-pose hand,
                // a sword points ahead when the arm hangs and a bow stands upright when the arm is raised to aim.
                prop.transform.SetPositionAndRotation(hand.position, rigGo.transform.rotation * Quaternion.Euler(90f, 0f, 0f));
                prop.transform.SetParent(hand, true);
                foreach (var renderer in prop.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
                return prop;
            }
            if (look.bow) rig.bow = Prop("Prop_Bow", leftHand);
            if (look.sword) rig.sword = Prop("Prop_Sword", rightHand);
            if (look.wheel)
            {
                rig.wheel = Prop("Prop_ChariotWheel", rightHand);
                if (rig.wheel != null) rig.wheel.SetActive(false);
            }
            var forearm = Bone("LeftLowerArm");
            if (look.shield && forearm != null)
            {
                rig.shield = Gen.Prim(PrimitiveType.Cylinder, "Shield", rigGo.transform, Vector3.zero, new Vector3(0.6f, 0.03f, 0.6f), look.accent);
                rig.shield.transform.SetPositionAndRotation(forearm.position + rigGo.transform.rotation * new Vector3(0f, 0f, 0.1f),
                    rigGo.transform.rotation * Quaternion.Euler(0f, 0f, 0f));
                rig.shield.transform.SetParent(forearm, true);
            }

            rig.renderers = rigGo.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        static Material CharacterMaterial(string modelName)
        {
            string texturePath = $"{CharacterDir}/{modelName}/{modelName}_Palette.png";
            // Palette textures are tiny colour swatches. Filtering or compression would smear the colours.
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer &&
                (importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            string materialPath = $"{CharacterDir}/{modelName}/{modelName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static T Save<T>(GameObject go, string name) where T : Component
        {
            Gen.EnsureFolder(Gen.PrefabDir);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Gen.PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<T>();
        }

        static GameObject Save(GameObject go, string name)
        {
            Gen.EnsureFolder(Gen.PrefabDir);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Gen.PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ---- player ----

        public static void BuildPlayer(CharacterDefinition definition)
        {
            var go = new GameObject("Abhimanyu") { layer = Layers.Player };
            var controller = go.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.95f, 0f);
            controller.height = 1.9f;
            controller.radius = 0.35f;
            var player = go.AddComponent<PlayableCharacter>();
            go.AddComponent<InsightAbility>();
            go.GetComponent<Health>().team = Team.Pandava;
            go.GetComponent<Health>().maxHealth = definition.maxHealth;
            player.definition = definition;
            player.rig = BuildCharacter(go.transform, Abhimanyu.With(bow: true, sword: true, shield: true, wheel: true), "Abhimanyu");

            // Arrows find the hero through this trigger, which stays on while he rides the chariot.
            var hurtbox = Gen.Go("Hurtbox", go.transform, Vector3.zero);
            var capsule = hurtbox.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.height = 1.9f;
            capsule.radius = 0.4f;
            Gen.SetLayer(go, Layers.Player);

            Player = Save<PlayableCharacter>(go, "Abhimanyu");
            definition.prefab = Player;
            EditorUtility.SetDirty(definition);
        }

        // ---- enemies ----

        public static void BuildEnemy(EnemyDefinition definition, Look look, float size)
        {
            var go = new GameObject("Enemy_" + definition.id) { layer = Layers.Enemy };
            var controller = go.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.95f * size, 0f);
            controller.height = 1.9f * size;
            controller.radius = 0.4f * size;
            var enemy = go.AddComponent<EnemyAI>();
            go.GetComponent<Health>().team = Team.Kaurava;
            go.GetComponent<Health>().maxHealth = definition.maxHealth;
            look.scale = size;
            enemy.rig = BuildHumanoid(go.transform, look);
            var label = go.AddComponent<WorldLabel>();
            label.style = WorldLabelStyle.Enemy;
            label.height = 2.4f * size;
            label.text = definition.displayName;
            label.enabled = false;
            enemy.label = label;
            Gen.SetLayer(go, Layers.Enemy);

            definition.prefab = Save<EnemyAI>(go, "Enemy_" + definition.id);
            EditorUtility.SetDirty(definition);
        }

        // ---- arrow ----

        public static void BuildArrow()
        {
            var go = new GameObject("Arrow");
            go.AddComponent<Arrow>();
            // The root is the arrow tip, so the shaft trails behind the hit point.
            Gen.Prim(PrimitiveType.Cube, "Shaft", go.transform, new Vector3(0f, 0f, -0.42f), new Vector3(0.035f, 0.035f, 0.85f), "Arrow");
            Gen.Prim(PrimitiveType.Cube, "Fletching", go.transform, new Vector3(0f, 0f, -0.8f), new Vector3(0.12f, 0.02f, 0.14f), "White");
            Arrow = Save<Arrow>(go, "Arrow");
        }

        // ---- chariot ----

        /// <summary>Chariot body, wheels and horses. Returns the wheel pivots and the horse group.</summary>
        public static void BuildChariotVisual(Transform root, string bodyMaterial, string trimMaterial, string flagMaterial,
            string horseMaterial, out Transform[] wheels, out GameObject horses)
        {
            Gen.Prim(PrimitiveType.Cube, "Platform", root, new Vector3(0f, 0.75f, 0f), new Vector3(1.6f, 0.15f, 1.9f), bodyMaterial);
            Gen.Prim(PrimitiveType.Cube, "FrontGuard", root, new Vector3(0f, 1.2f, 0.92f), new Vector3(1.6f, 0.8f, 0.1f), trimMaterial);
            Gen.Prim(PrimitiveType.Cube, "RailL", root, new Vector3(-0.78f, 1.1f, 0.1f), new Vector3(0.08f, 0.6f, 1.7f), bodyMaterial);
            Gen.Prim(PrimitiveType.Cube, "RailR", root, new Vector3(0.78f, 1.1f, 0.1f), new Vector3(0.08f, 0.6f, 1.7f), bodyMaterial);
            Gen.Prim(PrimitiveType.Cube, "Axle", root, new Vector3(0f, 0.65f, -0.2f), new Vector3(2.2f, 0.1f, 0.1f), "WoodDark");
            Gen.Prim(PrimitiveType.Cube, "Pole", root, new Vector3(0f, 0.8f, 2.1f), new Vector3(0.1f, 0.1f, 2.6f), "WoodDark");
            Gen.Prim(PrimitiveType.Cylinder, "Standard", root, new Vector3(-0.7f, 2.3f, -0.85f), new Vector3(0.06f, 1.5f, 0.06f), "WoodDark");
            Gen.Prim(PrimitiveType.Cube, "Flag", root, new Vector3(-0.7f, 3.4f, -1.4f), new Vector3(0.04f, 0.6f, 1.1f), flagMaterial);

            wheels = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1.08f : 1.08f;
                var pivot = Gen.Go(i == 0 ? "WheelL" : "WheelR", root, new Vector3(x, 0.65f, -0.2f));
                Gen.Prim(PrimitiveType.Cylinder, "Rim", pivot.transform, Vector3.zero, new Vector3(1.3f, 0.05f, 1.3f), "Wood", new Vector3(0f, 0f, 90f));
                Gen.Prim(PrimitiveType.Cube, "SpokeA", pivot.transform, Vector3.zero, new Vector3(0.12f, 1.25f, 0.08f), trimMaterial);
                Gen.Prim(PrimitiveType.Cube, "SpokeB", pivot.transform, Vector3.zero, new Vector3(0.12f, 0.08f, 1.25f), trimMaterial);
                wheels[i] = pivot.transform;
            }

            horses = Gen.Go("Horses", root, new Vector3(0f, 0f, 3.3f));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.55f : 0.55f;
                var horse = Gen.Go("Horse", horses.transform, new Vector3(x, 0f, 0f));
                Gen.Prim(PrimitiveType.Capsule, "Body", horse.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.6f, 0.95f, 0.6f), horseMaterial, new Vector3(90f, 0f, 0f));
                Gen.Prim(PrimitiveType.Cube, "Neck", horse.transform, new Vector3(0f, 1.75f, 0.85f), new Vector3(0.3f, 0.9f, 0.35f), horseMaterial, new Vector3(35f, 0f, 0f));
                Gen.Prim(PrimitiveType.Cube, "Head", horse.transform, new Vector3(0f, 2.1f, 1.3f), new Vector3(0.28f, 0.3f, 0.6f), horseMaterial);
                for (int leg = 0; leg < 4; leg++)
                {
                    var p = new Vector3(leg % 2 == 0 ? -0.18f : 0.18f, 0.45f, leg < 2 ? 0.6f : -0.6f);
                    Gen.Prim(PrimitiveType.Cube, "Leg", horse.transform, p, new Vector3(0.14f, 0.9f, 0.14f), horseMaterial);
                }
            }
        }

        public static void BuildChariot()
        {
            var go = new GameObject("Chariot") { layer = Layers.Player };
            // Kept low and narrow so arrows aimed at the rider pass over it and reach his hurtbox.
            var controller = go.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.8f, 0f);
            controller.height = 1.6f;
            controller.radius = 0.8f;
            controller.stepOffset = 0.4f;
            var chariot = go.AddComponent<ChariotController>();
            BuildChariotVisual(go.transform, "Wood", "Gold", "Saffron", "HorseWhite", out var wheels, out var horses);

            var seat = Gen.Go("Seat", go.transform, new Vector3(0f, 0.83f, -0.25f));
            var exit = Gen.Go("DismountPoint", go.transform, new Vector3(-2.1f, 0.15f, -0.4f));
            var driver = Gen.Go("Charioteer", go.transform, new Vector3(0.35f, 0.83f, 0.5f));
            BuildHumanoid(driver.transform, Charioteer.With(scale: 0.95f));

            var interactable = go.AddComponent<Interactable>();
            interactable.promptKey = "prompt.mount";
            interactable.radius = 3.4f;

            chariot.seat = seat.transform;
            chariot.dismountPoint = exit.transform;
            chariot.wheels = wheels;
            chariot.horses = horses;
            chariot.charioteer = driver;
            chariot.interactable = interactable;
            Gen.SetLayer(go, Layers.Player);
            Chariot = Save<ChariotController>(go, "Chariot");
        }

        // ---- camera ----

        public static void BuildCameraRig()
        {
            var go = new GameObject("CameraRig");
            var rig = go.AddComponent<CameraRig>();

            var camGo = Gen.Go("MainCamera", go.transform, new Vector3(0f, 3f, -6f));
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 700f;
            cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData();
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);

            var pivot = Gen.Go("Pivot", go.transform, new Vector3(0f, 1.55f, 0f));
            rig.mainCamera = cam;
            rig.pivot = pivot.transform;
            rig.followCamera = FollowCamera(go.transform, pivot.transform, "FollowCam", 20, 60f, 4.4f, new Vector3(0.55f, 0.1f, 0f), 0.35f);
            rig.aimCamera = FollowCamera(go.transform, pivot.transform, "AimCam", 5, 45f, 2.1f, new Vector3(0.75f, 0.05f, 0f), 0.25f);
            rig.chariotCamera = FollowCamera(go.transform, pivot.transform, "ChariotCam", 5, 66f, 8.5f, new Vector3(0f, 0.4f, 0f), 1.6f);

            var cutscene = Gen.Go("CutsceneCam", go.transform, new Vector3(0f, 3f, -6f)).AddComponent<CinemachineCamera>();
            SetLens(cutscene, 50f);
            cutscene.Priority = 0;
            rig.cutsceneCamera = cutscene;

            CameraRig = Save<CameraRig>(go, "CameraRig");
        }

        static void SetLens(CinemachineCamera camera, float fov)
        {
            var lens = camera.Lens;
            lens.FieldOfView = fov;
            lens.NearClipPlane = 0.2f;
            lens.FarClipPlane = 700f;
            camera.Lens = lens;
        }

        static CinemachineCamera FollowCamera(Transform parent, Transform pivot, string name, int priority, float fov,
            float distance, Vector3 shoulder, float armLength)
        {
            var camera = Gen.Go(name, parent, Vector3.zero).AddComponent<CinemachineCamera>();
            camera.Target.TrackingTarget = pivot;
            camera.Priority = priority;
            SetLens(camera, fov);
            var follow = camera.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.Damping = new Vector3(0.05f, 0.1f, 0.1f);
            follow.ShoulderOffset = shoulder;
            follow.VerticalArmLength = armLength;
            follow.CameraSide = 1f;
            follow.CameraDistance = distance;
            // The camera only avoids the environment layer, so characters and props never push it around.
            Gen.SetSerialized(follow,
                ("AvoidObstacles.Enabled", true),
                ("AvoidObstacles.CollisionFilter", Layers.EnvironmentMask),
                ("AvoidObstacles.CameraRadius", 0.2f),
                ("AvoidObstacles.DampingIntoCollision", 0f),
                ("AvoidObstacles.DampingFromCollision", 0.5f));
            return camera;
        }

        // ---- fate props ----

        public static void BuildFateProps()
        {
            // Elephant
            var elephant = new GameObject("Elephant");
            var charge = elephant.AddComponent<ChargingElephant>();
            var body = Gen.Go("Body", elephant.transform, Vector3.zero);
            Gen.Prim(PrimitiveType.Capsule, "Trunk", body.transform, new Vector3(0f, 2.3f, 0f), new Vector3(2.3f, 1.9f, 2.3f), "Elephant", new Vector3(90f, 0f, 0f));
            Gen.Prim(PrimitiveType.Sphere, "Head", body.transform, new Vector3(0f, 2.7f, 2.3f), Vector3.one * 1.7f, "Elephant");
            Gen.Prim(PrimitiveType.Cube, "Nose", body.transform, new Vector3(0f, 1.7f, 3.1f), new Vector3(0.4f, 1.9f, 0.4f), "Elephant", new Vector3(-12f, 0f, 0f));
            Gen.Prim(PrimitiveType.Cube, "EarL", body.transform, new Vector3(-1f, 2.8f, 2f), new Vector3(0.12f, 1.3f, 1f), "Elephant", new Vector3(0f, -25f, 0f));
            Gen.Prim(PrimitiveType.Cube, "EarR", body.transform, new Vector3(1f, 2.8f, 2f), new Vector3(0.12f, 1.3f, 1f), "Elephant", new Vector3(0f, 25f, 0f));
            Gen.Prim(PrimitiveType.Cube, "TuskL", body.transform, new Vector3(-0.45f, 2f, 3.2f), new Vector3(0.14f, 0.14f, 1.1f), "Ivory", new Vector3(15f, 0f, 0f));
            Gen.Prim(PrimitiveType.Cube, "TuskR", body.transform, new Vector3(0.45f, 2f, 3.2f), new Vector3(0.14f, 0.14f, 1.1f), "Ivory", new Vector3(15f, 0f, 0f));
            Gen.Prim(PrimitiveType.Cube, "Howdah", body.transform, new Vector3(0f, 3.75f, -0.2f), new Vector3(1.5f, 0.6f, 1.8f), "Maroon");
            for (int leg = 0; leg < 4; leg++)
            {
                var p = new Vector3(leg % 2 == 0 ? -0.75f : 0.75f, 0.7f, leg < 2 ? 1.3f : -1.3f);
                Gen.Prim(PrimitiveType.Cylinder, "Leg", body.transform, p, new Vector3(0.6f, 0.7f, 0.6f), "Elephant");
            }
            charge.body = body.transform;
            Elephant = Save(elephant, "Elephant");

            // Vultures
            var flock = new GameObject("VultureFlock");
            var orbit = flock.AddComponent<OrbitFlock>();
            var birds = new Transform[6];
            for (int i = 0; i < birds.Length; i++)
            {
                var bird = Gen.Go("Vulture", flock.transform, Gen.Polar(i * 60f, 9f, 14f));
                Gen.Prim(PrimitiveType.Cube, "Wings", bird.transform, Vector3.zero, new Vector3(2.2f, 0.05f, 0.45f), "Black");
                Gen.Prim(PrimitiveType.Cube, "Body", bird.transform, Vector3.zero, new Vector3(0.25f, 0.12f, 0.8f), "Black");
                birds[i] = bird.transform;
            }
            orbit.birds = birds;
            VultureFlock = Save(flock, "VultureFlock");

            // Lore echo dropped by the "Echo in the dust" event
            var echo = new GameObject("LoreEcho");
            var collectible = echo.AddComponent<Collectible>();
            collectible.flag = "";
            collectible.honour = 15;
            collectible.toastKey = "toast.lore";
            collectible.visual = BuildLotus(echo.transform, false).transform;
            LoreEcho = Save(echo, "LoreEcho");
        }

        /// <summary>Glowing lotus used for the womb-memory echoes.</summary>
        public static GameObject BuildLotus(Transform parent, bool withLight)
        {
            var lotus = Gen.Go("Lotus", parent, Vector3.zero);
            Gen.Prim(PrimitiveType.Sphere, "Heart", lotus.transform, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.28f, "OpenGold");
            for (int i = 0; i < 6; i++)
            {
                var petal = Gen.Go("Petal", lotus.transform, Vector3.zero, new Vector3(0f, i * 60f, 0f));
                Gen.Prim(PrimitiveType.Sphere, "Leaf", petal.transform, new Vector3(0f, 0.08f, 0.3f), new Vector3(0.24f, 0.08f, 0.5f), "Lotus", new Vector3(-28f, 0f, 0f));
            }
            if (withLight)
            {
                var light = Gen.Go("Glow", lotus.transform, new Vector3(0f, 0.5f, 0f)).AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.7f, 0.85f);
                light.range = 5f;
                light.intensity = 2f;
                light.shadows = LightShadows.None;
            }
            return lotus;
        }
    }
}
