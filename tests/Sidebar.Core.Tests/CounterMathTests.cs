namespace Sidebar.Core.Tests;

public sealed class CounterMathTests
{
    [Theory]
    [InlineData(0, 0, 0, 10, 10, 5, 75)]
    [InlineData(100, 50, 20, 200, 100, 70, 66.66666666666667)]
    public void Cpu_busy_uses_kernel_delta_that_includes_idle(ulong pk, ulong pu, ulong pi,
        ulong k, ulong u, ulong i, double expected)
        => Assert.Equal(expected, CounterMath.CpuBusyPercent(new(pk, pu, pi), new(k, u, i)));

    [Fact]
    public void Cpu_rejects_missing_baselines_resets_zero_and_inconsistent_idle()
    {
        var zero = new CpuTimes();
        Assert.Null(CounterMath.CpuBusyPercent(null, new(1, 1, 0)));
        Assert.Null(CounterMath.CpuBusyPercent(new(2, 0, 0), new(1, 1, 0)));
        Assert.Null(CounterMath.CpuBusyPercent(zero, zero));
        Assert.Null(CounterMath.CpuBusyPercent(zero, new(1, 10, 2)));
        Assert.Null(CounterMath.CpuBusyPercent(zero, new(ulong.MaxValue, 1, 1)));
    }

    [Theory]
    [InlineData(100, 25, 75)]
    [InlineData(100, 0, 100)]
    [InlineData(100, 100, 0)]
    [InlineData(ulong.MaxValue, 1, 100)]
    public void Used_percent_handles_memory_and_volume(ulong total, ulong available, double expected)
        => Assert.Equal(expected, CounterMath.UsedPercent(total, available));

    [Fact]
    public void Used_percent_rejects_invalid_capacity()
    {
        Assert.Null(CounterMath.UsedPercent(0, 0));
        Assert.Null(CounterMath.UsedPercent(10, 11));
    }

    [Fact]
    public void Network_uses_actual_elapsed_time_and_large_counters()
    {
        var last = new InterfaceBytes("wifi", 100, 10);
        Assert.Equal(4d, CounterMath.NetworkMbps(last, new("wifi", 2100, 1_000_010)));
        Assert.Equal(0d, CounterMath.NetworkMbps(last, new("wifi", 2100, 10)));
        Assert.Equal(0.000008d, CounterMath.NetworkMbps(
            new("wifi", 0, ulong.MaxValue - 1), new("wifi", 1000, ulong.MaxValue)));
        Assert.Null(CounterMath.NetworkMbps(null, last));
        Assert.Null(CounterMath.NetworkMbps(last, new("ethernet", 2100, 100)));
        Assert.Null(CounterMath.NetworkMbps(last, new("wifi", 200, 9)));
        Assert.Null(CounterMath.NetworkMbps(last, new("wifi", 100, 20)));
    }
}
