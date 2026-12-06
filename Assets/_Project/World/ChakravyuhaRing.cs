using System.Collections.Generic;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.World
{
    /// <summary>
    /// One gate of the formation. The static wall has a fixed gap. A shell of shields turns in front of it,
    /// and the way is clear only while one of the shell's gaps lines up with the gate.
    /// The shell is visual only: a door collider is switched on and off, so nothing ever pushes the hero.
    /// </summary>
    public sealed class ChakravyuhaRing : MonoBehaviour
    {
        static readonly List<ChakravyuhaRing> All = new();

        [Tooltip("1 is the outermost gate.")]
        public int ringIndex;
        [Tooltip("Radius of the static wall.")]
        public float radius;
        [Tooltip("Degrees. Where the static gate gap is.")]
        public float gateAngle;
        [Tooltip("Visual only. Turned with Quaternion.Euler(0, -shellAngle, 0).")]
        public Transform rotatingShell;
        [Tooltip("Angle of the first gap when the shell has not turned.")]
        public float shellGapAngle;
        [Tooltip("Gaps are evenly spaced around the shell.")]
        public int gapCount = 1;
        [Tooltip("Degrees of misalignment that still count as open.")]
        public float openHalfWindow = 3f;
        [Tooltip("Degrees per second. The sign sets the direction.")]
        public float rotationSpeed = 2f;
        [Tooltip("Blocks the gap. Disabled only while open.")]
        public Collider doorCollider;
        [Tooltip("Shown until the ring is unlocked.")]
        public GameObject lockedVisual;
        [Tooltip("Shown while the gate is open.")]
        public GameObject openVisual;
        [Tooltip("Objective marker target.")]
        public Transform gateMarker;

        float shellAngle, surgeMultiplier = 1f, surgeUntil;

        public bool Unlocked { get; private set; }
        public bool IsOpen { get; private set; }

        /// <summary>True for the ring the hero is fighting in. Only that ring sounds the conch.</summary>
        public bool IsCurrent { get; set; }

        /// <summary>The ring marked as current, or null.</summary>
        public static ChakravyuhaRing Current
        {
            get
            {
                foreach (var ring in All)
                    if (ring != null && ring.IsCurrent) return ring;
                return null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        float Spacing => 360f / Mathf.Max(1, gapCount);
        float Speed => rotationSpeed * (Time.time < surgeUntil ? surgeMultiplier : 1f);

        /// <summary>How far the gate is from the nearest shell gap, measured back along the shell's turn.</summary>
        float Offset => Mathf.Repeat(gateAngle - shellGapAngle - shellAngle, Spacing);

        /// <summary>Seconds until the gate lines up. 0 while open.</summary>
        public float SecondsUntilOpen
        {
            get
            {
                if (IsOpen) return 0f;
                float offset = Offset, spacing = Spacing;
                if (Mathf.Min(offset, spacing - offset) <= openHalfWindow) return 0f;
                float speed = Speed;
                if (Mathf.Abs(speed) < 0.0001f) return float.PositiveInfinity;
                // A shell turning the positive way closes the offset. The other way it grows to the next gap.
                float degrees = speed > 0f ? offset - openHalfWindow : spacing - offset - openHalfWindow;
                return Mathf.Max(0f, degrees) / Mathf.Abs(speed);
            }
        }

        void OnEnable()
        {
            All.Add(this);
            EventBus.Subscribe<RingRotationSurge>(OnSurge);
        }

        void OnDisable()
        {
            All.Remove(this);
            EventBus.Unsubscribe<RingRotationSurge>(OnSurge);
        }

        void Start() => ApplyState();

        void OnSurge(RingRotationSurge surge)
        {
            surgeMultiplier = surge.Multiplier;
            surgeUntil = Time.time + surge.Duration;
        }

        public void Unlock()
        {
            if (Unlocked) return;
            Unlocked = true;
            Refresh();
        }

        void Update()
        {
            shellAngle = Mathf.Repeat(shellAngle + Speed * Time.deltaTime, 360f);
            if (rotatingShell != null) rotatingShell.localRotation = Quaternion.Euler(0f, -shellAngle, 0f);
            Refresh();
        }

        void Refresh()
        {
            float offset = Offset;
            bool aligned = Mathf.Min(offset, Spacing - offset) <= openHalfWindow;
            bool open = Unlocked && aligned;
            if (open == IsOpen)
            {
                if (lockedVisual != null && lockedVisual.activeSelf == Unlocked) ApplyState();
                return;
            }
            IsOpen = open;
            ApplyState();
            if (!open || !IsCurrent) return;

            Vector3 position = gateMarker != null ? gateMarker.position : transform.position;
            if (Services.TryGet<AudioService>(out var audio)) audio.Play(Sfx.Conch, 0.9f);
            EventBus.Publish(new ConchBlast { Position = position, RingIndex = ringIndex });
        }

        void ApplyState()
        {
            if (doorCollider != null) doorCollider.enabled = !IsOpen;
            if (lockedVisual != null) lockedVisual.SetActive(!Unlocked);
            if (openVisual != null) openVisual.SetActive(IsOpen);
        }
    }
}
