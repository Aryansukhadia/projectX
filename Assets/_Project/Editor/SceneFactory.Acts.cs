using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Daiva;
using ProjectX.Story;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.EditorTools
{
    internal static partial class SceneFactory
    {
        // ---- Act 2: the field ----

        /// <summary>Centre of the formation as seen from the field. Its outer gate faces south at z = 300.</summary>
        static readonly Vector3 FieldFormationCentre = new Vector3(0f, 0f, 300f + VyuhaLayout.OuterRadius);

        static void BuildField()
        {
            NewScene(Noon);
            var env = Group("Environment");
            Ground(env, new Vector3(0f, 0f, 170f), new Vector2(360f, 470f), "GroundField");
            Gen.Prim(PrimitiveType.Cube, "Road", env, new Vector3(0f, 0.01f, 135f), new Vector3(8f, 0.02f, 330f), "Road");
            Boundary(env, new Vector3(-100f, 4f, 150f), new Vector3(1f, 12f, 390f));
            Boundary(env, new Vector3(100f, 4f, 150f), new Vector3(1f, 12f, 390f));
            Boundary(env, new Vector3(0f, 4f, -40f), new Vector3(202f, 12f, 1f));
            Boundary(env, new Vector3(0f, 4f, 336f), new Vector3(202f, 12f, 1f));

            // The formation on the horizon. Only the outer wall is solid.
            var formation = Group("Formation");
            formation.position = FieldFormationCentre;
            Gen.MeshObject("OuterWall", formation, "Wall_Outer", "WallMaroon", true);
            Gen.MeshObject("Wall_1", formation, "Wall_1", "WallMaroon", false);
            Gen.MeshObject("Shell_1", formation, "Shell_1", "ShellBronze", false);
            Gen.MeshObject("Wall_2", formation, "Wall_2", "WallMaroon", false);
            for (int i = 0; i < 9; i++)
                Banner(env, FieldFormationCentre + Gen.Polar(230f + i * 10f, VyuhaLayout.OuterRadius), "Maroon", 9f);

            // Lookout hill to the west, facing Arjuna's distant battle.
            var hill = Gen.Prim(PrimitiveType.Sphere, "Hill", env, new Vector3(-62f, -1f, 170f), new Vector3(38f, 6f, 38f), "GroundField");
            hill.AddComponent<MeshCollider>().sharedMesh = hill.GetComponent<MeshFilter>().sharedMesh;
            var far = Group("ArjunasBattle");
            far.position = new Vector3(-150f, 0f, 150f);
            for (int i = 0; i < 6; i++)
            {
                BrokenChariot(far, new Vector3(i * 6f - 15f, 0f, (i % 3) * 9f - 9f), i * 50f);
                Banner(far, new Vector3(i * 5f - 12f, 0f, (i % 2) * 14f - 7f), i % 2 == 0 ? "PandavaBlue" : "Maroon", 7f);
            }
            Gen.Prim(PrimitiveType.Sphere, "Flash", far, new Vector3(0f, 4f, 0f), Vector3.one * 2.5f, "OpenGold");

            // Battlefield litter, kept off the road. Fixed seed so every rebuild gives the same field.
            var random = new System.Random(1313);
            for (int i = 0; i < 46; i++)
            {
                float x = (float)(random.NextDouble() * 170.0 - 85.0);
                float z = (float)(random.NextDouble() * 285.0);
                if (Mathf.Abs(x) < 9f) x += x < 0f ? -12f : 12f;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(-62f, 170f)) < 24f) continue;
                var p = new Vector3(x, 0f, z);
                switch (i % 4)
                {
                    case 0: BrokenChariot(env, p, i * 37f); break;
                    case 1: Banner(env, p, i % 8 == 1 ? "PandavaBlue" : "Maroon", 4.5f, i * 21f); break;
                    case 2:
                        Gen.Prim(PrimitiveType.Sphere, "Rock", env, p + Vector3.up * 0.2f,
                            new Vector3(1.4f + i % 3, 0.9f, 1.2f + i % 2), "Stone");
                        break;
                    default:
                        Gen.Prim(PrimitiveType.Cube, "Spear", env, p + Vector3.up * 0.9f, new Vector3(0.05f, 2.2f, 0.05f),
                            "WoodDark", new Vector3(18f + i % 20, i * 40f, 0f));
                        break;
                }
            }

            var story = Group("Story");
            var spawn = Gen.Go("PlayerSpawn", story, new Vector3(-2.5f, 0.1f, -20f));
            var chariot = PlaceChariot(new Vector3(1.5f, 0.1f, -18f), 0f);
            MakeCheckpoint(story, "standard1", new Vector3(7f, 0f, 100f), Quaternion.identity, false);
            MakeCheckpoint(story, "standard2", new Vector3(7f, 0f, 200f), Quaternion.identity, false);

            // Wounded Pandava soldiers beside wrecks, off the road.
            Vector3[] woundedSpots = { new(-30f, 0f, 60f), new(35f, 0f, 140f), new(-28f, 0f, 215f) };
            var wounded = new Interactable[woundedSpots.Length];
            for (int i = 0; i < woundedSpots.Length; i++)
            {
                var go = Gen.Go("Wounded_" + (i + 1), story, woundedSpots[i], new Vector3(0f, i * 70f, 0f));
                // The rig animates its own joints, so the lying pose is applied to a holder above it.
                var holder = Gen.Go("Lying", go.transform, new Vector3(0f, 0.3f, 0f), new Vector3(-82f, 0f, 0f));
                PrefabFactory.BuildHumanoid(holder.transform, PrefabFactory.PandavaSoldier);
                var interactable = go.AddComponent<Interactable>();
                interactable.promptKey = "prompt.rescue";
                interactable.subjectKey = "name.wounded";
                interactable.idleDialogueId = "idle.wounded";
                interactable.radius = 3.2f;
                var label = go.AddComponent<WorldLabel>();
                label.text = "Wounded soldier";
                label.style = WorldLabelStyle.Name;
                label.height = 1.6f;
                label.maxDistance = 45f;
                BrokenChariot(story, woundedSpots[i] + new Vector3(3f, 0f, 1.5f), i * 80f);
                Banner(story, woundedSpots[i] + new Vector3(-2f, 0f, 2f), "PandavaBlue", 5f);
                wounded[i] = interactable;
            }

            // Fallen banners to raise.
            Vector3[] bannerSpots = { new(25f, 1.2f, 40f), new(-42f, 1.2f, 120f), new(46f, 1.2f, 250f) };
            for (int i = 0; i < bannerSpots.Length; i++)
            {
                var go = Gen.Go("FallenBanner_" + (i + 1), story, bannerSpots[i]);
                var collectible = go.AddComponent<Collectible>();
                collectible.flag = "banner." + (i + 1);
                collectible.dialogueId = "";
                collectible.honour = 10;
                collectible.toastKey = "toast.banner";
                collectible.radius = 2.4f;
                var visual = Gen.Go("Visual", go.transform, Vector3.zero);
                Gen.Prim(PrimitiveType.Cylinder, "Pole", visual.transform, Vector3.zero, new Vector3(0.07f, 1f, 0.07f), "WoodDark");
                Gen.Prim(PrimitiveType.Cube, "Flag", visual.transform, new Vector3(0f, 0.55f, 0.5f), new Vector3(0.04f, 0.7f, 1f), "Saffron");
                Gen.Prim(PrimitiveType.Sphere, "Glint", visual.transform, new Vector3(0f, 1.1f, 0f), Vector3.one * 0.2f, "OpenGold");
                collectible.visual = visual.transform;
            }

            var vantage = Gen.Go("Vantage", story, new Vector3(-62f, 2f, 170f));

            // The outer gate: a barricade across the breach in the outer wall.
            var gate = Breakable(story, "OuterGate", new Vector3(0f, 0f, 300f), 0f, 320f, Team.Kaurava,
                new Vector3(0f, 2.2f, 0f), new Vector3(VyuhaLayout.EntranceWidth + 0.6f, 4.4f, 1.6f), false, out var gateVisual);
            Gen.Prim(PrimitiveType.Cube, "Barricade", gateVisual, new Vector3(0f, 2.2f, 0f), new Vector3(VyuhaLayout.EntranceWidth, 4.4f, 0.9f), "WoodDark");
            for (int i = 0; i < 5; i++)
                Gen.Prim(PrimitiveType.Cube, "Spike", gateVisual, new Vector3(-4f + i * 2f, 2.2f, -0.9f), new Vector3(0.14f, 0.14f, 1.8f), "Iron", new Vector3(-20f, 0f, 0f));
            Gen.Prim(PrimitiveType.Cube, "Crest", gateVisual, new Vector3(0f, 3.4f, -0.5f), new Vector3(2.4f, 1.2f, 0.1f), "LockedRed");
            var breach = Gen.Go("BreachZone", story, new Vector3(0f, 0f, 309f));

            SkirmishGroup Skirmish(string name, Vector3 centre, params EnemyGroup[] groups) => new SkirmishGroup
            {
                centre = Gen.Go(name, story, centre).transform, groups = groups
            };

            var director = Gen.Go("Act2Director", null, Vector3.zero).AddComponent<Act2FieldDirector>();
            director.defaultSpawn = spawn.transform;
            director.mood = MusicMood.War;
            director.daivaAct = DaivaAct.Field;
            director.nextScene = "Act3_Vyuha";
            director.chariot = chariot;
            director.outerGate = gate;
            director.breachZone = breach.transform;
            director.wounded = wounded;
            director.vantage = vantage.transform;
            director.skirmishes = new[]
            {
                Skirmish("Skirmish_1", new Vector3(0f, 0f, 70f), G(DataFactory.Footman, 4)),
                Skirmish("Skirmish_2", new Vector3(-10f, 0f, 150f), G(DataFactory.Footman, 3), G(DataFactory.Archer, 2)),
                Skirmish("Skirmish_3", new Vector3(8f, 0f, 230f), G(DataFactory.Footman, 3), G(DataFactory.Heavy, 1), G(DataFactory.Archer, 2)),
                Skirmish("GateGuard", new Vector3(0f, 0f, 284f), G(DataFactory.Archer, 3), G(DataFactory.Footman, 3))
            };
            SaveScene("Act2_Field");
        }

        // ---- Act 3: inside the Chakravyuha ----

        static void BuildVyuha()
        {
            NewScene(Dust);
            var env = Group("Environment");
            Ground(env, Vector3.zero, new Vector2(240f, 240f), "GroundVyuha");
            Gen.MeshObject("OuterWall", env, "Wall_Outer", "WallMaroon", true);
            // The breach behind the hero is held by the press of soldiers until Jayadratha seals it for good.
            Vector3 breachPoint = Gen.Polar(VyuhaLayout.EntranceAngle, VyuhaLayout.OuterRadius);
            Boundary(env, breachPoint + Gen.Polar(VyuhaLayout.EntranceAngle, 1.6f) + Vector3.up * 3f, new Vector3(14f, 8f, 1f));
            Gen.Prim(PrimitiveType.Cylinder, "Dais", env, new Vector3(0f, 0.25f, 0f), new Vector3(5f, 0.25f, 5f), "Stone");
            Banner(env, Vector3.zero, "Maroon", 12f);

            var story = Group("Story");
            var spawn = Gen.Go("PlayerSpawn", story, Gen.Polar(VyuhaLayout.EntranceAngle, VyuhaLayout.OuterRadius - 5f, 0.1f));
            spawn.transform.rotation = Quaternion.LookRotation(-Gen.Polar(VyuhaLayout.EntranceAngle, 1f));

            var seal = Gen.Go("BreachSeal", story, breachPoint);
            seal.transform.rotation = Quaternion.LookRotation(-Gen.Polar(VyuhaLayout.EntranceAngle, 1f));
            Gen.Prim(PrimitiveType.Cube, "ShieldWall", seal.transform, new Vector3(0f, 2.2f, 0f), new Vector3(VyuhaLayout.EntranceWidth + 0.4f, 4.4f, 1f), "LockedRed");
            for (int i = 0; i < 5; i++)
                Gen.Prim(PrimitiveType.Cylinder, "Shield", seal.transform, new Vector3(-4f + i * 2f, 1.3f, 0.6f), new Vector3(1.5f, 0.05f, 1.5f), "ShellBronze", new Vector3(90f, 0f, 0f));
            var jayadratha = Gen.Go("Jayadratha", seal.transform, new Vector3(0f, 0f, 2.6f));
            PrefabFactory.BuildHumanoid(jayadratha.transform, Look.Of("Purple", "Iron", "Gold", true).With(sword: true, shield: true, scale: 1.2f));
            var jayadrathaLabel = jayadratha.AddComponent<WorldLabel>();
            jayadrathaLabel.text = "Jayadratha";
            jayadrathaLabel.style = WorldLabelStyle.Enemy;
            jayadrathaLabel.height = 2.9f;
            jayadrathaLabel.maxDistance = 80f;
            seal.SetActive(false);
            var breachView = Gen.Go("BreachView", story, breachPoint + new Vector3(7f, 3.2f, 17f));

            var rings = new ChakravyuhaRing[VyuhaLayout.Radii.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                float radius = VyuhaLayout.Radii[i], angle = VyuhaLayout.GateAngles[i];
                Vector3 outward = Gen.Polar(angle, 1f);
                Vector3 gatePoint = outward * radius;
                Quaternion inwardFacing = Quaternion.LookRotation(-outward);

                var ringGo = Gen.Go("Ring_" + (i + 1), story, Vector3.zero);
                Gen.MeshObject("Wall", ringGo.transform, $"Wall_{i + 1}", "WallMaroon", true);
                var shell = Gen.MeshObject("Shell", ringGo.transform, $"Shell_{i + 1}", "ShellBronze", false);

                var door = Gen.Go("Door", ringGo.transform, gatePoint);
                door.transform.rotation = inwardFacing;
                var doorCollider = door.AddComponent<BoxCollider>();
                doorCollider.center = new Vector3(0f, 2.2f, 0f);
                doorCollider.size = new Vector3(VyuhaLayout.GateWidth + 1f, 4.4f, 1.8f);

                var locked = Gen.Go("Locked", ringGo.transform, gatePoint);
                locked.transform.rotation = inwardFacing;
                Gen.Prim(PrimitiveType.Cube, "ShieldWall", locked.transform, new Vector3(0f, 1.9f, 0f), new Vector3(VyuhaLayout.GateWidth, 3.8f, 0.9f), "LockedRed");

                var open = Gen.Go("Open", ringGo.transform, gatePoint);
                open.transform.rotation = inwardFacing;
                Gen.Prim(PrimitiveType.Cube, "PostL", open.transform, new Vector3(-3.4f, 2.7f, 0f), new Vector3(0.45f, 5.4f, 0.45f), "OpenGold");
                Gen.Prim(PrimitiveType.Cube, "PostR", open.transform, new Vector3(3.4f, 2.7f, 0f), new Vector3(0.45f, 5.4f, 0.45f), "OpenGold");
                Gen.Prim(PrimitiveType.Cube, "Lintel", open.transform, new Vector3(0f, 5.4f, 0f), new Vector3(7.3f, 0.4f, 0.45f), "OpenGold");
                var glow = Gen.Go("Glow", open.transform, new Vector3(0f, 3f, -1.5f)).AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.82f, 0.4f);
                glow.range = 12f;
                glow.intensity = 4f;
                glow.shadows = LightShadows.None;
                open.SetActive(false);

                var marker = Gen.Go("GateMarker", ringGo.transform, gatePoint + Vector3.up * 1.2f);
                Banner(ringGo.transform, Gen.Polar(angle + VyuhaLayout.GateArc(i) * 1.4f, radius + 2.4f), "Maroon", 7f);
                Banner(ringGo.transform, Gen.Polar(angle - VyuhaLayout.GateArc(i) * 1.4f, radius + 2.4f), "Maroon", 7f);

                var ring = ringGo.AddComponent<ChakravyuhaRing>();
                ring.ringIndex = i + 1;
                ring.radius = radius;
                ring.gateAngle = angle;
                ring.rotatingShell = shell.transform;
                ring.shellGapAngle = VyuhaLayout.ShellGapAngle(i);
                ring.gapCount = VyuhaLayout.GapCount(i);
                ring.openHalfWindow = VyuhaLayout.OpenHalfWindow(i);
                ring.rotationSpeed = VyuhaLayout.RotationSpeed(i);
                ring.doorCollider = doorCollider;
                ring.lockedVisual = locked;
                ring.openVisual = open;
                ring.gateMarker = marker.transform;
                rings[i] = ring;

                // Checkpoint just inside the gate. Passing gate N puts the hero in ring N + 1.
                if (i < rings.Length - 1)
                    MakeCheckpoint(story, "ring" + (i + 2), outward * (radius - 4.5f), inwardFacing, false);
            }

            RingWave Wave(EnemyDefinition captain, params EnemyGroup[] groups) => new RingWave { captain = captain, groups = groups };

            var director = Gen.Go("Act3Director", null, Vector3.zero).AddComponent<Act3VyuhaDirector>();
            director.defaultSpawn = spawn.transform;
            director.mood = MusicMood.War;
            director.daivaAct = DaivaAct.Vyuha;
            director.nextScene = "Act4_Centre";
            director.rings = rings;
            director.outerRadius = VyuhaLayout.OuterRadius;
            director.entranceAngle = VyuhaLayout.EntranceAngle;
            director.breachSeal = seal;
            director.breachView = breachView.transform;
            director.waves = new[]
            {
                Wave(DataFactory.Heavy, G(DataFactory.Footman, 5), G(DataFactory.Archer, 2)),
                Wave(DataFactory.Elite, G(DataFactory.Footman, 4), G(DataFactory.Archer, 3)),
                Wave(DataFactory.Heavy, G(DataFactory.Footman, 5), G(DataFactory.Heavy, 1), G(DataFactory.Archer, 2)),
                Wave(DataFactory.Elite, G(DataFactory.Footman, 4), G(DataFactory.Elite, 1), G(DataFactory.Archer, 3)),
                Wave(DataFactory.Heavy, G(DataFactory.Footman, 4), G(DataFactory.Heavy, 2), G(DataFactory.Archer, 2)),
                Wave(DataFactory.Lakshmana, G(DataFactory.Elite, 3), G(DataFactory.Archer, 2))
            };
            SaveScene("Act3_Vyuha");
        }

        // ---- Act 4: the centre ----

        static Maharathi BuildMaharathi(Transform parent, string id, string name, float angle, Look look, float health,
            float volleyInterval, float arrowDamage)
        {
            const float ringRadius = 21f;
            Vector3 outward = Gen.Polar(angle, 1f);
            var go = Gen.Go(name, parent, outward * ringRadius);
            go.transform.rotation = Quaternion.LookRotation(-outward);

            var visual = Gen.Go("ChariotVisual", go.transform, Vector3.zero);
            PrefabFactory.BuildChariotVisual(visual.transform, "WoodDark", "Iron", "Maroon", "HorseBrown", out _, out _);
            var block = Gen.Go("Block", visual.transform, Vector3.zero).AddComponent<BoxCollider>();
            block.center = new Vector3(0f, 0.7f, 1.4f);
            block.size = new Vector3(2.3f, 1.4f, 6.2f);

            var figure = Gen.Go("Figure", go.transform, new Vector3(0f, 0.83f, -0.2f));
            look.bow = true;
            look.scale = 1.15f;
            // A warrior with a model in Art/Characters uses it. The others stay as primitives for now.
            var rig = PrefabFactory.BuildCharacter(figure.transform, look, name);

            // Only the root is on the enemy layer: its capsule is what the hero's blows and arrows hit.
            go.layer = Layers.Enemy;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.85f, -0.2f);
            capsule.height = 2.1f;
            capsule.radius = 0.5f;

            var label = go.AddComponent<WorldLabel>();
            label.text = name;
            label.style = WorldLabelStyle.Enemy;
            label.height = 3.8f;
            label.maxDistance = 90f;

            var warrior = go.AddComponent<Maharathi>();
            warrior.id = id;
            warrior.displayName = name;
            warrior.rig = rig;
            warrior.label = label;
            warrior.maxHealth = health;
            warrior.volleyInterval = volleyInterval;
            warrior.arrowDamage = arrowDamage;
            var hp = go.GetComponent<Health>();
            hp.team = Team.Kaurava;
            hp.maxHealth = health;
            return warrior;
        }

        static void BuildCentre()
        {
            NewScene(Dusk);
            var env = Group("Environment");
            Ground(env, Vector3.zero, new Vector2(140f, 140f), "GroundVyuha");
            Gen.MeshObject("ArenaWall", env, "Wall_Arena", "WallMaroon", true);
            Gen.MeshObject("OuterRing", env, "Wall_ArenaOuter", "WallMaroon", false);
            for (int i = 0; i < 12; i++)
                Banner(env, Gen.Polar(i * 30f + 15f, VyuhaLayout.ArenaRadius + 2.2f), "Maroon", 9f);

            var story = Group("Story");
            var spawn = Gen.Go("PlayerSpawn", story, new Vector3(-2.6f, 0.1f, -2f));
            var chariot = PlaceChariot(new Vector3(0f, 0.1f, -2f), 0f);

            var maharathis = Group("Maharathis");
            var drona = BuildMaharathi(maharathis, "drona", "Dronacharya", 90f, Look.Of("White", "White", "Gold", true), 200f, 3f, 9f);
            var karna = BuildMaharathi(maharathis, "karna", "Karna", 270f, Look.Of("Maroon", "Gold", "Gold", true), 200f, 2.8f, 10f);
            var kripa = BuildMaharathi(maharathis, "kripa", "Kripacharya", 30f, Look.Of("White", "Iron", "Iron"), 160f, 3.6f, 8f);
            var ashwatthama = BuildMaharathi(maharathis, "ashwatthama", "Ashwatthama", 150f, Look.Of("Black", "Iron", "LockedRed", true), 160f, 3.4f, 8f);
            var kritavarma = BuildMaharathi(maharathis, "kritavarma", "Kritavarma", 210f, Look.Of("PandavaBlue", "Iron", "Gold"), 160f, 3.6f, 8f);
            var brihadbala = BuildMaharathi(maharathis, "brihadbala", "Brihadbala", 330f, Look.Of("Purple", "Gold", "Gold", true), 160f, 3.6f, 8f);

            // The wheel Abhimanyu lifts when every weapon is gone. The director moves it beside the wreck.
            var wheel = Gen.Go("WheelPickup", story, new Vector3(2.4f, 0f, -2f));
            Gen.Prim(PrimitiveType.Cylinder, "Wheel", wheel.transform, new Vector3(0f, 0.1f, 0f), new Vector3(1.3f, 0.05f, 1.3f), "Wood");
            Gen.Prim(PrimitiveType.Cylinder, "Hub", wheel.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.3f, 0.08f, 0.3f), "OpenGold");
            var wheelPickup = wheel.AddComponent<Interactable>();
            wheelPickup.promptKey = "prompt.wheel";
            wheelPickup.radius = 3f;
            wheelPickup.priority = 3;
            var wheelLabel = wheel.AddComponent<WorldLabel>();
            wheelLabel.text = "Chariot wheel";
            wheelLabel.style = WorldLabelStyle.Lore;
            wheelLabel.height = 1.3f;
            wheelLabel.maxDistance = 60f;
            wheel.SetActive(false);

            var director = Gen.Go("Act4Director", null, Vector3.zero).AddComponent<Act4CentreDirector>();
            director.defaultSpawn = spawn.transform;
            director.mood = MusicMood.War;
            director.daivaAct = DaivaAct.None;
            director.nextScene = "";
            director.chariot = chariot;
            director.drona = drona;
            director.karna = karna;
            director.kripa = kripa;
            director.ashwatthama = ashwatthama;
            director.kritavarma = kritavarma;
            director.brihadbala = brihadbala;
            director.dushasanaSon = DataFactory.DushasanaSon;
            director.soldiers = new[] { G(DataFactory.Footman, 4), G(DataFactory.Archer, 1), G(DataFactory.Heavy, 1) };
            director.wheelPickup = wheelPickup;
            director.arenaRadius = VyuhaLayout.ArenaRadius;
            SaveScene("Act4_Centre");
        }
    }
}
