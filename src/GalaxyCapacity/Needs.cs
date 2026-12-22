using System;
using System.Linq;

namespace GalaxyCapacity;

// What the live galaxy asks of the tables: the helpers the patched game code calls.
internal static class Needs
{
    internal static int MaxStarId(GalaxyData galaxy) =>
        galaxy?.stars == null ? 0 : galaxy.stars.Where(star => star != null).Select(star => star.id).DefaultIfEmpty(0).Max();

    internal static int PlanetCount(GalaxyData galaxy) =>
        galaxy?.stars == null ? 0 : galaxy.stars.Where(star => star != null).Sum(star => star.planetCount);

    // GalaxyData's tables, before the stars are made: only their number is known, and a star's id is its index + 1.
    internal static void GrowGalaxyTables(GalaxyData galaxy)
    {
        var length = Sizing.AstroTable(Sizing.GameAstroData, galaxy.starCount);
        Sizing.Grow(ref galaxy.astrosData, length);
        Sizing.Grow(ref galaxy.astrosFactory, length);
    }

    // The sector model's pose arrays and buffers, for the galaxy of the game it belongs to.
    internal static int PoseTable(int game, SectorModel model) =>
        Sizing.AstroTable(game, MaxStarId(model.gameData?.galaxy));

    // A UI table of astro ids, for the galaxy being played.
    internal static int PlayedTable(int game) => Sizing.AstroTable(game, MaxStarId(GameMain.galaxy));

    // Planets a saved galaxy can list: the loops of the runtime import stop at this many.
    internal static int ImportLoop(int game, GalaxyData galaxy) => Math.Max(game, PlanetCount(galaxy));

    // Stars that get their initial hives: every star of the galaxy, as the game's own rule gives them to all of its stars.
    internal static int HiveBound(int game, SpaceSector sector) => Math.Max(game, sector.galaxy.starCount);
}
