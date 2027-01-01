using System.Reflection;
using System.Windows;
using NUnit.Framework;

namespace GitOut;

[SetUpFixture]
public class ThemeResourcesSetUp
{
    // The themes use "pack://application" uris, which WPF resolves from the entry assembly and caches
    // on first use. That is the test host here, so point WPF to GitOut before any test runs.
    [OneTimeSetUp]
    public void UseGitOutAsResourceAssembly()
    {
        Assembly? testHost = Assembly.GetEntryAssembly();
        Assembly.SetEntryAssembly(typeof(App).Assembly);
        _ = Application.ResourceAssembly;
        Assembly.SetEntryAssembly(testHost);
    }
}
