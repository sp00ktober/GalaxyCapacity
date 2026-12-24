using System.Collections.Generic;

namespace GalaxyCapacity;

// Which patch classes could not be applied; Titan Worlds' limit is raised only when none failed.
internal sealed class InstallResult
{
    private readonly List<string> _failed = new();

    internal IReadOnlyList<string> Failed => _failed;

    internal void Fail(string patchClass) => _failed.Add(patchClass);

    // Null when every class applied, else why the limit stays.
    internal string LimitWarning() => _failed.Count == 0 ? null :
        $"Titan Worlds' star limit stays as it is: the tables are not all resized ({string.Join(", ", _failed)} not applied).";
}
