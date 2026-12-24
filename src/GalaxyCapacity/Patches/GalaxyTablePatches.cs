using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;

namespace GalaxyCapacity.Patches;

// GalaxyData holds 25700 astros, enough for stars up to id 256. The tables grow as soon as the galaxy knows its star count, before
// any planet of a high star is written. Galaxies of up to 256 stars keep the game's tables.
[HarmonyPatch]
internal static class GalaxyTablePatches
{
    [HarmonyPatch(typeof(UniverseGen), nameof(UniverseGen.CreateGalaxy), typeof(GameDesc))]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> GrowWithStars(IEnumerable<CodeInstruction> code)
    {
        var list = code.ToList();
        var stars = AccessTools.Field(typeof(GalaxyData), nameof(GalaxyData.stars));
        var stores = Enumerable.Range(0, list.Count).Where(index => list[index].StoresField(stars)).ToList();
        Il.RequireCount(stores.Count, 1, "UniverseGen.CreateGalaxy stores of GalaxyData.stars");
        var store = stores[0];
        // galaxy; star count; newarr; stfld
        if (store < 3 || list[store - 1].opcode != OpCodes.Newarr || Il.LoadedLocal(list[store - 3]) < 0)
            throw new System.InvalidOperationException("UniverseGen.CreateGalaxy: the star array is not made as expected");
        var galaxy = list[store - 3];
        list.InsertRange(store + 1, new[]
        {
            new CodeInstruction(galaxy.opcode, galaxy.operand),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Needs), nameof(Needs.GrowGalaxyTables)))
        });
        return list;
    }

    // The runtime import stops after 25600 planets: its loops get the galaxy's planet count as their bound. Its first loop ends
    // in a lock, whose leave jumps back to the loop's head.
    [HarmonyPatch(typeof(GalaxyData), nameof(GalaxyData.ImportRuntimeData))]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> ImportAllPlanets(IEnumerable<CodeInstruction> code) =>
        Il.KeepLeaves(Il.HelpConstant(code, Sizing.GameAstroPoses, 2, "GalaxyData.ImportRuntimeData",
            AccessTools.Method(typeof(Needs), nameof(Needs.ImportLoop)), Il.This()));
}
