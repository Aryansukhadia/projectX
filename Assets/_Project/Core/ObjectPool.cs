using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Core
{
    /// <summary>Prefab pool. Tolerates pooled objects destroyed by a scene change.</summary>
    public sealed class ObjectPool<T> where T : Component
    {
        readonly T prefab;
        readonly Stack<T> free = new();

        public ObjectPool(T prefab) => this.prefab = prefab;

        public T Get(Vector3 position, Quaternion rotation)
        {
            while (free.Count > 0)
            {
                var item = free.Pop();
                if (item == null) continue;
                item.transform.SetPositionAndRotation(position, rotation);
                item.gameObject.SetActive(true);
                return item;
            }
            return Object.Instantiate(prefab, position, rotation);
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            free.Push(item);
        }

        public void Clear() => free.Clear();
    }
}
