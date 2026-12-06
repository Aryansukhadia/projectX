using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectX.Core
{
    /// <summary>
    /// Typed publish/subscribe channel for world events. Shared battle events (conch blasts, rotation surges,
    /// weapon breaks) go through here so a network layer can later mirror them to other fronts.
    /// </summary>
    public static class EventBus
    {
        static class Channel<T>
        {
            public static Action<T> Handlers;
        }

        static readonly List<Action> clearers = new();
        static readonly HashSet<Type> known = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();

        public static void Subscribe<T>(Action<T> handler)
        {
            if (known.Add(typeof(T))) clearers.Add(() => Channel<T>.Handlers = null);
            Channel<T>.Handlers += handler;
        }

        public static void Unsubscribe<T>(Action<T> handler) => Channel<T>.Handlers -= handler;

        public static void Publish<T>(T evt) => Channel<T>.Handlers?.Invoke(evt);

        public static void Clear()
        {
            foreach (var clear in clearers) clear();
        }
    }
}
