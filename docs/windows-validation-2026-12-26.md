# W1 replay validation, 2026-12-26

**Partial pass.** All three suites passed. The operator verified the default sidebar and CPU keyboard round trip. Continue with the one-minute and 15-minute CPU views before moving on to accessibility and scaling.

## Environment

| Evidence | Observation |
|---|---|
| Source | [45ecb6f272fb1251e3126ae42910e68c1a046c16](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/45ecb6f272fb1251e3126ae42910e68c1a046c16) on develop, clean checkout |
| Host | Windows 11 build 22631.6199, x64, local interactive non-elevated session, PowerShell 7.7.0, es-ES. Account group membership and virtualization status unverified. |
| Runtime | win-x64, checkout-local SDK 10.0.405, Windows Desktop 10.0.16 from `dev\windows.cmd info` |
| Displays | Two 1920 x 1080 displays. Primary at (0, 0), secondary at (-1920, 9). Work areas 1920 x 1032 at the same origins before launch and with the right sidebar open. |
| Scaling | Desktop graphics reported 96 DPI (100%). Per-monitor DPI and text scale unverified. High contrast off. |
| Connectivity | Online for GitHub, Microsoft SDK and NuGet downloads. Network configuration unchanged. No disconnected run or traffic trace. |

## Launcher

1. **Fail.** The first `dev\windows.cmd` downloaded the SDK but Windows PowerShell could not resolve `Get-FileHash`. The downloaded file independently matched the pinned SHA-512. Reproduced the lookup failure through cmd.exe with the inherited PowerShell module path.
2. **Pass on retry.** In a fresh child shell, limit module lookup to the built-in Windows PowerShell directory for this invocation. The unmodified launcher downloaded a fresh archive, verified it, restored packages, ran the tests and opened the sample. No persistent environment or policy change.

```powershell
$env:PSModulePath = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\Modules"
.\dev\windows.cmd
```

## Results

| Scenario | Result | Evidence |
|---|---|---|
| Core | Pass | 88 passed, zero failed or skipped |
| Presentation | Pass | 30 passed, zero failed or skipped |
| Desktop | Pass | 1 passed, zero failed or skipped. `Replay_windows_and_error_recovery` checked 180 DIP width, six buttons, graph reuse, range retention, reopening and missing-file handling. |
| Replay launch | Pass | Sample window enumerated. The packaged session JSON matched the fixture by SHA-256. |
| Default sidebar | Pass, operator | Dark sidebar on the right, Sample data label, CPU 19%, RAM 54.6%. |
| CPU keyboard round trip | Pass, operator | Enter opened CPU with a five-minute average of 36.1%. Escape returned focus to CPU. |

Desktop automation could enumerate the window but lacked access to inspect the dotnet host. The operator supplied the visual and keyboard observations. No screenshots or raw logs published.

## Remaining checks

| Scenario | Status |
|---|---|
| One-minute and 15-minute CPU averages, peak, incident timing and marker visibility | Not run |
| Frozen clock, remaining metrics, arrow inspection, Tab order, Escape from range control and Alt+F4 | Not run |
| Narrator, contrast themes, large text, alternate DPI, 240 DIP harness, long strings and values | Not run |
| 100 open/close cycles, memory and handle trends | Not run |
| Disconnected standard-account run and independent audit of network, settings, tasks, services and drivers | Not run |
| Native shell experiments | Not run, W2 |

See the [validation checklist](windows-validation.md) and [handoff](../WINDOWS-HANDOFF.md) for expected values and procedures.
