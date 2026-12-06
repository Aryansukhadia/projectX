using System;
using System.Collections;
using ProjectX.Characters;
using ProjectX.Core;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>
    /// Act 1, the Pandava camp at dawn. A small open area that teaches every control through the people
    /// in it: Yudhishthira gives the mission, Bhima teaches close combat, Sumitra the chariot.
    /// </summary>
    public sealed class Act1CampDirector : ActDirector
    {
        public Interactable yudhishthira, bhima, sumitra, uttara;
        public Destructible[] dummies;
        public Destructible[] targets;
        public Transform targetsMarker;
        public ChariotController chariot;
        public Transform[] flagGates;
        public GameObject campGateBarrier;
        public Transform exitZone;

        bool uttaraBusy;

        protected override IEnumerator RunAct()
        {
            if (campGateBarrier != null) campGateBarrier.SetActive(true);
            if (uttara != null) uttara.Interacted += _ => StartCoroutine(UttaraRoutine());

            if (!Flag("act1.intro"))
            {
                yield return Say("act1.intro");
                SetFlag("act1.intro");
                Toast("lesson.move", 9f, Hint(GameButton.Sprint), Hint(GameButton.Jump));
            }

            if (!Flag("act1.mission"))
            {
                Objective("obj.act1.yudhishthira", yudhishthira.transform);
                yield return WaitForInteract(yudhishthira);
                yield return Say("act1.mission");
                SetFlag("act1.mission");
            }

            if (!Flag("act1.melee")) yield return MeleeLesson();
            if (!Flag("act1.bow")) yield return BowLesson();
            if (!Flag("act1.chariot")) yield return ChariotLesson();

            if (!Flag("act1.ready"))
            {
                Objective("obj.act1.return", yudhishthira.transform);
                yield return WaitForInteract(yudhishthira);
                yield return Say("act1.blessing");
                SetFlag("act1.ready");
            }

            if (campGateBarrier != null) campGateBarrier.SetActive(false);
            Objective("obj.act1.rideout", exitZone);
            Toast("lesson.rideout", 7f, Hint(GameButton.Interact));
            yield return WaitUntilNear(exitZone, 7f);
            Game.GoToScene(nextScene);
        }

        IEnumerator MeleeLesson()
        {
            Objective("obj.act1.bhima", bhima.transform);
            yield return WaitForInteract(bhima);
            yield return Say("act1.bhima.intro");

            foreach (var dummy in dummies)
                if (dummy != null && dummy.IsBroken) dummy.Restore();
            Toast("lesson.melee", 9f, Hint(GameButton.Attack));
            while (true)
            {
                int left = CountStanding(dummies);
                if (left == 0) break;
                Objective("obj.act1.dummies", NearestStanding(dummies), dummies.Length - left, dummies.Length);
                yield return null;
            }

            Objective("obj.act1.block");
            Toast("lesson.block", 8f, Hint(GameButton.Block));
            float held = 0f;
            while (held < 1f)
            {
                if (Player.Combat.IsBlocking) held += Time.deltaTime;
                yield return null;
            }

            Objective("obj.act1.dodge");
            Toast("lesson.dodge", 8f, Hint(GameButton.Dodge));
            bool rolled = false;
            Action onDodge = () => rolled = true;
            Player.Motor.Dodged += onDodge;
            while (!rolled) yield return null;
            Player.Motor.Dodged -= onDodge;

            yield return Say("act1.bhima.done");
            SetFlag("act1.melee");
        }

        IEnumerator BowLesson()
        {
            foreach (var target in targets)
                if (target != null && target.IsBroken) target.Restore();
            Toast("lesson.bow", 11f, Hint(GameButton.Aim), Hint(GameButton.Attack));
            while (true)
            {
                int left = CountStanding(targets);
                if (left == 0) break;
                Objective("obj.act1.targets", targetsMarker, targets.Length - left, targets.Length);
                yield return null;
            }
            yield return Say("act1.bow.done");
            SetFlag("act1.bow");
        }

        IEnumerator ChariotLesson()
        {
            Objective("obj.act1.sumitra", sumitra.transform);
            yield return WaitForInteract(sumitra);
            yield return Say("act1.sumitra.intro");

            Objective("obj.act1.mount", chariot.transform);
            Toast("lesson.mount", 7f, Hint(GameButton.Interact));
            while (!Player.IsMounted) yield return null;

            Toast("lesson.chariot", 10f, Hint(GameButton.Attack));
            for (int i = 0; i < flagGates.Length; i++)
            {
                Objective("obj.act1.flags", flagGates[i], i + 1, flagGates.Length);
                while (Vector3.Distance(Flat(chariot.transform.position), Flat(flagGates[i].position)) > 6f)
                    yield return null;
                Audio.Play(Sfx.Bell, 0.6f);
            }

            yield return Say("act1.sumitra.done");
            SetFlag("act1.chariot");
        }

        IEnumerator UttaraRoutine()
        {
            if (uttaraBusy || Dialogue.IsPlaying) yield break;
            uttaraBusy = true;
            if (!Flag("keepsake.uttara"))
            {
                yield return Say("act1.uttara");
                SetFlag("keepsake.uttara");
                Player.Health.SetMax(Player.Health.Max + 15f, true);
                Game.AddHonour(10);
                Audio.Play(Sfx.Lotus, 0.7f);
                Toast("toast.keepsake", 6f);
            }
            else
            {
                yield return Say("idle.uttara");
            }
            uttaraBusy = false;
        }

        static int CountStanding(Destructible[] items)
        {
            int standing = 0;
            foreach (var item in items)
                if (item != null && !item.IsBroken) standing++;
            return standing;
        }

        Transform NearestStanding(Destructible[] items)
        {
            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (var item in items)
            {
                if (item == null || item.IsBroken) continue;
                float distance = (item.transform.position - Player.transform.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = item.transform;
            }
            return best;
        }

        static Vector3 Flat(Vector3 position) => new Vector3(position.x, 0f, position.z);
    }
}
