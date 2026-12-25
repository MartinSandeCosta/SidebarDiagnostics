---
name: Sidebar Diagnostics
description: A narrow, configurable desktop sidebar with history on demand.
colors:
  rail: "#000000"
  reading: "#FFFFFF"
  label: "#D4D7DA"
  selected: "#414449"
  warning: "#FF887F"
  surface: "#FFFFFF"
  ink: "#1B222A"
  secondary: "#4A5865"
  primary: "#0067A8"
  incident: "#A93227"
typography:
  group:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "16px"
    fontWeight: 600
    lineHeight: "24px"
  reading:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "14px"
    fontWeight: 600
    lineHeight: "20px"
  body:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "14px"
    fontWeight: 400
    lineHeight: "20px"
  detail:
    fontFamily: "Segoe UI Variable, Segoe UI, sans-serif"
    fontSize: "12px"
    fontWeight: 400
    lineHeight: "18px"
rounded:
  row: "4px"
  flyout: "10px"
spacing:
  inset: "15px"
  group: "20px"
  flyout: "24px"
components:
  metric:
    textColor: "{colors.reading}"
    typography: "{typography.reading}"
  metric-selected:
    backgroundColor: "{colors.selected}"
    textColor: "{colors.reading}"
    rounded: "{rounded.row}"
  metric-alert:
    textColor: "{colors.warning}"
  range-active:
    backgroundColor: "{colors.primary}"
    textColor: "{colors.reading}"
    padding: "8px 10px"
  history:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.flyout}"
    padding: "{spacing.flyout}"
---

# Sidebar Diagnostics UI guide

## Overview

**A quiet desktop sidebar.** Keep the clock and familiar hardware groups in sight. The useful number should be easy to find in the same place every time. Open the graph beside its source only when requested.

Preserve the 3.6.3 visual identity. The starting points are [original defaults](SidebarDiagnostics/Settings.cs), [sidebar styles](SidebarDiagnostics/App.xaml) and [grouped readings](SidebarDiagnostics/Sidebar.xaml). The [visual studies](docs/design/README.md) show how to improve legibility without filling the desktop with controls. The earlier web demo belongs to the research record.

## Colors

Black at 85% background opacity and white readings retain the original contrast. Apply alpha only to the background brush. Use an opaque fallback for contrast themes and when compositing makes text hard to read. Let users retain their preferred colors and opacity.

Use light gray for labels, white for values, and a restrained neutral fill on the metric whose graph is open. The light graph example uses blue for the measured line and selected range. A dashed threshold, a marker and a time-stamped sentence identify an alert. The dark sidebar uses a bell, text and a lighter red value. Keep the original configurable alert color for imports where readable. Never require red vision or flashing to notice a state.

Respect Windows system colors in contrast themes. Distinguish selected, focused and alerting states even with all custom brushes replaced. Target 4.5:1 for normal text and 3:1 for focus and chart marks against their background.

## Typography

Use the Windows UI font and tabular digits where supported. The token sizes are expressed in CSS pixels for design tools. Read the same numeric values as device-independent pixels (DIP) for WPF at standard text size. Preserve the user's font scale.

Group names are semibold at 16. Use 14 for readings and labels, 12 for secondary details and 17 for the clock. Use local number formats and keep the number and its unit together. Show up to one decimal in the sample view. Preserve full precision in the data.

## Layout

- Start with a 180 DIP strip at the right edge, 15 DIP content insets and 20 DIP between groups. Offer the left edge, selectable screen and custom width. The 240 DIP example shows user-selected extra space.
- Keep toolbar space above the clock. Show graph, Settings and close actions on pointer entry or keyboard focus when those features are available. The replay shows its sample label and close action at all times. Hide unimplemented actions.
- Start with clock and date, CPU, RAM, GPU when present, Drives and Network. Preserve configured order and aliases on import. Offer per-core, fan, voltage and other details without forcing all of them into a fresh layout.
- Align values to the trailing edge when they fit. When the label and complete value cannot share a line, give the value its own line. Wrap long names, allow rows to grow and scroll vertically when necessary. Drop optional mini graphs before taking space from a unit. Do not truncate digits, shrink text to fit or widen a docked sidebar on a value change.
- Lay out the graph toward the desktop interior. Start near 612 DIP wide. Clamp to the current work area, wrapping the summary and controls before reducing the plot. A flyout never changes reserved desktop width. Mirror the content flow for right-to-left languages while keeping the selected physical dock edge.

## Elevation & Depth

Use one flat, edge-aligned sidebar. Keep the desktop visible behind it. The graph and Settings use their own window surface with system elevation. Avoid individual panel shadows, decorative gradients and blur effects.

## Shapes

Square outer sidebar corners meet the screen edge. Use simple monochrome hardware glyphs at 18 DIP and preserve familiar icons where readable. A selected row has a 4 DIP radius. Reserve larger rounded corners for the graph window. The drive bar remains a thin capacity indicator.

## Components

| Situation | What the user sees and can do |
|---|---|
| Reading available | The label and value form a single keyboard target. A zero is a measured value. Hover can highlight the row without moving content. |
| First observation pending | Show “Waiting”. Preserve the label and position. |
| Missing, absent or denied | Use “No reading”, “Unavailable” or “Access denied”. Explain the source in details. Never prompt for elevation from a row. |
| Stale | Show “Stale” and elapsed time since the last good sample. Leave a gap in history. |
| Active incident | Show the affected group, bell and time. Use a steady emphasis by default. Keep the reading and selection visible together. |
| Selected or focused | The selected fill indicates the open graph. A separate 2 DIP outline indicates keyboard focus. Use a minimum 32 DIP interactive height with a larger hit area than the glyph. |
| History | One plot per flyout, 1/5/15 minute selection, latest/average/peak and readable incident status. Preserve empty time. Never invent zeroes to complete a line. |
| Dismissal | Escape from anywhere in the flyout returns to the originating row. If a picker is open, close it first. If the row disappeared, focus the next visible metric or the toolbar. |

Use accessible names including group, device, reading and unit. Announce state changes without reading every sample aloud. Keyboard inspection must expose the same timestamp and value as pointer inspection. Respect reduced motion. A refresh never moves focus.

## Do's and Don'ts

- Keep values in predictable positions. Show extra context on demand.
- Preserve the user's display, custom colors, width and metric choices.
- Do not turn each reading into a card or replace the clock with branding.
- Do not copy the browser preview's page header, reset button, permanent graph or footer into the Windows app.
