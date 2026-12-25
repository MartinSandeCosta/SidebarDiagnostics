# 00 · Establish a testable reading

**Outcome** A caller can tell a genuine 0% reading from a broken sensor and can reject a delayed duplicate. No Windows machine is needed.

**Prerequisite** A .NET 10 SDK. Read the [project boundaries](../../ARCHITECTURE.md) and [observation format](../fixtures/README.md#observation-format). This is the first task.

## Scope

Create only `src/Sidebar.Core/Sidebar.Core.csproj`, `tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj` and their C# sources. Use `net10.0`, nullable references and the SDK's [xUnit template](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-new-sdk-templates) for tests. The test project references Core. Use project paths directly. No solution edits, dependency changes to existing projects, UI, services, Windows APIs or driver packages.

## Work

1. Define an immutable series description with stable ID, unit and positive period, and a reading with its series, elapsed milliseconds, status and nullable numeric value. Keep wall time outside numeric comparisons.
2. Accept finite values in the unit's range. Normalize invalid numeric inputs to missing. Reject a blank ID, invalid period, negative timestamp or unknown unit. Preserve explicit nonnumeric states without a value.
3. Track the last accepted timestamp per series per replay. Accept a first sample at zero. Ignore duplicates and out-of-order packets without changing previously accepted data. Keep ordering independent across devices.
4. Add a test-only reader for [cases.json](../fixtures/cases.json) using the built-in JSON library. Read the `late-packets` case in file order. Resolve test content from the output directory so tests also run from the project directory. Keep test expectations outside Core.

## Acceptance

- [ ] The late-packet sequence accepts exactly 10, 20 and 30 at 0, 5,000 and 10,000 ms. A second series can accept its own point at 0.
- [ ] In-memory tests distinguish zero, 100, a negative number, 101%, null, NaN and infinity. A 1,024.5 Mbps reading is valid. Denied and missing remain distinct.
- [ ] Bad fixture entries identify their case or series. No test calls a sensor or waits for time to pass.

## Verify and stop

```text
dotnet build src/Sidebar.Core/Sidebar.Core.csproj -c Release
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
```

Include the discovered test count. Stop before history, rules or a desktop project.
