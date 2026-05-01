using System;
using System.Reflection;
using BepInEx;

namespace OmegasExperienceMultiplier;

internal static class NoGainExpLimitCompatibility
{
    private const string ApiTypeName = "NoGainExpLimit.NoGainExpLimitApi";
    private const string ContinuationPropertyName = "IsModExpContinuationCall";

    private static Func<bool>? isModExpContinuationCallGetter;
    private static bool loggedGetterError;

    internal static void Initialize()
    {
        isModExpContinuationCallGetter = null;
        loggedGetterError = false;

        BaseUnityPlugin? plugin = FindNoGainExpLimitPlugin();
        if (plugin == null)
        {
            OmegasExperienceMultiplier.LogDebug(message: "NoGainExpLimit not detected. Running standalone multiplier mode.");
            return;
        }

        Type? apiType = plugin.GetType().Assembly.GetType(name: ApiTypeName);
        if (apiType == null)
        {
            OmegasExperienceMultiplier.LogDebug(message: "NoGainExpLimit detected, but the compatibility API type was not found.");
            return;
        }

        PropertyInfo? propertyInfo = apiType.GetProperty(
            name: ContinuationPropertyName,
            bindingAttr: BindingFlags.Public | BindingFlags.Static
        );

        MethodInfo? getter = propertyInfo?.GetGetMethod(nonPublic: false);
        if (getter == null || getter.ReturnType != typeof(bool))
        {
            OmegasExperienceMultiplier.LogDebug(message: "NoGainExpLimit detected, but the continuation API getter was not found.");
            return;
        }

        try
        {
            isModExpContinuationCallGetter = (Func<bool>)Delegate.CreateDelegate(type: typeof(Func<bool>), method: getter);
            OmegasExperienceMultiplier.LogDebug(message: "NoGainExpLimit continuation API detected.");
        }
        catch (Exception ex)
        {
            OmegasExperienceMultiplier.LogDebug(message: $"Failed to bind NoGainExpLimit continuation API: {ex}");
        }
    }

    internal static bool IsModExpContinuationCall()
    {
        if (isModExpContinuationCallGetter == null)
        {
            return false;
        }

        try
        {
            return isModExpContinuationCallGetter();
        }
        catch (Exception ex)
        {
            LogGetterErrorOnce(ex: ex);
            return false;
        }
    }

    private static BaseUnityPlugin? FindNoGainExpLimitPlugin()
    {
        try
        {
            foreach (var obj in ModManager.ListPluginObject)
            {
                if (obj is not BaseUnityPlugin plugin)
                {
                    continue;
                }

                if (plugin.Info.Metadata.GUID == ModInfo.NoGainExpLimitGuid)
                {
                    return plugin;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            OmegasExperienceMultiplier.LogDebug(message: $"Error while checking for NoGainExpLimit: {ex}");
            return null;
        }
    }

    private static void LogGetterErrorOnce(Exception ex)
    {
        if (loggedGetterError == true)
        {
            return;
        }

        loggedGetterError = true;
        OmegasExperienceMultiplier.LogDebug(message: $"Error while reading NoGainExpLimit continuation API: {ex}");
    }
}
