using MelonLoader;
using Il2Cpp;
using System;
using System.Linq;

[assembly: MelonInfo(typeof(FireImprovementsMod.Core), "FireImprovementsMod", "1.2.7", "NnicolaeN")]
[assembly: MelonGame("Hinterland", "TheLongDark")]
[assembly: MelonColor(255, 255, 120, 20)]  // orange — fire colour

namespace FireImprovementsMod
{
    internal sealed class Core : MelonMod
    {
        public const string Version = "1.2.7";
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
            Logger.Msg(System.ConsoleColor.Yellow, "║      Fire Improvements Mod  v1.2.7      ║");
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
        /// Called by MelonLoader for every loaded scene. One location consists of several additive
        /// scenes (e.g. CoastalRegion, CoastalRegion_SANDBOX, CoastalRegion_VFX), so this runs many
        /// times per transition and everything here must be safe to repeat.
        /// </summary>
        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            Patches.WindResistancePatch.Reset();
            s_pendingApply = true;
        }

        // FireManager may not exist yet when the scene event fires, so wait for it in OnUpdate.
        private static bool s_pendingApply = false;

        public override void OnUpdate()
        {
            if (s_pendingApply && GameManager.GetFireManagerComponent() != null)
            {
                s_pendingApply = false;
                ApplyMaxFireDuration();
            }
        }

        // Vanilla limit of the FireManager we changed. It is tied to that exact instance: reading
        // it again from an already modified manager would return our own value.
        private static int   s_fireManagerId = 0;
        private static float s_vanillaMaxFireDuration;

        /// <summary>Writes the configured limit; 0 restores the vanilla one.</summary>
        internal static void ApplyMaxFireDuration()
        {
            try
            {
                var fm = GameManager.GetFireManagerComponent();
                if (fm == null)
                    return;  // main menu: applied once a save is loaded

                int id = fm.GetInstanceID();
                if (id != s_fireManagerId)
                {
                    s_fireManagerId = id;
                    s_vanillaMaxFireDuration = fm.m_MaxDurationHoursOfFire;
                }

                int maxHours = Settings.instance.maxFireDurationHours;
                fm.m_MaxDurationHoursOfFire = (maxHours == 0) ? s_vanillaMaxFireDuration : maxHours;
            }
            catch (Exception ex)
            {
                Logger?.Warning($"[MaxDuration] Failed: {ex.Message}");
            }
        }
    }
}
