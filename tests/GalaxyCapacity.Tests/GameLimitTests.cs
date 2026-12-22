using System;
using System.Globalization;
using System.Linq;
using System.Reflection.Emit;
using GalaxyCapacity.Patches;
using GalaxyCapacity.Tests.Support;
using HarmonyLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TitanWorlds.Api;

namespace GalaxyCapacity.Tests;

// The limits this mod leaves to the game must hold for the highest galaxy it asks for. A game update that lowers one fails here.
[TestClass]
public class GameLimitTests
{
    private const int Stars = 2048;
    private const int LastAstroId = Stars * Sizing.AstrosPerStar + Sizing.AstrosPerStar - 1;

    // L7: the speed tip table grows before each method that fills it; a new filler would index past it.
    [TestMethod]
    public void OnlyThePatchedMethodsFillTheSpeedTipTable()
    {
        CollectionAssert.AreEqual(new[] { "AddEntryDataWithFactory" }, Callers("AddSubTipEntryData"));
        CollectionAssert.AreEqual(SpeedTipPatches.Fillers.OrderBy(name => name, StringComparer.Ordinal).ToArray(), Callers("AddEntryDataWithFactory"));
    }

    private static string[] Callers(string name)
    {
        var callee = AccessTools.Method(typeof(UIReferenceSpeedTip), name);
        return AccessTools.GetDeclaredMethods(typeof(UIReferenceSpeedTip)).Where(method => method.GetMethodBody() != null)
            .Where(method => IlReader.Read(method).Any(instruction => instruction.Calls(callee))).Select(method => method.Name)
            .OrderBy(caller => caller, StringComparer.Ordinal).ToArray();
    }

    // L3: the nearest-star distance table is indexed by star index.
    [TestMethod]
    public void TheSectorModelsDistanceTableHoldsEveryStar()
    {
        var code = IlReader.Read(AccessTools.GetDeclaredConstructors(typeof(SectorModel)).Single(constructor => !constructor.IsStatic));
        var tables = Enumerable.Range(1, code.Count - 1).Where(at => code[at].opcode == OpCodes.Newarr && (Type)code[at].operand == typeof(double))
            .Select(at => Convert.ToInt32(code[at - 1].operand, CultureInfo.InvariantCulture)).ToList();
        CollectionAssert.AreEqual(new[] { Stars }, tables);
    }

    // L4: the astro id tests and hashes stop at star 2048's last planet.
    [TestMethod]
    [DataRow(typeof(SpaceSector), nameof(SpaceSector.IsGalaxyAstro))]
    [DataRow(typeof(SpaceSector), nameof(SpaceSector.IsPlanetAstro))]
    [DataRow(typeof(SpaceSector), nameof(SpaceSector.IsStarAstro))]
    [DataRow(typeof(SectorPhysics), nameof(SectorPhysics.HashPhysBlock))]
    [DataRow(typeof(SectorAudio), nameof(SectorAudio.HashAuBlock))]
    public void TheGamesAstroBoundReachesTheLastStarOf2048(Type type, string name)
    {
        var bounds = IlReader.Read(AccessTools.Method(type, name)).Where(instruction => instruction.opcode == OpCodes.Ldc_I4)
            .Select(instruction => (int)instruction.operand).Where(value => value > 100000 && value < 1000000).ToList();
        CollectionAssert.AreEqual(new[] { LastAstroId }, bounds);
    }

    // L13: the physics chunk of an astro is a hash into 32768 chunks; stars past 127 share a chunk, which the raycast tolerates.
    [TestMethod]
    public void EveryGalaxyAstroHashesIntoThePhysicsChunks()
    {
        var chunks = IlReader.Read(AccessTools.Method(typeof(SectorPhysics), nameof(SectorPhysics.HashPhysBlock)));
        Check.IsTrue(chunks.Count > 0);
        for (var astroId = 100; astroId <= LastAstroId; astroId++)
        {
            var hash = SectorPhysics.HashPhysBlock(astroId);
            Check.IsTrue(hash >= 0 && hash < 32768, $"astro {astroId} hashes to {hash}");
        }
    }

    // The call TitanLimit makes is the one Titan Worlds' API has.
    [TestMethod]
    public void TitanWorldsLimitIsRaisedToItsCeiling()
    {
        TitanLimit.Raise("dsp.galaxycapacity");
        Check.AreEqual(StarCapacity.Ceiling, StarCapacity.MaxStars);
        Check.AreEqual("dsp.galaxycapacity", StarCapacity.RaisedBy);
        Check.AreEqual(Stars, StarCapacity.Ceiling);
    }
}
