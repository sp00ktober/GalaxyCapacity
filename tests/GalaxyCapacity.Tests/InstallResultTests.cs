using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GalaxyCapacity.Tests;

// When Titan Worlds' limit may be raised.
[TestClass]
public class InstallResultTests
{
    [TestMethod]
    public void NoFailedClassLeavesNothingToWarnAbout()
    {
        Check.IsNull(new InstallResult().LimitWarning());
    }

    [TestMethod]
    public void FailedClassesAreNamedAndKeepTheLimit()
    {
        var result = new InstallResult();
        result.Fail("SectorModelPatches");
        result.Fail("HivePatches");
        var warning = result.LimitWarning();
        Check.IsNotNull(warning);
        StringAssert.Contains(warning, "SectorModelPatches");
        StringAssert.Contains(warning, "HivePatches");
        StringAssert.Contains(warning, "stays as it is");
    }
}
