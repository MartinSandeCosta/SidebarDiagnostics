# Delivery plan for Windows 11

**Windows 11 only, x64 first.** M0 through M11 are complete on macOS. Start [W1 on the Windows PC](../WINDOWS-HANDOFF.md) from [45ecb6f](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/45ecb6f272fb1251e3126ae42910e68c1a046c16). The desktop still runs the offline replay. No native Windows check has passed yet.

[Product](../PRODUCT.md) · [Initial briefs](features/README.md) · [Source review](research/baseline.md) · [Windows checklist](windows-validation.md)

## Experience to validate

| User action | Proposed behavior | Acceptance check |
|---|---|---|
| Glance at the sidebar | Clock, CPU busy time, memory used, system volume space used, network down/up. Keep units aligned. Keep the original hardware groups. Offer 60-second trends when there is room and the user enables them. Show GPU when a valid provider is available. | A 1080p screen at 125% fits the default set. No scrolling, unexpected prompts or public IP requests. |
| Select a metric or press Enter | Open an adjacent flyout with 1, 5 and 15 minute views, current, average, peak, source and sample age. Hover or use arrow keys to inspect time. Escape returns focus. | After ten minutes of sampling, selecting the 15-minute view shows those ten minutes immediately. A sleep gap remains empty. No extra poller starts. |
| Set a warning | Offer an editable example of CPU busy time at least 85% for 30 seconds. Notify once, clear after 30 seconds below 75%, wait five minutes between notifications. Make thresholds opt-in. | A 29-second burst is quiet. A steady 45-second event alerts once. Clicking the alert opens its graph with the event marked. A muted notification still leaves an in-app record. |
| Step away or share a screen | Offer snooze, a compact view and a privacy toggle hiding addresses, PC name and hardware identifiers. Keep the existing public IP lookup [off by default](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/SidebarDiagnostics/Monitoring.cs#L2171-L2182) and ask again after import. | Snoozing keeps graph history. No network lookup while off. Click-through mode retains a keyboard and tray route to history. |

## Initial Mac milestones

Run the [disposable tool check](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/README.md) from `develop`. Each row has an independent result that can be reviewed on Apple Silicon. Keep the tests with the implementation. Record the commit and evidence in the [progress record](#progress-record).

| Order | Mac milestone | Evidence before pushing to develop |
|---|---|---|
| M0 | Prepare a pinned .NET 10 environment and synthetic inputs | Start with empty local caches. Run a template test and compile WPF markup targeting Windows 11 x64. |
| M1 | [Validate observations](features/00-core.md) | Core builds. Invalid numbers, zero, duplicates and device ordering pass without a clock or device. |
| M2 | [Retain history](features/01-history.md) and [time alerts](features/02-alerts.md) | Run all 13 edge cases and the frozen CPU session. Replaying a short spike must never notify. Verify the three windows and independent device state. |
| M3 | Prepare [sidebar](features/03-sidebar.md) and [graph](features/04-graph.md) presentation on plain .NET | Read the six time series once. Test all frozen values, missing data, range switching, incident text, gap handling and point inspection. Ignore expected fields at runtime. |
| M4 | Cross-build the replay-only WPF window and graph | Compile Release XAML and desktop tests for win-x64. Inspect output for the bundled input and absence of legacy drivers and updater. Keep the [visual studies](design/README.md) as references. |
| M5 | Exercise the portable parts of future providers and display placement | Test counter arithmetic, a full volume, a reset network counter, scaled widths and negative display origins with synthetic inputs. Leave native handles and shell state alone. |

### Progress record

| Milestone | Evidence |
|---|---|
| M0 | [b36a4e5](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/b36a4e5efabe4b682a430a5c52b4e3435f41bba5) passed the empty-cache Mac probe with .NET 10.0.404. |
| M1 | [5562070](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/5562070ba976ea8b6ea928149b404b12b2c043fe) passed all 13 reading and ordering tests in an isolated copy. |
| M2 | [073a962](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/073a962c7a9edfd8f7cb7bce960f0afda752134c) passed 29 Core tests including the 13 fixture cases. The incident opens at 10:43:40, clears at 10:44:22 and survives range changes. |
| M3 | [bacffd9](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/bacffd9c9b719454f1fb6841f34572d14c3b0fef) passed 25 presentation tests. The 1, 5 and 15 minute CPU means display as 30.4%, 36.1% and 31.1%. |
| M4 | [4a34da6](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/4a34da65c8233d8a44f99393f2f441388c1a5ba1) compiled the WPF app and native test project for win-x64 with zero warnings. The output includes the original session file. The dependency manifest has no legacy sensor library, driver or updater. No Windows execution yet. |
| M5 | [219a6c5](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/219a6c51581602e37b05a6a24960564938322236) passed 44 Core tests. Counter arithmetic and display geometry are pure calculations. Windows providers and shell integration are outstanding. |

**First replay verified on macOS.** At [f920dd2](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/f920dd2d64af640780a44e1c327e7e4593b20950), [the verification script](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/verify-mac.sh) passed from a clean export of the development sources and fixtures on Apple Silicon. All 44 Core and 26 presentation tests passed. The Windows application and its native test project compiled without warnings or errors. The replay shows synthetic data only. The [environment investigation](research/windows-requirements.md) reproduced a Finnish time formatting issue that M6 fixed.

## Portable milestones M6 through M11

Implementation lives on `develop`. A linked commit marks a verified portable milestone. The final column tracks Windows work separately.

| Milestone | Scope | Mac evidence or acceptance check | Windows check |
|---|---|---|---|
| M6 [39a7bad](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/39a7badc9b26398dea52f340dbdf3911eb5d532e) | Make the replay use one explicit culture for times. Test live locale selection separately. | Reproduced Finnish separator drift on the baseline. All 28 presentation tests passed separately under fi-FI, ar-SA and en-US, including active graph and sidebar time agreement and explicit live locale selection. | W1 checks fonts, bidirectional layout and clipping. |
| M7 [92ef6d5](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/92ef6d5dbd7eae2540008d8b102045fefbabc1ae) | Separate the [six-stream file reader](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/f920dd2d64af640780a44e1c327e7e4593b20950/src/Sidebar.Presentation/ReplaySession.cs#L36-L73) from a session that accepts live observations. Add independent sampling with a controlled clock. | 50 Core and 28 presentation tests passed. Repeated the four sampling checks three more times. Partial hardware, blocked reads, cancellation, delayed callbacks, restart gaps, backoff and unchanged replay results passed. The desktop still uses the frozen input. | W3 connects Windows providers and compares measurements. |
| M8 [c5dff70](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/c5dff7029bb9efdf41d161d91fd613b80aa21419) | Build a read-only settings import preview and resource fallback checks. | 61 Core and 28 presentation tests passed. The preview handles missing, corrupt, oversized, unversioned and versioned inputs, preserves aliases and order, flags unknown hardware and leaves side effects off. The source bytes stayed unchanged. Tested fallback and format arguments for 231 base keys across 13 locales. | W4 tests real files, hotkeys and sign-in. |
| M9 [8c6816f](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/8c6816ffbbe632d4879c5456fd322ae78f5cd652) | Add snooze, bounded incident retention and notification eligibility to the live session. | 68 Core and 28 presentation tests passed. Simulated 86,400 readings with duplicates. Live watches retain at most 1,024 transitions per series for 15 minutes by default. Snooze, expiration, active incidents, cooldown, independent watches and one-time eligibility passed. No OS notifications are sent. | W4 tests OS delivery and activation. |
| M10 [871e0f9](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/871e0f94946ca54d4dacee706644bef571f512ae) | Model display selection and AppBar registration against a simulated shell. | 78 Core and 28 presentation tests passed. A fake shell exercised both edges, signed coordinates, adjusted bounds, duplicate and reentrant callbacks, display loss and return, DPI-only changes, stale restarts and cleanup on failure or close. Explorer itself is still untested. | W2 exercises Explorer in a VM, then a real display dock. |
| M11 [8d3e0b1](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/8d3e0b10dfe0e2c08663bf1b492ca098ade59c32) | Test sensor identity and failure handling with synthetic fixtures matching historical layouts. Rehearse release staging. | 87 Core and 30 presentation tests passed. Synthetic snapshots exercise old and current CPU layouts, hybrid GPUs, mixed memory units, identity, zero, loss, staleness and denied access. Verified 407 self-contained x64 replay files and their checksums. Rejected extra fixtures, a driver file, a changed sample and a damaged app host. No license notices bundled. Real captures and redistribution review remain open. | W5 verifies devices. W6 validates a signed production candidate. |

**Final Mac verification at [d21201b](https://github.com/MartinSandeCosta/SidebarDiagnostics/commit/d21201b9a02562c0b3262810dbd9d18261e4f99e).** A follow-up to M8 fixed malformed text in the import preview, including deferred hotkeys and parameters. Duplicate JSON keys are rejected. A clean export passed 88 Core and 30 presentation tests separately under fi-FI, ar-SA and en-US with .NET SDK 10.0.404. The x64 desktop and test project compiled with zero warnings and errors. The rehearsal rechecked 407 files. [Continue on Windows](../WINDOWS-HANDOFF.md) or consult the [environment matrix](research/windows-requirements.md#where-to-run-each-remaining-check).

## Windows 11 acceptance and integration

**Windows bootstrap ready for its first native run.** The [launcher](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/windows.cmd) keeps the SDK, NuGet caches, CLI state and temporary files under `dev/.local/windows/`. Verified the official 10.0.405 SDK ZIP against its SHA-512 and extracted the pinned GitHub source archive on macOS. W1 still needs to exercise the launcher, the desktop test and the interactive sample on Windows.

Start W1 in an interactive Windows 11 x64 session on the PC or a VM. Record an emulated run separately. Reserve hardware-specific claims for representative devices. Capture the build, account, displays and results in a copy of the [native checklist](windows-validation.md).

| Order | Windows milestone | Exit condition |
|---|---|---|
| W1 | Run the offline replay and desktop tests as a standard user | Verify text wrapping, keyboard return, actual DPI, Narrator and contrast. Recheck the incident after switching ranges. No network, elevation, startup task or settings writes. |
| W2 | Validate the shell integration before committing to the rest of the UI | Test overlay, tray recovery, AppBar negotiation, signed screen coordinates and Explorer restart on two displays. Compare WPF and WinUI only if a reproducible framework problem blocks use. |
| W3 | Measure everyday sensors | Connect native counters to the M7 runner and tested arithmetic, then compare matching time windows with Windows. Verify cancellation and backoff with real providers. A failed adapter must leave CPU and the UI responsive. Establish GPU capability on actual machines. |
| W4 | Restore persistent preferences and notifications | Validate legacy import against real installations, conflict recovery, keyboard shortcuts, translated layouts, snooze, notification activation and Do Not Disturb. Verify rollback and sign-in choices. |
| W5 | Validate optional coverage | Test the [hardware library candidate](research/baseline.md) without a driver first. Compare sanitized real captures with M11 fixtures. Publish measured capabilities by device. Keep advanced sensors optional. |
| W6 | Qualify a release candidate | Remove replay dependencies and include reviewed licenses and notices. Complete the checks below, including physical hardware, performance, signing, install and removal. Review the production diff and its references before promotion. |

## Branch and release policy

- [main](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/main) is the default branch and holds production code and user-facing materials. Keep the existing release there until a replacement passes native validation.
- [develop](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/develop) holds implementation milestones, tests, replay data and the optional Mac environment. Push each verified increment. The demo has no live sensors.
- [planning](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/planning) owns the product notes, design references, research, work briefs and this record. The fixtures and tool instructions here reflect the planning baseline. Use the versions on `develop` for current builds.
- For a release, prepare a reviewed change from `main` containing only approved production paths and user-facing docs. Exclude planning, development tooling, tests and sample-only functionality. Build and verify that exact change before merging. Never merge either working branch wholesale into `main`.

## Settings migration and rollback

- Offer a read-only import of `%LOCALAPPDATA%\SidebarDiagnostics\settings.json`. Back up the input, validate ranges and size, map [existing metric keys](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/SidebarDiagnostics/Monitoring.cs#L2383-L2414) without renumbering and save a versioned copy under a distinct fork path using atomic replacement. Replace the [current direct overwrite](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/SidebarDiagnostics/Settings.cs#L17-L47). Handle corrupt JSON with a visible recovery option. Keep the source untouched.
- Preserve layout, aliases, units, themes, hotkeys and thresholds. Preview unresolved hardware IDs. Translate the old screen index once. Ask before enabling startup, network lookups or desktop notifications. Do not copy updater choices or elevated tasks. Detect conflicting hotkeys gracefully.
- There are 231 base resource entries and 13 localized files. A key comparison found 169 missing base names each in Danish, German, Japanese and Dutch, 15 in Swiss German and three in French. This measures key coverage only. Review [PR 459](https://github.com/ArcadeRenegade/SidebarDiagnostics/pull/459) and verify fallback, placeholders, long text and Arabic layout.

## Distribution through GitHub Releases

Use [MartinSandeCosta/SidebarDiagnostics releases](https://github.com/MartinSandeCosta/SidebarDiagnostics/releases) as the sole public download channel. Link to it from the README and the app’s **View releases** action. Keep internal test builds private. Mark public previews and release candidates as prereleases.

- Start with a portable Windows 11 x64 ZIP and manual updates. For public builds sign the executables, publish checksums, preserve [GPLv3 and attribution](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/LICENSE.md), include corresponding source and document dependencies. Test a per-user installer separately. [MSIX cannot bundle a Windows driver](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-prepare). Keep advanced provisioning separate.
- For future CI, run core replay tests independently, then build the WPF app and run a fake-provider smoke test on Windows. Keep physical display and sensor tests on real PCs. Run a [NuGet dependency audit](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) including transitive dependencies after migration. If self-contained, budget for [republishing runtime patches](https://learn.microsoft.com/en-us/dotnet/core/deploying/runtime-patch-selection). Defer automatic updates until signature verification, failure recovery and rollback pass. Roll back to the last verified fork build with its matching settings backup. On first preview failure, remove only the preview and its own startup entry.

## Conditions for claiming Windows 11 support

| Test surface | Minimum evidence before release |
|---|---|
| Clean Windows 11 | Test the packaged Release build on updated 25H2 and 26H2 x64 with a standard account, Defender and Memory Integrity enabled, offline and online. Verify the portable build and installer explain the Windows 11 requirement on an unsupported machine. No UAC prompt for core use, no WinRing0 artifact or service, no required outbound connection. Verify install, logon, upgrade, failed import, uninstall and reboot. |
| Desktop shell | Left and right edges, 100/125/150/200% DPI, 1080p plus 4K, rotated and negative-origin screens, auto-hide taskbar, Snap, fullscreen, Win+D, virtual desktops and Explorer restart. Cycle sleep and hot-plug ten times. Zero stuck margins, repeated reposition loops, duplicate tray icons or lost settings. |
| Real sensors | Intel hybrid laptop with iGPU, AMD desktop, NVIDIA or AMD discrete graphics, NVMe, Wi-Fi, Ethernet and VPN. Record OS build, driver and provider versions. Cross-check like-for-like units and time windows with Windows counters or vendor tools. Check missing sensors, no-driver mode and denied access. Clearly label untested hardware. |
| Graphs and alerts | Replay constant, spiking, sustained, missing and resumed samples with a fake clock. Test threshold oscillation, simultaneous rules, snooze and Do Not Disturb. One incident per sustained breach. No alert or zero reading during a gap. Verify keyboard navigation, Narrator and high contrast. |
| Performance | After warm-up on a documented reference PC, sample 20 series at 1 Hz with graphs closed. Target under 1% of total machine CPU averaged over ten minutes and under 150 MiB private bytes. Then measure 50 graph opens and target a 95th percentile under 150 ms. Log a 24-hour soak and 100 open/close cycles. Investigate sustained handle or memory growth. No performance measurements have been taken yet. |

**Later candidates** include independent sidebars on multiple monitors, long-term CSV logging, battery-aware profiles, S.M.A.R.T. details and an ARM64 build. Skip a public plugin system, remote dashboard and hardware controls for now. They add maintenance and permission questions without helping the first everyday workflow.
