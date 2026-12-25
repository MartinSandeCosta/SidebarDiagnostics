# Architecture for Sidebar Diagnostics 4.0

**Version 4.0.** Source and test paths refer to the [development branch](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/develop). Start from the [assigned brief](docs/features/README.md). The existing `SidebarDiagnostics.sln` remains the reference for 3.6.3.

## What owns each decision?

| Project | Owns | Dependency boundary |
|---|---|---|
| `src/Sidebar.Core` | Validated readings, bounded per-series history, elapsed-time rules and incident records | Plain `net10.0`. No Windows, UI, disk, network or sensor dependency. |
| `tests/Sidebar.Core.Tests` | Data-driven checks using the [shared examples](docs/fixtures/README.md) | References Core. Use the .NET 10 SDK xUnit template for this new test project. |
| `src/Sidebar.Presentation` | Read the synthetic session, prepare display values and history for inspection | Plain `net10.0`, references Core. Exercise this project and its tests directly on macOS. |
| `src/Sidebar.Desktop` | WPF views, keyboard and pointer input, focus and composition | References Presentation. The first demonstration reads only bundled sample data. |
| `src/Sidebar.Windows` (later) | Native counters, per-monitor geometry, shell hooks, notifications and startup integration | References Core. Desktop owns lifetime. Keep shell calls behind small interfaces that can be simulated. |
| Optional hardware adapter (later) | Sensor discovery and unit mapping for advanced devices | References Core. The everyday path must work when this module is missing or denied. |

Use the [Windows 11 SDK target](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/winrt-apis-desktop-apps) `net10.0-windows10.0.26100.0` for the desktop and Windows projects. Enable WPF only in Desktop. Publish x64 first. The target framework selects APIs. [Release evidence](docs/roadmap.md) determines the support table.

## Who calls whom?

1. A replay source or Windows provider supplies observations. One writer serializes each series. The first demonstration advances synthetic elapsed time without sleeping. A future live provider owns its handles, cancellation and backoff. Do not start overlapping reads.
2. Core validates each observation once. An accepted observation updates its history and the enabled rule for that series exactly once. Use the same ordered stream for both. The [data contract](docs/fixtures/README.md) defines gaps, identity, units and time.
3. The application stores incident transitions separately from the graph window. A transition can update an in-app record, and later may request an OS notification. Closing a flyout or muting notifications cannot erase history.
4. Desktop reads snapshots. Only the UI thread changes bindings. A live source may coalesce screen updates, but must feed every accepted observation to alert evaluation. No WPF timer may perform sensor I/O.
5. On shutdown cancel outstanding operations, remove native hooks, release any AppBar reservation, dispose handles and stop callbacks before destroying the window. There are no native hooks in the first demonstration.

## Decisions and evidence

| Decision | Consequence | Revisit when |
|---|---|---|
| Keep modern WPF and isolate shell interop | Reuse familiar controls and resources selectively. Both WPF and WinUI need the AppBar protocol. | A small Windows experiment isolates a blocking WPF-specific issue. See the [framework comparison](docs/research/baseline.md). |
| Keep history and rules independent of views | A graph can reveal a spike from before it opened. A zoom change cannot replay an alert. | Change the retention budget only after measuring memory and rendering cost. |
| Run as the signed-in user | Windows counters first. The legacy DLL, WinRing0, elevated startup task and Squirrel feed stay outside the new dependency graph. | Check optional sensor coverage on real hardware before considering a narrowly scoped helper. |
| Prefer independent files and identity | Use `SidebarDiagnostics4` as the new executable stem. Reserve `%LOCALAPPDATA%\SidebarDiagnostics4\` for future preferences. No writes in replay mode. | Test read-only migration and rollback before shipping persistence. |

## Reference map for the old implementation

| Area | Read for intent | Avoid carrying forward |
|---|---|---|
| Startup | [App.xaml.cs](SidebarDiagnostics/App.xaml.cs), [App.config](SidebarDiagnostics/App.config), [Utilities.cs](SidebarDiagnostics/Utilities.cs) | Automatic upstream updates, a shared startup task or settings path |
| Sampling | [SidebarModel.cs](SidebarDiagnostics/SidebarModel.cs), [Monitoring.cs](SidebarDiagnostics/Monitoring.cs) | UI-driven polling, English sensor names as stable identity, missing readings treated as numbers |
| Graph | [GraphModel.cs](SidebarDiagnostics/GraphModel.cs) | Collecting samples only while the graph is open |
| Window | [Windows.cs](SidebarDiagnostics/Windows.cs), [Sidebar.xaml.cs](SidebarDiagnostics/Sidebar.xaml.cs) | Registration loops, monitor index as sole identity, applying scale twice |
| Recovery | [Settings.xaml.cs](SidebarDiagnostics/Settings.xaml.cs) | Importing click-through or hidden mode without a reachable tray or keyboard command |

## After the replay demonstration

The first Windows experiment should isolate AppBar behavior from sensors. Use the [native checklist](docs/windows-validation.md). Then add one Windows provider at a time. For each, compare identical measurement units and time windows against a trusted source, and repeat with access denied. Keep dependency updates reviewable separately from behavior changes. Packaging, settings import and GitHub Releases follow the [delivery plan](docs/roadmap.md).
