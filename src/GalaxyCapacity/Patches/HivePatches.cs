using System.Collections.Generic;
using HarmonyLib;

namespace GalaxyCapacity.Patches;

// A new game seeds initial hives only for stars below index 100. The bound becomes the galaxy's star count where that is more, so
// every system gets hives as every star does in the game's own galaxies. The 100 stays in the code for MultiSun, which maps a sun
// to its host's index right before it.
[HarmonyPatch]
internal static class HivePatches
{
    internal const int SeededStars = 100;

    [HarmonyPatch(typeof(SpaceSector), nameof(SpaceSector.SetForNewGame))]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> SeedEveryStar(IEnumerable<CodeInstruction> code) =>
        Il.HelpConstant(code, SeededStars, 1, "SpaceSector.SetForNewGame", AccessTools.Method(typeof(Needs), nameof(Needs.HiveBound)), Il.This());
}
