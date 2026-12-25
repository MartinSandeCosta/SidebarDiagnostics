using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sidebar.Core.Tests;

public sealed class SensorMappingTests
{
    private sealed record Fixture(Case[] Cases);
    private sealed record Case(string Name, SensorDevice[] Devices);
    private static SensorDevice[] Devices(string name)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        var fixture = JsonSerializer.Deserialize<Fixture>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "sensors.json")), options)!;
        return fixture.Cases.Single(c => c.Name == name).Devices;
    }

    [Theory]
    [InlineData("old-cpu", 2, 0)]
    [InlineData("current-hybrid", 4, 1)]
    public void Cpu_layout_uses_names_without_confusing_thread_zero_with_total_or_max(string name, int threads, int maximum)
    {
        var metrics = new SensorMapper().Map(0, Devices(name));
        Assert.Single(metrics, m => m.Kind == SensorMetricKind.CpuTotal);
        Assert.Equal(maximum, metrics.Count(m => m.Kind == SensorMetricKind.CpuMaximum));
        Assert.Equal(threads, metrics.Count(m => m.Kind == SensorMetricKind.CpuThread));
        Assert.All(metrics.Where(m => m.Kind == SensorMetricKind.CpuThread), m => Assert.Equal(ReadingUnit.Percent, m.Unit));
    }

    [Fact]
    public void Hidden_cpu_does_not_hide_intel_and_hybrid_adapters_keep_distinct_ids_and_units()
    {
        var devices = Devices("current-hybrid");
        var metrics = new SensorMapper().Map(0, devices, cpuVisible: false);
        Assert.DoesNotContain(metrics, m => m.DeviceId == "cpu/0");
        Assert.Equal(3, metrics.Count(m => m.Kind == SensorMetricKind.GpuCore));
        Assert.Equal(metrics.Count, metrics.Select(m => m.Id).Distinct().Count());
        var shared = Assert.Single(metrics, m => m.Kind == SensorMetricKind.SharedMemory);
        Assert.Equal(ReadingUnit.Megabytes, shared.Unit);
        Assert.Equal(512, shared.Value);
        var dedicated = Assert.Single(metrics, m => m.DeviceId == "intel/0" && m.Kind == SensorMetricKind.DedicatedMemory);
        Assert.Equal(256, dedicated.Value);
        Assert.Equal(25, Assert.Single(metrics, m => m.DeviceId == "intel/0" && m.Kind == SensorMetricKind.DedicatedLoad).Value);
        Assert.Equal(25, Assert.Single(metrics, m => m.DeviceId == "nvidia/0" && m.Kind == SensorMetricKind.DedicatedLoad).Value);
        Assert.Equal(ReadingUnit.Gigabytes, Assert.Single(metrics, m => m.DeviceId == "nvidia/0" && m.Kind == SensorMetricKind.DedicatedMemory).Unit);
        Assert.Equal(metrics.Select(m => m.Id), new SensorMapper().Map(0, devices, false).Select(m => m.Id));
    }

    [Fact]
    public void Missing_denied_invalid_zero_and_disappearance_remain_distinct()
    {
        var mapper = new SensorMapper(1000);
        var first = mapper.Map(0, Devices("failures"));
        Assert.Equal(ReadingStatus.Denied, Assert.Single(first, m => m.Kind == SensorMetricKind.CpuTotal).Status);
        Assert.Equal(ReadingStatus.Missing, Assert.Single(first, m => m.Kind == SensorMetricKind.CpuThread).Status);
        var zero = Assert.Single(first, m => m.Kind == SensorMetricKind.GpuCore);
        Assert.Equal(0, zero.Value);
        Assert.Equal(ReadingStatus.Ok, zero.Status);
        Assert.Equal(ReadingStatus.Missing, Assert.Single(first, m => m.Kind == SensorMetricKind.DedicatedLoad).Status);
        var gone = mapper.Map(2001, []);
        var stale = Assert.Single(gone, m => m.Id == zero.Id);
        Assert.Equal(ReadingStatus.Unavailable, stale.Status);
        Assert.True(stale.IsStale);
        Assert.Equal(0, stale.LastValidAtMs);
        Assert.Null(stale.Value);
        var invalid = new SensorDevice("intel/0", SensorDeviceKind.IntelGpu,
            [new("load/0", "GPU Core", SensorType.Load, double.NaN)]);
        var bad = Assert.Single(mapper.Map(3000, [invalid]), m => m.Id == zero.Id);
        Assert.Equal(ReadingStatus.Missing, bad.Status);
        Assert.True(bad.IsStale);
        var recovered = invalid with { Sensors = [new("load/0", "GPU Core", SensorType.Load, 0)] };
        var good = Assert.Single(mapper.Map(4000, [recovered]), m => m.Id == zero.Id);
        Assert.False(good.IsStale);
        Assert.Equal(4000, good.LastValidAtMs);
    }

    [Fact]
    public void Memory_activity_is_not_dedicated_capacity_load()
    {
        var sensors = new SensorSample[] { new("load/1", "GPU Memory", SensorType.Load, 42) };
        var mapper = new SensorMapper();
        Assert.Empty(mapper.Map(0, [new("amd/0", SensorDeviceKind.AmdGpu, sensors)]));
        var nvidia = new SensorMapper().Map(0, [new("nvidia/0", SensorDeviceKind.NvidiaGpu, sensors)]);
        Assert.Equal(42, Assert.Single(nvidia, m => m.Kind == SensorMetricKind.DedicatedLoad).Value);
    }

    [Fact]
    public void Duplicate_names_preserve_identity_and_ambiguous_memory_does_not_produce_a_ratio()
    {
        var device = new SensorDevice("gpu/0", SensorDeviceKind.AmdGpu,
        [
            new("a", "GPU Memory Used", SensorType.SmallData, 10),
            new("b", "GPU Memory Used", SensorType.SmallData, 20),
            new("c", "GPU Memory Total", SensorType.SmallData, 100),
            new("d", "GPU Core", SensorType.Load, double.PositiveInfinity)
        ]);
        var metrics = new SensorMapper().Map(0, [device]);
        Assert.Equal(2, metrics.Count(m => m.Kind == SensorMetricKind.DedicatedMemory));
        Assert.Equal(ReadingStatus.Missing, Assert.Single(metrics, m => m.Kind == SensorMetricKind.DedicatedLoad).Status);
        Assert.Equal(ReadingStatus.Missing, Assert.Single(metrics, m => m.Kind == SensorMetricKind.GpuCore).Status);
    }

    [Fact]
    public void Mapped_readings_feed_history_without_converting_gaps_into_alerts_or_zeroes()
    {
        var mapper = new SensorMapper();
        var memory = Assert.Single(mapper.Map(0, Devices("current-hybrid")),
            m => m.Kind == SensorMetricKind.SharedMemory);
        var session = new MonitoringSession([memory.Reading.Series]);
        session.Append(memory.Reading);
        session.Append(mapper.Map(3000, []).Single(m => m.Id == memory.Id).Reading);
        var history = session.Capture(memory.Id, 3000, 1).History;
        Assert.Equal(ReadingUnit.Megabytes, history.Series.Unit);
        Assert.Equal(512, history.Mean);
        Assert.Equal(1, history.ValidCount);
        Assert.Equal(HistoryStatus.Unavailable, history.Status);
        Assert.Null(history.Latest);
        Assert.Equal(0, history.LastGoodMs);
    }

    [Fact]
    public void Rejects_ambiguous_identifiers_and_old_snapshots_before_committing_state()
    {
        var mapper = new SensorMapper();
        var original = Devices("old-cpu").Single();
        var first = mapper.Map(100, [original]);
        Assert.Throws<ArgumentOutOfRangeException>(() => mapper.Map(99, []));
        Assert.Throws<ArgumentException>(() => mapper.Map(101, [original, original]));
        var duplicate = original with { Sensors = [original.Sensors[0], original.Sensors[0]] };
        Assert.Throws<ArgumentException>(() => mapper.Map(101, [duplicate]));
        var next = mapper.Map(101, [original with { Sensors = original.Sensors.Reverse().ToArray() }]);
        Assert.Equal(first.Select(m => m.Id).Order(), next.Select(m => m.Id).Order());
    }

    [Fact]
    public void Mixed_counter_families_never_form_a_capacity_ratio()
    {
        var device = new SensorDevice("gpu", SensorDeviceKind.IntelGpu,
        [
            new("a", "GPU Memory Used", SensorType.SmallData, 10),
            new("b", "D3D Dedicated Memory Total", SensorType.SmallData, 100)
        ]);
        var result = new SensorMapper().Map(0, [device]);
        var load = Assert.Single(result, m => m.Kind == SensorMetricKind.DedicatedLoad);
        Assert.Equal(ReadingStatus.Missing, load.Status);
        Assert.Null(load.Value);
    }
}
