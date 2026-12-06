using System.Collections;
using System.Collections.Generic;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Story
{
    /// <summary>
    /// Act 4, the centre. Six Maharathis surround Abhimanyu and strip him of chariot, bow, shield and sword,
    /// until he fights with a chariot wheel and then bare hands. A phase ends on time or damage dealt, never
    /// on a win: the ending is fixed, and the score is how long and how well the player held.
    /// </summary>
    public sealed class Act4CentreDirector : ActDirector
    {
        const int PhaseCount = 5;

        public ChariotController chariot;
        public Maharathi drona, karna, kripa, ashwatthama, kritavarma, brihadbala;
        public EnemyDefinition dushasanaSon;
        public EnemyGroup[] soldiers;
        public Interactable wheelPickup;
        public float arenaRadius = 26f;
        public float[] phaseSeconds = { 45f, 40f, 40f, 40f, 25f };
        public float[] phaseDamage = { 400f, 300f, 300f, 300f, 0f };

        readonly List<EnemyAI> alive = new();
        readonly List<EnemyDefinition> soldierDeck = new();
        Maharathi[] six;
        float pumpTimer;
        int deckIndex;

        protected override IEnumerator RunAct()
        {
            six = new[] { karna, kripa, ashwatthama, kritavarma, brihadbala, drona };
            BuildSoldierDeck();
            if (wheelPickup != null) wheelPickup.gameObject.SetActive(false);

            int phase = StartPhase();
            ApplyPhaseState(phase);

            if (!Flag("act4.intro"))
            {
                yield return Say("act4.intro");
                SetFlag("act4.intro");
            }

            if (phase <= 1)
            {
                BeginPhase(1);
                if (chariot != null && !chariot.Wrecked && !Player.IsMounted) Player.Mount(chariot);
                Objective("obj.act4.p1");
                Toast("lesson.chariot", 8f, Hint(GameButton.Attack));
                yield return HoldPhase(1);
                yield return LoseChariot();
            }

            if (phase <= 2)
            {
                BeginPhase(2);
                Objective("obj.act4.p2");
                Toast("lesson.bow", 8f, Hint(GameButton.Aim), Hint(GameButton.Attack));
                yield return HoldPhase(2);
                yield return LoseBow();
            }

            if (phase <= 3)
            {
                BeginPhase(3);
                Objective("obj.act4.p3");
                Toast("lesson.block", 7f, Hint(GameButton.Block));
                yield return HoldPhase(3, 0.5f);
                yield return LoseShield();
                yield return HoldPhase(3, 0.5f);
                yield return LoseSword();
            }

            if (phase <= 4)
            {
                BeginPhase(4);
                yield return TakeUpWheel();
                Objective("obj.act4.p4");
                yield return HoldPhase(4);
                yield return LoseWheel();
            }

            BeginPhase(5);
            yield return FinalStand();
            yield return Ending();
        }

        // ---- phase bookkeeping ----

        int StartPhase()
        {
            string id = Save.Data.sceneName == SceneName ? Save.Data.checkpointId : "";
            if (!string.IsNullOrEmpty(id) && id.Length > 1 && id[0] == 'p' && int.TryParse(id.Substring(1), out int phase))
                return Mathf.Clamp(phase, 1, PhaseCount);
            return 1;
        }

        /// <summary>Rebuilds what the hero has already lost when respawning into a later phase.</summary>
        void ApplyPhaseState(int phase)
        {
            var loadout = Player.Loadout;
            if (phase >= 2 && chariot != null) chariot.Wreck();
            if (phase >= 3) loadout.Break(WeaponType.Bow);
            if (phase >= 4)
            {
                loadout.Break(WeaponType.Shield);
                loadout.Break(WeaponType.Sword);
            }
        }

        void BeginPhase(int phase)
        {
            Save.SetCheckpoint(SceneName, "p" + phase);
            EventBus.Publish(new RingChanged { Ring = 7, RingCount = 7 });
            Audio.SetMood(phase >= 5 ? MusicMood.Mourning : MusicMood.War);
            // More of the six join in as the fight goes on.
            int engaged = Mathf.Min(six.Length, 1 + phase);
            for (int i = 0; i < six.Length; i++)
                if (six[i] != null) six[i].Engaged = i < engaged;
        }

        /// <summary>Runs a share of a phase: until its time is up or the damage threshold is met.</summary>
        IEnumerator HoldPhase(int phase, float share = 1f)
        {
            float seconds = phaseSeconds[Mathf.Min(phase - 1, phaseSeconds.Length - 1)] * share;
            float damage = phaseDamage[Mathf.Min(phase - 1, phaseDamage.Length - 1)] * share;
            float startDamage = Player.Combat.DamageDealt;
            float elapsed = 0f;
            while (elapsed < seconds && (damage <= 0f || Player.Combat.DamageDealt - startDamage < damage))
            {
                if (Player.Health.IsDead) yield return WhileDead();
                if (Game.GameplayActive)
                {
                    elapsed += Time.deltaTime;
                    Game.Stats.secondsHeldAtCentre += Time.deltaTime;
                    PumpSoldiers(3 + phase);
                }
                yield return null;
            }
        }

        // ---- soldiers ----

        void BuildSoldierDeck()
        {
            soldierDeck.Clear();
            if (soldiers == null) return;
            foreach (var group in soldiers)
                for (int i = 0; i < group.count; i++)
                    if (group.definition != null) soldierDeck.Add(group.definition);
        }

        /// <summary>Keeps a steady press of soldiers coming in from the edge of the arena.</summary>
        void PumpSoldiers(int target)
        {
            pumpTimer -= Time.deltaTime;
            if (pumpTimer > 0f || soldierDeck.Count == 0) return;
            pumpTimer = 2.2f;
            alive.RemoveAll(enemy => enemy == null || !enemy.isActiveAndEnabled || enemy.Health.IsDead);
            if (alive.Count >= target) return;

            var definition = soldierDeck[deckIndex++ % soldierDeck.Count];
            Vector3 position = EdgePoint(arenaRadius - 3.5f);
            var enemy = Spawner.Spawn(definition, position, Quaternion.LookRotation(-position.normalized));
            if (enemy != null) alive.Add(enemy);
        }

        Vector3 EdgePoint(float radius)
        {
            Vector3 point = Polar(Random.Range(0f, 360f), radius);
            point.y = Player.transform.position.y;
            return point;
        }

        void DismissSoldiers()
        {
            foreach (var enemy in alive)
                if (enemy != null && enemy.isActiveAndEnabled && !enemy.Health.IsDead) enemy.Dismiss();
            alive.Clear();
        }

        // ---- the disarming strikes ----

        /// <summary>One Maharathi's story strike. The hero cannot be hurt while it plays out.</summary>
        IEnumerator Strike(Maharathi warrior, string narrationId, System.Action onImpact)
        {
            if (Player.Health.IsDead) yield return WhileDead();
            Player.Health.Invulnerable = true;
            if (!string.IsNullOrEmpty(narrationId)) Narrate(narrationId);
            Audio.Play(Sfx.Drum);
            if (warrior != null)
            {
                Toast("toast.act4.strike", 3.5f, warrior.displayName);
                yield return StartCoroutine(warrior.ScriptedShot(Player.transform, onImpact));
            }
            else
            {
                yield return new WaitForSeconds(1f);
                onImpact?.Invoke();
            }
            Player.Rig.Flash(new Color(1f, 0.85f, 0.3f), 0.4f);
            yield return new WaitForSeconds(0.8f);
            Player.Health.Invulnerable = false;
        }

        void Mend(float fraction)
        {
            Player.Health.Heal(Player.Health.Max * fraction);
            Player.Stamina.Refill();
        }

        IEnumerator LoseChariot()
        {
            yield return Strike(kripa, "act4.kripa", () =>
            {
                if (chariot != null && chariot.charioteer != null) chariot.charioteer.SetActive(false);
                Audio.Play(Sfx.Hit);
            });
            yield return Strike(ashwatthama, "act4.ashwatthama", () =>
            {
                if (chariot != null) chariot.Wreck();
                else if (Player.IsMounted) Player.Dismount();
                Audio.Play(Sfx.Break);
            });
            Toast("toast.act4.chariot", 5f);
            Mend(0.35f);
        }

        IEnumerator LoseBow()
        {
            Narrate("act4.drona");
            yield return new WaitForSeconds(2.5f);
            yield return Strike(karna, "act4.karna", () =>
            {
                Player.Loadout.Break(WeaponType.Bow);
                Audio.Play(Sfx.Break);
            });
            Toast("toast.act4.bow", 5f);
            Mend(0.35f);
        }

        IEnumerator LoseShield()
        {
            yield return Strike(kritavarma, "act4.kritavarma", () =>
            {
                Player.Loadout.Break(WeaponType.Shield);
                Audio.Play(Sfx.Break);
            });
            Toast("toast.act4.shield", 5f);
        }

        IEnumerator LoseSword()
        {
            yield return Strike(brihadbala, "act4.brihadbala", () =>
            {
                Player.Loadout.Break(WeaponType.Sword);
                Audio.Play(Sfx.Break);
            });
            Toast("toast.act4.sword", 5f);
            Mend(0.35f);
        }

        IEnumerator TakeUpWheel()
        {
            if (wheelPickup == null)
            {
                Player.Loadout.Grant(WeaponType.Wheel);
                yield break;
            }
            // The wheel lies by the wreck, wherever the chariot fell.
            if (chariot != null)
            {
                Vector3 beside = chariot.transform.position + chariot.transform.right * 2.2f;
                beside.y = Player.transform.position.y;
                if (PolarRadius(beside) > arenaRadius - 3f) beside = beside.normalized * (arenaRadius - 3f);
                wheelPickup.transform.position = beside;
            }
            wheelPickup.gameObject.SetActive(true);
            Narrate("act4.wheel");
            Objective("obj.act4.wheel", wheelPickup.transform);

            bool taken = false;
            System.Action<PlayableCharacter> onTaken = _ => taken = true;
            wheelPickup.Interacted += onTaken;
            while (!taken)
            {
                if (Player.Health.IsDead) yield return WhileDead();
                if (Game.GameplayActive)
                {
                    Game.Stats.secondsHeldAtCentre += Time.deltaTime;
                    PumpSoldiers(4);
                }
                yield return null;
            }
            wheelPickup.Interacted -= onTaken;
            wheelPickup.gameObject.SetActive(false);
            Player.Loadout.Grant(WeaponType.Wheel);
            Audio.Play(Sfx.Bell);
            Toast("toast.act4.wheel", 6f, Hint(GameButton.Attack));
        }

        IEnumerator LoseWheel()
        {
            // All six loose together.
            foreach (var warrior in six)
                if (warrior != null && warrior != drona)
                    StartCoroutine(warrior.ScriptedShot(Player.transform, null));
            yield return Strike(drona, "act4.wheel.broken", () =>
            {
                Player.Loadout.Break(WeaponType.Wheel);
                Audio.Play(Sfx.Break);
            });
            Toast("toast.act4.unarmed", 5f);
            Mend(0.25f);
        }

        // ---- the fall ----

        EnemyAI son;

        IEnumerator FinalStand()
        {
            // From here the story decides the ending, not a stray arrow.
            Player.Health.Undying = true;
            foreach (var warrior in six)
                if (warrior != null) warrior.Engaged = false;
            DismissSoldiers();

            if (dushasanaSon != null)
            {
                Vector3 position = EdgePoint(Mathf.Min(arenaRadius - 4f, 12f));
                Vector3 facing = Player.transform.position - position;
                facing.y = 0f;
                son = Spawner.Spawn(dushasanaSon, position, Quaternion.LookRotation(facing));
                if (son != null) son.Health.Undying = true;
            }

            yield return Say("act4.dushasana");
            Objective("obj.act4.p5", son != null ? son.transform : null);

            float seconds = phaseSeconds[Mathf.Min(PhaseCount - 1, phaseSeconds.Length - 1)];
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (Game.GameplayActive)
                {
                    elapsed += Time.deltaTime;
                    Game.Stats.secondsHeldAtCentre += Time.deltaTime;
                }
                if (Player.Health.Current <= 1.5f) break;
                if (son != null && son.Health.Fraction < 0.45f) break;
                yield return null;
            }
        }

        IEnumerator Ending()
        {
            Objectives.Clear();
            Audio.SetMood(MusicMood.Mourning);
            Player.CommandSource = null;
            Player.ControlEnabled = false;
            Player.Health.Invulnerable = true;
            Player.Motor.Halt();

            Vector3 hero = Player.transform.position;
            Vector3 foe = son != null ? son.transform.position : hero + Vector3.forward * 2f;
            Vector3 between = (hero + foe) * 0.5f;
            Vector3 side = Vector3.Cross(Vector3.up, foe - hero).normalized;
            if (side.sqrMagnitude < 0.5f) side = Vector3.right;

            // Both strike, and both fall.
            Audio.Play(Sfx.Hit);
            Player.Rig.PlayDeath();
            if (son != null)
            {
                son.enabled = false;
                son.Health.Invulnerable = true;
                son.rig.Windup = 0f;
                son.rig.PlayDeath();
            }
            yield return Cutscenes.Play(new[]
            {
                new CutsceneShot
                {
                    from = between + side * 6f + Vector3.up * 1.4f, to = between + side * 4.5f + Vector3.up * 1.1f,
                    lookAt = between + Vector3.up * 0.4f, seconds = 5f, dialogueId = "act4.end.fall"
                }
            });

            // Dushasana's son rises first.
            if (son != null)
            {
                son.rig.ResetPose();
                son.rig.Windup = 1f;
            }
            Audio.Play(Sfx.Drum);
            yield return Cutscenes.Play(new[]
            {
                new CutsceneShot
                {
                    from = hero - side * 2.5f + Vector3.up * 0.5f, to = hero - side * 3.2f + Vector3.up * 0.4f,
                    lookAt = foe + Vector3.up * 1.6f, seconds = 4f, dialogueId = "act4.end.rise"
                }
            });

            // The blow is not shown. The camera leaves him to the sky.
            Audio.Play(Sfx.Bell);
            if (son != null) son.rig.Windup = 0f;
            yield return Cutscenes.Play(new[]
            {
                new CutsceneShot
                {
                    from = hero + Vector3.up * 6f - side * 3f, to = hero + Vector3.up * 30f - side * 6f,
                    lookAt = hero, seconds = 9f, dialogueId = "act4.end.epilogue"
                }
            });

            Player.ControlEnabled = false;
            EventBus.Publish(new ScreenTint { Color = Color.white, Seconds = 2f });
            yield return new WaitForSecondsRealtime(2.2f);
            Game.CompleteRun();
            Game.SetMode(GameMode.Results);
        }
    }
}
