namespace OmegasExperienceMultiplier;

internal static class ElementContainerPatch
{
    private const int MaxConsecutiveIntegerInSinglePrecision = 1 << 24;
    private const int LargeFloatSafetyMargin = 1024;
    private const int VanillaFractionalExpSafetyMargin = 1;
    private const float MaxSafeAdjustedExp = int.MaxValue - LargeFloatSafetyMargin;

    private static bool loggedOverflowClamp;

    internal static void ModExpPrefix(ElementContainer __instance, int ele, ref float a, bool chain)
    {
        if (OmegasExperienceMultiplierConfig.EnableExperienceMultiplier.Value == false)
        {
            return;
        }

        if (a <= 0f)
        {
            return;
        }

        if (NoGainExpLimitCompatibility.IsModExpContinuationCall() == true)
        {
            LogContinuationSkip(ele: ele, rawExp: a);
            return;
        }

        float multiplier = GetEffectiveMultiplier(ele: ele);
        if (multiplier == 1f)
        {
            return;
        }

        float originalExp = a;
        float multipliedExp = originalExp * multiplier;
        float maxSafeExp = GetMaxSafeExpForVanilla(__instance: __instance, ele: ele, chain: chain);
        if (float.IsNaN(multipliedExp) == true || float.IsInfinity(multipliedExp) == true || multipliedExp > maxSafeExp)
        {
            LogOverflowClampOnce(originalExp: originalExp, multiplier: multiplier, clampedExp: maxSafeExp);
            a = maxSafeExp;
            return;
        }

        a = multipliedExp;
        LogAppliedMultiplier(ele: ele, originalExp: originalExp, multiplier: multiplier, multipliedExp: multipliedExp);
    }

    private static float GetEffectiveMultiplier(int ele)
    {
        float multiplier = OmegasExperienceMultiplierConfig.ExperienceMultiplier.Value;
        if (OmegasExperienceMultiplierConfig.TryGetElementMultiplier(elementId: ele, multiplier: out float elementMultiplier) == true)
        {
            multiplier = elementMultiplier;
        }

        if (multiplier < 0f)
        {
            return 0f;
        }

        return multiplier;
    }

    private static float GetMaxSafeExpForVanilla(ElementContainer __instance, int ele, bool chain)
    {
        Element element = __instance.GetElement(id: ele);
        if (element == null)
        {
            return MaxSafeAdjustedExp;
        }

        long remainingIntCapacity = (long)int.MaxValue - element.vExp;
        if (remainingIntCapacity <= 0)
        {
            return 0f;
        }

        float vanillaPositiveExpMultiplier = GetVanillaPositiveExpMultiplier(__instance: __instance, element: element, chain: chain);
        if (vanillaPositiveExpMultiplier <= 0f)
        {
            return MaxSafeAdjustedExp;
        }

        long adjustedSafetyMargin = GetAdjustedSafetyMargin(element: element, remainingIntCapacity: remainingIntCapacity);
        long safeRemainingIntCapacity = remainingIntCapacity - adjustedSafetyMargin;
        if (safeRemainingIntCapacity <= 0)
        {
            return 0f;
        }

        float safeAdjustedCapacity = GetSafeAdjustedCapacity(safeRemainingIntCapacity: safeRemainingIntCapacity);
        return safeAdjustedCapacity / vanillaPositiveExpMultiplier;
    }

    private static long GetAdjustedSafetyMargin(Element element, long remainingIntCapacity)
    {
        long safetyMargin = 0;

        if (remainingIntCapacity > MaxConsecutiveIntegerInSinglePrecision)
        {
            safetyMargin += LargeFloatSafetyMargin;
        }

        if (element.UseExpMod == true)
        {
            safetyMargin += VanillaFractionalExpSafetyMargin;
        }

        return safetyMargin;
    }

    private static float GetSafeAdjustedCapacity(long safeRemainingIntCapacity)
    {
        if (safeRemainingIntCapacity <= MaxConsecutiveIntegerInSinglePrecision)
        {
            return safeRemainingIntCapacity;
        }

        if (safeRemainingIntCapacity > MaxSafeAdjustedExp)
        {
            return MaxSafeAdjustedExp;
        }

        return safeRemainingIntCapacity;
    }

    private static float GetVanillaPositiveExpMultiplier(ElementContainer __instance, Element element, bool chain)
    {
        float multiplier = 1f;

        if (chain == false && __instance.Card != null && __instance.Card.isChara)
        {
            multiplier *= __instance.Card.Chara.GetDaysTogetherBonus() / 100f;
        }

        if (element.UseExpMod == true)
        {
            int potential = 100;
            if (element.UsePotential == true)
            {
                potential = element.Potential;
            }

            int clampedPotential = UnityEngine.Mathf.Clamp(value: potential, min: 10, max: 1000);
            int denominator = 100 + UnityEngine.Mathf.Max(a: 0, b: element.ValueWithoutLink) * 25;
            multiplier *= (float)clampedPotential / denominator;
        }

        return multiplier;
    }

    private static void LogOverflowClampOnce(float originalExp, float multiplier, float clampedExp)
    {
        if (loggedOverflowClamp == true)
        {
            return;
        }

        loggedOverflowClamp = true;
        OmegasExperienceMultiplier.LogError(
            message: $"Experience multiplier result was non-finite or too large and has been clamped before vanilla EXP processing. rawExp={originalExp}, multiplier={multiplier}, clampedExp={clampedExp}"
        );
    }

    private static void LogAppliedMultiplier(int ele, float originalExp, float multiplier, float multipliedExp)
    {
        OmegasExperienceMultiplier.LogDebug(
            message: $"Applied EXP multiplier. ele={ele}, rawExp={originalExp}, multiplier={multiplier}, multipliedExp={multipliedExp}"
        );
    }

    private static void LogContinuationSkip(int ele, float rawExp)
    {
        OmegasExperienceMultiplier.LogDebug(
            message: $"Skipped NoGainExpLimit continuation EXP call. ele={ele}, rawExp={rawExp}"
        );
    }
}
