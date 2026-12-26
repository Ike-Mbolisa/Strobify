using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Strobify.Dmx;

/// <summary>
/// Finds the COM port of a USB-DMX dongle by the driver behind it, so
/// nothing depends on a fixed port number (Windows can assign a new one
/// when the dongle moves to another USB socket).
/// </summary>
public static class DmxPortFinder
{
    // Driver device names, in order of preference: FTDI (e.g. Eurolite
    // USB-DMX512-PRO MK2), then Silicon Labs CP210x.
    private static readonly string[] DriverPrefixes = [@"\Device\VCP", @"\Device\Silabser"];

    /// <summary>Returns e.g. "COM8". Throws if no supported dongle is connected.</summary>
    [SupportedOSPlatform("windows")]
    public static string Find()
    {
        // Windows keeps this key in step with the ports present right now.
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM");

        var ports = key?.GetValueNames()
            .Select(name => (Device: name, Port: key.GetValue(name) as string ?? ""))
            .ToList() ?? [];

        return Choose(ports) ?? throw new IOException("No USB-DMX interface found. Is it plugged in?");
    }

    /// <summary>Picks the port to use from (driver device name, COM port) pairs, or null if none is a supported dongle.</summary>
    public static string? Choose(IReadOnlyCollection<(string Device, string Port)> ports)
    {
        foreach (var prefix in DriverPrefixes)
        {
            var match = ports
                .Where(p => p.Port != "" && p.Device.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Device, StringComparer.OrdinalIgnoreCase)
                .Select(p => p.Port)
                .FirstOrDefault();

            if (match != null)
                return match;
        }

        return null;
    }
}
