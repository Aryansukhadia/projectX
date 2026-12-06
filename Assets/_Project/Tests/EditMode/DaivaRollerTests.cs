using System.Collections.Generic;
using NUnit.Framework;
using ProjectX.Daiva;
using UnityEngine;

namespace ProjectX.Tests
{
    public sealed class DaivaRollerTests
    {
        readonly List<DaivaEvent> pool = new();

        [SetUp]
        public void SetUp()
        {
            for (int i = 0; i < 6; i++)
            {
                var evt = ScriptableObject.CreateInstance<DaivaEvent>();
                evt.id = "event" + i;
                evt.weight = 1f + i * 0.5f;
                evt.cooldown = 30f;
                evt.inVyuha = true;
                evt.inField = i % 2 == 0;
                pool.Add(evt);
            }
            pool[5].requiresMounted = true;
            pool[4].minRing = 4;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var evt in pool) Object.DestroyImmediate(evt);
            pool.Clear();
        }

        List<string> Sequence(int seed, int count)
        {
            var roller = new DaivaRoller(seed, pool);
            var query = new DaivaQuery { Act = DaivaAct.Vyuha, Ring = 5, Mounted = false };
            var ids = new List<string>();
            float now = 0f;
            for (int i = 0; i < count; i++)
            {
                now += roller.NextDelay(45f, 90f);
                var evt = roller.Roll(query, now);
                ids.Add(evt != null ? evt.id : "none");
            }
            return ids;
        }

        [Test]
        public void SameSeed_RepeatsTheSequence() =>
            CollectionAssert.AreEqual(Sequence(1234, 20), Sequence(1234, 20));

        [Test]
        public void DifferentSeeds_GiveDifferentSequences() =>
            CollectionAssert.AreNotEqual(Sequence(1234, 20), Sequence(98765, 20));

        [Test]
        public void Conditions_AreRespected()
        {
            var roller = new DaivaRoller(7, pool);
            var query = new DaivaQuery { Act = DaivaAct.Field, Ring = 0, Mounted = false };
            float now = 0f;
            for (int i = 0; i < 60; i++)
            {
                now += 100f;
                var evt = roller.Roll(query, now);
                if (evt == null) continue;
                Assert.IsTrue(evt.inField, $"{evt.id} is not a field event.");
                Assert.IsFalse(evt.requiresMounted, $"{evt.id} needs a chariot.");
            }
        }

        [Test]
        public void RingLimits_ApplyInsideTheFormation()
        {
            var roller = new DaivaRoller(11, pool);
            var query = new DaivaQuery { Act = DaivaAct.Vyuha, Ring = 2, Mounted = false };
            float now = 0f;
            for (int i = 0; i < 60; i++)
            {
                now += 100f;
                var evt = roller.Roll(query, now);
                if (evt != null) Assert.LessOrEqual(evt.minRing, 2, $"{evt.id} belongs to a deeper ring.");
            }
        }

        [Test]
        public void NeverRepeatsBackToBack_WhenAnotherEventIsAvailable()
        {
            var roller = new DaivaRoller(99, pool);
            var query = new DaivaQuery { Act = DaivaAct.Vyuha, Ring = 6, Mounted = true };
            DaivaEvent last = null;
            float now = 0f;
            for (int i = 0; i < 80; i++)
            {
                now += 200f;
                var evt = roller.Roll(query, now);
                Assert.IsNotNull(evt);
                Assert.AreNotSame(last, evt);
                last = evt;
            }
        }

        [Test]
        public void Cooldown_BlocksAnEventUntilItExpires()
        {
            var only = new List<DaivaEvent> { pool[0] };
            var roller = new DaivaRoller(5, only);
            var query = new DaivaQuery { Act = DaivaAct.Vyuha, Ring = 1 };
            Assert.IsNotNull(roller.Roll(query, 0f));
            Assert.IsNull(roller.Roll(query, 10f), "Still cooling down.");
            Assert.IsNotNull(roller.Roll(query, 31f));
        }
    }
}
