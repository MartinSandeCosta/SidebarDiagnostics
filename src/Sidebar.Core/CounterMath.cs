namespace Sidebar.Core;

public readonly record struct CpuTimes(ulong Kernel, ulong User, ulong Idle);
public readonly record struct InterfaceBytes(string AdapterId, long AtMs, ulong Bytes);

public static class CounterMath
{
    // Windows kernel time already includes idle. Never subtract it twice.
    public static double? CpuBusyPercent(CpuTimes? previous, CpuTimes current)
    {
        if (previous is not { } last || current.Kernel < last.Kernel ||
            current.User < last.User || current.Idle < last.Idle) return null;

        var kernel = current.Kernel - last.Kernel;
        var user = current.User - last.User;
        var idle = current.Idle - last.Idle;
        if (idle > kernel || user > ulong.MaxValue - kernel) return null;
        var total = kernel + user;
        return total == 0 ? null : (total - idle) * 100d / total;
    }

    public static double? UsedPercent(ulong total, ulong available)
    {
        if (total == 0 || available > total) return null;
        return (total - available) * 100d / total;
    }

    public static double? NetworkMbps(InterfaceBytes? previous, InterfaceBytes current)
    {
        if (previous is not { } last || string.IsNullOrWhiteSpace(last.AdapterId) ||
            last.AdapterId != current.AdapterId || current.Bytes < last.Bytes ||
            last.AtMs < 0 || current.AtMs <= last.AtMs) return null;

        // Decimal megabits per second. Take the integer delta before converting to double.
        return (current.Bytes - last.Bytes) * 8d / (current.AtMs - last.AtMs) / 1000d;
    }
}
