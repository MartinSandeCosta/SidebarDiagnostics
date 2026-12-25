# 02 · Distinguish an incident from a spike

**Outcome** A sustained CPU load opens one incident. Users can inspect a shorter spike without being interrupted.

**Prerequisite** [00](00-core.md) passes. This task works independently of history. Read the [alert rules](../fixtures/README.md#alert-rules) and [example sequences](../fixtures/cases.json). Limit changes to rule evaluation in `src/Sidebar.Core` and its tests.

## Work

1. Give each enabled watch its own state and monotonic timestamps. Accept the series period, threshold, recovery threshold, two durations and notification cooldown as inputs. Use only accepted readings for the watched series.
2. Apply the four phases in the contract. Measure duration from the first qualifying timestamp. Ignore the number of observations. Evaluate the threshold on the full-precision input.
3. Return timestamped transitions. Preserve the active incident through missing data. Expose eligible and silent openings distinctly. Retain the first qualifying timestamp and the first subsequent drop below the opening threshold as incident details for the graph. A gap before the drop makes the exact duration unknown. No timers, wall-clock calls, notifications or WPF types.
4. Replay all `expectEvents` cases from a fresh evaluator per case. Assert exact ordered transitions including empty arrays. An omitted `enabled` means true in these test cases only. Test a new production watch defaulting to off.

## Acceptance

- [ ] `short` stays quiet. `thresholds` opens at 30,000 ms and clears at 70,000 ms. Exactly 75% does not count toward recovery.
- [ ] `delayed` opens at the observed 32,000 ms. `sleep-gap` cannot count suspended time toward a breach.
- [ ] `cooldown` records all three openings. Only the first and third are eligible to notify. Expiration itself emits nothing.
- [ ] [Session CPU data](../fixtures/session.json) yields one opening at 820,000 ms and one clear at 862,000 ms. The high run starts at 790,000 ms and ends at 832,000 ms. Feed no other stream into that watch.

## Verify and stop

```text
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
```

Report any unexpected transition with case ID, timestamp and state. No view, settings editor, snooze or notification delivery in this task.
