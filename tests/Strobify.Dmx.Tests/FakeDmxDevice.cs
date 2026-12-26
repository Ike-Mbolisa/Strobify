using Strobify.Dmx;

namespace Strobify.Dmx.Tests;

/// <summary>A pretend USB-DMX dongle that can be unplugged, or made to hang, on command.</summary>
internal sealed class FakeDmxDevice
{
    private int _openCount, _closeCount, _frameCount;

    public volatile bool PluggedIn = true;
    public volatile byte[] LastFrame = [];

    /// <summary>While reset, Send blocks, like a serial write that never completes.</summary>
    public ManualResetEventSlim NotStuck { get; } = new(true);

    public int OpenCount => Volatile.Read(ref _openCount);
    public int CloseCount => Volatile.Read(ref _closeCount);
    public int FrameCount => Volatile.Read(ref _frameCount);

    public IDmxOutput Open()
    {
        if (!PluggedIn)
            throw new IOException("Not plugged in.");

        Interlocked.Increment(ref _openCount);
        return new Output(this);
    }

    private sealed class Output(FakeDmxDevice device) : IDmxOutput
    {
        public void Send(ReadOnlySpan<byte> channels)
        {
            device.NotStuck.Wait();

            if (!device.PluggedIn)
                throw new IOException("Unplugged.");

            device.LastFrame = channels.ToArray();
            Interlocked.Increment(ref device._frameCount);
        }

        public void Dispose()
        {
            Interlocked.Increment(ref device._closeCount);

            // Real ports can throw when closed after the device has gone.
            if (!device.PluggedIn)
                throw new IOException("Can't close: device is gone.");
        }
    }
}
