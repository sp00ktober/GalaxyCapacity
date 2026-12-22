using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;

namespace GalaxyCapacity.Patches;

// The walk that places the stars runs 256 rounds and ends short of 4 positions per star past about 300 stars (its 1250 positions). For
// more it gets as many rounds as positions asked for; it stops at the count as before, so the stars of a galaxy the game
// can make stay where they are.
[HarmonyPatch]
internal static class StarPositionPatches
{
    internal const int GameRounds = 256;

    [HarmonyPatch(typeof(UniverseGen), "RandomPoses")]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> MoreRounds(IEnumerable<CodeInstruction> code)
    {
        var list = code.ToList();
        // The walk has three loops of 256: the tries of a first position, of a step, and the rounds, in that order.
        var constants = Il.Constants(list, GameRounds);
        Il.RequireCount(constants.Count, 3, "UniverseGen.RandomPoses loads of 256");
        var rounds = constants[2];
        // maxCount is the second argument of the static method.
        return Il.InsertAfter(list, new[] { rounds }, () => new[]
        {
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Sizing), nameof(Sizing.WalkRounds)))
        });
    }
}
