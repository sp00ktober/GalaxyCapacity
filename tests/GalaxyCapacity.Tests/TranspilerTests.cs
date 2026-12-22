using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using GalaxyCapacity.Patches;
using GalaxyCapacity.Tests.Support;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GalaxyCapacity.Tests;

// Every transpiler runs over the IL of the game method it patches: it must add its calls at the expected sites and change nothing
// else. A changed game fails here, not as wrong behaviour in the game.
[TestClass]
public class TranspilerTests
{
    private delegate IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code);

    // Sites and the instructions added at each; Anchor is what the game's instruction before the addition must be.
    private sealed record Case(string Name, MethodBase Target, Transpiler Run, int Sites, int Added, MethodInfo Helper, Func<CodeInstruction, bool> Anchor);

    private static MethodInfo Own(Type type, string name) => AccessTools.Method(type, name);

    private static Case Constant(string name, MethodBase target, Transpiler run, int sites, int added, MethodInfo helper, int value) =>
        new(name, target, run, sites, added, helper, instruction => instruction.LoadsConstant(value));

    private static IEnumerable<Case> Cases()
    {
        var stars = AccessTools.Field(typeof(GalaxyData), nameof(GalaxyData.stars));
        yield return new("CreateGalaxy", AccessTools.Method(typeof(UniverseGen), nameof(UniverseGen.CreateGalaxy), new[] { typeof(GameDesc) }),
            GalaxyTablePatches.GrowWithStars, 1, 2, Own(typeof(Needs), nameof(Needs.GrowGalaxyTables)), instruction => instruction.StoresField(stars));
        yield return Constant("ImportRuntimeData", AccessTools.Method(typeof(GalaxyData), nameof(GalaxyData.ImportRuntimeData)),
            GalaxyTablePatches.ImportAllPlanets, 2, 2, Own(typeof(Needs), nameof(Needs.ImportLoop)), Sizing.GameAstroPoses);
        yield return Constant("CreateGalaxyAstroBuffer", AccessTools.Method(typeof(SectorModel), nameof(SectorModel.CreateGalaxyAstroBuffer)),
            SectorModelPatches.SizeFromGalaxy, SectorModelPatches.Sites, 2, Own(typeof(Needs), nameof(Needs.PoseTable)), Sizing.GameAstroPoses);
        yield return Constant("SetForNewGame", AccessTools.Method(typeof(SpaceSector), nameof(SpaceSector.SetForNewGame)),
            HivePatches.SeedEveryStar, 1, 2, Own(typeof(Needs), nameof(Needs.HiveBound)), HivePatches.SeededStars);
        yield return Constant("RandomPoses", AccessTools.Method(typeof(UniverseGen), "RandomPoses"),
            StarPositionPatches.MoreRounds, 1, 2, Own(typeof(Sizing), nameof(Sizing.WalkRounds)), StarPositionPatches.GameRounds);
        yield return Constant("FilterInit", AccessTools.Method(typeof(UISV_FilterResult), nameof(UISV_FilterResult.Init)),
            FilterTablePatches.SizeTable, 1, 1, Own(typeof(Needs), nameof(Needs.PlayedTable)), Sizing.GameFilterTable);
        foreach (var name in FilterBoundPatches.Methods)
            yield return Constant("Filter." + name, AccessTools.Method(typeof(UISV_FilterResult), name), FilterBoundPatches.BoundByTable, 1, 3,
                Own(typeof(Sizing), nameof(Sizing.Current)), Sizing.GameFilterTable);
    }

    public static IEnumerable<object[]> Names() => Cases().Select(item => new object[] { item.Name });

    private static Case Find(string name) => Cases().Single(item => item.Name == name);

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void AddsOnlyItsCallsAtTheSites(string name)
    {
        var item = Find(name);
        Check.IsNotNull(item.Target, "target not found");
        var original = IlReader.Read(item.Target);
        var result = item.Run(IlReader.Read(item.Target)).ToList();
        Check.AreEqual(original.Count + item.Sites * item.Added, result.Count);
        // Every game instruction stays, in order: what is not one of them was added.
        var added = new List<int>();
        for (int at = 0, next = 0; at < result.Count; at++)
        {
            if (next < original.Count && result[at].opcode == original[next].opcode && Equals(result[at].operand, original[next].operand))
                next++;
            else
                added.Add(at);
        }
        Check.AreEqual(item.Sites * item.Added, added.Count);
        Check.AreEqual(item.Sites, result.Count(instruction => instruction.Calls(item.Helper)));
        // Each addition is a run that follows the game's anchor right away.
        for (var site = 0; site < item.Sites; site++)
        {
            var first = added[site * item.Added];
            Check.IsTrue(added.Skip(site * item.Added).Take(item.Added).SequenceEqual(Enumerable.Range(first, item.Added)), "the addition is not one run");
            Check.IsTrue(item.Anchor(result[first - 1]), $"site {site} does not follow its anchor");
            Check.IsTrue(result[first + item.Added - 1].Calls(item.Helper));
        }
    }

    [TestMethod]
    [DynamicData(nameof(Names))]
    public void FailsWhenASiteIsGone(string name)
    {
        var item = Find(name);
        var code = IlReader.Read(item.Target);
        code.RemoveAt(code.FindIndex(instruction => item.Anchor(instruction)));
        Check.ThrowsExactly<InvalidOperationException>(() => _ = item.Run(code).ToList());
    }

    [TestMethod]
    public void RoundsAreTheWalksOuterLoop()
    {
        var code = StarPositionPatches.MoreRounds(IlReader.Read(AccessTools.Method(typeof(UniverseGen), "RandomPoses"))).ToList();
        var at = code.FindIndex(instruction => instruction.Calls(AccessTools.Method(typeof(Sizing), nameof(Sizing.WalkRounds))));
        // The round counter: load, dup, 1, add, store, then the 256 and the branch back.
        Check.AreEqual(OpCodes.Dup, code[at - 6].opcode);
        Check.AreEqual(OpCodes.Ldc_I4_1, code[at - 5].opcode);
        Check.AreEqual(OpCodes.Add, code[at - 4].opcode);
        Check.IsTrue(code[at - 2].LoadsConstant(256));
        Check.AreEqual(OpCodes.Ldarg_1, code[at - 1].opcode);
        Check.IsTrue(code[at + 1].opcode.FlowControl == FlowControl.Cond_Branch);
    }
}
