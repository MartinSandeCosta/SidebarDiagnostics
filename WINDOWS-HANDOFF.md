# Windows 11 handoff for Sidebar Diagnostics

**Start here when the user asks to continue from this link.** Take the session through W1. Work in the user's Windows workspace, obtain the source, run the launcher, verify the sample and record evidence. Do the setup yourself. Follow the user's current scope and permissions. If a browser cannot display this file, [open its raw text](https://raw.githubusercontent.com/MartinSandeCosta/SidebarDiagnostics/planning/WINDOWS-HANDOFF.md).

Use an interactive, non-elevated Windows 11 x64 console. Everything added for development belongs inside the repository folder. Allow the local SDK ZIP, source and public package downloads. No machine or user-wide installs, persistent environment changes, execution-policy changes, elevated tasks, services, drivers, startup entries or security changes. If a local approach fails, diagnose it first. Ask only when access, a necessary decision or an action outside this scope is genuinely required. Explain the specific blocker and the smallest change needed before taking such an action.

[Windows checkpoint 45ecb6f](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/45ecb6f272fb1251e3126ae42910e68c1a046c16) · [Project instructions](AGENTS.md) · [Roadmap](docs/roadmap.md) · [Windows checklist](docs/windows-validation.md) · [Architecture](ARCHITECTURE.md)

**[W1 results, 2026-12-26](docs/windows-validation-2026-12-26.md).** All 119 tests passed on Windows 11 x64. The operator confirmed the right sidebar, CPU and RAM readings, Enter and Escape. Resume with the one-minute and 15-minute CPU views and incident markers, then finish the remaining W1 checks. If Windows PowerShell cannot find `Get-FileHash`, see the process-only workaround in the record.

## 1. Get the working copy

The public fork is `https://github.com/MartinSandeCosta/SidebarDiagnostics.git`. Work on `develop`. Read the [project instructions](AGENTS.md) from `planning`. The root solution and original `SidebarDiagnostics/` directory belong to 3.6.3. Leave any installed version and settings alone.

- **Existing checkout**. Inspect the current folder and its parent repository before cloning. Check `git remote get-url origin` and `git status --short --branch`. In a clean checkout of this fork, use `git fetch origin --prune`, `git switch develop` and `git pull --ff-only origin develop`. Preserve unsaved work. Use an isolated checkout if needed. Record `git rev-parse HEAD` and review changes since the checkpoint before running a newer launcher.
- **Fresh workspace**. Run the following in PowerShell from a writable development directory with a short path. The destination must be new. The block chooses installed Git when available and otherwise retrieves a pinned source archive using built-in Windows tools. It leaves the shell at the repository root.

```powershell
$checkpoint = '45ecb6f272fb1251e3126ae42910e68c1a046c16'
$destination = Join-Path (Get-Location) 'SidebarDiagnostics'
if (Test-Path -LiteralPath $destination) { throw 'Inspect the existing directory before continuing.' }
if (Get-Command git.exe -CommandType Application -ErrorAction SilentlyContinue) {
    git.exe clone --branch develop https://github.com/MartinSandeCosta/SidebarDiagnostics.git $destination
    if ($LASTEXITCODE -ne 0) { throw 'Clone failed. Inspect the error before continuing.' }
    Set-Location -LiteralPath $destination
    git.exe rev-parse HEAD
} else {
    $scratch = Join-Path $destination 'dev\.local\windows'
    New-Item -ItemType Directory -Path $scratch -Force -ErrorAction Stop | Out-Null
    $archive = Join-Path $scratch 'source.zip'
    $url = "https://codeload.github.com/MartinSandeCosta/SidebarDiagnostics/zip/$checkpoint"
    & "$env:SystemRoot\System32\curl.exe" -q --fail --location --proto '=https' --proto-redir '=https' --retry 2 --output $archive $url
    if ($LASTEXITCODE -ne 0) { throw 'Source download failed.' }
    & "$env:SystemRoot\System32\tar.exe" -xf $archive --strip-components 1 -C $destination
    if ($LASTEXITCODE -ne 0) { throw 'Source extraction failed.' }
    Set-Location -LiteralPath $destination
    $hash = (Get-FileHash -LiteralPath '.\dev\windows.cmd' -Algorithm SHA256).Hash
    if ($hash -ne '2dcbe584eabc28122d17e0981d453f0b09750276c8b9a08b9bc44df9116df911') { throw 'Unexpected launcher content.' }
    Remove-Item -LiteralPath $archive
    Set-Content -LiteralPath (Join-Path $scratch 'source-commit.txt') -Value $checkpoint
}
```

The ZIP works without Git for builds and tests. On a later visit reuse the extracted folder and its `dev\.local\windows\source-commit.txt`. Use an existing authorized GitHub connection for repository updates if Git is unavailable. If pushing is blocked, retain the edits and record the pending files locally. Do not copy tokens into the checkout.

## 2. Run W1 automatically

In the chosen working copy, execute this one command in a terminal that can stay open while you inspect the app.

```powershell
.\dev\windows.cmd
```

[The launcher](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/windows.cmd) downloads the portable Windows x64 SDK 10.0.405 from Microsoft on first use, verifies the pinned SHA-512 before extracting, restores from NuGet.org and tests Core, Presentation and Desktop in order. If all pass it opens the offline sample. The desktop test briefly opens real WPF windows. The final process stays alive until the sidebar closes. Do not launch a second copy while inspecting it.

- Use `.\dev\windows.cmd info` for SDK path and runtime details. Use `.\dev\windows.cmd verify` for only the three suites. Repeat a single suite with `core`, `presentation` or `desktop`. Use `.\dev\windows.cmd run` for a second launch with no network restore or build. Keep the network configuration unchanged and report the connectivity actually observed.
- Stop at the first failing step, preserve its output in `dev\.local\windows\` and diagnose it. A checksum mismatch requires a fresh verified download. Never skip verification. A path-length failure calls for a shorter checkout path. Fix reproducible application failures on `develop` and rerun the affected tests before repeating the combined checks.
- Use [the validation record](docs/windows-validation.md) to record the exact commit, OS build, architecture, console, scale, locale and results. Inspect the rendered app and keyboard behavior when desktop access is available. Leave inaccessible manual checks pending. Ask for user observation only where the environment cannot provide it. Advance to W2 once W1 is accepted and the requested scope includes further implementation.

## 3. Compare the replay

The desktop still uses a frozen synthetic session.

| Check | Expected at the checkpoint |
|---|---|
| Automated | 88 Core tests, 30 Presentation tests and one Windows desktop test named `Replay_windows_and_error_recovery`. The desktop test checks six buttons, graph reuse, range selection, reopening and recovery when the sample file is missing. |
| First launch | Dark 180 DIP sidebar on the right, **Sample data**, 10:45:00 AM on 12/25/2026. CPU 19%, RAM 54.6%, GPU 11%, C: 72%, Wi-Fi down 6.6 Mbps and up 2.1 Mbps. Time is frozen. No elevation, sign-in task, external lookup, driver or settings write. |
| CPU graph | Open with Enter. Five-minute average 36.1%, peak 95%. Change to one minute for 30.4% and 15 minutes for 31.1%. The high CPU event opened at 10:43:40 UTC and cleared at 10:44:22. The reading stayed at or above 85% for 42 seconds. The one-minute view keeps the incident text while its opening marker is outside the plot. |
| Navigation | Inspect points with the arrow keys. Switching metrics reuses the graph and keeps the selected range. Escape returns focus to the source row. Reopening starts at five minutes. Check high contrast, Narrator, keyboard-only use and scaling. |

If the sample is missing, compare `session.json` beside the executable with `docs/fixtures/session.json`. If times differ, record the Windows region and active culture. If layout fails, capture the scale, work area and a cropped image with personal data removed. Test the default width first. The wider layout needs a test harness or a temporary test change. No width picker ships in this sample.

## What the Mac verified

A clean export of [d21201b](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/d21201b9a02562c0b3262810dbd9d18261e4f99e) passed all 118 portable tests in Finnish, Arabic and US English environments on Apple Silicon with SDK 10.0.404. The x64 WPF application, XAML resources and desktop test project compiled with zero warnings and errors. The [.NET rehearsal](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/rehearse-release.sh) checked 407 files. The subsequent Windows bootstrap commit changed only files under `dev/`. On the Mac the [Microsoft archive](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json) matched the pin, contained the desktop runtime and SDK, and passed ZIP integrity checks. The pinned GitHub ZIP extracted with the expected launcher checksum.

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
- Push verified implementation milestones to `develop`. Keep documentation, task context, validation results and roadmap updates on `planning`. For a separate planning checkout, use `git worktree add --detach dev/.local/plan origin/planning` inside the repository. Commit the evidence there, push it with `git -C dev/.local/plan push origin HEAD:planning` from the development root and remove the clean worktree with `git worktree remove dev/.local/plan` after verifying the push. Keep raw logs, binaries and personal identifiers out of the repository.
- Keep `main` production-only. Public releases go through [this fork's GitHub Releases](https://github.com/MartinSandeCosta/SidebarDiagnostics/releases), starting with a reviewed portable x64 ZIP and manual updates. Leave CI unchanged unless a migration is requested.
- For delegated work, use the smallest capable model, give each worker one bounded change and run the combined tests before pushing. End each session by updating this checkpoint, the roadmap and the first outstanding Windows action.

## Remove the Windows environment

Close the sample and any running test processes. After preserving outstanding changes and removing any temporary Git worktree, delete only `dev/.local/windows/` and the generated `bin/` and `obj/` subdirectories of the six modern projects under `src/` and `tests/`. No system uninstall or profile edit is needed. Leave the legacy project and any existing installation alone.
