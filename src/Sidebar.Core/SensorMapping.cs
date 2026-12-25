namespace Sidebar.Core;

public enum SensorDeviceKind { Cpu, IntelGpu, AmdGpu, NvidiaGpu, Other }
public enum SensorType { Load, SmallData, Data, Other }
public enum SensorMetricKind { CpuTotal, CpuMaximum, CpuThread, GpuCore, DedicatedMemory, SharedMemory, DedicatedLoad }

public sealed record SensorSample(string Id, string Name, SensorType Type, double? Value,
    ReadingStatus Status = ReadingStatus.Ok);
public sealed record SensorDevice(string Id, SensorDeviceKind Kind, IReadOnlyList<SensorSample> Sensors);
public sealed record SensorMetric(string DeviceId, string Name, SensorMetricKind Kind,
    Reading Reading, long? LastValidAtMs, bool IsStale)
{
    public string Id => Reading.Series.Id;
    public ReadingUnit Unit => Reading.Series.Unit;
    public ReadingStatus Status => Reading.Status;
    public double? Value => Reading.Value;
}

// Maps provider snapshots. Device and sensor IDs must be stable provider identifiers.
public sealed class SensorMapper
{
    private readonly int _periodMs;
    private long _lastAtMs = -1;

    public SensorMapper(int periodMs = 1000)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(periodMs);
        _periodMs = periodMs;
    }

    private readonly Dictionary<string, SensorMetric> _previous = new(StringComparer.Ordinal);

    public IReadOnlyList<SensorMetric> Map(long atMs, IEnumerable<SensorDevice> devices, bool cpuVisible = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(atMs);
        ArgumentNullException.ThrowIfNull(devices);
        if (atMs <= _lastAtMs)
            throw new ArgumentOutOfRangeException(nameof(atMs), "Snapshots must advance monotonically.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var current = new Dictionary<string, SensorMetric>(StringComparer.Ordinal);
        foreach (var device in devices)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(device.Id);
            if (!ids.Add(device.Id)) throw new ArgumentException("Duplicate device ID.", nameof(devices));
            var sensors = device.Sensors;
            var sensorIds = new HashSet<string>(StringComparer.Ordinal);
            bool gpu = device.Kind is SensorDeviceKind.IntelGpu or SensorDeviceKind.AmdGpu or SensorDeviceKind.NvidiaGpu;
            foreach (var sensor in sensors)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(sensor.Id);
                if (!sensorIds.Add(sensor.Id)) throw new ArgumentException("Duplicate sensor ID.", nameof(devices));
                var kind = Classify(device.Kind, sensor);
                if (kind is null) continue;
                if (kind == SensorMetricKind.DedicatedLoad && sensors.Any(s => IsMemory(s) &&
                    s.Name is "GPU Memory Used" or "D3D Dedicated Memory Used" or
                        "GPU Memory Total" or "D3D Dedicated Memory Total")) continue;
                var unit = sensor.Type switch
                {
                    SensorType.SmallData => ReadingUnit.Megabytes,
                    SensorType.Data => ReadingUnit.Gigabytes,
                    _ => ReadingUnit.Percent
                };
                Add(device, "sensor/" + Uri.EscapeDataString(sensor.Id), sensor.Name, kind.Value,
                    unit, sensor.Status, sensor.Value, atMs, current);
            }

            if (!gpu) continue;
            var used = sensors.Where(s => IsMemory(s) && s.Name is "GPU Memory Used" or "D3D Dedicated Memory Used").ToArray();
            var total = sensors.Where(s => IsMemory(s) && s.Name is "GPU Memory Total" or "D3D Dedicated Memory Total").ToArray();
            if (used.Length == 0 && total.Length == 0) continue;
            // Ambiguous pairs cannot be safely combined.
            var status = ReadingStatus.Missing;
            double? load = null;
            if (used.Length == 1 && total.Length == 1)
            {
                var u = used[0];
                var t = total[0];
                if (u.Status == ReadingStatus.Denied || t.Status == ReadingStatus.Denied) status = ReadingStatus.Denied;
                else if (u.Status == ReadingStatus.Unavailable || t.Status == ReadingStatus.Unavailable) status = ReadingStatus.Unavailable;
                else if (u.Status == ReadingStatus.Ok && t.Status == ReadingStatus.Ok &&
                    (u.Name == "GPU Memory Used") == (t.Name == "GPU Memory Total"))
                {
                    double? uMb = ToMb(u);
                    double? tMb = ToMb(t);
                    if (uMb is >= 0 && tMb is > 0 && double.IsFinite(uMb.Value) && double.IsFinite(tMb.Value) && uMb <= tMb)
                    {
                        load = uMb / tMb * 100;
                        status = ReadingStatus.Ok;
                    }
                }
            }
            Add(device, "derived/dedicated-load", "Dedicated memory load", SensorMetricKind.DedicatedLoad,
                ReadingUnit.Percent, status, load, atMs, current);
        }

        foreach (var (id, old) in _previous)
            if (!current.ContainsKey(id))
                current.Add(id, old with { Reading = new(old.Reading.Series, atMs, ReadingStatus.Unavailable),
                    IsStale = IsOld(old.LastValidAtMs, atMs) });
        _lastAtMs = atMs;
        _previous.Clear();
        foreach (var entry in current) _previous.Add(entry.Key, entry.Value);
        return current.Values.Where(m => cpuVisible || m.Kind is not
            (SensorMetricKind.CpuTotal or SensorMetricKind.CpuMaximum or SensorMetricKind.CpuThread)).ToArray();
    }

    private void Add(SensorDevice device, string suffix, string name, SensorMetricKind kind, ReadingUnit unit,
        ReadingStatus status, double? value, long atMs, Dictionary<string, SensorMetric> current)
    {
        // A provider can reuse an index for a different metric after a layout change.
        var id = $"{Uri.EscapeDataString(device.Id)}/{kind}/{unit}/{suffix}";
        var series = new SeriesDescription(id, unit, _periodMs);
        var reading = status == ReadingStatus.Ok
            ? Reading.Normalize(series, atMs, value) : new Reading(series, atMs, status);
        long? lastValid = reading.Status == ReadingStatus.Ok ? atMs :
            _previous.TryGetValue(id, out var previous) ? previous.LastValidAtMs : null;
        current.Add(id, new(device.Id, name, kind, reading, lastValid,
            (reading.Status is ReadingStatus.Missing or ReadingStatus.Unavailable) && IsOld(lastValid, atMs)));
    }

    private bool IsOld(long? lastValid, long atMs) => lastValid.HasValue && atMs - lastValid > 2L * _periodMs;

    private static bool IsMemory(SensorSample s) => s.Type is SensorType.Data or SensorType.SmallData;
    private static double? ToMb(SensorSample s) => s.Type == SensorType.Data ? s.Value * 1024 : s.Value;

    private static SensorMetricKind? Classify(SensorDeviceKind device, SensorSample sensor)
    {
        if (device == SensorDeviceKind.Cpu && sensor.Type == SensorType.Load)
        {
            if (sensor.Name == "CPU Total") return SensorMetricKind.CpuTotal;
            if (sensor.Name == "CPU Core Max") return SensorMetricKind.CpuMaximum;
            if (sensor.Name == "CPU Core" || sensor.Name.StartsWith("CPU Core #", StringComparison.Ordinal))
                return SensorMetricKind.CpuThread;
        }
        if (device is not (SensorDeviceKind.IntelGpu or SensorDeviceKind.AmdGpu or SensorDeviceKind.NvidiaGpu)) return null;
        if (sensor.Type == SensorType.Load && sensor.Name == "GPU Core") return SensorMetricKind.GpuCore;
        // AMD reports memory activity under this name. NVIDIA reports occupied capacity.
        if (device == SensorDeviceKind.NvidiaGpu && sensor.Type == SensorType.Load && sensor.Name == "GPU Memory")
            return SensorMetricKind.DedicatedLoad;
        if (!IsMemory(sensor)) return null;
        return sensor.Name switch
        {
            "GPU Memory Used" or "D3D Dedicated Memory Used" => SensorMetricKind.DedicatedMemory,
            "D3D Shared Memory Used" => SensorMetricKind.SharedMemory,
            _ => null
        };
    }
}
