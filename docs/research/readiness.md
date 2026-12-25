# Handoff review of the early concept

**25 December 2026.** This historical review predates the [implementation briefs](../features/README.md). The screen below was a browser simulation with synthetic readings. Use the [new visual references](../design/README.md) for native UI decisions. The application has not been implemented or tested.

![Previous demo showing an open CPU graph next to a wide sidebar](early-concept.png)

## Findings that shaped the briefs

The 3.6.3 checkout had no 4.0 direction or core test project. Product intent and design guidance now live in this repository. [Task 00](../features/00-core.md) establishes the first testable project when implementation starts.

**The prototype answers visual questions better than behavioral ones.** I tested storage at a constant 72% with a 70% threshold for two minutes. Only the graph range changed.

| Visible range | Preview result |
|---|---|
| 15 minutes | Alert at 10:32 |
| 5 minutes | Alert at 10:42 |
| 1 minute | No alert in this window |

The demo intentionally replays only the visible samples. Copying that logic into the app would change the incident time when a user zooms. In production, the graph can hide an older marker while the same incident remains active. The [old polling control](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/SidebarDiagnostics/Settings.xaml#L124-L125) also allows 100 to 5,000 ms intervals, so counting samples as seconds would break imported preferences. A timestamped replay with an independently checked outcome would settle both questions.

**Some important behavior lives in event handlers.** [Settings.xaml.cs](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/SidebarDiagnostics/Settings.xaml.cs#L56-L75) makes the tray icon visible for click-through or nonzero offsets. Hiding it clears both offsets and click-through. Preserve a reliable route back to Settings after import, even if a hotkey fails. Decide whether resetting offsets is still desirable before copying that side effect.

## How to size a task

| Kind of work | Most useful evidence | When to prepare it |
|---|---|---|
| A label, unit or isolated formatter | A normal input and a troublesome one, each with expected output | With the task |
| A visible interaction | One screenshot at actual sidebar width and the states that affect user decisions, including unavailable data and focus | Before building that interaction |
| Alert timing, sampling, settings import | A small replay or sanitized input file with independently reviewed expected results | Before assigning the logic |
| AppBar, DPI, resume, sensor privileges, release signing | A Windows experiment, observable pass conditions and experienced review | Before promising support or accepting an implementation |

Each assignment should identify the user outcome, the code it may change, behavior that must survive, and how to verify it. Milestone 5 alone spans history, rendering, alert rules, snooze, event navigation and notifications. Split it wherever one behavior can be tested independently. Avoid detailed pseudocode for algorithms that still need a Windows experiment.

**Suggested pilot after the first build exists.** Give the intended model one bounded task from a clean checkout, without chat history. Review it against an independently prepared edge case. Record first-pass correctness, clarification requests, unrelated changes and review time. If the model misses a rule, add the missing example. If it cannot build, fix setup instructions. If it understands the rule but repeatedly fails the same Windows integration, reserve that work for stronger review. This is cheaper to evaluate than preparing every feature in advance.

[GitHub’s guidance](https://docs.github.com/en/copilot/tutorials/cloud-agent/get-the-best-results) favors focused tasks with clear acceptance criteria. The [SWE-RPG preprint](https://arxiv.org/abs/2608.09072) identified missed implicit requirements as a common failure in Python and Java tasks. [Research on repository context files](https://arxiv.org/abs/2602.11988) also cautions against excessive general instructions. These studies inform the recommendation. Neither establishes the performance of a particular model on this C# project.

## Impeccable review of the previous mockup

**The concept passes as a visual reference for the normal desktop state.** The compact graph, aligned readings and marked threshold explain the product well. For the native app, keep the desktop sidebar and temporary graph flyout. Leave the demo header, reset button, permanent two-column layout and instructional footer in the preview.

The [Impeccable](https://impeccable.style/) source detector returned zero findings. I also ran the existing 32 WebKit checks successfully, reviewed rendered states and tested keyboard and layout behavior. The following ratings are my judgment of the HTML reference. They do not measure WPF readiness or certify accessibility.

| Dimension | Score | Evidence |
|---|---|---|
| Accessibility | 3/4 | Seven selected text and background pairs measured 5.4 to 15.7 in contrast ratio. Escape handling is local to the plot. |
| Performance | 3/4 | No external assets. Pointer inspection rebuilds SVG markup and reads tooltip size on each move. |
| Theming | 2/4 | Shared color variables coexist with fixed control and chart colors. No demonstrated high-contrast state. |
| Responsive layout | 2/4 | Standard sizes fit. Narrow desktop rows overflow in a stress test. |
| Implementation integrity | 3/4 | Clear sample-data disclosure. The simulation omits ongoing incident state and missing readings. |
| **Total** | **13/20** | **Acceptable as a concept. Needs additional states for handoff.** |

### Observations from the original HTML

No blocking defects in the intended demo. One major, three minor and one polish finding follow.

| Priority | Evidence and impact | Recommended follow-up |
|---|---|---|
| P1 | The desktop rail normally uses 263 CSS pixels. At 180 CSS pixels, a synthetic 1,024.5 Mbps reading exceeded the row by 16 pixels. The [old default](https://github.com/MartinSandeCosta/SidebarDiagnostics/blob/8893ef75ca25511c2d5431eb1741c246413017e9/SidebarDiagnostics/Settings.cs#L366-L377) is 180 WPF units. | Use `$impeccable adapt` to check a compact reference. Prioritize readable values and units over sparklines. Test imported widths separately in WPF. |
| P2 | Escape returns focus from the plot. The range, switch and threshold controls have no equivalent flyout-level behavior. | Use `$impeccable harden` to review dismissal and focus return, including an open dropdown. |
| P2 | All readings are available. Cold start, stale data and sensor denial have no visible examples. | Use `$impeccable clarify` to differentiate unavailable data from a genuine zero. |
| P2 | Fixed colors leave the graph and selected state unverified under system contrast themes. | Use `$impeccable audit` with system-theme captures. Check the threshold and incident marker without relying on color. |
| P3 | Repeated pointer updates may cause avoidable layout work. No lag was established. | Use `$impeccable optimize` only if profiling confirms a problem. Finish visual review with `$impeccable polish`. |

WebKit checks ran on macOS. The 180-pixel test temporarily changed the rendered container and text, leaving the saved files intact. CSS widths approximate a design constraint. Actual Windows text metrics, Narrator, touch, display scaling and hardware access remain untested.

The source for the browser simulation stays outside the application. Only its static image and the review are retained here. The first implementation uses [documented replay cases](../fixtures/README.md).
