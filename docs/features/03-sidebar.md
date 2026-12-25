# 03 · Read the sidebar at a glance

**Outcome** A standard Windows 11 account can open a clearly labeled sample session in the original narrow layout, spot the readings and close it. Nothing changes on the desktop after exit.

**Prerequisites** [History](01-history.md) and [incident detection](02-alerts.md) pass. Use Windows 11 x64 with the .NET 10 SDK for native checks. Read [DESIGN.md](../../DESIGN.md) and compare the [three studies](../design/states.png).

## Mac milestone

Build the session reader, reading formatting and view data in `src/Sidebar.Presentation` with `tests/Sidebar.Presentation.Tests` targeting plain `net10.0`. Run those tests on macOS. Cross-compile the desktop projects using the [Mac guide](../../dev/README.md). Defer the window launch and all visual evidence to Windows.

## Scope

Create `src/Sidebar.Desktop/Sidebar.Desktop.csproj` and its WPF sources. Create `tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj` for presentation tests with the desktop target and the same test framework as Core. Tests reference Desktop. Reference the new Core project. Keep the 3.6.3 solution, startup and installer untouched. No AppBar, Win32 hooks, hardware access, Settings, telemetry, network calls or persistent files.

## Work

1. Use the [desktop target and identity](../../ARCHITECTURE.md). Launch unelevated. Show one non-reserving test window against the right edge of the primary work area. Size to available height. Leave a discoverable close action and Alt+F4. Never force focus on refresh.
2. Bundle [session.json](../fixtures/session.json) as read-only content from its existing path. Read each stream in listed order. Apply its metadata, append accepted observations to Core and feed only watched CPU samples into the rule. Ignore all `expect*` data. Keep history and transitions in one session instance. Use the frozen UTC clock for this demonstration.
3. Render the six rows below. Keep “Sample data” visible. In live use the clock will follow Windows preferences. Use en-US formatting at the frozen time of 10:45:00 AM UTC on 12/25/2026.
4. Bind through a presentation model. Allow width and reading state to be supplied by tests. Use test inputs for the middle and right studies. No new settings UI or real-time scheduling is required.

| Series ID | Group and row | Frozen display |
|---|---|---|
| `cpu.total.busy` | CPU / Busy | 19% |
| `ram.physical.used` | RAM / Used | 54.6% |
| `gpu.0.3d` | GPU / 3D usage | 11% |
| `volume.c.used` | Drives / C: / Space used | 72% and corresponding bar |
| `net.wifi.down` | Network / Wi-Fi / Download | 6.6 Mbps |
| `net.wifi.up` | Network / Wi-Fi / Upload | 2.1 Mbps |

## Acceptance

- [ ] At 180 DIP and 125% scaling on a 1080p screen, the clock, five groups and six readings fit. No graph occupies desktop space. The cleared incident has no active warning.
- [ ] At 180 and 240 DIP, try 1,024.5 Mbps, a long device name, a genuine zero, waiting, stale, unavailable and denied. Values retain units and never clip. Status replaces the current number.
- [ ] A missing or malformed file results in a readable error and a working close action. No fallback to live probing or the old settings file.
- [ ] Keyboard focus is visible. Reading names include their group and unit. No nonfunctional Settings, graph or tray buttons.

## Verify and stop

```text
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
dotnet test tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj -c Release
dotnet run --project src/Sidebar.Desktop/Sidebar.Desktop.csproj -c Release
```

Record Windows build, DPI, widths and screenshots. Mark the graph and shell sections of the [native checklist](../windows-validation.md) pending. Stop before adding the flyout.
