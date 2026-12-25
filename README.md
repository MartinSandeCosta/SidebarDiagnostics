# Sidebar Diagnostics

A Windows desktop sidebar for CPU, memory, graphics, network and storage readings.

**Planning branch for Windows 11.** [Production](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/main) remains at 3.6.3. See [develop](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/develop) for work in progress. Windows compatibility still requires native testing. Future public downloads will appear in [this fork's GitHub Releases](https://github.com/MartinSandeCosta/SidebarDiagnostics/releases).

## Plan and development

The [initial replay](docs/roadmap.md#progress-record) passed 70 portable tests with the default settings. Continue with [the next Mac tasks](docs/roadmap.md#next-mac-tasks). See [which checks need Windows or real devices](docs/research/windows-requirements.md), including the cross-build results and a locale issue.

- [Check the Mac development environment](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/README.md) before assigning work on Apple Silicon.
- [Start with the first work briefs](docs/features/README.md) for scope, dependencies, examples and verification.
- [Product](PRODUCT.md) and [roadmap](docs/roadmap.md) describe the experience and release criteria.
- [Architecture](ARCHITECTURE.md) and [design](DESIGN.md) define how the parts fit together. [View the UI studies](docs/design/README.md).
- [Source investigation](docs/research/baseline.md) and [readiness review](docs/research/readiness.md) explain the main risks.

## Original 3.6.3 documentation

The notes below describe [ArcadeRenegade's upstream project](https://github.com/ArcadeRenegade/SidebarDiagnostics), including its author, older Windows targets and original dependencies. Its [historical release](https://github.com/ArcadeRenegade/SidebarDiagnostics/releases/tag/v3.6.3) uses a hardware library that embeds WinRing0. See the [driver findings](docs/research/baseline.md) before evaluating the legacy build.

### Features
* Monitors CPU, RAM, GPU, network, and logical drives.
* Create graphs for all metrics.
* Allows for lots of customization.
* Allows alerts for various values.
* Allows binding hotkeys.
* Supports monitors of all DPI types.
* Has a clock at the top.

### Important

If you are changing your screen's DPI settings, <a href="https://github.com/ArcadeRenegade/SidebarDiagnostics/wiki/DPI-Settings">view this page!</a>

### Author Note

This software will always be free on GitHub. If you really like it please consider donating. I'd appreciate it!
Thanks.

https://www.paypal.me/arcaderenegade

### Supported OS

* Windows 10
* Windows 8.1
* Windows 8
* Windows 7

### License

GNU GENERAL PUBLIC LICENSE

Please provide a link to this GitHub repository if reuploading. Thank you.

### Info

Written in C# .NET WPF.

Currently compiled in <a href="https://dotnet.microsoft.com/download/dotnet-framework/thank-you/net472-web-installer">.NET 4.7.2</a>.

You will need to run it as administrator.

Data provided by <a href="https://github.com/LibreHardwareMonitor/LibreHardwareMonitor">Libre Hardware Monitor</a>. Please thank the library's contributors for their support!

<img src="http://i.imgur.com/70LkdwO.png" />

<img src="http://i.imgur.com/mkrO6W6.png" />
