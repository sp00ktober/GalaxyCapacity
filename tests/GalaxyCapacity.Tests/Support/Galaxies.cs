using System.Linq;
using System.Runtime.CompilerServices;

namespace GalaxyCapacity.Tests.Support;

// Galaxies, a game and a sector made without the engine: only the fields the helpers read.
internal static class Galaxies
{
    internal static GalaxyData Of(int starCount, int planetsEach = 0)
    {
        var galaxy = new GalaxyData
        {
            starCount = starCount,
            stars = Enumerable.Range(1, starCount).Select(id => new StarData { id = id, planets = new PlanetData[planetsEach], planetCount = planetsEach }).ToArray()
        };
        return galaxy;
    }

    internal static SectorModel ModelOf(GalaxyData galaxy)
    {
        var model = Bare<SectorModel>();
        model.gameData = Bare<GameData>();
        model.gameData.galaxy = galaxy;
        return model;
    }

    internal static SpaceSector SectorOf(GalaxyData galaxy)
    {
        var sector = Bare<SpaceSector>();
        sector.galaxy = galaxy;
        return sector;
    }

    // An instance whose constructor did not run: the engine's base classes cannot be made here.
    internal static T Bare<T>() where T : class => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
}
