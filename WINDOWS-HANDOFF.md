# Continue Sidebar Diagnostics on Windows 11

**Next milestone is W1.** Run the existing sample in an interactive Windows 11 x64 session as a standard user. Record what works and fix reproducible failures before adding native features. All Windows checks are open. The app displays a fixed 15-minute recording made from synthetic data.

[Development checkpoint d21201b](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/d21201b9a02562c0b3262810dbd9d18261e4f99e) · [Roadmap](docs/roadmap.md) · [Windows checklist](docs/windows-validation.md) · [Architecture](ARCHITECTURE.md)

## Open the right checkout

For a fresh checkout, use PowerShell in a development directory.

```powershell
git clone --branch develop https://github.com/MartinSandeCosta/SidebarDiagnostics.git
Set-Location SidebarDiagnostics
```

For an existing checkout, check `git status --short --branch` and preserve local work. From a clean checkout use `git fetch origin --prune`, `git switch develop` and `git pull --ff-only origin develop`. Confirm that `origin` is the MartinSandeCosta fork.

```powershell
git status --short --branch
git rev-parse HEAD
git show origin/planning:AGENTS.md
git show origin/planning:WINDOWS-HANDOFF.md
dotnet --info
dotnet --list-runtimes
```

The baseline is `d21201b9a02562c0b3262810dbd9d18261e4f99e`. If the branch has advanced, inspect later changes and record the actual commit. Use the x64 .NET 10 SDK with Microsoft.WindowsDesktop.App 10. Run commands against the individual projects. The root solution and original `SidebarDiagnostics/` directory belong to 3.6.3. Leave any installed version and its settings alone.

## First Windows session

1. Allow package restore, then run each command from the development checkout. Stop at a failed command and capture the error. The desktop test opens real WPF windows on an STA thread.
2. Use [the validation record](docs/windows-validation.md) to record OS build, architecture, console, scale, locale and results. A single interactive PC is enough to start. An interactive x64 VM also works for W1.
3. After restore, launch the sample offline for the manual checks. Leave security features enabled. A remote session may need to stay connected. Record the network condition actually tested.

```powershell
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
dotnet test tests/Sidebar.Presentation.Tests/Sidebar.Presentation.Tests.csproj -c Release
dotnet test tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj -c Release
dotnet run --project src/Sidebar.Desktop/Sidebar.Desktop.csproj -c Release --no-restore
```

| Check | Expected at the checkpoint |
|---|---|
| Automated | 88 Core tests, 30 Presentation tests and one Windows desktop test named `Replay_windows_and_error_recovery`. The desktop test checks six buttons, graph reuse, range selection, reopening and recovery when the sample file is missing. |
| First launch | Dark 180 DIP sidebar on the right, **Sample data**, 10:45:00 AM on 12/25/2026. CPU 19%, RAM 54.6%, GPU 11%, C: 72%, Wi-Fi down 6.6 Mbps and up 2.1 Mbps. Time is frozen. No elevation, sign-in task, external lookup, driver or settings write. |
| CPU graph | Open with Enter. Five-minute average 36.1%, peak 95%. Change to one minute for 30.4% and 15 minutes for 31.1%. The high CPU event opened at 10:43:40 UTC and cleared at 10:44:22. The reading stayed at or above 85% for 42 seconds. The one-minute view keeps the incident text while its opening marker is outside the plot. |
| Navigation | Inspect points with the arrow keys. Switching metrics reuses the graph and keeps the selected range. Escape returns focus to the source row. Reopening starts at five minutes. Check high contrast, Narrator, keyboard-only use and scaling. |

If the sample is missing, compare `session.json` beside the executable with `docs/fixtures/session.json`. If times differ, record the Windows region and active culture. If layout fails, capture the scale, work area and a cropped image with personal data removed. Test the default width first. The wider layout needs a test harness or a temporary test change. No width picker ships in this sample.

## What the Mac verified

A clean export of the checkpoint passed all 118 portable tests in Finnish, Arabic and US English environments on Apple Silicon with SDK 10.0.404. The x64 WPF application, XAML resources and desktop test project compiled with zero warnings and errors. The [.NET rehearsal](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/rehearse-release.sh) checked 407 files. Native execution, UI behavior and hardware still need Windows evidence.

| Existing implementation on `develop` | Where to continue |
|---|---|
| M6 · `src/Sidebar.Presentation/TimeFormat.cs` | Replay uses fixed formatting. Pass the selected culture to `TimeFormat.Live` for a live view. |
| M7 · `MonitoringSession.cs`, `Sampling.cs` and `CounterMath.cs` under `src/Sidebar.Core/` | Keep one clock and one runner. Add native readers in W3 and use a short synchronous sink. Start a fresh generation on resume. Windows readers must release handles on cancellation. `ReplaySession` still validates the fixed six-stream file. The sidebar and graph models still accept that replay. |
| M8 · `SettingsImport.cs` | Read-only preview with a 1 MiB cap. Invalid Unicode and duplicate keys return a corrupt result. All legacy hardware IDs need matching. The 231 base resource keys are checked against 13 translations with fallback. Settings persistence, localized UI and real import need W4. |
| M9 · `Alerts.cs` and `MonitoringSession.cs` | Deliver only the non-null output of `Append(reading, out notification)`. Never replay notifications from snapshots. `SnoozeUntil` uses elapsed milliseconds. Default retention is 15 minutes and at most 1,024 transitions per series. Active incidents and cooldown survive expiry. |
| M10 · `DockController.cs` and `DockGeometry.cs` | Implement `IDockShell` in a Windows adapter in W2. Use one controller per window on its dispatcher. Handle reentrant callbacks, signed pixels and fresh shell generations. The current window uses the primary work area only. |
| M11 · `SensorMapping.cs` and `docs/fixtures/sensors.json` | The fixtures are synthetic. Map complete, monotonically timed snapshots. Feed each metric's `Reading` to its session. Preserve provider IDs, thread identity, separate memory units and missing states. Obtain sanitized real captures in W5. |

## After W1

- **W2** begins with overlay, tray recovery and AppBar negotiation. Test registration, position changes, mixed DPI, Explorer restart, cleanup and reconnect against the [shell checklist](docs/windows-validation.md#native-shell-experiment-after-the-first-briefs). Reproduce on a real dock before claiming dock support.
- **W3** connects everyday Windows counters, starting with CPU. Compare like-for-like units and time windows. Keep replay available for regression tests. **W4** covers import, atomic saves, rollback, hotkeys, consent for startup or network access, snooze and OS notification delivery.
- **W5** checks optional sensors on real Intel, AMD and NVIDIA devices, including hybrid graphics. Keep the CPU panel independent of GPU discovery. Test denied access with standard permissions and Memory Integrity enabled.
- **W6** requires a separate production build without sample dependencies. The rehearsal included zero bundled license or notice files. Review .NET and Windows Desktop 10.0.15, Windows SDK .NET 10.0.26100.57 and the actual release versions. Supply applicable notices, GPL source, signatures and checksums. Follow the [performance and release criteria](docs/roadmap.md#conditions-for-claiming-windows-11-support). Keep ARM64 experimental.

## Working agreement

- Preserve the original narrow, readable hardware groups, clock, quick graphs and optional alerts. Use Impeccable with [PRODUCT.md](PRODUCT.md), [DESIGN.md](DESIGN.md) and the [reference studies](docs/design/README.md) for UI changes. Evaluate the rendered WPF surface.
- Push verified implementation milestones to `develop`. Keep documentation, task context, validation results and roadmap updates on `planning`. On a fresh clone, `git worktree add --track -b planning ../SidebarDiagnostics-planning origin/planning` opens a separate planning tree. If a local planning branch already exists, reuse it. Keep raw logs, binaries and personal identifiers out of the repository.
- Keep `main` production-only. Public releases go through [this fork's GitHub Releases](https://github.com/MartinSandeCosta/SidebarDiagnostics/releases), starting with a reviewed portable x64 ZIP and manual updates. Leave CI unchanged unless a migration is requested.
- For delegated work, use the smallest capable model, give each worker one bounded change and run the combined tests before pushing. End each session by updating this checkpoint, the roadmap and the first outstanding Windows action.
