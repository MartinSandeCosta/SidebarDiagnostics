using System.Threading.Channels;

namespace Sidebar.Core.Tests;

public sealed class SamplingTests
{
    private sealed class Clock : ISamplingClock
    {
        private readonly object _gate = new();
        private long _now;
        private readonly List<(long Due, TaskCompletionSource Completion)> _pending = [];
        public Channel<int> Delays { get; } = Channel.CreateUnbounded<int>();
        public long NowMs { get { lock (_gate) return _now; } }

        public Task DelayAsync(int milliseconds, CancellationToken cancellationToken)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_gate) _pending.Add((_now + milliseconds, completion));
            Delays.Writer.TryWrite(milliseconds);
            return completion.Task.WaitAsync(cancellationToken);
        }

        public void Advance(long milliseconds)
        {
            lock (_gate)
            {
                _now += milliseconds;
                foreach (var item in _pending.Where(p => p.Due <= _now)) item.Completion.TrySetResult();
                _pending.RemoveAll(p => p.Due <= _now);
            }
        }
    }

    private static Task<T> Next<T>(ChannelReader<T> reader) =>
        reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    [Fact]
    public async Task Stalled_reader_does_not_block_others_and_restart_rejects_late_results()
    {
        var clock = new Clock();
        var readings = Channel.CreateUnbounded<Reading>();
        using var runner = new SamplingRunner(clock, r => readings.Writer.TryWrite(r));
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stalled = new TaskCompletionSource<double?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var slow = new SamplingSource(new("slow", ReadingUnit.Percent, 100), async token =>
        {
            entered.TrySetResult(token);
            var result = await stalled.Task;
            finished.TrySetResult();
            return result;
        });
        var fast = new SamplingSource(new("fast", ReadingUnit.Percent, 100), _ => Task.FromResult<double?>(42));
        runner.Start([slow, fast]);
        var oldToken = await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("fast", (await Next(readings.Reader)).Series.Id);
        Assert.Equal(100, await Next(clock.Delays.Reader));
        clock.Advance(100);
        Assert.Equal(100, (await Next(readings.Reader)).AtMs);
        Assert.Equal(100, await Next(clock.Delays.Reader));

        runner.Stop();
        Assert.True(oldToken.IsCancellationRequested);
        clock.Advance(900);
        runner.Start([fast]);
        var restarted = await Next(readings.Reader);
        Assert.Equal(1000, restarted.AtMs);
        Assert.Equal(1000, runner.NowMs);
        stalled.SetResult(99);
        await finished.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(100, await Next(clock.Delays.Reader));
        clock.Advance(100);
        var next = await Next(readings.Reader);
        Assert.Equal("fast", next.Series.Id);
        Assert.Equal(1100, next.AtMs);
    }

    [Fact]
    public async Task Errors_are_reported_with_bounded_independent_backoff()
    {
        var clock = new Clock();
        var readings = Channel.CreateUnbounded<Reading>();
        using var runner = new SamplingRunner(clock, r => readings.Writer.TryWrite(r));
        int calls = 0;
        var source = new SamplingSource(new("gpu", ReadingUnit.Percent, 10), _ =>
            ++calls switch
            {
                1 => Task.FromException<double?>(new UnauthorizedAccessException()),
                2 => Task.FromException<double?>(new IOException()),
                _ => Task.FromResult<double?>(30)
            });
        runner.Start([source]);
        Assert.Equal(ReadingStatus.Denied, (await Next(readings.Reader)).Status);
        Assert.Equal(20, await Next(clock.Delays.Reader));
        clock.Advance(20);
        Assert.Equal(ReadingStatus.Missing, (await Next(readings.Reader)).Status);
        Assert.Equal(40, await Next(clock.Delays.Reader));
        clock.Advance(40);
        Assert.Equal(30, (await Next(readings.Reader)).Value);
        Assert.Equal(10, await Next(clock.Delays.Reader));
    }

    [Fact]
    public async Task Synchronously_blocked_reader_does_not_prevent_stop_or_other_readers()
    {
        var clock = new Clock();
        var readings = Channel.CreateUnbounded<Reading>();
        using var runner = new SamplingRunner(clock, r => readings.Writer.TryWrite(r));
        using var unblock = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var exited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var blocking = new SamplingSource(new("blocked", ReadingUnit.Percent, 10), _ =>
        {
            entered.TrySetResult();
            unblock.Wait();
            exited.TrySetResult();
            return Task.FromResult<double?>(1);
        });
        try
        {
            runner.Start([blocking, new(new("other", ReadingUnit.Percent, 10), _ => Task.FromResult<double?>(2))]);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("other", (await Next(readings.Reader)).Series.Id);
            runner.Stop();
        }
        finally { unblock.Set(); }
        await exited.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Restart_creates_a_history_gap_and_does_not_count_sleep_towards_an_alert()
    {
        var clock = new Clock();
        var cpu = new SeriesDescription("cpu", ReadingUnit.Percent, 100);
        var session = new MonitoringSession([cpu], new Dictionary<string, AlertRule>
        {
            [cpu.Id] = new(openForMs: 100, enabled: true)
        });
        using var runner = new SamplingRunner(clock, reading => session.Append(reading));
        var source = new SamplingSource(cpu, _ => Task.FromResult<double?>(99));
        runner.Start([source]);
        Assert.Equal(100, await Next(clock.Delays.Reader));
        runner.Stop();
        clock.Advance(10_000);
        runner.Start([source]);
        Assert.Equal(100, await Next(clock.Delays.Reader));
        var resumed = session.Capture(cpu.Id, runner.NowMs, 1);
        Assert.Equal(10_000, Assert.Single(resumed.History.BreakBeforeMs));
        Assert.Empty(resumed.Events);
        clock.Advance(100);
        Assert.Equal(100, await Next(clock.Delays.Reader));
        Assert.Equal(10_100, Assert.Single(session.Capture(cpu.Id, runner.NowMs, 1).Events).AtMs);
    }
}
