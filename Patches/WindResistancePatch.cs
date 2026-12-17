using Il2Cpp;
using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FireImprovementsMod.Patches
{
    /// <summary>
    /// Reduces the chance that wind extinguishes a fire.
    ///
    /// The game calls Fire.FireShouldBlowOutFromWind() EVERY FRAME from Fire.Update(), and the
    /// vanilla check has no randomness: it is true for as long as the wind is strong enough and
    /// the fire is not sheltered. Rolling a new dice on each call is therefore useless: at 60 fps
    /// even 99% resistance fails within a couple of seconds.
    ///
    /// Instead every fire gets ONE roll per gust. The roll is kept until the wind has been too
    /// weak to threaten that fire for CalmHours of game time; the next gust gets a new roll.
    ///   At 50%  — a gust blows the fire out half as often.
    ///   At 100% — wind never extinguishes fires.
    /// </summary>
    [HarmonyPatch(typeof(Fire), nameof(Fire.FireShouldBlowOutFromWind))]
    internal class WindResistancePatch
    {
        // Wind speed jitters around the blow-out threshold, so a short dip is not a new gust.
        private const float CalmHours = 0.5f;

        private sealed class Gust
        {
            public float Roll;        // 0–100, compared with the setting on every call
            public float LastDanger;  // game time (hours) when the wind last threatened the fire
        }

        private static readonly Dictionary<IntPtr, Gust> s_gusts = new();

        internal static void Reset() => s_gusts.Clear();

        static void Postfix(Fire __instance, ref bool __result)
        {
            // Vanilla says the fire is safe, or no protection is configured: nothing to change.
            if (!__result)
                return;

            int resistance = Settings.instance.windResistancePercent;
            if (resistance <= 0)
                return;

            if (resistance >= 100)
            {
                __result = false;
                return;
            }

            var tod = GameManager.GetTimeOfDayComponent();
            if (tod == null)
                return;
            float now = tod.GetHoursPlayedNotPaused();

            if (!s_gusts.TryGetValue(__instance.Pointer, out Gust gust))
            {
                gust = new Gust { Roll = UnityEngine.Random.value * 100f };
                s_gusts[__instance.Pointer] = gust;
            }
            else if (now - gust.LastDanger > CalmHours)
            {
                gust.Roll = UnityEngine.Random.value * 100f;
            }
            gust.LastDanger = now;

            if (gust.Roll < resistance)
                __result = false;
        }
    }
}
