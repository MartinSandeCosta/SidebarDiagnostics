# Windows 11 x64

From an interactive x64 console in the checkout, run `.\dev\windows.cmd`. The first run downloads the [Microsoft .NET 10 SDK ZIP](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json) from Microsoft, checks its pinned SHA-512 before extracting, restores the three test projects from NuGet.org and runs them in Release mode. The desktop test opens real windows. The launcher then opens the offline sample.

| Command | Result |
|---|---|
| `.\dev\windows.cmd info` | Prepare the private SDK and report its location and version |
| `.\dev\windows.cmd verify` | Run all three suites without leaving the sample open |
| `.\dev\windows.cmd core`, `presentation` or `desktop` | Restore and test one suite |
| `.\dev\windows.cmd run` | Open the last built sample with no download, restore or rebuild |

Use a short checkout path. The launcher uses Windows' curl, PowerShell for the hash check, and tar. It runs without elevation, an installer or a persistent PATH change. The SDK, NuGet caches, CLI home and temporary files live in `dev/.local/windows/`. Each project also creates its normal `bin/` and `obj/` directories. Close the app and test processes before deleting those generated directories to remove the environment. The [Windows handoff](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/planning/WINDOWS-HANDOFF.md) covers first checkout, expected readings and validation.

# Disposable .NET environment for Apple Silicon Macs

Run these commands from the repository root with Nix available. The first run needs access to Nix package sources and NuGet. No change to a user profile, shell startup file, solution, dependency manifest or CI job is required.

```sh
./dev/mac
./dev/mac --version
./dev/mac nuget locals all --list
```

With no arguments, the launcher creates two disposable SDK templates. It runs one xUnit test on macOS, builds a WPF control for the planned Windows 11 SDK target and checks for compiled XAML. It removes both temporary projects on exit. This checks the tools only. It works before task 00.

With arguments, the launcher forwards them to `dotnet`. Each command is independent. A new agent does not need to inherit an interactive shell. In a separate worktree, start from `develop` for sources and fixtures. Read briefs with `git show origin/planning:docs/features/README.md`. A clean checkout of `main` contains the production version.

## Verify a development milestone

Run `./dev/verify-mac.sh` for the two portable test suites and the Windows x64 cross-build. The script checks the compiled XAML, compares the bundled sample session against its source and inspects the dependency manifest. It never launches a Windows executable. To review progress and native acceptance criteria, read the [roadmap](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/planning/docs/roadmap.md).

## What an agent can verify

| Tasks | Apple Silicon Mac | Windows 11 x64 |
|---|---|---|
| 00 through 02 | Build and run all Core tests | Repeat before release |
| 03 and 04 | Run presentation tests and compile WPF, XAML and desktop tests | Run the desktop tests and UI, verify focus, layout, Narrator and scaling |
| Later platform work | Test platform-independent logic with recorded inputs | Check live providers, AppBar, Explorer restart, tray and packaging |

Use these commands to repeat an individual check.

```sh
./dev/mac test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
./dev/mac test tests/Sidebar.Presentation.Tests/Sidebar.Presentation.Tests.csproj -c Release
./dev/mac build src/Sidebar.Desktop/Sidebar.Desktop.csproj -c Release -r win-x64 -p:EnableWindowsTargeting=true
./dev/mac build tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj -c Release -r win-x64 -p:EnableWindowsTargeting=true
```

Use the planned target framework in the desktop project before restore. Pass [EnableWindowsTargeting](https://learn.microsoft.com/en-us/dotnet/core/tools/sdk-errors/netsdk1100) only on the Mac command line. [WPF runs on Windows](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/). Leave [native checks](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/planning/docs/windows-validation.md) pending until they run there. Keep the legacy solution outside these commands.

## Rehearse the Windows x64 replay

Run `./dev/rehearse-release.sh` from the root with Nix and Python 3.9 or newer. It stages a self-contained win-x64 replay locally, verifies the app, runtime and WPF machine types, compares `session.json` byte for byte, and checks for test fixtures, driver and updater artifacts. The app still needs its sample file.

After a successful run, `dev/.local/m11-file-list.txt`, `m11-checksums.sha256` and `m11-license-inventory.txt` describe the temporary output. The script removes the binaries on exit. The inventory distinguishes bundled notices from license metadata in the exact restored packages. Review redistribution terms and supply notices, matching source and signatures separately before any public build. This command never uploads a release.

## Storage and cleanup

- The launcher uses [nix shell](https://nix.dev/manual/nix/stable/command-ref/new-cli/nix3-shell.html) with a pinned Nixpkgs revision providing .NET SDK 10.0.404. Nix can reuse its shared store. Unreferenced store paths are eligible for [garbage collection](https://nix.dev/manual/nix/stable/package-management/garbage-collection) when it runs. There is no project retention timer.
- The .NET home, CLI state, NuGet caches and temporary projects live under the ignored `dev/.local/` in this checkout. Only public packages are needed for the tool check. Keep credentials out of the disposable home.
- After commands finish, delete `dev/.local/` to discard the environment. The next invocation recreates it. No profile removal or global cleanup is needed. Future real project builds can also produce their normal `bin/` and `obj/` directories next to the projects.
