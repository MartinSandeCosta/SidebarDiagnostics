namespace Sidebar.Core;

public sealed record DockDisplay(string Id, PixelRect WorkArea, double Dpi, bool Primary);
public sealed record DockRequest(string? PreferredDisplay, DockEdge Edge, double WidthDip, bool Visible, bool ReserveSpace);

// Physical pixel rectangles cross this boundary. A null result indicates shell failure.
public interface IDockShell
{
    bool Register();
    PixelRect? Query(PixelRect proposed, DockEdge edge);
    PixelRect? Set(PixelRect proposed, DockEdge edge);
    void Remove();
    void Move(PixelRect bounds);
}

// Own one instance per window on its dispatcher. Post a fresh reconciliation after a
// rejected reentrant request if the display, shell generation or visibility changed.
public sealed class DockController : IDisposable
{
    private readonly IDockShell shell;

    public DockController(IDockShell shell) =>
        this.shell = shell ?? throw new ArgumentNullException(nameof(shell));

    private bool registered;
    private bool busy;
    private bool disposed;
    private DockRequest? lastRequest;
    private DockDisplay? lastDisplay;
    private PixelRect? lastBounds;
    private PixelRect? lastProposal;
    private long shellGeneration;

    public string? ActiveDisplay => lastDisplay?.Id;
    public PixelRect? Bounds => lastBounds;
    public bool Registered => registered;

    // Duplicate display signals are ignored. PositionChanged explicitly checks the shell again.
    public bool Reconcile(DockRequest request, IReadOnlyList<DockDisplay> displays) =>
        Update(request, displays, false);

    public bool PositionChanged(DockRequest request, IReadOnlyList<DockDisplay> displays) =>
        Update(request, displays, true);

    // Explorer has discarded its registrations. Removing the old one could affect the new shell.
    public bool ExplorerRestarted(long generation, DockRequest request, IReadOnlyList<DockDisplay> displays)
    {
        if (disposed || busy) return false;
        if (generation <= shellGeneration) return true;
        shellGeneration = generation;
        registered = false;
        lastRequest = null;
        lastProposal = null;
        return Update(request, displays, false);
    }

    private bool Update(DockRequest request, IReadOnlyList<DockDisplay> displays, bool positionSignal)
    {
        if (disposed || busy) return false;
        busy = true;
        try
        {
            if (!request.Visible || displays.Count == 0)
            {
                Release();
                Invalidate();
                return true;
            }

            var display = displays.FirstOrDefault(d => d.Id == request.PreferredDisplay)
                ?? displays.FirstOrDefault(d => d.Primary) ?? displays[0];
            var proposed = DockGeometry.Calculate(display.WorkArea, request.Edge, request.WidthDip, display.Dpi);
            bool same = request == lastRequest && display == lastDisplay;
            if (same && (!positionSignal || !request.ReserveSpace)) return true;

            if (!request.ReserveSpace) Release();
            PixelRect result = proposed;
            if (request.ReserveSpace)
            {
                if (!registered)
                {
                    if (!shell.Register()) { Invalidate(); return false; }
                    registered = true;
                    if (disposed) return false;
                }
                var queried = shell.Query(proposed, request.Edge);
                if (disposed || queried is not PixelRect q || q.Width <= 0 || q.Height <= 0)
                {
                    Release();
                    Invalidate();
                    return false;
                }
                // Restore the desired thickness after the shell adjusts the rectangle.
                long width = Math.Min(proposed.Width, request.Edge == DockEdge.Left
                    ? (long)int.MaxValue - q.Left : (long)q.Right - int.MinValue);
                var restored = request.Edge == DockEdge.Left
                    ? q with { Right = checked((int)(q.Left + width)) }
                    : q with { Left = checked((int)(q.Right - width)) };
                if (same && restored == lastProposal && lastBounds.HasValue) return true;
                var set = shell.Set(restored, request.Edge);
                if (disposed || set is not PixelRect actual || actual.Width <= 0 || actual.Height <= 0)
                {
                    Release();
                    Invalidate();
                    return false;
                }
                lastProposal = restored;
                result = actual;
            }
            else lastProposal = null;

            if (disposed) return false;
            if (lastBounds != result) shell.Move(result);
            if (disposed) return false;
            lastBounds = result;
            lastRequest = request;
            lastDisplay = display;
            return true;
        }
        catch
        {
            Invalidate();
            Release();
            throw;
        }
        finally
        {
            busy = false;
            if (disposed)
            {
                Invalidate();
                Release();
            }
        }
    }

    private void Invalidate()
    {
        lastRequest = null;
        lastDisplay = null;
        lastProposal = null;
        lastBounds = null;
    }

    private void Release()
    {
        if (!registered) return;
        registered = false;
        shell.Remove();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (busy) return;
        Invalidate();
        Release();
    }
}
