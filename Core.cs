using MelonLoader;
using Il2Cpp;
using Il2CppTLD.Gameplay;
using System;
using System.Linq;

[assembly: MelonInfo(typeof(FireImprovementsMod.Core), "FireImprovementsMod", "1.2.6", "NnicolaeN")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonColor(255, 255, 120, 20)]  // orange — fire colour

namespace FireImprovementsMod
{
    internal sealed class Core : MelonMod
    {
        public const string Version = "1.2.6";
        internal static MelonLogger.Instance Logger;

        /// <summary>True if the Skill-Adjustment mod is loaded alongside ours.</summary>
        internal static bool SkillAdjustmentPresent { get; private set; } = false;

        public override void OnInitializeMelon()
        {
            Logger = LoggerInstance;
            Settings.OnLoad();

            // Detect whether Skill-Adjustment is installed
            SkillAdjustmentPresent = MelonMod.RegisteredMelons
                .Any(m => m.Info.Name == "Skill-Adjustment");

            Logger.Msg(System.ConsoleColor.Yellow, "╔══════════════════════════════════════════╗");
            Logger.Msg(System.ConsoleColor.Yellow, "║      Fire Improvements Mod  v1.2.6      ║");
            Logger.Msg(System.ConsoleColor.Yellow, "╚══════════════════════════════════════════╝");
            Logger.Msg($"  Fuel burn multiplier  : x{Settings.instance.burnDurationMultiplier}");
            Logger.Msg($"  Max fire duration     : {Settings.instance.maxFireDurationHours}h (vanilla ~12h)");
            Logger.Msg($"  Wind resistance       : {Settings.instance.windResistancePercent}%");
            Logger.Msg($"  Fire-start bonus      : +{Settings.instance.fireStartBonusPercent}%");
            Logger.Msg($"  Indoor warmth bonus   : +{Settings.instance.indoorWarmthBonus}°C");
            Logger.Msg($"  Outdoor warmth bonus  : +{Settings.instance.outdoorWarmthBonus}°C");

            if (SkillAdjustmentPresent)
            {
                Logger.Msg(System.ConsoleColor.Cyan,
                    "  [Compat] Skill-Adjustment detected.");
                Logger.Msg(System.ConsoleColor.Cyan,
                    "    * Fire-start bonus (+" + Settings.instance.fireStartBonusPercent +
                    "%) stacks additively on top of Skill-Adjustment base chances.");
                Logger.Msg(System.ConsoleColor.Cyan,
                    "    * Burn duration multiplier (x" + Settings.instance.burnDurationMultiplier +
                    ") multiplies on top of Skill-Adjustment duration bonuses.");
            }

        }

        /// <summary>
        /// Called by MelonLoader after each scene finishes initialising.
        /// Re-applies all field-level overrides because the game may have
        /// re-created its manager components for the new scene.
        /// </summary>
        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            if (!IsPlayableScene(sceneName))
                return;

            // Reset cached vanilla values; managers may have been recreated for the new scene
            s_baseIndoorWarmth   = float.NaN;
            s_baseOutdoorWarmth  = float.NaN;
            s_baseMaxFireDuration = -1;
            // Attempt immediate apply; if FireManager isn't ready yet, OnUpdate will retry.
            bool fmReady = GameManager.GetFireManagerComponent() != null;
            s_needsRetryApply = !fmReady;

            ApplyFireManagerWarmth();
            ApplyMaxFireDuration();
        }

        // Flag: FireManager wasn't available on scene init — retry each Update until it is.
        private static bool s_needsRetryApply = false;

        public override void OnUpdate()
        {
            if (!s_needsRetryApply)
                return;

            // FireManager may not exist immediately after scene load — keep retrying.
            var fm = GameManager.GetFireManagerComponent();
            if (fm == null)
                return;

            // FireManager is now available; apply and stop retrying.
            s_needsRetryApply = false;
            ApplyFireManagerWarmth();
            ApplyMaxFireDuration();
        }

        // Cached vanilla values — recorded on first application per scene
        private static float s_baseIndoorWarmth  = float.NaN;
        private static float s_baseOutdoorWarmth = float.NaN;
        private static float s_baseMaxFireDuration = -1f;  // -1 = not yet captured

        internal static void ApplyFireManagerWarmth()
        {
            // Early-exit only when nothing was ever applied (bases not yet captured).
            // If bases ARE captured, we must still run so that setting bonuses to 0
            // writes base+0 = vanilla back into the EM component.
            if (Settings.instance.indoorWarmthBonus == 0 && Settings.instance.outdoorWarmthBonus == 0
                && float.IsNaN(s_baseIndoorWarmth))
                return;

            try
            {
                var emm = GameManager.GetExperienceModeManagerComponent();
                if (emm == null)
                {
                    Logger?.Warning("[FireWarmth] ExperienceModeManager not found.");
                    return;
                }

                ExperienceMode em = emm.GetCurrentExperienceMode();
                if (em == null)
                {
                    Logger?.Warning("[FireWarmth] ExperienceMode not found.");
                    return;
                }

                // Record vanilla values once per scene so repeated calls don't stack.
                // Guard against sentinel values (e.g. -1E+38) that the game uses when the
                // warmth-from-fire feature is inactive in the current experience mode.
                // In that case treat the base as 0 so the bonus still takes effect.
                if (float.IsNaN(s_baseIndoorWarmth))
                {
                    float raw = em.m_MinAirTemperatureFromFireIndoors;
                    s_baseIndoorWarmth = (raw < -1000f) ? 0f : raw;
                }
                if (float.IsNaN(s_baseOutdoorWarmth))
                {
                    float raw = em.m_MinAirTemperatureFromFireOutdoors;
                    s_baseOutdoorWarmth = (raw < -1000f) ? 0f : raw;
                }

                float newIndoor  = s_baseIndoorWarmth  + Settings.instance.indoorWarmthBonus;
                float newOutdoor = s_baseOutdoorWarmth + Settings.instance.outdoorWarmthBonus;

                em.m_MinAirTemperatureFromFireIndoors  = newIndoor;
                em.m_MinAirTemperatureFromFireOutdoors = newOutdoor;
            }
            catch (Exception ex)
            {
                Logger?.Warning($"[FireWarmth] Failed to apply warmth bonus: {ex.Message}");
            }
        }

        internal static void ApplyMaxFireDuration()
        {
            int maxHours = Settings.instance.maxFireDurationHours;

            // Early-exit only when nothing was ever applied.
            // If the base was captured, we must run so that maxHours=0 writes
            // the vanilla value back (base) instead of leaving a stale override.
            if (maxHours == 0 && s_baseMaxFireDuration < 0f)
                return;

            try
            {
                var fm = GameManager.GetFireManagerComponent();
                if (fm == null)
                {
                    Logger?.Warning("[MaxDuration] FireManager not found.");
                    return;
                }

                if (s_baseMaxFireDuration < 0f)
                    s_baseMaxFireDuration = fm.m_MaxDurationHoursOfFire;

                fm.m_MaxDurationHoursOfFire = (maxHours == 0) ? s_baseMaxFireDuration : maxHours;
            }
            catch (Exception ex)
            {
                Logger?.Warning($"[MaxDuration] Failed: {ex.Message}");
            }
        }

        // Exclude main-menu and loading screens only; apply to every other scene.
        // Outdoor/interior scenes like "CoastalHouseB" have no mode suffix but are
        // fully playable — a whitelist of suffixes missed them entirely.
        private static bool IsPlayableScene(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            // Non-gameplay scenes: main menu, boot, credits, DLC entry points.
            return !name.Contains("MainMenu")
                && !name.Contains("Boot")
                && !name.Contains("Credits")
                && !name.Contains("Empty")
                && !name.Contains("Logotype");
        }
    }
}
