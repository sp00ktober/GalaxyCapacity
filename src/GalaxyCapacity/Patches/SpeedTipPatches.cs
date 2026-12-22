using System.Reflection;
using HarmonyLib;

namespace GalaxyCapacity.Patches;

// The reference speed tip keeps a table of 25700 astros, made once when the UI starts. It is grown from the galaxy being played
// before the tip fills it.
[HarmonyPatch]
internal static class SpeedTipPatches
{
    internal static readonly FieldInfo Table = AccessTools.Field(typeof(UIReferenceSpeedTip), "loadedSubTipDatas");

    [HarmonyPatch(typeof(UIReferenceSpeedTip), nameof(UIReferenceSpeedTip.SetSubTip))]
    [HarmonyPrefix]
    internal static void GrowFromGalaxy(UIReferenceSpeedTip __instance) => Grow(__instance, GameMain.galaxy);

    internal static void Grow(UIReferenceSpeedTip tip, GalaxyData galaxy)
    {
        var table = (RefSpeedSubTipEntryData[])Table.GetValue(tip);
        Sizing.Grow(ref table, Sizing.AstroTable(Sizing.GameAstroData, Needs.MaxStarId(galaxy)));
        Table.SetValue(tip, table);
    }
}
