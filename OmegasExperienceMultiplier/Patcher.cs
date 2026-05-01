using HarmonyLib;

namespace OmegasExperienceMultiplier;

internal static class Patcher
{
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    [HarmonyBefore(new[] { ModInfo.NoGainExpLimitGuid })]
    [HarmonyPatch(declaringType: typeof(ElementContainer), methodName: nameof(ElementContainer.ModExp))]
    internal static void ElementContainerModExpPrefix(ElementContainer __instance, int ele, ref float a, bool chain)
    {
        ElementContainerPatch.ModExpPrefix(__instance: __instance, ele: ele, a: ref a, chain: chain);
    }
}
