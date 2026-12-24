using System;
using BepInEx;
using BepInEx.Bootstrap;

namespace GalaxyCapacity;

// Lets the game hold up to 2048 stars: the tables the game sizes for 255 follow the galaxy, and Titan Worlds' star limit is raised.
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(TitanWorldsGuid, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    internal const string TitanWorldsGuid = "net.titanworlds.plugin";

    internal void Awake() // called by Unity
    {
        // Raise only once every table is resized; an exception out of Install leaves the limit as it is.
        var installed = PatchInstaller.Install(Logger);
        if (installed.LimitWarning() is string warning)
            Logger.LogWarning(warning);
        else
            RaiseTitanWorlds();
    }

    // Without Titan Worlds nothing asks for more stars: the tables still follow the galaxy, harmlessly.
    private void RaiseTitanWorlds()
    {
        if (!Chainloader.PluginInfos.ContainsKey(TitanWorldsGuid))
        {
            Logger.LogInfo("Titan Worlds is not loaded: its star limit stays as it is.");
            return;
        }
        try
        {
            TitanLimit.Raise(MyPluginInfo.PLUGIN_GUID);
            Logger.LogInfo("Titan Worlds' star limit is raised.");
        }
        catch (Exception exception) when (exception is TypeLoadException or MissingMemberException or InvalidOperationException)
        {
            Logger.LogWarning($"Titan Worlds' star limit stays as it is: {exception.Message}");
        }
    }
}
