using System;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using OmegasExperienceMultiplier.UI;

namespace OmegasExperienceMultiplier;

internal static class ModInfo
{
    internal const string Guid = "omegaplatinum.elin.omegasexperiencemultiplier";
    internal const string Name = "Omegas Experience Multiplier";
    internal const string Version = "1.0.0";
    internal const string NoGainExpLimitGuid = "omegaplatinum.elin.nogainexplimit";
    internal const string ModOptionsGuid = "evilmask.elinplugins.modoptions";
}

[BepInPlugin(GUID: ModInfo.Guid, Name: ModInfo.Name, Version: ModInfo.Version)]
[BepInDependency(ModInfo.NoGainExpLimitGuid, BepInDependency.DependencyFlags.SoftDependency)]
internal class OmegasExperienceMultiplier : BaseUnityPlugin
{
    internal static OmegasExperienceMultiplier? Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        OmegasExperienceMultiplierConfig.LoadConfig(config: Config);
        NoGainExpLimitCompatibility.Initialize();
        Harmony.CreateAndPatchAll(type: typeof(Patcher), harmonyInstanceId: ModInfo.Guid);

        if (HasModOptionsPlugin() == false)
        {
            return;
        }

        try
        {
            UIController.RegisterUI();
        }
        catch (Exception ex)
        {
            LogDebug(message: $"An error occurred during UI registration: {ex}");
        }
    }

    private static bool HasModOptionsPlugin()
    {
        try
        {
            foreach (var obj in ModManager.ListPluginObject)
            {
                if (obj is not BaseUnityPlugin plugin)
                {
                    continue;
                }

                if (plugin.Info.Metadata.GUID == ModInfo.ModOptionsGuid)
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex)
        {
            LogDebug(message: $"Error while checking for Mod Options: {ex}");
            return false;
        }
    }

    internal static void LogDebug(object message, [CallerMemberName] string caller = "")
    {
        Instance?.Logger.LogDebug(data: $"[{caller}] {message}");
    }

    internal static void LogInfo(object message)
    {
        Instance?.Logger.LogInfo(data: message);
    }

    internal static void LogError(object message)
    {
        Instance?.Logger.LogError(data: message);
    }
}
