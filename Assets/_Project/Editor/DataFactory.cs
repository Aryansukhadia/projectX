using System.Collections.Generic;
using System.Linq;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Daiva;
using ProjectX.EditorTools.Content;
using ProjectX.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProjectX.EditorTools
{
    /// <summary>Creates the ScriptableObject data: weapons, characters, enemies, fate events, story text, config.</summary>
    internal static class DataFactory
    {
        public const string ConfigPath = Gen.DataDir + "/GameConfig.asset";
        public const string InputPath = Gen.DataDir + "/ProjectXControls.inputactions";
        public const string StyleSheetPath = Gen.Root + "/UI/ProjectX.uss";
        public const string ThemePath = Gen.Root + "/UI/ProjectXTheme.tss";

        public static CharacterDefinition Abhimanyu;
        public static EnemyDefinition Footman, Archer, Heavy, Elite, Lakshmana, DushasanaSon;
        public static ChapterDefinition Chapter;
        public static GameConfig Config;

        // ---- combat data ----

        public static void BuildCombatData()
        {
            Gen.EnsureFolder(Gen.DataDir + "/Weapons");
            Gen.EnsureFolder(Gen.DataDir + "/Enemies");
            Gen.EnsureFolder(Gen.DataDir + "/Characters");

            var bow = Weapon("bow", "Bow", WeaponType.Bow);
            bow.damage = 30f; bow.knockback = 3f; bow.drawTime = 0.65f; bow.minArrowSpeed = 24f; bow.maxArrowSpeed = 52f;
            var sword = Weapon("sword", "Sword", WeaponType.Sword);
            sword.damage = 22f; sword.heavyMultiplier = 2.2f; sword.range = 2.3f; sword.arc = 130f;
            sword.lightDuration = 0.36f; sword.heavyDuration = 0.75f; sword.staminaCost = 6f; sword.knockback = 4f;
            var shield = Weapon("shield", "Shield", WeaponType.Shield);
            shield.damage = 0f;
            var wheel = Weapon("wheel", "Chariot wheel", WeaponType.Wheel);
            wheel.damage = 30f; wheel.heavyMultiplier = 1.8f; wheel.range = 2.9f; wheel.arc = 360f;
            wheel.lightDuration = 0.55f; wheel.heavyDuration = 0.95f; wheel.staminaCost = 10f; wheel.knockback = 7f;
            var fists = Weapon("fists", "Bare hands", WeaponType.Fists);
            fists.damage = 9f; fists.heavyMultiplier = 2f; fists.range = 1.5f; fists.arc = 100f;
            fists.lightDuration = 0.3f; fists.heavyDuration = 0.6f; fists.staminaCost = 4f; fists.knockback = 2.5f;

            Abhimanyu = Gen.LoadOrCreate<CharacterDefinition>(Gen.DataDir + "/Characters/Abhimanyu.asset");
            Abhimanyu.id = "abhimanyu";
            Abhimanyu.displayName = "Abhimanyu";
            Abhimanyu.maxHealth = 120f;
            Abhimanyu.maxStamina = 100f;
            Abhimanyu.staminaRegen = 20f;
            Abhimanyu.weapons = new[] { bow, sword, shield, wheel, fists };

            Footman = Enemy("footman", "Kaurava footman", EnemyKind.Melee, false, 40f, 3.6f, 9f, 1.9f, 1.7f, 0.5f, 3f, 22f, 5);
            Archer = Enemy("archer", "Kaurava archer", EnemyKind.Archer, false, 28f, 3.2f, 7f, 1.9f, 2.6f, 0.6f, 2f, 26f, 6);
            Archer.preferredRange = 14f; Archer.arrowSpeed = 26f; Archer.spread = 3.5f;
            Heavy = Enemy("heavy", "Mace bearer", EnemyKind.Heavy, false, 95f, 2.6f, 20f, 2.3f, 2.6f, 0.85f, 7f, 22f, 12);
            Elite = Enemy("elite", "Royal guard", EnemyKind.Melee, false, 80f, 4.2f, 13f, 2f, 1.3f, 0.4f, 4f, 26f, 15);
            Lakshmana = Enemy("lakshmana", "Lakshmana, son of Duryodhana", EnemyKind.Melee, true, 320f, 4.3f, 16f, 2.1f, 1.2f, 0.45f, 5f, 30f, 80);
            DushasanaSon = Enemy("dushasana_son", "Dushasana's son", EnemyKind.Heavy, true, 600f, 3.4f, 14f, 2.4f, 1.6f, 0.7f, 6f, 80f, 0);
        }

        static WeaponDefinition Weapon(string id, string name, WeaponType type)
        {
            var weapon = Gen.LoadOrCreate<WeaponDefinition>($"{Gen.DataDir}/Weapons/{name.Replace(' ', '_')}.asset");
            weapon.id = id;
            weapon.displayName = name;
            weapon.type = type;
            return weapon;
        }

        static EnemyDefinition Enemy(string id, string name, EnemyKind kind, bool named, float health, float speed,
            float damage, float range, float cooldown, float windup, float knockback, float aggro, int honour)
        {
            var enemy = Gen.LoadOrCreate<EnemyDefinition>($"{Gen.DataDir}/Enemies/{id}.asset");
            enemy.id = id;
            enemy.displayName = name;
            enemy.kind = kind;
            enemy.named = named;
            enemy.maxHealth = health;
            enemy.moveSpeed = speed;
            enemy.damage = damage;
            enemy.attackRange = range;
            enemy.attackCooldown = cooldown;
            enemy.windup = windup;
            enemy.knockback = knockback;
            enemy.aggroRange = aggro;
            enemy.honour = honour;
            return enemy;
        }

        public static void BuildEnemyPrefabs()
        {
            var soldier = PrefabFactory.KauravaSoldier;
            PrefabFactory.BuildEnemy(Footman, soldier.With(sword: true, shield: true), 1f);
            PrefabFactory.BuildEnemy(Archer, Look.Of("Maroon", "WoodDark", "Iron").With(bow: true), 0.96f);
            PrefabFactory.BuildEnemy(Heavy, Look.Of("Black", "Iron", "Iron").With(sword: true, weapon: "WoodDark"), 1.25f);
            PrefabFactory.BuildEnemy(Elite, Look.Of("Black", "Gold", "Maroon").With(sword: true, shield: true), 1.08f);
            PrefabFactory.BuildEnemy(Lakshmana, Look.Of("Purple", "Gold", "Gold", true).With(sword: true, shield: true), 1.15f);
            PrefabFactory.BuildEnemy(DushasanaSon, Look.Of("Maroon", "Black", "Gold", true).With(sword: true, weapon: "Iron"), 1.3f);
        }

        // ---- fate ----

        static DaivaEvent[] BuildDaiva()
        {
            Gen.EnsureFolder(Gen.DataDir + "/Daiva");
            var events = new List<DaivaEvent>();

            DaivaEvent Event(string id, string title, string line, DaivaIcon icon, Sfx sound, DaivaEffect effect,
                float magnitude, float duration, float weight, float cooldown, bool field, bool vyuha)
            {
                var evt = Gen.LoadOrCreate<DaivaEvent>($"{Gen.DataDir}/Daiva/{id}.asset");
                evt.id = id; evt.title = title; evt.line = line; evt.icon = icon; evt.sound = sound;
                evt.effect = effect; evt.magnitude = magnitude; evt.duration = duration;
                evt.weight = weight; evt.cooldown = cooldown; evt.inField = field; evt.inVyuha = vyuha;
                evt.minRing = 0; evt.maxRing = 99; evt.requiresMounted = false;
                evt.prefab = null; evt.spawnDefinition = null; evt.spawnCount = 0; evt.dialogueId = "";
                events.Add(evt);
                return evt;
            }

            Event("conch_of_krishna", "Conch of Krishna",
                "Far across the field, Panchajanya sounds. Your breath returns.",
                DaivaIcon.Conch, Sfx.Conch, DaivaEffect.StaminaRegen, 2.5f, 20f, 1.2f, 100f, true, true);
            Event("gandivas_twang", "Gandiva's Twang",
                "Your father's bow sings in the south. Strike as he would.",
                DaivaIcon.Bow, Sfx.ArrowLoose, DaivaEffect.DamageBuff, 1.4f, 15f, 1f, 110f, true, true);
            Event("dust_storm", "Dust Storm",
                "Dust swallows the field. Their archers shoot blind.",
                DaivaIcon.Dust, Sfx.Roll, DaivaEffect.DustStorm, 6f, 18f, 1f, 120f, true, true);
            var elephant = Event("maddened_elephant", "Maddened Elephant",
                "A war elephant has broken its chains. Get out of its path.",
                DaivaIcon.Elephant, Sfx.Horn, DaivaEffect.ElephantCharge, 1f, 8f, 1f, 90f, true, true);
            elephant.prefab = PrefabFactory.Elephant;
            Event("rotation_surge", "Rotation Surge",
                "Drona's drums quicken. The rings turn faster: gates align sooner and close sooner.",
                DaivaIcon.Wheel, Sfx.Drum, DaivaEffect.RotationSurge, 2.2f, 14f, 1.2f, 80f, false, true);
            Event("deserters_tip", "Deserter's Tip",
                "A Kaurava soldier throws down his spear and points out the captain's weak side.",
                DaivaIcon.Eye, Sfx.Bell, DaivaEffect.RevealWeakPoint, 0.3f, 20f, 0.9f, 120f, false, true);
            var axle = Event("broken_axle", "Broken Axle",
                "The axle cracks. The chariot drags until Sumitra binds it.",
                DaivaIcon.Axle, Sfx.Break, DaivaEffect.ChariotSlow, 0.4f, 12f, 1f, 120f, true, false);
            axle.requiresMounted = true;
            var taunt = Event("taunt_of_duryodhana", "Taunt of Duryodhana",
                "\"A boy, alone? Bring me his crown.\" The royal guard comes for you.",
                DaivaIcon.Banner, Sfx.Drum, DaivaEffect.EliteSquad, 1f, 25f, 0.8f, 150f, true, true);
            taunt.spawnDefinition = Elite;
            taunt.spawnCount = 3;
            taunt.minRing = 2;
            var omen = Event("vulture_omen", "Vulture Omen",
                "Vultures wheel above the centre of the formation. They are patient.",
                DaivaIcon.Vulture, Sfx.Horn, DaivaEffect.Omen, 1f, 14f, 0.7f, 200f, true, true);
            omen.prefab = PrefabFactory.VultureFlock;
            var echo = Event("echo_in_the_dust", "Echo in the Dust",
                "Something glows in the dust nearby. A memory that is not yours alone.",
                DaivaIcon.Lotus, Sfx.Lotus, DaivaEffect.LoreEcho, 1f, 30f, 0.35f, 400f, true, true);
            echo.prefab = PrefabFactory.LoreEcho;
            echo.dialogueId = "lore.1";

            foreach (var evt in events) EditorUtility.SetDirty(evt);
            return events.ToArray();
        }

        // ---- story text ----

        static void BuildText(out TextTable table, out DialogueLibrary library)
        {
            var builder = new ContentBuilder();
            CoreContent.Fill(builder);
            WorldContent.Fill(builder);
            StoryContent.Fill(builder);
            UiContent.Fill(builder);
            SceneContent.Fill(builder);

            table = Gen.LoadOrCreate<TextTable>(Gen.DataDir + "/TextTable_en.asset");
            table.entries.Clear();
            var seenKeys = new HashSet<string>();
            foreach (var (key, text) in builder.Texts)
                if (seenKeys.Add(key)) table.entries.Add(new TextTable.Entry { key = key, text = text });

            string dir = Gen.DataDir + "/Dialogue";
            Gen.EnsureFolder(dir);
            library = Gen.LoadOrCreate<DialogueLibrary>(Gen.DataDir + "/DialogueLibrary.asset");
            library.dialogues.Clear();
            var keep = new HashSet<string>();
            var seenIds = new HashSet<string>();
            foreach (var (id, lines) in builder.Dialogues)
            {
                if (!seenIds.Add(id)) continue;
                string path = $"{dir}/{id.Replace('.', '_')}.asset";
                keep.Add(path);
                var dialogue = Gen.LoadOrCreate<DialogueDefinition>(path);
                dialogue.id = id;
                dialogue.lines = lines.Select(l => new DialogueLine { speaker = l.speaker, text = l.text }).ToList();
                library.dialogues.Add(dialogue);
            }
            // Remove dialogue assets whose id no longer exists in the content files.
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueDefinition", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(path)) AssetDatabase.DeleteAsset(path);
            }
        }

        // ---- config ----

        public static void BuildConfig()
        {
            var daiva = BuildDaiva();
            BuildText(out var table, out var library);

            Gen.EnsureFolder(Gen.DataDir + "/Chapters");
            Chapter = Gen.LoadOrCreate<ChapterDefinition>(Gen.DataDir + "/Chapters/Chakravyuha.asset");
            Chapter.id = "chakravyuha";
            Chapter.title = "Chakravyuha: The Thirteenth Day";
            Chapter.summary = "Day 13 of the war. Abhimanyu, sixteen, breaks into the formation no one else can enter. " +
                              "He knows the way in. No one ever told him the way out.";
            Chapter.character = Abhimanyu;
            Chapter.scenes = new[] { "Act1_Camp", "Act2_Field", "Act3_Vyuha", "Act4_Centre" };
            Chapter.daivaPool = daiva;
            Chapter.daivaMinInterval = 45f;
            Chapter.daivaMaxInterval = 90f;

            var panel = Gen.LoadOrCreate<PanelSettings>(Gen.DataDir + "/PanelSettings.asset");
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null) Debug.LogError($"[ProjectX] UI theme not found at {ThemePath}. UI text will not render.");
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;

            Config = Gen.LoadOrCreate<GameConfig>(ConfigPath);
            Config.startChapter = Chapter;
            Config.chapters = new[] { Chapter };
            Config.dialogueLibrary = library;
            Config.textTable = table;
            Config.titleScene = "Title";
            Config.inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (Config.inputActions == null) Debug.LogError($"[ProjectX] Input actions not found at {InputPath}.");
            Config.panelSettings = panel;
            Config.styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (Config.styleSheet == null) Debug.LogError($"[ProjectX] Style sheet not found at {StyleSheetPath}.");
            Config.cameraRigPrefab = PrefabFactory.CameraRig;
            Config.arrowPrefab = PrefabFactory.Arrow;

            foreach (var asset in new Object[] { Chapter, panel, Config, table, library, Abhimanyu })
                EditorUtility.SetDirty(asset);
        }
    }

    /// <summary>
    /// Fallback text for keys the scenes reference. The story and world content files are read first and win,
    /// so these only apply if one of them drops a key.
    /// </summary>
    internal static class SceneContent
    {
        public static void Fill(ContentBuilder b)
        {
            b.Text("name.yudhishthira", "Yudhishthira");
            b.Text("name.bhima", "Bhima");
            b.Text("name.sumitra", "Sumitra");
            b.Text("name.uttara", "Uttara");
            b.Text("name.wounded", "the wounded soldier");
            b.Text("prompt.rescue", "Help {0}");
            b.Text("prompt.wheel", "Lift the chariot wheel");
            b.Text("toast.checkpoint", "Checkpoint reached.");
            b.Text("toast.echo", "Womb memory {0} of 3 recovered.");
            b.Text("toast.banner", "Fallen banner raised ({0}).");
            b.Text("toast.lore", "An echo in the dust.");
            b.Dialogue("idle.yudhishthira", ("Yudhishthira", "Dharma goes with you, child."));
            b.Dialogue("idle.bhima", ("Bhima", "Break the wall. I will be right behind you."));
            b.Dialogue("idle.sumitra", ("Sumitra", "The horses are ready when you are."));
            b.Dialogue("idle.uttara", ("Uttara", "Come back to me."));
            b.Dialogue("idle.wounded", ("Wounded soldier", "Water... thank you, prince."));
            b.Dialogue("lore.1", ("Echo", "The wheel has seven rims. The seventh is where it turns on you."));
        }
    }
}
