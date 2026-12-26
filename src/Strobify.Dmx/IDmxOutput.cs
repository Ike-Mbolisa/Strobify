namespace Strobify.Dmx;

/// <summary>
/// A transport that can push one DMX frame (512 channel bytes) out to
/// real hardware. Implementations: FtdiOpenDmxOutput (USB dongle),
/// NullDmxOutput (no hardware -- used when nothing is connected).
/// </summary>
public interface IDmxOutput : IDisposable
{
    /// <summary>Sends one frame. Must throw if it cannot, so DmxTransmitLoop knows to reconnect.</summary>
    void Send(ReadOnlySpan<byte> channels);
}
