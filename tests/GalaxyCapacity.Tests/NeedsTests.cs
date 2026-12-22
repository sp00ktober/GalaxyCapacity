using System.Linq;
using GalaxyCapacity.Patches;
using GalaxyCapacity.Tests.Support;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GalaxyCapacity.Tests;

// What the helpers the patched game code calls answer for a galaxy.
[TestClass]
public class NeedsTests
{
    [TestMethod]
    public void MaxStarIdAndPlanetCountFollowTheStars()
    {
        var galaxy = Galaxies.Of(300, planetsEach: 3);
        galaxy.stars[10] = null;
        Check.AreEqual(300, Needs.MaxStarId(galaxy));
        Check.AreEqual(299 * 3, Needs.PlanetCount(galaxy));
        Check.AreEqual(0, Needs.MaxStarId(null));
        Check.AreEqual(0, Needs.PlanetCount(new GalaxyData()));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(64)]
    [DataRow(80)]
    [DataRow(255)]
    [DataRow(256)]
    public void GalaxiesTheGameCanHoldKeepItsTables(int starCount)
    {
        var galaxy = new GalaxyData { starCount = starCount };
        AstroData[] data = galaxy.astrosData;
        PlanetFactory[] factories = galaxy.astrosFactory;
        Needs.GrowGalaxyTables(galaxy);
        Check.AreSame(data, galaxy.astrosData);
        Check.AreSame(factories, galaxy.astrosFactory);
        Check.AreEqual(Sizing.GameAstroData, galaxy.astrosData.Length);
    }

    [TestMethod]
    public void BigGalaxiesGetTablesForTheirLastStarsPlanets()
    {
        var galaxy = new GalaxyData { starCount = 1024 };
        galaxy.astrosData[7].id = 7;
        Needs.GrowGalaxyTables(galaxy);
        Check.AreEqual(102500, galaxy.astrosData.Length);
        Check.AreEqual(102500, galaxy.astrosFactory.Length);
        Check.AreEqual(7, galaxy.astrosData[7].id);
        // MultiSun grows the tables for its suns later; they only grow.
        Needs.GrowGalaxyTables(new GalaxyData { starCount = 10, astrosData = galaxy.astrosData, astrosFactory = galaxy.astrosFactory });
        Check.AreEqual(102500, galaxy.astrosData.Length);
    }

    [TestMethod]
    public void TablesAlreadyGrownByAnotherModStay()
    {
        var galaxy = new GalaxyData { starCount = 300, astrosData = new AstroData[150000], astrosFactory = new PlanetFactory[150000] };
        Needs.GrowGalaxyTables(galaxy);
        Check.AreEqual(150000, galaxy.astrosData.Length);
        Check.AreEqual(150000, galaxy.astrosFactory.Length);
    }

    [TestMethod]
    public void PoseTablesAreTheGamesUpTo255StarsAndGrowWithTheGalaxyAfter()
    {
        Check.AreEqual(Sizing.GameAstroPoses, Needs.PoseTable(Sizing.GameAstroPoses, Galaxies.ModelOf(Galaxies.Of(80))));
        Check.AreEqual(Sizing.GameAstroPoses, Needs.PoseTable(Sizing.GameAstroPoses, Galaxies.ModelOf(Galaxies.Of(255))));
        Check.AreEqual(102500, Needs.PoseTable(Sizing.GameAstroPoses, Galaxies.ModelOf(Galaxies.Of(1024))));
        Check.AreEqual(Sizing.GameAstroPoses, Needs.PoseTable(Sizing.GameAstroPoses, Galaxies.ModelOf(null)));
    }

    [TestMethod]
    public void ImportLoopsCoverEveryPlanetOfTheGalaxy()
    {
        Check.AreEqual(Sizing.GameAstroPoses, Needs.ImportLoop(Sizing.GameAstroPoses, Galaxies.Of(80, 10)));
        Check.AreEqual(30000, Needs.ImportLoop(Sizing.GameAstroPoses, Galaxies.Of(1000, 30)));
    }

    [TestMethod]
    public void EveryStarGetsInitialHivesAndTheGamesBoundStaysAsTheFloor()
    {
        Check.AreEqual(100, Needs.HiveBound(100, Galaxies.SectorOf(Galaxies.Of(64))));
        Check.AreEqual(100, Needs.HiveBound(100, Galaxies.SectorOf(Galaxies.Of(100))));
        Check.AreEqual(1024, Needs.HiveBound(100, Galaxies.SectorOf(Galaxies.Of(1024))));
    }

    [TestMethod]
    public void TheSpeedTipTableGrowsWithTheGalaxyAndKeepsItsData()
    {
        var tip = Galaxies.Bare<UIReferenceSpeedTip>();
        RefSpeedSubTipEntryData[] Table() => (RefSpeedSubTipEntryData[])SpeedTipPatches.Table.GetValue(tip);
        SpeedTipPatches.Table.SetValue(tip, new RefSpeedSubTipEntryData[Sizing.GameAstroData]);
        Table()[5].astroId = 5;
        var table = Table();
        SpeedTipPatches.Grow(tip, Galaxies.Of(80));
        Check.AreSame(table, Table());
        SpeedTipPatches.Grow(tip, Galaxies.Of(1024));
        Check.AreEqual(102500, Table().Length);
        Check.AreEqual(5, Table()[5].astroId);
        SpeedTipPatches.Grow(tip, Galaxies.Of(80));
        Check.AreEqual(102500, Table().Length);
        Check.AreEqual(0, Table().Skip(6).Count(entry => entry.astroId != 0));
    }
}
