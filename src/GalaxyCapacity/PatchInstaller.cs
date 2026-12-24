using System;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;

namespace GalaxyCapacity;

// Applies the patch classes one by one: one that a changed game breaks is logged and reported, and the others keep working.
internal static class PatchInstaller
{
    internal static InstallResult Install(ManualLogSource log)
    {
        var result = new InstallResult();
        var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        foreach (var type in typeof(PatchInstaller).Assembly.GetTypes().Where(type => type.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0))
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception exception) when (exception is InvalidOperationException or HarmonyException or MissingMemberException)
            {
                result.Fail(type.Name);
                log.LogError($"{type.Name} is not applied: {exception.Message}");
            }
        }
        return result;
    }
}
