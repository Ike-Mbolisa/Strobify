using System.Collections.Concurrent;
using System.Diagnostics;
using Strobify.Dmx;

namespace Strobify.Dmx.Tests;

public class DmxTransmitLoopTests
{
    private readonly DmxUniverse _universe = new();
    private readonly FakeDmxDevice _device = new();
    private readonly ConcurrentQueue<DmxConnectionStatus> _statuses = new();

    private DmxTransmitLoop StartLoop(Action<DmxConnectionStatus>? onStatus = null)
    {
        var loop = new DmxTransmitLoop(_universe, _device.Open, intervalMs: 1, retryDelayMs: 10);
        loop.StatusChanged += _statuses.Enqueue;
        loop.StatusChanged += onStatus;
        loop.Start();
        return loop;
    }

    private DmxConnectionState[] States => _statuses.Select(s => s.State).ToArray();

    private static void WaitUntil(Func<bool> condition) =>
        Assert.True(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(5)), "Timed out waiting.");

    private void WaitForMoreFrames()
    {
        var before = _device.FrameCount;
        WaitUntil(() => _device.FrameCount > before + 2);
    }

    [Fact]
    public void Sends_the_current_universe_and_reports_connected_once()
    {
        _universe.Set(7, 200);
        using var loop = StartLoop();

        WaitForMoreFrames();

        Assert.Equal(200, _device.LastFrame[6]);
        Assert.Equal([DmxConnectionState.Connected], States);
    }

    [Fact]
    public void Reconnects_after_unplugging_and_sends_the_latest_values()
    {
        using var loop = StartLoop();
        WaitForMoreFrames();

        _device.PluggedIn = false;
        WaitUntil(() => _statuses.Any(s => s.State == DmxConnectionState.Disconnected));
        _universe.Set(1, 99);
        _device.PluggedIn = true;
        WaitForMoreFrames();

        Assert.Equal(99, _device.LastFrame[0]);
        Assert.Equal(DmxConnectionState.Connected, States[^1]);
        Assert.Equal(2, _device.OpenCount);
        Assert.Equal(1, _device.CloseCount);
    }

    [Fact]
    public void Connects_when_the_device_is_plugged_in_after_startup()
    {
        _device.PluggedIn = false;
        using var loop = StartLoop();
        WaitUntil(() => !_statuses.IsEmpty);

        _device.PluggedIn = true;
        WaitForMoreFrames();

        Assert.Equal([DmxConnectionState.Disconnected, DmxConnectionState.Connected], States);
    }

    [Fact]
    public void Repeated_identical_failures_are_reported_once()
    {
        _device.PluggedIn = false;
        using var loop = StartLoop();
        Thread.Sleep(200);

        Assert.Single(_statuses);
    }

    [Fact]
    public void A_status_handler_that_throws_does_not_stop_output()
    {
        using var loop = StartLoop(_ => throw new InvalidOperationException("Broken display"));

        WaitForMoreFrames();
    }

    [Fact]
    public void Stop_closes_the_output_and_sends_nothing_more()
    {
        var loop = StartLoop();
        WaitForMoreFrames();

        loop.Stop();
        var frames = _device.FrameCount;
        Thread.Sleep(50);

        Assert.Equal(frames, _device.FrameCount);
        Assert.Equal(1, _device.CloseCount);
    }

    [Fact]
    public void Stop_returns_even_if_a_send_is_stuck_and_closes_it_later()
    {
        var loop = StartLoop();
        WaitForMoreFrames();
        _device.NotStuck.Reset();
        Thread.Sleep(50);

        var elapsed = Stopwatch.StartNew();
        loop.Stop();
        Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(4));
        Assert.Equal(0, _device.CloseCount);

        _device.NotStuck.Set();
        WaitUntil(() => _device.CloseCount == 1);
    }
}
