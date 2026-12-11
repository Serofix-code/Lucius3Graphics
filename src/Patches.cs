using HarmonyLib;

namespace Lucius3Graphics
{
    internal static class Patches
    {
        // Outdoors the game fades the sun's shadows down to 0.6 strength, indoors up to 1.
        // With the new look they stop at ShadowDarkness outdoors instead.
        [HarmonyPatch(typeof(SunObj), "Update")]
        static class SunShadows
        {
            static void Postfix(SunObj __instance)
            {
                if (!Look.Active || !Player.Get || Player.Get.isInside) return;
                var light = __instance.GetComponent<UnityEngine.Light>();
                float floor = Settings.ShadowDarkness.Value;
                if (light && light.shadowStrength < floor) light.shadowStrength = floor;
            }
        }
    }
}
