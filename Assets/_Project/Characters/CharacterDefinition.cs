using ProjectX.Combat;
using UnityEngine;

namespace ProjectX.Characters
{
    /// <summary>Data for one playable hero. Abhimanyu is the first. Arjuna and Bhima are added as new assets.</summary>
    [CreateAssetMenu(menuName = "ProjectX/Character", fileName = "Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public PlayableCharacter prefab;

        [Header("Vitals")]
        public float maxHealth = 120f;
        public float maxStamina = 100f;
        public float staminaRegen = 20f;

        [Header("Movement")]
        public float walkSpeed = 4.6f;
        public float sprintSpeed = 7.6f;
        public float sprintCostPerSecond = 9f;
        public float jumpHeight = 1.3f;
        public float dodgeSpeed = 10.5f;
        public float dodgeDuration = 0.42f;
        public float dodgeCost = 22f;

        [Header("Weapons")]
        public WeaponDefinition[] weapons;
    }
}
