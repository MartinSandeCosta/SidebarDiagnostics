# Which tests actually need a Windows PC?

[Roadmap](../roadmap.md) · [Native checklist](../windows-validation.md) · [Development commit f920dd2](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/f920dd2d64af640780a44e1c327e7e4593b20950)

**Continue development on macOS.** Use an interactive Windows 11 VM to test the app as soon as one is available. Reserve physical machines for claims about specific equipment, display connections, power transitions and performance. A remote operator with the relevant devices can supply that evidence.

## What was verified

On 26 December 2026, a clean export of the development sources, fixtures and tooling ran on Apple Silicon with .NET SDK 10.0.404. All work took place in a temporary development directory. No Windows application was launched.

| Experiment | Observation | Limit |
|---|---|---|
| Run `./dev/verify-mac.sh` | 44 Core and 26 presentation tests passed. Windows x64 WPF and desktop tests compiled with zero warnings and errors. | The desktop test was compiled only. |
| Cross-build the desktop tests for `win-arm64` | Build passed with zero warnings and errors. | No ARM64 runtime evidence. |
| [Publish self-contained](https://learn.microsoft.com/en-us/dotnet/core/deploying/) for both architectures | The app host, CLR and native WPF library had the requested PE architecture. The runtime manifest matched each target. Both included WPF and a byte-identical session file. | Disposable, unsigned outputs for investigation. No release or ARM64 support claim. |
| Run presentation tests with Finnish regional settings | 25 passed. The active warning rendered `10.44.57` where the frozen replay expects `10:44:57`. | Reproducible at the pinned commit. A trial change was confined to the temporary copy. |

The [sidebar](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/f920dd2d64af640780a44e1c327e7e4593b20950/src/Sidebar.Presentation/SidebarModel.cs#L60-L68) sets an explicit display culture for the clock but interpolates the warning timestamp using the current culture. The [graph](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/f920dd2d64af640780a44e1c327e7e4593b20950/src/Sidebar.Presentation/GraphModel.cs#L55-L58) uses invariant time. The [time separator in a custom .NET format](https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-date-and-time-format-strings#date-and-time-separator-specifiers) depends on the selected culture. Applying the existing replay culture to the warning made all 26 tests pass under Finnish, Arabic and US English settings in the experiment. Keep live regional preferences separate from the deterministic replay.

To reproduce the failure on the original development commit, run this from its repository root.

```sh
LANG=fi_FI.UTF-8 LC_ALL=fi_FI.UTF-8 ./dev/mac test tests/Sidebar.Presentation.Tests/Sidebar.Presentation.Tests.csproj -c Release
```

## Where to run each remaining check

| Area | macOS with the existing launcher | Interactive Windows 11 VM | Representative physical equipment |
|---|---|---|---|
| W1 · Replay and accessibility | Test labels, formatting, graph selection, inspection, gaps and malformed inputs. Cross-compile the actual XAML. | Run WPF, test both widths at multiple scales, Tab, Enter, Escape, Narrator and contrast. Reopen the graph and inspect handle growth. | Only needed here for device-specific rendering or display behavior. |
| W2 · Docking and recovery | Simulate registration, shell-adjusted bounds, duplicate notifications, Explorer restart, preferred display loss and recovery. Compile native adapters. | Verify actual work-area changes, tray recovery, hotkeys, maximization and virtual displays. | Unplug real displays and docks. Check mixed-DPI reconnects, GPU/display-driver state, lid close and resume. |
| W3 · Live data | Build an incremental sampler with a fake clock and independent sources. Test cancellation, resets, stalled readers and backoff. Cross-compile provider calls. | Call Windows counters and compare guest CPU, memory, volumes and virtual interfaces with Windows in that same guest. | Validate real hybrid cores, discrete and integrated GPUs, VRAM, NIC changes, NVMe and sensor accuracy against trusted readings on that machine. |
| W4 · Preferences and alerts | Parse synthetic legacy settings, preserve aliases, validate versioning, migration, snooze, notification deduplication and recovery choices. Test fallback resources. | Test actual file replacement, permissions, startup, hotkey conflicts, Explorer notification activation and Do Not Disturb. | Real devices help match imported sensor identities and monitor preferences after reconnects. |
| W5 · Optional sensors | Test capability mapping, absent and denied states, duplicate names and unit conversions from saved data. | Prove graceful degradation when drivers are absent or access is denied. | Match the sensor source and driver to each advertised device, with normal Windows protections enabled. |
| W6 · Distribution | Stage and inspect output files, verify architecture, manifests, license contents and checksums. Run simulated load and memory tests. | Test installation, upgrade, rollback, removal, sign-in and clean-machine launch. Use authorized [signing infrastructure](https://learn.microsoft.com/en-us/azure/artifact-signing/how-to-signing-integrations) for signing. | Measure the release CPU, memory and latency targets on a documented reference machine, including the long soak and real power cycles. |

## Choosing a Windows environment

1. **For one test environment, prefer an interactive Windows 11 x64 VM.** A remote x64 guest matches the initial release architecture. Microsoft describes [Windows client images in Azure](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/client-images) for eligible subscriptions and [remote access from macOS](https://learn.microsoft.com/en-us/windows-app/get-started-connect-devices-desktops-apps). Record virtualization and remote display settings in the evidence.
2. **For an entirely local loop, Windows 11 Arm is useful.** [Apple Silicon virtualization](https://kb.parallels.com/en/125375) can run an Arm guest. Start with the ARM64 replay, then try the x64 build under [Windows app emulation](https://learn.microsoft.com/en-us/windows/arm/apps-on-arm-x86-emulation). Kernel drivers require a native build. Preserve separate x64 results.
3. **For unattended checks, distinguish the runner image from the product target.** [GitHub lists](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) standard Windows x64 and Windows 11 Arm runners. The standard [x64 image](https://github.com/actions/runner-images/blob/main/images/windows/Windows2025-Readme.md) is Windows Server. The [desktop test](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/f920dd2d64af640780a44e1c327e7e4593b20950/tests/Sidebar.Desktop.Tests/DesktopTests.cs#L39-L70) opens real windows and raises button events programmatically. A passing run would still leave [visible UI interaction](https://learn.microsoft.com/en-us/azure/devops/pipelines/test/ui-testing-considerations#ui-testing-in-visible-ui-mode) and screen-reader behavior to verify. No workflow was added or run.

### Why some evidence must come from devices

The [AppBar protocol](https://learn.microsoft.com/en-us/windows/win32/shell/application-desktop-toolbars) permits the shell to change a proposed rectangle. A mock can exercise the response logic. A VM can demonstrate actual negotiation. Only a physical connection test reproduces a particular dock and display driver resetting during unplug or resume.

A VM observes the resources assigned to its guest. [GPU partitioning and device assignment](https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/plan/plan-for-gpu-acceleration-in-windows-server) can expose different hardware capabilities. Record exactly what was accessible. A guest with a passed-through GPU can provide useful evidence for that GPU, while tests of heat, fans, voltage and other board sensors need access to those actual sources. Check [processor groups](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes) before claiming whole-system CPU coverage above 64 logical processors.
