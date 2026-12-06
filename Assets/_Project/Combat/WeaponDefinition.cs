using UnityEngine;

namespace ProjectX.Combat
{
    public enum WeaponType { Bow, Sword, Shield, Wheel, Fists }

    public enum WeaponState { NotOwned, Ready, Broken }

    [CreateAssetMenu(menuName = "ProjectX/Weapon", fileName = "Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public WeaponType type;

        [Header("Strike")]
        public float damage = 20f;
        public float heavyMultiplier = 2.2f;
        public float range = 2.2f;
        [Tooltip("Width of the swing in degrees. 360 hits all around.")]
        public float arc = 120f;
        public float lightDuration = 0.36f;
        public float heavyDuration = 0.75f;
        public float staminaCost = 6f;
        public float knockback = 4f;

        [Header("Bow")]
        public float drawTime = 0.65f;
        public float minArrowSpeed = 24f;
        public float maxArrowSpeed = 52f;
    }
}
