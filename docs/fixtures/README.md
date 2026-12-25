# Replay contract

These JSON files are synthetic examples for the first five briefs. They contain no personal identifiers, live hardware information or executable logic. Read only the entries needed for the assigned task. Version 1 intentionally fixes one polling period per series per run.

## Files

| Input | Meaning |
|---|---|
| [cases.json](cases.json) | Independent CPU examples. Reset state per case. Cases with `expectWindow` check history. Cases with `expectEvents` check one rule, enabled unless explicitly false. |
| [session.json](session.json) | A single frozen session with six series and one explicitly enabled demo watch. It ends at 10:45:00 UTC. Use its last 5 minutes for the default graph. The 901 CPU observations include the initial boundary. |

Treat every `expect*` field as a test assertion only. The desktop must derive all readings, summaries and incidents from inputs. Future tests may copy the JSON into the output directory using project content items. Keep one source file per fixture in this directory.

## Observation format

- Each series has a stable, case-sensitive ID that includes its device, a unit and a positive `periodMs`. The ID is independent of translated labels. Do not mix series. CPU, RAM, GPU and volume use `percent` from 0 to 100 inclusive. Wi-Fi uses nonnegative decimal megabits per second (`Mbps`).
- Each point is `[atMs, reading]`. Nonnegative integer milliseconds are relative to the session origin. For display in `session.json`, add them to `originUtc`. Independent cases use elapsed time only. For durations, use elapsed time only. Inputs arrive in listed order. Ignore a timestamp equal to or earlier than the last accepted timestamp for that series. Do not sort the input.
- A finite, in-range number means `ok`, including zero. The strings `missing`, `unavailable` and `denied` mean a missed read, unsupported or absent hardware, and access denied. Each carries no numeric value. At a provider boundary convert null, non-finite or out-of-range readings to `missing`. Reject malformed fixture structure and unknown status strings with the case or series ID.
- Live collection is later work. Use a monotonic clock, discard stale callbacks across restarts and reset pending durations on a cadence change. The replay advances instantly. Do not use wall-clock delays.

## Windows and gaps

For a query at `nowMs`, select times **strictly after** `nowMs - minutes × 60000` and **through** `nowMs`. Retain at most 15 minutes. A 1 Hz series has at most 900 points in a full window. Do not pad a partial window or interpolate missing time.

The newest accepted point determines current status even if the visible range is short. With no observations, report `waiting`. If the newest point is numeric and its age exceeds twice the polling period, report `stale`. An explicit nonnumeric status persists until replaced. Return a null latest value for every status except `ok`. Keep the last good timestamp separately.

Compute count, arithmetic mean and peak from valid points inside the window. An empty set has count 0, null mean and null peak. Compare unrounded means with absolute tolerance 0.000001. For the reference display, round the unrounded result to the nearest tenth, ties to even. Omit a trailing decimal zero. Start a new line segment after any invalid reading or when successive timestamps differ by **more than** twice the period. `breakBeforeMs` lists the first valid point of each subsequent segment visible in that window. Never bridge a gap. A standalone point is a dot.

## Alert rules

An event is `[atMs, kind]`. Evaluate the entire accepted stream once before choosing a chart range. The sample watch is enabled only in the demo. Production watches are opt-in.

| Phase | Evidence | Result |
|---|---|---|
| Idle | First value at or above 85% | Start timing at that observation with zero elapsed time. |
| Pending | All observed values stay at or above 85% for at least 30,000 ms | Open once, at the first qualifying observation. A lower value cancels the pending duration. |
| Active | Values at or above 75% | Stay active. Do not fire again. |
| Recovering | Values stay strictly below 75% for at least 30,000 ms | Emit `cleared` once. A value at or above 75% cancels recovery. |

Use the numbers from the rule object. An invalid observation or a gap longer than twice the period resets either pending duration. An already open incident stays active until valid recovery. Process the first valid point after a gap as the start of fresh timing. A disabled rule produces no events.

An `opened` event makes one notification eligible. Another opening less than 300,000 ms later is `opened-silent`. Record the incident, skip the notification and keep the original cooldown deadline. At the deadline a new opening is eligible again. No deferred notification fires on expiry. These are domain outcomes only. Do not invoke Windows notifications in the replay.

## Manual cross-check

CPU first exceeds the threshold at 10:43:10, opens at **10:43:40**, drops below 75% at 10:43:52 and clears at **10:44:22**. A second burst from 10:44:27 through 10:44:36 stays quiet. The 1-minute view contains only the second burst and the recovery event. The opening time in history must remain unchanged.

| CPU view ending 10:45:00 | Valid points | Latest | Mean shown | Peak |
|---|---:|---:|---:|---:|
| 1 minute | 60 | 19% | 30.4% | 95% |
| 5 minutes | 300 | 19% | 36.1% | 95% |
| 15 minutes | 900 | 19% | 31.1% | 95% |
