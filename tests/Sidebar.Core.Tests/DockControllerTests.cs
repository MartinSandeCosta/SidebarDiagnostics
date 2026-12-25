using Sidebar.Core;

namespace Sidebar.Core.Tests;

public sealed class DockControllerTests
{
    private sealed class Shell : IDockShell
    {
        public int Registers, Removes, Queries, Sets, Moves;
        public bool RegisterOk = true;
        public bool QueryOk = true;
        public bool SetOk = true;
        public Func<PixelRect, PixelRect> QueryAdjustment = r => r;
        public Func<PixelRect, PixelRect> SetAdjustment = r => r;
        public Action? OnSet;
        public PixelRect LastSet, LastMove;
        public bool Register() { Registers++; return RegisterOk; }
        public PixelRect? Query(PixelRect r, DockEdge edge) { Queries++; return QueryOk ? QueryAdjustment(r) : null; }
        public PixelRect? Set(PixelRect r, DockEdge edge)
        {
            Sets++;
            LastSet = r;
            OnSet?.Invoke();
            return SetOk ? SetAdjustment(r) : null;
        }
        public void Remove() => Removes++;
        public void Move(PixelRect r) { Moves++; LastMove = r; }
    }

    private static readonly DockDisplay Primary = new("primary", new(0, 0, 1920, 1080), 96, true);
    private static readonly DockDisplay Left = new("left", new(-3840, -2160, 0, 0), 144, false);
    private static readonly DockRequest Request = new("left", DockEdge.Right, 200, true, true);

    [Fact]
    public void Negotiates_signed_bounds_restores_thickness_and_moves_to_final_rectangle()
    {
        var shell = new Shell
        {
            QueryAdjustment = r => r with { Left = r.Right - 10, Top = r.Top + 20 },
            SetAdjustment = r => r with { Bottom = r.Bottom - 15 }
        };
        using var controller = new DockController(shell);
        shell.OnSet = () => Assert.False(controller.PositionChanged(Request, [Primary, Left]));
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.Equal(new PixelRect(-300, -2140, 0, 0), shell.LastSet);
        Assert.Equal(new PixelRect(-300, -2140, 0, -15), shell.LastMove);
        Assert.Equal(shell.LastMove, controller.Bounds);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.True(controller.PositionChanged(Request, [Primary, Left]));
        Assert.Equal(1, shell.Registers);
        Assert.Equal(1, shell.Sets);
        Assert.Equal(1, shell.Moves);
    }

    [Fact]
    public void Unplug_falls_back_and_reconnect_restores_preference_with_dpi_updates()
    {
        var shell = new Shell();
        using var controller = new DockController(shell);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.Equal("left", controller.ActiveDisplay);
        Assert.True(controller.Reconcile(Request, [Primary]));
        Assert.Equal("primary", controller.ActiveDisplay);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.Equal("left", controller.ActiveDisplay);
        Assert.True(controller.Reconcile(Request, [Primary, Left with { Dpi = 192 }]));
        Assert.Equal(400, controller.Bounds!.Value.Width);
        Assert.Equal(1, shell.Registers);
        Assert.Equal(4, shell.Sets);
    }

    [Fact]
    public void Overlay_hide_restart_and_dispose_manage_registration()
    {
        var shell = new Shell();
        var controller = new DockController(shell);
        var overlay = Request with { ReserveSpace = false };
        Assert.True(controller.Reconcile(overlay, [Primary, Left]));
        Assert.Equal(0, shell.Registers);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.True(controller.ExplorerRestarted(1, Request, [Primary, Left]));
        Assert.True(controller.ExplorerRestarted(1, Request, [Primary, Left]));
        Assert.Equal(2, shell.Registers);
        Assert.Equal(0, shell.Removes);
        Assert.True(controller.Reconcile(overlay, [Primary, Left]));
        Assert.Equal(1, shell.Removes);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.True(controller.Reconcile(Request with { Visible = false }, [Primary, Left]));
        Assert.Equal(2, shell.Removes);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        controller.Dispose();
        controller.Dispose();
        Assert.Equal(3, shell.Removes);
        Assert.False(controller.Reconcile(Request, [Primary, Left]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Failure_releases_owned_registration_and_allows_retry(int failure)
    {
        var shell = new Shell { RegisterOk = failure != 0, QueryOk = failure != 1, SetOk = failure != 2 };
        using var controller = new DockController(shell);
        Assert.False(controller.Reconcile(Request, [Primary, Left]));
        Assert.False(controller.Registered);
        Assert.Equal(failure == 0 ? 0 : 1, shell.Removes);
        Assert.Equal(0, shell.Moves);
        shell.RegisterOk = shell.QueryOk = shell.SetOk = true;
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        Assert.True(controller.Registered);
    }

    [Fact]
    public void Changed_shell_position_is_negotiated_and_empty_displays_release()
    {
        var shell = new Shell();
        using var controller = new DockController(shell);
        Assert.True(controller.Reconcile(Request, [Primary, Left]));
        shell.QueryAdjustment = r => r with { Top = r.Top + 50 };
        Assert.True(controller.PositionChanged(Request, [Primary, Left]));
        Assert.Equal(-2110, shell.LastMove.Top);
        Assert.Equal(2, shell.Sets);
        Assert.True(controller.Reconcile(Request, []));
        Assert.Null(controller.Bounds);
        Assert.Equal(1, shell.Removes);
    }

    [Fact]
    public void Stale_restart_cannot_reapply_a_disconnected_display_or_revive_a_hidden_bar()
    {
        var shell = new Shell();
        using var controller = new DockController(shell);
        Assert.True(controller.ExplorerRestarted(2, Request, [Primary]));
        Assert.True(controller.ExplorerRestarted(1, Request, [Primary, Left]));
        Assert.Equal("primary", controller.ActiveDisplay);
        Assert.True(controller.Reconcile(Request with { Visible = false }, [Primary]));
        Assert.True(controller.ExplorerRestarted(2, Request, [Primary]));
        Assert.False(controller.Registered);
        Assert.Equal(1, shell.Registers);
        Assert.Equal(1, shell.Removes);
    }

    [Fact]
    public void Close_during_negotiation_releases_once_without_a_late_move()
    {
        var shell = new Shell();
        using var controller = new DockController(shell);
        shell.OnSet = controller.Dispose;
        Assert.False(controller.Reconcile(Request, [Primary]));
        Assert.False(controller.Registered);
        Assert.Null(controller.Bounds);
        Assert.Equal(0, shell.Moves);
        Assert.Equal(1, shell.Removes);
    }

    [Fact]
    public void Failing_adapter_releases_its_reservation_and_left_docking_can_retry()
    {
        var shell = new Shell { OnSet = () => throw new InvalidOperationException() };
        using var controller = new DockController(shell);
        var request = Request with { Edge = DockEdge.Left };
        Assert.Throws<InvalidOperationException>(() => controller.Reconcile(request, [Left]));
        Assert.False(controller.Registered);
        Assert.Equal(1, shell.Removes);
        shell.OnSet = null;
        shell.QueryAdjustment = r => r with { Left = r.Left + 41, Right = r.Left + 51 };
        Assert.True(controller.Reconcile(request, [Left]));
        Assert.Equal(new PixelRect(-3799, -2160, -3499, 0), controller.Bounds);
        Assert.Equal(2, shell.Registers);
    }
}
