# Sidebar Diagnostics 4.0

<!-- impeccable:product-schema 1 -->

## Platform

Windows 11 desktop. The initial validation target is x64. No public 4.0 release has been qualified. [Release criteria](docs/roadmap.md) describe what still needs Windows testing.

## Stack

C# and WPF on .NET 10 LTS, with a platform-independent monitoring core. [Architecture](ARCHITECTURE.md) defines the proposed project boundaries.

## Users

People who keep an eye on their Windows PC while working, browsing, playing or on a call. They want to notice an unusual reading without losing focus, then see what happened before they opened a graph. Returning 3.6.3 users should be able to bring their layout with them.

## Product Purpose

When the desktop briefly slows down, select CPU and see the preceding minutes immediately. A short burst is visible in the graph. A sustained problem can raise one useful, optional alert. Selecting the alert opens the metric at the relevant time. Closing the graph leaves monitoring running.

## Brand Commitments

Keep the original Sidebar Diagnostics identity and purpose. A narrow edge of the desktop shows the clock and familiar hardware groups. Preserve control of placement, width, opacity, colors, visible readings, order, units and shortcuts. Keep everyday readings legible and put detailed graphs and per-core breakdowns a deliberate action away. [Design guidance](DESIGN.md) translates this into layout and interaction rules.

## Operating Context

- The sidebar stays at the selected display edge. Overlay and reserve-space modes have different effects on maximized windows.
- The everyday set is CPU busy time, physical memory used, system volume space used, download and upload. Show GPU readings only with a trustworthy source. Distinguish capacity, throughput and activity.
- People change displays, scale factors and network adapters. The app must recover after sleep, disconnects and Explorer restart without losing the selected display or access to Settings.

## Capabilities and Constraints

**First demonstration.** Replay synthetic measurements, browse 1, 5 and 15 minutes of history and inspect a sustained CPU event. Clearly identify sample data. See the [five work briefs](docs/features/README.md).

**Release goal.** Standard-user launch, no added driver for the everyday set, independent settings, optional alerts, tray and hotkey access, and read-only import of legacy preferences. Local history stays in memory. Startup, external IP lookup and notifications require user choice. No telemetry or automatic driver installation.

**Distribution.** The application remains free and open source under the [existing license](LICENSE.md). Public builds belong on [this fork's GitHub Releases](https://github.com/MartinSandeCosta/SidebarDiagnostics/releases). Preserve upstream attribution.

**Later decisions.** Exact GPU coverage, optional elevated sensor access, ARM64, disk logging and multiple independent sidebars depend on measured needs. Do not promise them in the first release.

## Product Principles

1. Show what happened before the user looked.
2. Keep the desktop usable. A status change must never steal keyboard focus.
3. Distinguish a real zero from a delayed, missing or denied reading.
4. Keep a working route to Settings even when the sidebar is hidden or click-through.
5. Serve the common case when one sensor fails.

## Accessibility & Inclusion

Provide keyboard access, meaningful screen-reader names and non-color state cues. Respect Windows contrast themes, text scaling and reduced motion. Verify long translations and right-to-left layouts. Preserve stable metric identifiers across languages.

## Evidence on Hand

[Original investigation](docs/research/baseline.md), [preview review](docs/research/readiness.md) and [synthetic examples](docs/fixtures/README.md). These are inputs to development. Runtime performance, native accessibility and hardware compatibility remain unverified.
