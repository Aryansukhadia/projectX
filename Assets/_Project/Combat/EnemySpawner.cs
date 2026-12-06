using System;
using System.Collections.Generic;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Combat
{
    [Serializable]
    public struct EnemyGroup
    {
        public EnemyDefinition definition;
        public int count;
    }

    /// <summary>Spawns and recycles soldiers for one scene.</summary>
    public sealed class EnemySpawner
    {
        readonly Dictionary<EnemyDefinition, ObjectPool<EnemyAI>> pools = new();
        readonly Transform parent;

        public EnemySpawner(Transform parent) => this.parent = parent;

        public EnemyAI Spawn(EnemyDefinition definition, Vector3 position, Quaternion rotation, bool captain = false)
        {
            if (definition == null || definition.prefab == null) return null;
            if (!pools.TryGetValue(definition, out var pool))
            {
                pool = new ObjectPool<EnemyAI>(definition.prefab);
                pools[definition] = pool;
            }
            var enemy = pool.Get(position, rotation);
            enemy.transform.SetParent(parent, true);
            enemy.Spawn(definition, captain, pool.Release);
            return enemy;
        }

        /// <summary>Spawns a group spread around a centre point. Returns what was created.</summary>
        public List<EnemyAI> SpawnGroup(IEnumerable<EnemyGroup> groups, Func<int, Vector3> positionForIndex,
            Vector3 lookAt)
        {
            var spawned = new List<EnemyAI>();
            int index = 0;
            foreach (var group in groups)
            {
                for (int i = 0; i < group.count; i++)
                {
                    Vector3 position = positionForIndex(index++);
                    Vector3 facing = lookAt - position;
                    facing.y = 0f;
                    var rotation = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Quaternion.identity;
                    var enemy = Spawn(group.definition, position, rotation);
                    if (enemy != null) spawned.Add(enemy);
                }
            }
            return spawned;
        }

        public static int AliveCount(List<EnemyAI> enemies)
        {
            int alive = 0;
            foreach (var enemy in enemies)
                if (enemy != null && !enemy.Health.IsDead) alive++;
            return alive;
        }
    }
}
