using System;

namespace GalaxyCapacity;

// What the game's tables need for a galaxy. Each answer is at least the game's own size, so a small galaxy costs what it does today.
internal static class Sizing
{
    // A star id owns the astro ids id * 100 .. id * 100 + 99: the star itself and its planets.
    internal const int AstrosPerStar = 100;

    // GalaxyData's own tables, the sector model's pose arrays and the speed tip table, as the game sizes them.
    internal const int GameAstroData = 25700;
    internal const int GameAstroPoses = 25600;
    internal const int GameFilterTable = 102500;

    // Raw positions asked for by the stars the game allows (four per star, 255): up to this the walk stays as the game has it.
    internal const int GameWalkRawLimit = 4 * 255;

    // Length of a table indexed by astro id for stars up to maxStarId.
    internal static int AstroTable(int game, int maxStarId) => Math.Max(game, (maxStarId + 1) * AstrosPerStar);

    // Rounds of the star position walk: the game's own up to what it can place, then enough for the raw count.
    internal static int WalkRounds(int game, int rawCount) => rawCount <= GameWalkRawLimit ? game : Math.Max(game, rawCount);

    // The length of the filter table that exists, never under the game's.
    internal static int Current(int game, byte[] table) => table == null ? game : Math.Max(game, table.Length);

    // Grows a table to length; never shrinks it, and keeps what it holds.
    internal static void Grow<T>(ref T[] table, int length)
    {
        if (table != null && table.Length >= length)
            return;
        Array.Resize(ref table, length);
    }
}
