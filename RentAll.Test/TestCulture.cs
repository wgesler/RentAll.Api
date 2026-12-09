using System.Globalization;
using System.Runtime.CompilerServices;

namespace RentAll.Test;

// Same fixed culture as RentAll.Api/Program.cs: dates and numbers never follow the machine's regional settings.
internal static class TestCulture
{
    [ModuleInitializer]
    internal static void UseFixedCulture()
    {
        var fixedCulture = new CultureInfo("en-US", useUserOverride: false);
        CultureInfo.DefaultThreadCurrentCulture = fixedCulture;
        CultureInfo.DefaultThreadCurrentUICulture = fixedCulture;
        CultureInfo.CurrentCulture = fixedCulture;
        CultureInfo.CurrentUICulture = fixedCulture;
    }
}
