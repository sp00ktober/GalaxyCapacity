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

// The game's own star placement, run outside the game as the game has it and as the patch changes it.
[TestClass]
public class WalkTests
{
    private static readonly int[] Seeds = Enumerable.Range(1, 12).Select(seed => seed * 7919).ToArray();
    private static readonly MethodInfo Walk = AccessTools.Method(typeof(UniverseGen), "GenerateTempPoses");
    private static readonly MethodInfo Random = AccessTools.Method(typeof(UniverseGen), "RandomPoses");
    private static readonly FieldInfo Poses = AccessTools.Field(typeof(UniverseGen), "tmp_poses");

    private delegate List<(double X, double Y, double Z)> Placer(int seed, int count);

    // The walk with RandomPoses as the transpiler leaves it, made of the game's IL.
    private static Placer Game(Func<IEnumerable<CodeInstruction>, IEnumerable<CodeInstruction>> transpiler)
    {
        var random = IlCompiler.Compile(Random, transpiler(IlReader.Read(Random)));
        var code = IlReader.Read(Walk).Select(instruction => instruction.Calls(Random) ? new CodeInstruction(OpCodes.Call, random) { labels = instruction.labels } : instruction);
        var walk = IlCompiler.Compile(Walk, code);
        return (seed, count) =>
        {
            var placed = (int)walk.Invoke(null, new object[] { seed, count, 4, 2.0, 2.3, 3.5, 0.18 });
            var list = ((List<VectorLF3>)Poses.GetValue(null)).Select(pose => (pose.x, pose.y, pose.z)).ToList();
            Check.AreEqual(placed, list.Count);
            return list;
        };
    }

    [TestMethod]
    public void TheCompiledWalkIsTheGamesOwn()
    {
        var compiled = Game(code => code);
        foreach (var seed in Seeds.Take(3))
        {
            var placed = (int)Walk.Invoke(null, new object[] { seed, 80, 4, 2.0, 2.3, 3.5, 0.18 });
            var game = ((List<VectorLF3>)Poses.GetValue(null)).Select(pose => (pose.x, pose.y, pose.z)).ToList();
            Check.AreEqual(placed, game.Count);
            CollectionAssert.AreEqual(game, compiled(seed, 80));
        }
    }

    [TestMethod]
    [DataRow(64)]
    [DataRow(80)]
    [DataRow(255)]
    public void GalaxiesTheGameCanMakeKeepEveryStarWhereItWas(int count)
    {
        Placer game = Game(code => code), patched = Game(StarPositionPatches.MoreRounds);
        foreach (var seed in Seeds)
        {
            var expected = game(seed, count);
            Check.AreEqual(count, expected.Count, "the game itself places all of them");
            CollectionAssert.AreEqual(expected, patched(seed, count), $"seed {seed}");
        }
    }

    // The game's walk places about 1250 positions, so it ends short of 1500 stars (4 positions each) and more.
    [TestMethod]
    [DataRow(1500)]
    [DataRow(2048)]
    public void BigGalaxiesGetAllTheirStarsWhichTheGameCannotPlace(int count)
    {
        Check.IsTrue(Game(code => code)(Seeds[0], count).Count < count, "the game's walk places them all: this patch is not needed any more");
        AllPlaced(count);
    }

    [TestMethod]
    public void GalaxiesInBetweenKeepTheirCount() => AllPlaced(1024);

    private static void AllPlaced(int count)
    {
        var patched = Game(StarPositionPatches.MoreRounds);
        foreach (var seed in Seeds.Take(3))
        {
            var poses = patched(seed, count);
            Check.AreEqual(count, poses.Count, $"seed {seed}");
            Check.AreEqual(count, poses.Distinct().Count());
        }
    }
}
