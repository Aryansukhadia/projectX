using System;
using System.Collections.Generic;
using ProjectX.Characters;
using ProjectX.Core;
using UnityEngine;

namespace ProjectX.Combat
{
    public struct WeaponStateChanged
    {
        public WeaponLoadout Loadout;
        public WeaponType Type;
        public WeaponState State;
    }

    /// <summary>
    /// The weapons a character carries. Weapons can break and cannot be repaired, which is how the
    /// finale strips Abhimanyu down from chariot and bow to a chariot wheel.
    /// </summary>
    public sealed class WeaponLoadout : MonoBehaviour
    {
        readonly Dictionary<WeaponType, WeaponDefinition> definitions = new();
        readonly Dictionary<WeaponType, WeaponState> states = new();
        HumanoidRig rig;

        public event Action<WeaponType, WeaponState> Changed;

        public void Init(IEnumerable<WeaponDefinition> weapons, HumanoidRig humanoidRig)
        {
            rig = humanoidRig;
            definitions.Clear();
            states.Clear();
            if (weapons != null)
                foreach (var weapon in weapons)
                    if (weapon != null)
                    {
                        definitions[weapon.type] = weapon;
                        // The wheel is carried in the data but only picked up in the finale.
                        states[weapon.type] = weapon.type == WeaponType.Wheel ? WeaponState.NotOwned : WeaponState.Ready;
                    }
            RefreshVisuals();
        }

        public WeaponState StateOf(WeaponType type) => states.TryGetValue(type, out var state) ? state : WeaponState.NotOwned;

        public bool Has(WeaponType type) => StateOf(type) == WeaponState.Ready;

        public WeaponDefinition Get(WeaponType type) => definitions.TryGetValue(type, out var weapon) ? weapon : null;

        /// <summary>The melee weapon in hand: sword, then wheel, then bare fists.</summary>
        public WeaponDefinition ActiveMelee
        {
            get
            {
                if (Has(WeaponType.Sword)) return Get(WeaponType.Sword);
                if (Has(WeaponType.Wheel)) return Get(WeaponType.Wheel);
                return Get(WeaponType.Fists);
            }
        }

        public void Break(WeaponType type)
        {
            if (StateOf(type) != WeaponState.Ready) return;
            Set(type, WeaponState.Broken);
        }

        public void Grant(WeaponType type)
        {
            if (!definitions.ContainsKey(type) || StateOf(type) == WeaponState.Ready) return;
            Set(type, WeaponState.Ready);
        }

        void Set(WeaponType type, WeaponState state)
        {
            states[type] = state;
            RefreshVisuals();
            Changed?.Invoke(type, state);
            EventBus.Publish(new WeaponStateChanged { Loadout = this, Type = type, State = state });
        }

        void RefreshVisuals()
        {
            if (rig == null) return;
            bool sword = Has(WeaponType.Sword);
            rig.SetWeaponVisible(WeaponType.Bow, Has(WeaponType.Bow));
            rig.SetWeaponVisible(WeaponType.Sword, sword);
            rig.SetWeaponVisible(WeaponType.Shield, Has(WeaponType.Shield));
            rig.SetWeaponVisible(WeaponType.Wheel, !sword && Has(WeaponType.Wheel));
        }
    }
}
