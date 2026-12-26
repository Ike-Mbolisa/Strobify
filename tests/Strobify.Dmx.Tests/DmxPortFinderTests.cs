using Strobify.Dmx;

namespace Strobify.Dmx.Tests;

public class DmxPortFinderTests
{
    [Fact]
    public void Prefers_ftdi_and_ignores_bluetooth() =>
        Assert.Equal("COM8", DmxPortFinder.Choose(
            [(@"\Device\BthModem0", "COM3"), (@"\Device\Silabser0", "COM6"), (@"\Device\VCP0", "COM8")]));

    [Fact]
    public void Falls_back_to_silicon_labs() =>
        Assert.Equal("COM6", DmxPortFinder.Choose([(@"\Device\BthModem0", "COM3"), (@"\Device\Silabser0", "COM6")]));

    [Fact]
    public void Returns_null_when_only_bluetooth_ports_exist() =>
        Assert.Null(DmxPortFinder.Choose([(@"\Device\BthModem0", "COM3")]));
}
