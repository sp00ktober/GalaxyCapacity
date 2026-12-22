using System.Collections.Generic;
using HarmonyLib;

namespace GalaxyCapacity.Patches;

// The sector model's pose arrays and their compute buffers hold 25600 astros. They are made once, when the game starts, from the
// finished galaxy, and the shaders get the buffers from the model after that (UpdateAstroBuffer binds them every frame).
[HarmonyPatch]
internal static class SectorModelPatches
{
    internal const int Sites = 4; // two arrays, two buffers

    [HarmonyPatch(typeof(SectorModel), nameof(SectorModel.CreateGalaxyAstroBuffer))]
    [HarmonyTranspiler]
    internal static IEnumerable<CodeInstruction> SizeFromGalaxy(IEnumerable<CodeInstruction> code) =>
        Il.HelpConstant(code, Sizing.GameAstroPoses, Sites, "SectorModel.CreateGalaxyAstroBuffer", AccessTools.Method(typeof(Needs), nameof(Needs.PoseTable)), Il.This());
}
