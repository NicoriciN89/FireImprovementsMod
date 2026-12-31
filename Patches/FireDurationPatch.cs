using Il2Cpp;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace FireImprovementsMod.Patches
{
    /// <summary>
    /// Multiplies the burn duration of every fuel item (firewood, coal, accelerant, etc.).
    ///
    /// How it works:
    ///   Every GearItem that can be used as fuel has a FuelSourceItem component with the
    ///   field m_BurnDurationHours — how many in-game hours that item burns.
    ///   The patch fires once during each item instance's Awake(), remembers the vanilla value
    ///   and multiplies it by the configured multiplier. When the settings are confirmed,
    ///   ApplyToLoaded() sets the new value on the items that are already in the game.
    ///
    ///   Examples at x1.5:
    ///     Firewood  1.0h → 1.5h
    ///     Coal      3.0h → 4.5h
    ///     Cedar log 2.0h → 3.0h
    /// </summary>
    [HarmonyPatch(typeof(GearItem), "Awake")]
    internal class FuelDurationPatch
    {
        // Vanilla hours of every fuel item that woke up, by the instance id of its FuelSourceItem.
        private static readonly Dictionary<int, float> s_vanillaHours = new();

        static void Postfix(GearItem __instance)
        {
            // m_FuelSourceItem is null when the GearItem is not a fuel type
            var fuel = __instance.m_FuelSourceItem;
            if (fuel == null)
                return;

            float vanilla = fuel.m_BurnDurationHours;
            s_vanillaHours[fuel.GetInstanceID()] = vanilla;
            fuel.m_BurnDurationHours = vanilla * Settings.instance.burnDurationMultiplier;
        }

        /// <summary>Puts the current multiplier on the fuel that is already loaded.</summary>
        internal static void ApplyToLoaded()
        {
            // Also finds inactive items (backpack, containers) and prefabs. Prefabs never woke up,
            // so they are not in the list and stay vanilla.
            foreach (FuelSourceItem fuel in Resources.FindObjectsOfTypeAll<FuelSourceItem>())
            {
                if (fuel != null && s_vanillaHours.TryGetValue(fuel.GetInstanceID(), out float vanilla))
                    fuel.m_BurnDurationHours = vanilla * Settings.instance.burnDurationMultiplier;
            }
        }
    }
}
