# First implementation tasks

Use these briefs on [develop](https://github.com/MartinSandeCosta/SidebarDiagnostics/tree/develop). Check the [milestones](../roadmap.md#progress-record) before assigning work. The first demonstration should answer “What caused that CPU alert?” using a fixed example. It should work offline without sensor access. Start at 00 and take one row per change. Each title opens a brief with its own inputs and finish line.

| Order | Brief | Requires | Observable result |
|---|---|---|---|
| 00 | [Create the core and validate readings](00-core.md) | .NET 10 SDK | Run tests for a real zero, invalid samples and ordering on any development host. |
| 01 | [Retain history and mark gaps](01-history.md) | 00 | Query the last 1, 5 or 15 minutes without a graph window. |
| 02 | [Detect sustained CPU incidents](02-alerts.md) | 00 | Identify the same incident under variable polling and reject the short spike. |
| 03 | [Show the original-style sidebar](03-sidebar.md) | 01 and 02 | A standard-user WPF window displays six replayed metrics in five groups. |
| 04 | [Inspect a recent spike](04-graph.md) | 03 | Open a graph, change range, inspect the alert, dismiss and reopen with the same history. |

The [Mac verification](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/develop/dev/README.md) is complete. Tasks 00 through 02 passed. The portable logic for 03 and 04 passed its tests. The app and native tests cross-compiled. [Windows 11 x64 acceptance](../windows-validation.md) remains open.

## How to assign a task

Copy the paragraph below, substitute one path from the table and include any change in scope.

    Work on develop. Read the instructions and the assigned brief with
    git show origin/planning:AGENTS.md and git show origin/planning:docs/features/00-core.md.
    Verify prerequisites, check the existing implementation and run the acceptance
    checks. Stay within scope. Report changed files, results,
    checks you could not run and any unresolved decision. Leave later tasks alone.

For a small context window, read the brief and the linked sections first. Use the [replay contract](../fixtures/README.md) for field meanings and expected values. Load the long session file with a JSON reader in the relevant tests. There is no need to paste the 901 CPU observations or the historical investigation into a prompt.

Start with a clean checkout and keep any unrelated local work intact. When a prerequisite is missing, report its task number. Do not invent a mock replacement inside a downstream task. If a brief and fixture disagree, identify the exact case before changing expected outputs. No brief requires a commit, push or release.

## Review a change

1. Check the diff against the named area. Confirm that the old solution, dependencies, update feed and startup behavior have not changed.
2. Run the brief's commands from the repository root. The [test runner](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test) is the default .NET 10 SDK runner. The commands become usable as projects are created.
3. Record an independent edge case in addition to the provided examples. For Windows work include the actual build, scale factor, keyboard path and captures. Mark missing evidence as pending.
4. Continue to the [Windows experiment](../windows-validation.md) after 04. Live providers, AppBar integration, tray recovery, settings import, notifications and [distribution](../roadmap.md) are separate work.

The [product](../../PRODUCT.md) sets intent. The [architecture](../../ARCHITECTURE.md) assigns responsibility. The [replay contract](../fixtures/README.md) defines numbers and time. The [design guide](../../DESIGN.md) defines the UI. Previous studies are background.
