# 04 · Inspect the spike and return to work

**Outcome** One action opens recent history beside the selected metric. The alert keeps its original time as the user zooms. Dismissing the graph returns focus to the same row.

**Prerequisite** [03](03-sidebar.md) passes portable tests and cross-compilation. Validate the running window on Windows before native sign-off. Use the [graph study](../design/graph.png), [component behavior](../../DESIGN.md#components) and [manual cross-check](../fixtures/README.md#manual-cross-check) and [gap examples](../fixtures/cases.json).

## Scope

Use the new Presentation project for graph data and inspection tests on Mac. Cross-build the Desktop view and native tests. Run the latter on Windows. Reuse 03's existing replay session and Core snapshots. Do not recalculate readings in the UI. No external chart dependency is necessary for this first static plot. Do not add a provider, global hotkey, threshold editor, snooze or Windows notifications.

## Work

1. Make a reading a single target for click and Enter. Open a single adjacent modeless flyout toward the desktop interior. Switching metrics reuses it. Do not shift the sidebar or reserve additional desktop space.
2. Start at 5 minutes. Support 1, 5 and 15 minutes. Keep the selected range when switching metrics within an open flyout. Reopening starts at 5 minutes. A range change only asks for another snapshot. Display the source, unit, time range and latest, mean and peak. Show time since last good read when a value is stale.
3. Use a 0 to 100 scale for percentages. For Mbps use a zero baseline and an upper bound at least as large as the visible peak, with a positive minimum span. Plot valid segments at their actual times. Leave empty portions blank. When no valid samples exist, display “No readings in this range” and omit numeric summaries.
4. Show the dashed CPU threshold and a labeled opening marker when its timestamp is in range. Keep a textual incident summary if the active period overlaps the range. If it began earlier, include its true opening time. Use the stored incident details for the duration sentence. Omit the sentence when the duration is unknown. An unwatched metric has no rule overlay. Never infer a new incident from the selected points.
5. On keyboard activation focus the plot. Left and Right move one observation, Home and End reach the first and last. Expose timestamp, unit and value or status to Narrator. Pointer inspection uses the same lookup. A recorded missing point exposes its status. An unsampled stretch has no synthetic point or interpolated value. A close button and Escape from any flyout control restore focus to the initiating row.

## Acceptance

- [ ] CPU at 5 minutes shows 19% latest, 36.1% average and 95% peak. One incident opened at 10:43:40 and cleared at 10:44:22. The high run lasted 42 seconds. The shorter spike has no marker.
- [ ] Switch to 1 minute. Show 30.4% average and no opening marker. The text retains the earlier opening and in-range clearance. At 15 minutes the average is 31.1% and the original marker is visible again.
- [ ] Repeat open, switch range, change metric and dismiss. History counts and the original two CPU transitions are unchanged. Only one flyout exists.
- [ ] Inspect a single point and an empty range. In the `left-edge` case, the next observation after 10,000 ms reads “No reading” at 15,000 ms. No connecting line crosses the gap. No stray CPU markers appear on other metrics.
- [ ] At both widths the active row stays visible and focus returns from the plot, range control and close button. Capture a contrast-theme view and a keyboard-only pass.

## Verify and stop

```text
dotnet test tests/Sidebar.Core.Tests/Sidebar.Core.Tests.csproj -c Release
dotnet test tests/Sidebar.Desktop.Tests/Sidebar.Desktop.Tests.csproj -c Release
dotnet run --project src/Sidebar.Desktop/Sidebar.Desktop.csproj -c Release
```

Record the [first replay window checks](../windows-validation.md#first-replay-window) and compare the capture with the visual study. Leave the live provider and native AppBar experiment for separate review.
