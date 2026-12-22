using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace GalaxyCapacity.Patches;

// The statistics star view's filter keeps a byte per astro for stars up to id 1024 and ignores the rest. The table is made for the
// galaxy being played (UISV_Hierarchy starts it with the game), and the bounds read its length.
[HarmonyPatch(typeof(UISV_FilterResult), nameof(UISV_FilterResult.Init))]
internal static class FilterTablePatches
{
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> SizeTable(IEnumerable<CodeInstruction> code) =>
        Il.HelpConstant(code, Sizing.GameFilterTable, 1, "UISV_FilterResult.Init", AccessTools.Method(typeof(Needs), nameof(Needs.PlayedTable)));
}

// The six methods that test an astro id against the table, or clear it.
[HarmonyPatch]
internal static class FilterBoundPatches
{
    internal static readonly string[] Methods =
    {
        nameof(UISV_FilterResult.SetStarState), nameof(UISV_FilterResult.SetPlanetState), nameof(UISV_FilterResult.GetAstroState),
        nameof(UISV_FilterResult.GetStarState), nameof(UISV_FilterResult.GetPlanetState), nameof(UISV_FilterResult.Reset)
    };

    [HarmonyTargetMethods]
    internal static IEnumerable<MethodBase> Targets()
    {
        foreach (var name in Methods)
            yield return AccessTools.Method(typeof(UISV_FilterResult), name);
    }

    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> BoundByTable(IEnumerable<CodeInstruction> code) =>
        Il.HelpConstant(code, Sizing.GameFilterTable, 1, "UISV_FilterResult", AccessTools.Method(typeof(Sizing), nameof(Sizing.Current)),
            Il.This(), new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(UISV_FilterResult), "galaxyAstros")));
}
