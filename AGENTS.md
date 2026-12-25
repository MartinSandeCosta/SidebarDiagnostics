# Working on Sidebar Diagnostics

## Start with the requested scope

- This branch holds planning documents. Work on 4.0 in `develop`. Read the [branch rules](docs/roadmap.md#branch-and-release-policy) before preparing a release. Keep main production-only.
- For the current checkpoint, start with the [Windows handoff](WINDOWS-HANDOFF.md) and [validation record](docs/windows-validation.md). The [initial briefs](docs/features/README.md) describe the existing replay. Use [PRODUCT.md](PRODUCT.md) for intent, [ARCHITECTURE.md](ARCHITECTURE.md) for ownership and [DESIGN.md](DESIGN.md) for UI.
- For delegated tasks, use the smallest capable model. Complete the assigned task and its checks. Leave unrelated tasks and the legacy solution alone. Report the checks run and any Windows evidence still missing. Use historical reviews as background.

## Tools and checks

- Use Nix for host tool installation. Preserve repository package management, bootstrap scripts, dependency workflows and CI unless the user specifically requests a migration. Never change CI to compensate for a local limitation.
- On Apple Silicon macOS, run `./dev/mac` from the root to verify tools. In the briefs, replace the leading `dotnet` with `./dev/mac` for Core commands. Run `./dev/verify-mac.sh` on develop for the full check. See the [Mac guide](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/README.md). Keep CLI state in `dev/.local/`. Do not install tools into the user's Nix profile. Leave native Windows checks pending on macOS.
- On Windows 11 x64, follow the [handoff](WINDOWS-HANDOFF.md). Use `.\dev\windows.cmd` on develop for the full check and interactive sample, `.\dev\windows.cmd verify` for the suites or `.\dev\windows.cmd core` for a quick check. Use this checkout-local SDK for new tasks. Keep the environment inside the repository. Never install tools into the Windows profile or machine or change persistent policies. Ask only if a genuine blocker requires an exception.
- For UI work, use Impeccable when available and compare the rendered result with the [visual references](docs/design/README.md). Verify the actual Windows surface. A source scan cannot establish layout or keyboard behavior.
- Keep the new app independent of the legacy updater, startup task, settings writes and driver binaries. Leave Windows protections enabled.

## Writing and contributions

Use plain prose, hyphens in place of em dashes and no Markdown blockquotes. Explain each decision once. Omit co-author trailers from commits and AI co-author references from pull requests.
