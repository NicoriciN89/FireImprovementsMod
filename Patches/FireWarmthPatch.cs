using Il2Cpp;
using HarmonyLib;
using System;

namespace FireImprovementsMod.Patches
{
    /// <summary>
    /// Adds the configured bonus to the air temperature while the player is near a burning fire.
    ///
    /// Weather.CalculateCurrentTemperature() rebuilds m_CurrentTemperature from scratch on every
    /// call (base + blizzard + heat sources, ...), so adding to the finished value cannot accumulate.
    ///
    /// Up to v1.2.6 the mod edited ExperienceMode.m_MinAirTemperatureFromFireIndoors/Outdoors.
    /// That was wrong in two ways: the field is a minimum temperature, not a bonus, and it
    /// belongs to a shared asset, so every scene load added the bonus again.
    /// </summary>
    [HarmonyPatch(typeof(Weather), nameof(Weather.CalculateCurrentTemperature))]
    internal class FireWarmthPatch
    {
        private static bool s_errorLogged = false;

        static void Postfix(Weather __instance)
        {
            int indoor  = Settings.instance.indoorWarmthBonus;
            int outdoor = Settings.instance.outdoorWarmthBonus;
            if (indoor <= 0 && outdoor <= 0)
                return;

            try
            {
                int bonus = __instance.IsIndoorEnvironment() ? indoor : outdoor;
                if (bonus <= 0)
                    return;

                var fm     = GameManager.GetFireManagerComponent();
                var player = GameManager.GetPlayerTransform();
                if (fm == null || player == null || !fm.PointInRadiusOfBurningFire(player.position))
                    return;

                // Respect the game's own upper limit, but never lower an already higher value.
                float current = __instance.m_CurrentTemperature;
                float warmed  = Math.Min(current + bonus, __instance.m_MaxAirTemperature);
                if (warmed > current)
                    __instance.m_CurrentTemperature = warmed;
            }
            catch (Exception ex)
            {
                // Called every frame: report once instead of flooding the log.
                if (s_errorLogged)
                    return;
                s_errorLogged = true;
                Core.Logger?.Warning($"[FireWarmth] Failed to apply warmth bonus: {ex.Message}");
            }
        }
    }
}
