# Visual references for Windows 11

[Design guide](../../DESIGN.md) · [Sidebar brief](../features/03-sidebar.md) · [Graph brief](../features/04-graph.md)

These are static studies using synthetic data, prepared with [Impeccable](https://impeccable.style/). They show design intent at 100% layout scale. The images use double-resolution exports for legibility. The images end after the last reading. The native sidebar will fill the available height.

## Preserve the original footprint

![Three independent studies showing the default 180 DIP strip, long readings and sensor states at 180 DIP, and an active alert at 240 DIP](states.png)

The first column matches the frozen [session](../fixtures/session.json). The middle column is a stress case. It shows a waiting CPU, stale memory, denied GPU access, a long download rate and keyboard focus on a genuine zero. The wider column illustrates an earlier alert state and a larger network value. Only one sidebar is needed for the demonstration.

## Inspect without losing your place

![The five-minute CPU graph opens to the left of the original-width sidebar. It shows 19 percent latest, 36.1 percent average, 95 percent peak, and one cleared alert.](graph.png)

The line comes from the same replay as the sidebar. The dashed rule crosses both spikes. Only the longer spike opens an incident. The selected row remains visible. In left-edge mode the flyout belongs on the right.

## Review with Impeccable

1. Use `$impeccable critique` to compare a capture against the original clock, hardware order, reading hierarchy and configurable placement. Flag any permanent decoration that displaces a reading.
2. Use `$impeccable adapt` and `$impeccable harden` for long values, text scale, missing sensors and localization. Compare both widths. Verify a two-line value at 180 DIP.
3. Use `$impeccable audit` for the design reference. Verify focus, system colors, Narrator and native scaling on [Windows](../windows-validation.md). A browser detector cannot certify WPF.
4. Use `$impeccable polish` for spacing and clarity after behavior passes. Recheck the failing case and keep before/after captures.

The [Impeccable metadata](../../.impeccable/design.json) previews design tokens and static examples for design tools. It has no application dependency. No native Windows screenshots have been taken.
