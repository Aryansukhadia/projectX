using System;
using System.Collections;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.Story
{
    [Serializable]
    public class SkirmishGroup
    {
        public Transform centre;
        public EnemyGroup[] groups;
    }

    /// <summary>
    /// Act 2, the field of Kurukshetra. A chariot ride to the formation with optional things to find on
    /// the way, ending with the charge that breaks the outer gate.
    /// </summary>
    public sealed class Act2FieldDirector : ActDirector
    {
        public ChariotController chariot;
        public Destructible outerGate;
        public Transform breachZone;
        public Interactable[] wounded;
        public Transform vantage;
        public SkirmishGroup[] skirmishes;

        protected override IEnumerator RunAct()
        {
            // Bring the chariot to wherever the hero respawned and start the act already riding.
            if (chariot != null)
            {
                chariot.Teleport(SpawnPoint.position, SpawnPoint.rotation);
                Player.Mount(chariot);
            }

            SpawnSkirmishes();
            SetUpWounded();
            if (vantage != null && !Flag("act2.vantage")) StartCoroutine(VantageRoutine());

            if (!Flag("act2.intro"))
            {
                yield return Say("act2.intro");
                SetFlag("act2.intro");
                Toast("lesson.chariot", 10f, Hint(GameButton.Attack));
            }

            if (!outerGate.IsBroken)
            {
                Objective("obj.act2.drive", outerGate.transform);
                yield return WaitUntilNear(outerGate.transform, 60f);
                Narrate("act2.gate");
                Objective("obj.act2.breakgate", outerGate.transform);
                Toast("lesson.gate", 9f, Hint(GameButton.Attack));
                while (!outerGate.IsBroken) yield return null;
                Game.AddHonour(50);
                Audio.Play(Sfx.Conch);
                Narrate("act2.gate.broken");
            }

            Objective("obj.act2.enter", breachZone);
            yield return WaitUntilNear(breachZone, 7f);
            yield return Say("act2.breach");
            Game.GoToScene(nextScene);
        }

        void SpawnSkirmishes()
        {
            if (skirmishes == null) return;
            foreach (var skirmish in skirmishes)
            {
                if (skirmish == null || skirmish.centre == null || skirmish.groups == null) continue;
                Vector3 centre = skirmish.centre.position;
                Spawner.SpawnGroup(skirmish.groups, index =>
                {
                    // Loose ring around the centre, widening as the group grows.
                    float angle = index * 137.5f * Mathf.Deg2Rad;
                    float radius = 1.5f + 0.9f * index;
                    return centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Mathf.Min(radius, 9f);
                }, Player.transform.position);
            }
        }

        void SetUpWounded()
        {
            if (wounded == null) return;
            for (int i = 0; i < wounded.Length; i++)
            {
                var soldier = wounded[i];
                if (soldier == null) continue;
                string flag = "act2.wounded." + (i + 1);
                if (Flag(flag))
                {
                    soldier.enabled = false;
                    continue;
                }
                soldier.Interacted += _ =>
                {
                    if (Flag(flag)) return;
                    SetFlag(flag);
                    soldier.enabled = false;
                    Game.AddHonour(15);
                    Audio.Play(Sfx.Bell, 0.6f);
                    Narrate("act2.wounded.thanks");
                    Toast("toast.rescued", 4f);
                };
            }
        }

        IEnumerator VantageRoutine()
        {
            yield return WaitUntilNear(vantage, 12f);
            SetFlag("act2.vantage");
            Game.AddHonour(10);
            Narrate("act2.arjuna");
        }
    }
}
