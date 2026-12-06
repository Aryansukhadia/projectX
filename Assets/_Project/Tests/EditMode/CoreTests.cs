using System.Collections.Generic;
using NUnit.Framework;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Tests
{
    public sealed class SaveSystemTests
    {
        [Test]
        public void Progress_SurvivesReload()
        {
            var store = new MemorySaveStore();
            var save = new SaveSystem(store);
            save.StartNewRun("day13", "Act1_Camp", 42);
            save.SetFlag("echo.1");
            save.SetFlag("echo.2");
            save.SetCheckpoint("Act3_Vyuha", "ring3");
            save.Data.walkthroughSeen = true;
            save.Save();

            var reloaded = new SaveSystem(store);
            Assert.IsTrue(reloaded.Data.hasRun);
            Assert.AreEqual("Act3_Vyuha", reloaded.Data.sceneName);
            Assert.AreEqual("ring3", reloaded.Data.checkpointId);
            Assert.AreEqual(42, reloaded.Data.runSeed);
            Assert.AreEqual(2, reloaded.CountFlags("echo."));
            Assert.IsTrue(reloaded.Data.walkthroughSeen);
        }

        [Test]
        public void NewRun_ClearsProgress_KeepsSettings()
        {
            var save = new SaveSystem(new MemorySaveStore());
            save.StartNewRun("day13", "Act1_Camp", 1);
            save.SetFlag("act1.mission");
            save.Data.stats.honour = 90;
            save.Data.settings.lookSensitivity = 1.7f;
            save.Data.lampsLit = 3;

            save.StartNewRun("day13", "Act1_Camp", 2);
            Assert.IsFalse(save.HasFlag("act1.mission"));
            Assert.AreEqual(0, save.Data.stats.honour);
            Assert.AreEqual(1.7f, save.Data.settings.lookSensitivity);
            Assert.AreEqual(3, save.Data.lampsLit);
        }

        [Test]
        public void CorruptSave_ResetsInsteadOfThrowing()
        {
            var store = new MemorySaveStore();
            store.Save(SaveSystem.Key, "{ not json");
            SaveSystem save = null;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.DoesNotThrow(() => save = new SaveSystem(store));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            Assert.IsFalse(save.Data.hasRun);
        }
    }

    public sealed class EventBusTests
    {
        [Test]
        public void Publish_ReachesOnlySubscribers()
        {
            int received = 0;
            void Handler(RingChanged e) => received += e.Ring;
            EventBus.Subscribe<RingChanged>(Handler);
            EventBus.Publish(new RingChanged { Ring = 3, RingCount = 7 });
            EventBus.Unsubscribe<RingChanged>(Handler);
            EventBus.Publish(new RingChanged { Ring = 5, RingCount = 7 });
            Assert.AreEqual(3, received);
        }
    }

    public sealed class StaminaTests
    {
        [Test]
        public void Use_FailsWhenEmpty_AndRegensAfterDelay()
        {
            var stamina = new Stamina(50f, 10f);
            Assert.IsTrue(stamina.TryUse(40f));
            Assert.IsFalse(stamina.TryUse(20f));
            stamina.Tick(0.5f);
            Assert.AreEqual(10f, stamina.Current, 0.001f, "No regen during the delay.");
            stamina.Tick(1f);
            stamina.Tick(1f);
            Assert.Greater(stamina.Current, 10f);
        }
    }

    public sealed class HealthTests
    {
        GameObject go;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void Undying_NeverDropsBelowOne()
        {
            go = new GameObject("health");
            var health = go.AddComponent<Health>();
            health.Init(50f);
            health.Undying = true;
            health.TakeDamage(new DamageInfo { Amount = 500f });
            Assert.IsFalse(health.IsDead);
            Assert.AreEqual(1f, health.Current, 0.001f);
        }

        [Test]
        public void Filter_ReducesDamage_AndDeathFiresOnce()
        {
            go = new GameObject("health");
            var health = go.AddComponent<Health>();
            health.Init(30f);
            health.DamageFilter = info => info.Amount * 0.5f;
            int deaths = 0;
            health.Died += _ => deaths++;
            health.TakeDamage(new DamageInfo { Amount = 20f });
            Assert.AreEqual(20f, health.Current, 0.001f);
            health.TakeDamage(new DamageInfo { Amount = 100f });
            health.TakeDamage(new DamageInfo { Amount = 100f });
            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(1, deaths);
        }
    }

    public sealed class WeaponLoadoutTests
    {
        readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        WeaponDefinition Weapon(WeaponType type)
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            weapon.type = type;
            created.Add(weapon);
            return weapon;
        }

        [Test]
        public void LosingWeapons_FallsBackSwordThenWheelThenFists()
        {
            var go = new GameObject("loadout");
            created.Add(go);
            var loadout = go.AddComponent<WeaponLoadout>();
            loadout.Init(new[]
            {
                Weapon(WeaponType.Bow), Weapon(WeaponType.Sword), Weapon(WeaponType.Shield), Weapon(WeaponType.Wheel),
                Weapon(WeaponType.Fists)
            }, null);

            Assert.AreEqual(WeaponType.Sword, loadout.ActiveMelee.type);
            Assert.AreEqual(WeaponState.NotOwned, loadout.StateOf(WeaponType.Wheel), "The wheel is picked up in the finale.");

            loadout.Break(WeaponType.Sword);
            Assert.AreEqual(WeaponType.Fists, loadout.ActiveMelee.type);
            loadout.Grant(WeaponType.Wheel);
            Assert.AreEqual(WeaponType.Wheel, loadout.ActiveMelee.type);
            loadout.Break(WeaponType.Wheel);
            Assert.AreEqual(WeaponType.Fists, loadout.ActiveMelee.type);
            Assert.IsFalse(loadout.Has(WeaponType.Wheel));
        }
    }
}
