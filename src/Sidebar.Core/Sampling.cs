using System.Diagnostics;

namespace Sidebar.Core;

public interface ISamplingClock
{
    long NowMs { get; }
    Task DelayAsync(int milliseconds, CancellationToken cancellationToken);
}

public sealed class SamplingClock : ISamplingClock
{
    private readonly long _origin = Stopwatch.GetTimestamp();
    public long NowMs => (long)Stopwatch.GetElapsedTime(_origin).TotalMilliseconds;
    public Task DelayAsync(int milliseconds, CancellationToken cancellationToken) =>
        Task.Delay(milliseconds, cancellationToken);
}

public sealed record SamplingSource(SeriesDescription Series, Func<CancellationToken, Task<double?>> ReadAsync);

// Source I/O runs independently. The sink is a synchronous, short handoff
// (typically MonitoringSession.Append), never a UI dispatcher or another read.
public sealed class SamplingRunner : IDisposable
{
    private readonly ISamplingClock _clock;
    private readonly Action<Reading> _sink;
    private readonly object _gate = new();
    private Run? _run;
    private readonly long _origin;
    private bool _disposed;
    public long NowMs => Math.Max(0, _clock.NowMs - _origin);

    public SamplingRunner(Action<Reading> sink) : this(new SamplingClock(), sink) { }

    public SamplingRunner(ISamplingClock clock, Action<Reading> sink)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(sink);
        _clock = clock;
        _sink = sink;
        _origin = clock.NowMs;
    }

    private sealed class Run
    {
        public CancellationTokenSource Cancellation { get; } = new();
        public Task[] Workers { get; set; } = [];
    }

    // A restart replaces the active generation without resetting elapsed time.
    // Providers must observe cancellation to release their own hardware handles.
    public void Start(IEnumerable<SamplingSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var list = sources.ToArray();
        if (list.Any(s => s is null || s.Series is null || s.ReadAsync is null) ||
            list.Select(s => s.Series.Id).Distinct(StringComparer.Ordinal).Count() != list.Length)
            throw new ArgumentException("Sources must have readers and unique series IDs.", nameof(sources));

        Run? previous;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            previous = _run;
            var run = new Run();
            _run = run;
            // Each reader gets its own worker, including readers that block before returning a Task.
            run.Workers = list.Select(source => Task.Run(() => SampleAsync(run, source))).ToArray();
        }
        if (previous is not null) _ = ReleaseAsync(previous);
    }

    public void Stop()
    {
        Run? run;
        lock (_gate)
        {
            run = _run;
            _run = null;
        }
        if (run is not null) _ = ReleaseAsync(run);
    }

    public void Dispose()
    {
        lock (_gate) _disposed = true;
        Stop();
    }

    private static async Task ReleaseAsync(Run run)
    {
        try
        {
            await run.Cancellation.CancelAsync().ConfigureAwait(false);
            await Task.WhenAll(run.Workers).ConfigureAwait(false);
        }
        finally
        {
            run.Cancellation.Dispose();
        }
    }

    private async Task SampleAsync(Run run, SamplingSource source)
    {
        var token = run.Cancellation.Token;
        int failures = 0;
        try
        {
            while (!token.IsCancellationRequested)
            {
                double? value = null;
                var status = ReadingStatus.Ok;
                try
                {
                    value = await source.ReadAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
                catch (UnauthorizedAccessException) { status = ReadingStatus.Denied; }
                catch (NotSupportedException) { status = ReadingStatus.Unavailable; }
                catch (Exception) { status = ReadingStatus.Missing; }

                lock (_gate)
                {
                    if (_run != run || token.IsCancellationRequested) return;
                    long at = NowMs;
                    var reading = status == ReadingStatus.Ok
                        ? Reading.Normalize(source.Series, at, value)
                        : Reading.NonNumeric(source.Series, at, status);
                    _sink(reading);
                    status = reading.Status;
                }

                failures = status == ReadingStatus.Ok ? 0 : Math.Min(failures + 1, 4);
                int delay = (int)Math.Min(int.MaxValue, (long)source.Series.PeriodMs * (1 << failures));
                await _clock.DelayAsync(delay, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
