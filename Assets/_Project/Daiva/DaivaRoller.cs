using System;
using System.Collections.Generic;

namespace ProjectX.Daiva
{
    /// <summary>
    /// Picks fate events. Pure C# and seeded, so a run can be replayed: the same seed and the same
    /// queries give the same sequence.
    /// </summary>
    public sealed class DaivaRoller
    {
        readonly Random random;
        readonly IReadOnlyList<DaivaEvent> pool;
        readonly Dictionary<DaivaEvent, float> lastFired = new();
        readonly List<DaivaEvent> candidates = new();
        DaivaEvent previous;

        public DaivaRoller(int seed, IReadOnlyList<DaivaEvent> pool)
        {
            random = new Random(seed);
            this.pool = pool ?? Array.Empty<DaivaEvent>();
        }

        public float NextDelay(float min, float max)
        {
            if (max < min) max = min;
            return min + (float)random.NextDouble() * (max - min);
        }

        /// <summary>
        /// Weighted pick among the events that match and are off cooldown. Returns null if none can strike.
        /// </summary>
        public DaivaEvent Roll(in DaivaQuery query, float now)
        {
            // Always draw, so the sequence stays in step even when nothing is eligible.
            double draw = random.NextDouble();

            candidates.Clear();
            foreach (var evt in pool)
            {
                if (evt == null || evt.weight <= 0f || !evt.Matches(query)) continue;
                if (lastFired.TryGetValue(evt, out float fired) && now - fired < evt.cooldown) continue;
                candidates.Add(evt);
            }
            // Never the same event twice in a row when there is a choice.
            if (candidates.Count > 1) candidates.Remove(previous);
            if (candidates.Count == 0) return null;

            float total = 0f;
            foreach (var evt in candidates) total += evt.weight;
            float target = (float)draw * total;
            DaivaEvent picked = candidates[candidates.Count - 1];
            foreach (var evt in candidates)
            {
                target -= evt.weight;
                if (target < 0f)
                {
                    picked = evt;
                    break;
                }
            }

            lastFired[picked] = now;
            previous = picked;
            return picked;
        }
    }
}
