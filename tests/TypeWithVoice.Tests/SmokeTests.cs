using Xunit;

namespace TypeWithVoice.Tests;

public class SmokeTests
{
    [Fact(DisplayName = "SMOKE app and tests run as 64-bit")]
    public void Runs_as_64_bit() => Assert.Equal(8, IntPtr.Size);

    [Fact(DisplayName = "SMOKE models group is selectable")]
    [Trait("Category", "Models")]
    public void App_assembly_is_loadable() =>
        Assert.Equal("TypeWithVoice", typeof(App.App).Assembly.GetName().Name);
}
