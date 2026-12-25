# Windows validation record

**Blank test plan.** No row records a pass. Use a copy for evidence. Mark each scenario Pass, Fail or Not run, and attach the commit, OS build, account type, display arrangement, DPI, text scale, selected edge and work area before and after the operation. Remove machine names and addresses from captures.

## Select the environment

Record the OS architecture, app architecture, VM or physical device, and whether the session uses a remote or local console. An interactive Windows 11 x64 VM is sufficient for the first replay pass. Record an Arm guest or an emulated run separately. Follow the [environment matrix](research/windows-requirements.md) for subsequent hardware tests. The [portable queue](roadmap.md#next-mac-tasks) can continue in parallel.

## Start in a Windows 11 x64 desktop session

Use a clean checkout of [the verified development commit](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/f920dd2d64af640780a44e1c327e7e4593b20950), a standard desktop session and a .NET 10 SDK. Run from the repository root. Allow network access for the initial restore. Then disconnect before launching the sample. Record the results against the actual commit and OS build.

```powershell
git rev-parse HEAD
dotnet --version
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
dotnet test tests/Sidebar.Presentation.Tests/Sidebar.Presentation.Tests.csproj -c Release
dotnet test tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj -c Release
dotnet run --project src/Sidebar.Desktop/Sidebar.Desktop.csproj -c Release --no-restore
```

Check the output for 44 Core tests and 26 presentation tests at this commit. Record the active culture if the [known timestamp case](research/windows-requirements.md#what-was-verified) fails. The desktop test opens real WPF windows. Verify both the automated result and manual interaction. Record a failure before changing any expected value. Compare with [the static references](design/README.md).

## First replay window

| Scenario | Expected observation |
|---|---|
| Standard account, offline, no optional driver | Clear sample-data label, no elevation, external calls, service, scheduled task or settings write. The original installation is untouched. |
| 180 and 240 device-independent units (DIP), 100%, 125%, 150% and 200% | Values retain their units. Test a long translation and 1,024.5 Mbps. At large text sizes, rows can expand and scroll. No clipped digits. |
| Keyboard only | Tab reaches each metric. Enter opens its graph. Escape from the plot or a range control returns focus to the source row. An open selector dismisses first. Alt+F4 exits the test window. |
| Narrator and Windows contrast themes | Row name, status, value, units and selected range are announced. A gap is distinct from zero. The graph exposes a textual summary. Focus and event markers survive system colors. |
| Open and close repeatedly | One flyout and one history per series. No new source or duplicated event on reopening. Capture memory and handle trends over 100 cycles. |

## Native shell experiment after the first briefs

Instrument registration count, negotiated rectangle, actual window bounds and display identity. Use physical pixels at the shell boundary. The positions below are synthetic examples for the future native adapter.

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
