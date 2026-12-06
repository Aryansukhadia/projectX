using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Core
{
    /// <summary>
    /// Small explicit service locator. Services are registered by <see cref="GameBootstrap"/> in the Boot scene,
    /// so nothing hides a singleton inside a MonoBehaviour.
    /// </summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> registry = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => registry.Clear();

        public static void Register<T>(T service) where T : class
        {
            registry[typeof(T)] = service ?? throw new ArgumentNullException(nameof(service));
        }

        public static void Unregister<T>(T service) where T : class
        {
            if (registry.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, service))
                registry.Remove(typeof(T));
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (registry.TryGetValue(typeof(T), out var found))
            {
                // A destroyed UnityEngine.Object is still a non-null C# reference.
                if (found is UnityEngine.Object unityObject && unityObject == null)
                {
                    registry.Remove(typeof(T));
                }
                else
                {
                    service = (T)found;
                    return true;
                }
            }
            service = null;
            return false;
        }

        public static T Get<T>() where T : class
        {
            if (TryGet<T>(out var service)) return service;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered. Start from the Boot scene.");
        }

        public static bool Has<T>() where T : class => TryGet<T>(out _);
    }
}
