namespace Strobify.Dmx;

public enum DmxConnectionState
{
    /// <summary>Frames are being accepted by the output.</summary>
    Connected,

    /// <summary>The output couldn't be opened or stopped accepting frames. The loop keeps retrying.</summary>
    Disconnected,
}

/// <param name="Error">Why the output is disconnected; null when connected.</param>
public sealed record DmxConnectionStatus(DmxConnectionState State, Exception? Error = null);

/// <summary>
/// Repeatedly sends the universe's current frame out through an
/// IDmxOutput at a fixed interval. DMX fixtures only hold their state
/// while frames keep arriving, so this has to run continuously, not just
/// whenever a value changes.
///
/// The loop owns the output: it opens it, and if opening or sending fails
/// (e.g. the dongle was unplugged) it closes it and keeps trying to open a
/// new one until it's stopped. All of that happens on the loop's own
/// thread, so a slow or stuck port never blocks the caller.
/// </summary>
public class DmxTransmitLoop : IDisposable
{
    /// <summary>Pause before reopening an output that had been working, so a brief glitch recovers quickly.</summary>
    private const int FirstRetryDelayMs = 100;

    /// <summary>Longest Stop() waits for the thread. Must exceed the serial outputs' write timeout.</summary>
    private const int StopTimeoutMs = 1500;

    private readonly DmxUniverse _universe;
    private readonly Func<IDmxOutput> _openOutput;
    private readonly int _intervalMs;
    private readonly int _retryDelayMs;

    private CancellationTokenSource? _cts;
    private Thread? _thread;

    /// <summary>
    /// Raised on the loop's thread when the connection state or the error
    /// message changes. Handlers must not block: UI code should use
    /// Dispatcher.BeginInvoke, not Invoke.
    /// </summary>
    public event Action<DmxConnectionStatus>? StatusChanged;

    /// <param name="universe">Where the frames come from.</param>
    /// <param name="openOutput">Opens the output. Called again for every reconnect attempt; should throw if it can't open.</param>
    /// <param name="intervalMs">Pause between frames.</param>
    /// <param name="retryDelayMs">Pause between reconnect attempts.</param>
    public DmxTransmitLoop(DmxUniverse universe, Func<IDmxOutput> openOutput, int intervalMs = 25, int retryDelayMs = 1000)
    {
        _universe = universe;
        _openOutput = openOutput;
        _intervalMs = intervalMs;
        _retryDelayMs = retryDelayMs;
    }

    public void Start()
    {
        if (_thread != null)
            return;

        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _thread = new Thread(() => Run(token)) { IsBackground = true, Name = "DMX output" };
        _thread.Start();
    }

    /// <summary>
    /// Stops sending and closes the output. If the output is stuck, this
    /// returns after a short timeout and the thread closes it when it can.
    /// </summary>
    public void Stop()
    {
        _cts?.Cancel();
        _thread?.Join(StopTimeoutMs);

        _thread = null;
        _cts = null;
    }

    public void Dispose() => Stop();

    private void Run(CancellationToken token)
    {
        DmxConnectionStatus? lastStatus = null;

        while (!token.IsCancellationRequested)
        {
            IDmxOutput? output = null;
            var wasConnected = false;

            try
            {
                output = _openOutput();

                while (!token.IsCancellationRequested)
                {
                    output.Send(_universe.Snapshot());

                    // Only a frame that went out proves the connection works.
                    if (!wasConnected)
                    {
                        wasConnected = true;
                        Report(new DmxConnectionStatus(DmxConnectionState.Connected), ref lastStatus);
                    }

                    token.WaitHandle.WaitOne(_intervalMs);
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                    Report(new DmxConnectionStatus(DmxConnectionState.Disconnected, ex), ref lastStatus);
            }
            finally
            {
                Close(output);
            }

            token.WaitHandle.WaitOne(wasConnected ? FirstRetryDelayMs : _retryDelayMs);
        }
    }

    private void Report(DmxConnectionStatus status, ref DmxConnectionStatus? last)
    {
        if (last?.State == status.State && last.Error?.Message == status.Error?.Message)
            return;

        last = status;

        try
        {
            StatusChanged?.Invoke(status);
        }
        catch
        {
            // A faulty status display must never stop the lights.
        }
    }

    private static void Close(IDmxOutput? output)
    {
        try
        {
            output?.Dispose();
        }
        catch
        {
            // Closing a port whose device has been unplugged can throw.
        }
    }
}
