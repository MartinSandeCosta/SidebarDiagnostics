# 01 · Keep the last 15 minutes

**Outcome** The first graph opened after a slowdown can show earlier data. A missing reading leaves an honest gap.

**Prerequisite** [00](00-core.md) passes. Read [windows and gaps](../fixtures/README.md#windows-and-gaps). Work in the history area of `src/Sidebar.Core` and `tests/Sidebar.Core.Tests` only. Reuse 00's accepted readings.

## Work

1. Append per series in accepted order. Bound storage by elapsed time on every append. Expire points at or before the 15-minute cutoff. Support the synthetic periods supplied here. No background timer or persistence.
2. Return an immutable snapshot for 1, 5 or 15 minutes at a supplied elapsed time at or after the last input. Include the ordered observations with timestamps and explicit status entries, segment boundaries, current status, last good time, latest value, count, mean and peak. Keep last good time separately if its point expires. Reject unsupported ranges. Repeated queries do not mutate history.
3. Use a single linear pass over the selected points for summaries. Keep the latest status distinct from a previous numeric value. A stale input cannot become a fresh zero.
4. Load [cases.json](../fixtures/cases.json) entries with `expectWindow` and compare every expected field. Use [session.json](../fixtures/session.json) to check all three CPU windows. The test reader may expand to support the new data.

## Acceptance

- [ ] `left-edge` excludes the point at exactly 0 ms when queried at 60,000 ms. The result is four valid points, mean 25%, peak 50% and new segments at 45,000 and 60,000 ms.
- [ ] At exactly twice the polling period the latest value remains current. One millisecond later its status is stale. An empty stream has no numeric mean. In `left-edge`, the 15,000 ms observation still reports `missing` for inspection.
- [ ] Of 901 CPU observations at 1 Hz, only 900 remain at 900,000 ms. Querying one minute and then fifteen gives 60 and 900 valid points respectively. An earlier snapshot cannot change after a subsequent append.
- [ ] Interleaving another device's observations never changes CPU statistics. Feed an hour of 1 Hz data and check bounded storage.

## Verify and stop

```text
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
```

Report the three means and retained count. Leave chart drawing, alarm logic and high-rate downsampling outside this task.
