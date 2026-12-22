using System.Runtime.CompilerServices;
using TitanWorlds.Api;

namespace GalaxyCapacity;

// The only code that names Titan Worlds' types. It runs only when Titan Worlds is loaded: it is not inlined, so the runtime
// resolves those types when it is called and not before.
internal static class TitanLimit
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Raise(string guid) => StarCapacity.Raise(guid, StarCapacity.Ceiling);
}
