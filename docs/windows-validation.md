# Windows validation record

**Windows evidence pending.** Start with the [Windows handoff](../WINDOWS-HANDOFF.md). Copy this file to a dated record on `planning` for each validation run. Mark each scenario Pass, Fail or Not run, and attach the commit, OS build, account type, display arrangement, DPI, text scale, selected edge and work area before and after the operation. Remove machine names and addresses from captures.

## Select the environment

Record the OS architecture, app architecture, VM or physical device, and whether the session uses a remote or local console. An interactive Windows 11 x64 VM is sufficient for the first replay pass. Record an Arm guest or an emulated run separately. Follow the [environment matrix](research/windows-requirements.md) for subsequent hardware tests. See the [completed portable checks](roadmap.md#portable-milestones-m6-through-m11) for the Mac baseline.

## Start in a Windows 11 x64 desktop session

Use a clean checkout of [the verified development commit](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/d21201b9a02562c0b3262810dbd9d18261e4f99e), a standard desktop session and a .NET 10 SDK. Run from the repository root. Allow network access for the initial restore. After restore, use an offline session for manual replay if possible. Record the results against the actual commit and OS build.

```powershell
git rev-parse HEAD
dotnet --version
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
dotnet test tests/Sidebar.Presentation.Tests/Sidebar.Presentation.Tests.csproj -c Release
dotnet test tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj -c Release
dotnet run --project src/Sidebar.Desktop/Sidebar.Desktop.csproj -c Release --no-restore
```

Expect 88 Core and 30 presentation tests at the checkpoint. The single desktop test opens real WPF windows. Verify both the automated result and manual interaction. Record a failure before changing any expected value. Compare with [the static references](design/README.md).

## Result for this run

| Evidence | Record |
|---|---|
| Source commit, .NET SDK, runtime and Windows build | Pending |
| CPU architecture, session type, account, locale, accessibility and display settings | Pending |
| Core, Presentation and Desktop counts, errors and failing scenario | Not run |
| Manual checks, captures and follow-up commit | Not run |
| First outstanding step after this run | W1 |

## First replay window

| Scenario | Expected observation |
|---|---|
| Standard account, offline, no optional driver | Clear sample-data label, no elevation, external calls, service, scheduled task or settings write. The original installation is untouched. |
| 180 DIP by default, 240 DIP with a test harness, at 100%, 125%, 150% and 200% | Values retain their units. Use test inputs for a long translation and 1,024.5 Mbps. Mark unavailable cases as Not run. At large text sizes, rows can expand and scroll. No clipped digits. |
| Keyboard only | Tab reaches each metric. Enter opens its graph. Escape from the plot or a range control returns focus to the source row. Alt+F4 exits the test window. |
| Narrator and Windows contrast themes | Row name, status, value, units and selected range are announced. A gap is distinct from zero. The graph exposes a textual summary. Focus and event markers survive system colors. |
| Open and close repeatedly | One flyout and one history per series. No new source or duplicated event on reopening. Capture memory and handle trends over 100 cycles. |

## Native shell experiment after the first briefs

Begin W2 after W1. Adapt [the simulated controller](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/src/Sidebar.Core/DockController.cs) to Explorer. Instrument registration count, negotiated rectangle, actual window bounds and display identity. Use physical pixels at the shell boundary. The positions below are synthetic examples for the future native adapter.

| Action | Pass condition |
|---|---|
| Overlay, then reserve space | Overlay leaves the work area unchanged. Reserve mode registers once and keeps maximized windows off the sidebar. |
| Right edge at 150%, width 200 DIP, display to the left of the primary | Width is 300 px. For an unobstructed display from x = -3840 to x = 0 the proposed horizontal interval is [-300, 0). An adjusted shell rectangle wins. |
| Display above the primary, top = -2160 | Retain the signed top coordinate. Do not force y to zero. Repeat on the left edge and with taskbar auto-hide. |
| Duplicate position signal, then DPI-only change | No unregister/register loop. Recalculate thickness once for the new DPI even if the work area had not changed. |
| Unplug display, sleep, wake, reconnect | Fall back to the primary display and restore the preferred display on return. Repeat ten times. No oscillation or orphaned reservation. |
| Explorer restart, Win+D, fullscreen, Snap, virtual desktop, close | Recover exactly one tray icon and one active reservation where applicable. No stolen focus or remaining margin after close. |
| Click-through with a conflicting hotkey | Settings is reachable via the tray. Hiding that route cannot strand the user. |

Record Windows-only checks as pending on other hosts. See the [AppBar investigation](research/baseline.md) and [full release criteria](roadmap.md).
