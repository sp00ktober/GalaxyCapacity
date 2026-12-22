using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GalaxyCapacity.Tests;

[TestClass]
public class SizingTests
{
    [TestMethod]
    [DataRow(Sizing.GameAstroPoses, 1, Sizing.GameAstroPoses)]
    [DataRow(Sizing.GameAstroPoses, 80, Sizing.GameAstroPoses)]
    [DataRow(Sizing.GameAstroPoses, 255, Sizing.GameAstroPoses)]
    [DataRow(Sizing.GameAstroData, 256, Sizing.GameAstroData)]
    [DataRow(Sizing.GameAstroPoses, 256, 25700)]
    [DataRow(Sizing.GameAstroData, 257, 25800)]
    [DataRow(Sizing.GameAstroPoses, 1024, 102500)]
    [DataRow(Sizing.GameFilterTable, 1024, Sizing.GameFilterTable)]
    [DataRow(Sizing.GameAstroPoses, 2048, 204900)]
    public void AstroTableHoldsTheLastStarsPlanetsAndNeverFallsUnderTheGames(int game, int maxStarId, int expected)
    {
        Check.AreEqual(expected, Sizing.AstroTable(game, maxStarId));
        // The last astro id of the last star: its ninety-nine planets.
        Check.IsTrue(Sizing.AstroTable(game, maxStarId) > maxStarId * Sizing.AstrosPerStar + 99);
    }

    [TestMethod]
    public void TableForTheLastStarOf2048FitsTheGamesAstroBound() =>
        Check.AreEqual(204899 + 1, Sizing.AstroTable(Sizing.GameAstroPoses, 2048));

    [TestMethod]
    [DataRow(64 * 4)]
    [DataRow(80 * 4)]
    [DataRow(255 * 4)]
    [DataRow(1)]
    public void WalkKeepsTheGamesRoundsForTheCountsItCanPlace(int rawCount) => Check.AreEqual(256, Sizing.WalkRounds(256, rawCount));

    [TestMethod]
    [DataRow(255 * 4 + 1)]
    [DataRow(1024 * 4)]
    [DataRow(2048 * 4)]
    public void WalkGetsOneRoundPerRawPositionBeyond(int rawCount) => Check.AreEqual(rawCount, Sizing.WalkRounds(256, rawCount));

    [TestMethod]
    public void GrowKeepsWhatTheTableHoldsAndNeverShrinks()
    {
        var table = new[] { 1, 2, 3 };
        var same = table;
        Sizing.Grow(ref table, 2);
        Check.AreSame(same, table);
        Sizing.Grow(ref table, 3);
        Check.AreSame(same, table);
        Sizing.Grow(ref table, 5);
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 0, 0 }, table);
        int[] none = null;
        Sizing.Grow(ref none, 2);
        Check.AreEqual(2, none.Length);
    }

    [TestMethod]
    public void CurrentIsTheTablesLengthOrTheGamesWhenThereIsNone()
    {
        Check.AreEqual(Sizing.GameFilterTable, Sizing.Current(Sizing.GameFilterTable, null));
        Check.AreEqual(Sizing.GameFilterTable, Sizing.Current(Sizing.GameFilterTable, new byte[10]));
        Check.AreEqual(204900, Sizing.Current(Sizing.GameFilterTable, new byte[204900]));
    }
}
