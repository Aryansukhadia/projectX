using System;
using System.Collections;
using System.Collections.Generic;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.World;
using UnityEngine;

namespace ProjectX.Story
{
    [Serializable]
    public class RingWave
    {
        public EnemyGroup[] groups;
        public EnemyDefinition captain;
    }

    /// <summary>
    /// Act 3, inside the Chakravyuha. Six rotating gates stand between the breach and the centre. In each
    /// ring the hero must bring down the ring captain to unlock the gate, then pass when the gates align.
    /// Ring 7 is the centre and belongs to Act 4.
    /// </summary>
    public sealed class Act3VyuhaDirector : ActDirector
    {
        const int RingCount = 7;

        public ChakravyuhaRing[] rings;
        public float outerRadius = 84f;
        public float entranceAngle = 270f;
        public RingWave[] waves;
        public GameObject breachSeal;
        public Transform breachView;

        readonly List<EnemyAI> ringEnemies = new();
        EnemyAI captain;
        int currentRing = 1;

        public override int RingIndex => currentRing;
        public override EnemyAI CurrentCaptain => captain != null && !captain.Health.IsDead ? captain : null;

        protected override IEnumerator RunAct()
        {
            int gateCount = Mathf.Min(rings.Length, waves.Length);
            // A save made after the last gate starts past the loop and goes straight on to the centre.
            int startRing = Mathf.Clamp(StartRing(), 1, gateCount + 1);
            if (breachSeal != null) breachSeal.SetActive(Flag("act3.jayadratha"));

            // Gates behind a respawned hero are already open.
            for (int r = 1; r < startRing; r++) rings[r - 1].Unlock();

            if (!Flag("act3.intro"))
            {
                yield return Say("act3.intro");
                SetFlag("act3.intro");
            }

            for (int ring = startRing; ring <= gateCount; ring++)
            {
                currentRing = ring;
                var gate = rings[ring - 1];
                foreach (var other in rings) other.IsCurrent = other == gate;
                EventBus.Publish(new RingChanged { Ring = ring, RingCount = RingCount });

                SpawnWave(ring);

                if (captain != null)
                {
                    if (captain.Definition.named && !Flag("act3.lakshmana"))
                    {
                        Objective("obj.act3.named", captain.transform, captain.Definition.displayName);
                        while (!captain.Health.IsDead && !IsNear(captain.transform.position, 14f)) yield return null;
                        if (!captain.Health.IsDead) yield return Say("act3.lakshmana");
                        SetFlag("act3.lakshmana");
                    }
                    if (captain.Definition.named)
                        Objective("obj.act3.named", captain.transform, captain.Definition.displayName);
                    else
                        Objective("obj.act3.captain", captain.transform, ring);
                    while (!captain.Health.IsDead) yield return null;
                    if (captain.Definition.named) Narrate("act3.lakshmana.fallen");
                }

                gate.Unlock();
                Audio.Play(Sfx.Drum);
                Objective("obj.act3.gate", gate.gateMarker != null ? gate.gateMarker : gate.transform);
                if (ring == startRing) Toast("lesson.gate.align", 9f);
                while (PolarRadius(Player.transform.position) > gate.radius - 1.5f) yield return null;

                // Through. Leave the old ring behind and bank the progress.
                DismissRing();
                Player.Health.Heal(Player.Health.Max * 0.3f);
                Player.Stamina.Refill();
                Game.AddHonour(20);
                Save.SetCheckpoint(SceneName, "ring" + (ring + 1));
                Audio.Play(Sfx.Bell, 0.7f);
                Toast("toast.ring.cleared", 4f, ring, RingCount - 1);

                if (ring == 1 && !Flag("act3.jayadratha")) yield return JayadrathaCutscene();
            }

            foreach (var other in rings) other.IsCurrent = false;
            currentRing = RingCount;
            EventBus.Publish(new RingChanged { Ring = RingCount, RingCount = RingCount });
            Objectives.Clear();
            yield return Say("act3.centre");
            Game.GoToScene(nextScene);
        }

        /// <summary>Ring the hero respawns in, read from a checkpoint id such as "ring3".</summary>
        int StartRing()
        {
            string id = Save.Data.sceneName == SceneName ? Save.Data.checkpointId : "";
            if (!string.IsNullOrEmpty(id) && id.StartsWith("ring", StringComparison.Ordinal) &&
                int.TryParse(id.Substring(4), out int ring))
                return ring;
            return 1;
        }

        // ---- ring geometry ----

        float OuterRadiusOf(int ring) => ring <= 1 ? outerRadius : rings[ring - 2].radius;
        float InnerRadiusOf(int ring) => rings[ring - 1].radius;
        float EntryAngleOf(int ring) => ring <= 1 ? entranceAngle : rings[ring - 2].gateAngle;

        /// <summary>Signed sweep in degrees from where the hero enters a ring to its gate.</summary>
        float SweepOf(int ring, float midRadius)
        {
            float sweep = Mathf.DeltaAngle(EntryAngleOf(ring), rings[ring - 1].gateAngle);
            // Entry and gate nearly in line: still spread the wave along the corridor.
            if (Mathf.Abs(sweep) < 8f) sweep = 24f / midRadius * Mathf.Rad2Deg;
            return sweep;
        }

        void SpawnWave(int ring)
        {
            ringEnemies.Clear();
            captain = null;
            var wave = waves[ring - 1];
            float outer = OuterRadiusOf(ring), inner = InnerRadiusOf(ring);
            float mid = (outer + inner) * 0.5f;
            float half = Mathf.Max(0.5f, (outer - inner) * 0.5f - 2.5f);
            float entry = EntryAngleOf(ring);
            float sweep = SweepOf(ring, mid);

            int total = 0;
            if (wave.groups != null)
                foreach (var group in wave.groups) total += group.count;

            if (wave.groups != null)
            {
                var spawned = Spawner.SpawnGroup(wave.groups, index =>
                {
                    float t = total <= 1 ? 0.7f : Mathf.Lerp(0.4f, 0.92f, index / (float)(total - 1));
                    float lane = ((index % 3) - 1) * half * 0.65f;
                    return Polar(entry + sweep * t, mid + lane);
                }, Polar(entry, mid));
                ringEnemies.AddRange(spawned);
            }

            if (wave.captain != null)
            {
                // The captain holds the ground just before the gate.
                float back = 5f / mid * Mathf.Rad2Deg * Mathf.Sign(sweep);
                Vector3 position = Polar(entry + sweep - back, mid);
                Vector3 facing = Polar(entry, mid) - position;
                captain = Spawner.Spawn(wave.captain, position, Quaternion.LookRotation(facing), true);
                if (captain != null) ringEnemies.Add(captain);
            }
        }

        void DismissRing()
        {
            foreach (var enemy in ringEnemies)
                if (enemy != null && enemy.isActiveAndEnabled && !enemy.Health.IsDead) enemy.Dismiss();
            ringEnemies.Clear();
            captain = null;
        }

        IEnumerator JayadrathaCutscene()
        {
            if (breachSeal != null) breachSeal.SetActive(true);
            Audio.SetMood(MusicMood.War);
            Vector3 breach = Polar(entranceAngle, outerRadius);
            Vector3 view = breachView != null
                ? breachView.position
                : Polar(entranceAngle, outerRadius - 16f) + Vector3.up * 5f;
            Vector3 lookAt = breach + Vector3.up * 2f;
            Vector3 hero = Player.transform.position;
            Audio.Play(Sfx.Drum);
            yield return Cutscenes.Play(new[]
            {
                new CutsceneShot
                {
                    from = view, to = Vector3.Lerp(view, lookAt, 0.35f), lookAt = lookAt, seconds = 5f,
                    dialogueId = "act3.jayadratha"
                },
                new CutsceneShot
                {
                    from = hero + new Vector3(0f, 9f, 0f) + (breach - hero).normalized * 7f,
                    to = hero + new Vector3(0f, 14f, 0f) + (breach - hero).normalized * 11f,
                    lookAt = hero + Vector3.up, seconds = 4f, dialogueId = "act3.alone"
                }
            });
            SetFlag("act3.jayadratha");
        }

        // ---- fate events stay inside the ring corridor ----

        public override bool TryGetSpawnPoint(float minDistance, float maxDistance, out Vector3 point)
        {
            point = default;
            if (Player == null || currentRing > rings.Length) return false;
            Corridor(out float angle, out float radius);
            float arc = UnityEngine.Random.Range(minDistance, maxDistance) / radius * Mathf.Rad2Deg;
            if (UnityEngine.Random.value < 0.5f) arc = -arc;
            point = Polar(angle + arc, radius);
            point.y = Player.transform.position.y;
            return true;
        }

        public override bool TryGetCrossingPath(out Vector3 from, out Vector3 to)
        {
            from = to = default;
            if (Player == null || currentRing > rings.Length) return false;
            Corridor(out float angle, out float radius);
            // A short chord through the hero's position stays between the two walls.
            float arc = Mathf.Min(24f / radius * Mathf.Rad2Deg, 32f);
            if (UnityEngine.Random.value < 0.5f) arc = -arc;
            from = Polar(angle + arc, radius);
            to = Polar(angle - arc, radius);
            from.y = to.y = Player.transform.position.y;
            return true;
        }

        void Corridor(out float angle, out float radius)
        {
            Vector3 position = Player.transform.position;
            float outer = OuterRadiusOf(currentRing), inner = InnerRadiusOf(currentRing);
            angle = PolarAngle(position);
            radius = Mathf.Clamp(PolarRadius(position), inner + 3f, outer - 3f);
        }
    }
}
