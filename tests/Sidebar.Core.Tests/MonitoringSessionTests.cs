namespace Sidebar.Core.Tests;

public sealed class MonitoringSessionTests
{
    private static readonly SeriesDescription Cpu = new("cpu", ReadingUnit.Percent, 1000);
    private static readonly SeriesDescription Net = new("wifi", ReadingUnit.Mbps, 5000);

    [Fact]
    public void Partial_hardware_and_independent_watches_share_no_state()
    {
        var rule = new AlertRule(openForMs: 1000, enabled: true);
        var session = new MonitoringSession([Cpu, Net], new Dictionary<string, AlertRule> { [Cpu.Id] = rule });
        Assert.Equal(HistoryStatus.Waiting, session.Capture(Net.Id, 0, 1).History.Status);
        Assert.True(session.Append(Reading.Normalize(Cpu, 0, 90)));
        Assert.True(session.Append(Reading.Normalize(Net, 0, 1234)));
        Assert.False(session.Append(Reading.Normalize(Cpu, 0, 0)));
        Assert.True(session.Append(Reading.Normalize(Cpu, 1000, 91)));
        Assert.False(session.Append(Reading.Normalize(Cpu, 500, 10)));
        var frame = session.Capture(Cpu.Id, 1000, 1);
        Assert.Equal(2, frame.History.ValidCount);
        Assert.Equal(1000, Assert.Single(frame.Events).AtMs);
        Assert.Equal(1000, frame.ActiveIncident!.OpenedAtMs);
        Assert.Empty(session.Capture(Net.Id, 1000, 1).Events);
        session.Append(Reading.NonNumeric(Cpu, 2000, ReadingStatus.Denied));
        Assert.Equal(HistoryStatus.Denied, session.Capture(Cpu.Id, 2000, 1).History.Status);
        Assert.Equal(91, frame.History.Latest);
        Assert.Equal(1234, session.Capture(Net.Id, 2000, 1).History.Latest);
    }

    [Fact]
    public void Validates_topology_and_unknown_readings_without_requiring_all_replay_devices()
    {
        Assert.Empty(new MonitoringSession([]).Series);
        Assert.Throws<ArgumentException>(() => new MonitoringSession([Net, Net]));
        Assert.Throws<ArgumentException>(() => new MonitoringSession([Cpu],
            new Dictionary<string, AlertRule> { [Net.Id] = new() }));
        var session = new MonitoringSession([Net]);
        Assert.Throws<KeyNotFoundException>(() => session.Append(Reading.Normalize(Cpu, 0, 10)));
        Assert.Throws<KeyNotFoundException>(() => session.Capture(Cpu.Id, 0, 1));
    }
}
