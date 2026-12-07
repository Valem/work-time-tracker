# Today and Week — Technical Concept

**Version:** v1.2.1 (v1.2.0 approved 2026-12-07) · **Feature:** 003-today-and-week · **Brief:** [brief.md](brief.md) v1.1.0 (approved) · **Vision:** [vision.md](../../vision.md) v1.4.2 · **Builds on:** [001 concept](../001-foundation/concept.md) v1.6.6, [002 concept](../002-holiday-planner/concept.md) v1.1.7

## 1. Executive Context

* **Goal:** The first screen becomes the picture the brief asks for: today on top, running, and the week as seven timelines on one clock with the timesheet figures beside each day,
  the lunch pause from–to included. The host supplies every segment, figure, flag and position from the unchanged domain; the window comes up once, where it was left.
* **Built for the next changes:** the week answer carries each day's segments by kind, so a month view reuses the day row and a pause window (`docs/ideas/pause-windows.md`) costs
  what ADR-010 names; no rule, store or data file changes, so this feature is undone by a release without migration.

### Use Case Inventory

| UC | Actor | Goal | Outcomes |
|----|-------|------|----------|
| UC-004 | Person | (001, extended) Read off the week for the timesheet: each day's timeline with start – end, lunch pause from – to, deducted amount and total; step through weeks by keyboard | 2, 3, 4, 5, 6 |
| UC-010 | Person | Glance at today while it runs: total so far, start, pause so far, the timeline up to «jetzt» | 1, 4 |
| UC-011 | Person | Start the app again: the open window comes forward; a later start opens where and as large as it was left | 7 |

### Functional Requirements & Technical Solutions

| FR | Description | Technical Solution |
|----|-------------|--------------------|
| FR-011 | The first screen opens on today: the running total, the start, the pause deducted so far, and a timeline up to «jetzt» with a key under it naming each kind and its spans (the open one «– jetzt»), the timeline's text equivalent; current within a minute without any action; the card stays above the week while earlier weeks are shown (outcome 1; T2, T4) | `week.get` also answers today's row and now, from one reading of the clock (ADR-010); the UI's 30 s refresh (001 §5) |
| FR-012 | The week as seven timelines on one common clock — work, lunch pause, evening pause, the use after it — and beside each day start – end, the lunch pause from – to, the amount deducted, marked «Mindestpause» where the tier minimum is more than the real pause and without a span where there was no pause, and the total; the week total; a key under the week naming each kind; today marked and reading «läuft» in place of its end — once an evening pause has begun, its end like a finished day, the minutes after it still in the total; days ahead without times, pause, total or timeline, their marks kept; every figure as the week view shows it today; each row opens its day view as in 0.6.0 (outcomes 2, 3, 4; brief decisions 2, 3, 6–8; T1) | Day rows carry their place, segments and lunch; the answer carries one clock (ADR-010); the segments are `Workday`'s own spans, unchanged |
| FR-013 | ← and → step to the previous and next week, «Diese Woche» returns to the current one; the shown week stays until the next arrives and the keyboard focus stays where it was (outcome 5) | A key handler on the week screen only; the answer hook keeps the last answer across a change of week; step controls stay focusable at the range's ends (`aria-disabled`) |
| FR-014 | In a Windows contrast theme every kind in today's, the week's and the day view's timelines stays distinguishable from every other kind and from the empty track (outcome 6; T5) | `@media (forced-colors: active)`: per kind a system colour plus a pattern or edge, `forced-color-adjust: none` on the segments only, shared by every timeline; the normal light and dark looks unchanged |
| FR-015 | One window: a second start brings the open window forward, restored if minimized, and restarts a stopped Recorder as every start does; the window reopens where and as large as it was left, maximized if it was; from start to the first paint it shows the page's background for Windows' light or dark app mode (outcome 7; T3) | An instance lock and signal per session and data folder; the placement in a small file beside the data file (ADR-011); before first show the form's and web view's background and text colour are the page's own for Windows' light or dark app mode, or the system's in a contrast theme — the page's colours repeated in the host (`WindowLook`, TD-4) |
| FR-004 | (001, cited) Week and day view — the week extended by FR-012; the day view stays as it is | — |
| FR-010 | (002, cited) The week's day marks — unchanged beside each day, on days ahead too (owner, brief decision 8) | — |
| NFR-001 | (unchanged, 002 §1) No network connection but its exceptions; this feature adds none | — |
| NFR-005 | **(extended)** The de-CH locale also supplies «Heute», «bisher», «seit», «läuft», «jetzt», «Diese Woche», «Mindestpause», the key's kind names and the step hints naming ← and → | — |

### Business Rules

No rule is added or changed: the twenty business rules of 001 and 002 stay as written and their 20 tests as they are. The screen shows what these already derive:

| BR | From | Shown as |
|----|------|----------|
| BR-001 | 001 | use starting at a sign-in or unlock (QA fixtures) |
| BR-005 | 001 | a day's start and end (24:00 past midnight) |
| BR-007 | 001 | the lunch pause from – to |
| BR-008 | 001 | the deducted amount; «Mindestpause» where raised |
| BR-010 | 001 | the week total |
| BR-012 | 001 | evening pause, use after it |

### Traceability Matrix

| Phase | FR | UC | BR |
|-------|----|----|----|
| Phase-1 | FR-004, FR-010, FR-011, FR-012, FR-013, FR-014 | UC-004, UC-010 | BR-005, BR-007, BR-008, BR-010, BR-012 |
| Phase-2 | FR-011, FR-012, FR-015 | UC-004, UC-011 | — |

| Brief outcome | FR | AC |
|---------------|----|----|
| 1 opens on today, running, untouched | FR-011 | AC-1.1 |
| 2 the week as timelines on one clock | FR-012 | AC-1.2 |
| 3 figures beside each day, «Mindestpause», equal to the week view | FR-012 | AC-1.3 |
| 4 today «läuft» or its end after an evening pause, days ahead only their marks | FR-012 | AC-1.4 |
| 5 arrow keys, «Diese Woche», focus kept | FR-013 | AC-1.5 |
| 6 contrast theme | FR-014 | AC-1.6 |
| 7 one window, reopens where it was | FR-015 | AC-2.1, AC-2.2, AC-2.3 |
| Inputs/Outputs: rules, totals, day screen and data file unchanged | FR-004, FR-012 | AC-1.3, AC-1.8, AC-2.4 |

## 2. Architecture Decision Records (ADRs)

Project-wide ones live in `docs/decisions/`; none changes. **Owner** = hard to undo, cost or security: none in this feature.

**ADR-002** [Distribution](../../decisions/ADR-002-distribution.md) — unchanged channel; the release goes out by tag as 002's did.\
**ADR-004** [Data store](../../decisions/ADR-004-data-store.md) — unchanged: no schema step, the data file stays at schema 2; the window placement lives beside it, not in it (ADR-011).\
**ADR-005** [CI](../../decisions/ADR-005-ci.md) — unchanged verify: 20 rule tests, the architecture test, the UI type check with its locale probes, the hygiene check.\
**ADR-006** [Web UI](../../decisions/ADR-006-web-ui.md) — unchanged: CSP `'self'`, the lockdown, no new package; the contrast styles are CSS only.

### ADR-010: The week answer carries the picture (feature only)

**Context:** The UI computes nothing (001 §5), yet the screen draws today and seven days on one clock, marks today and the days ahead, places «jetzt» and shows which deducted amount
is a raised minimum. `day.get` already carries one day's segments; a week row carries only figures and no flag for today.\
**Decision:** `week.get` answers, beside 002's rows: each row's place (past, today, ahead), its segments by kind and its lunch; today's row and now, always, whatever week is shown; and
one clock for everything drawn on the screen. The segments are `Workday`'s own — work spans, lunch pause, evening pause, evening use (001 §3) — in time order, `running` on today's
span that reaches now; the night pause and Windows' own wakes stay the day view's. The clock runs 06:00–24:00, from the earlier whole hour where a segment on the screen or now lies
before 06:00; «jetzt» is drawn at the running segment's end when one runs, else at now. One
application query reads the clock once and derives week — the asked Monday's, or without one the week holding today — and today from that reading, so the card, today's row and «jetzt» agree to the minute. The UI maps a kind to its style, the basis
`tierMinimum` to «Mindestpause» and the place `today` to «läuft» until the row carries an evening pause, and shows only the marks of a row whose place is `ahead`.\
**Rejected alternatives:** seven `day.get` per week — eight round trips per step, and the UI would decide which day is today · a separate `today.get` — a second clock reading, so the card
and today's row could differ by a minute · the clock fitted in the UI — it would compute positions · 00:00–24:00 as in the day view — the work fills less than half of each row · a clock
fitted to each week's earliest and latest minute — the axis would shift at every step.\
**Consequences:** one answer per step and refresh — one week's answer is about 2.8 KB, against about 1 KB in 0.6.0; `Wtt.BridgeTypes` declares the new fields, so a rename fails verify; `day.get`, `wtt-cli` and every
total are untouched. Named pause windows (an idea, not built) would cost more than a kind: a name on the segment, and the row's single lunch value becoming a list of deducted
pauses — a change to this contract and to the row's pause cell; nothing is built for it now.

### ADR-011: One window per data folder, its placement beside the data file (feature only)

**Context:** Outcome 7. Only the Recorder holds a mutex; the App opens at a fixed 1100 × 720 with no saved bounds. The placement is a new local setting about the window, not about
the person's time. The window needs it before it first shows, while the data file may still wait up to 30 s for a Recorder's migration or fail to open (001 §6).\
**Decision:** At start, before launching the Recorder or opening the data file, the App takes a named lock for this session and data folder, named like the Recorder's mutex. When
another App holds it, the new one allows any process to take the foreground (`ASFW_ANY` — it does not know the holder's process), signals the holder through a named event of the same
scope and waits up to 1 s for its acknowledgement; later starts at the same moment signal by turns, so each is acknowledged on its own. Acknowledged, it exits without a window. Not
acknowledged — the holder is closing — it tries for the lock in rounds of 0.5 s and signals again after each, so a start that took the lock meanwhile answers; holding the lock, it
starts as the first. After 10 s of rounds (the round under way finishes: about 12 s, up to about 22 s while other starts take their turns) it opens a lone window: no lock, never
signalled, at 001's first size, neither reading nor writing `window.json`. The holder, signalled, acknowledges, restores its window as it was before it was minimized, activates it and
ensures the Recorder runs (as every start does, 001 §6). At close the holder first stops answering signals, then writes the window's normal outer bounds in screen pixels and whether it
is maximized to `window.json` in the data folder, then releases the lock — a start during the close waits for the lock and reads the placement just written. Where the lock's kernel
objects cannot be opened (made by another program or with other rights), the App writes the reason to the error log and runs alone as a 0.6.0 window does — no hand-over, never
signalled — keeping its placement. The file is read before the window first shows. A missing, unreadable or invalid file gives 001's client area of 1100 × 720 centred on the primary
screen; bounds that overlap no attached screen's working area — one pixel of overlap counts as on screen — give the saved size, cut to the primary screen's working area, centred on it.\
**Rejected alternatives:** `WindowsFormsApplicationBase.IsSingleInstance` (Microsoft.VisualBasic) — keyed on the program, not the data folder: a scratch `--data` run would bring the
person's window forward instead of opening its own, and its named pipe would join what the lockdown review covers · the registry under HKCU — outlives uninstall unless the installer
learns it, and is one per user, not per data folder · the data file's `meta` table — needs the file open before the window shows, and puts window chrome into the person's time
data and every copy of it.\
**Consequences:** uninstall removes the placement with the data folder (001 K3); an App on another data folder opens its own window (QA, `run.ps1 -Data`); 0.6.0 still opens the data
file; named kernel objects only, no network (NFR-001); a placement saved on a screen at another scaling reopens at the same pixels, and Windows rescales it when it moves.

## 3. Static Architecture

### Domain Model

The domain is unchanged. What the week answer derives from it, never stored:

```mermaid
classDiagram
  class WeekAt {
    <<one clock reading>>
    WorkWeek week
    Workday today
    DateTimeOffset now
  }
  class Workday {
    <<001, unchanged>>
    start, end, break, total
    workSpans()
    lunch, eveningPause, eveningUse
  }
  class DayPicture {
    <<host view of a day row>>
    Place place
    List~Segment~ segments
    LunchView lunch
  }
  class Segment {
    SegmentKind kind
    int start
    int end
    bool running
  }
  class Clock {
    int from
    int to
  }
  WeekAt --> "7" Workday : the shown week
  WeekAt --> "1" Workday : today
  Workday --> DayPicture : re-expressed in minutes
  DayPicture "1" o-- "*" Segment
  WeekAt --> Clock : holds everything drawn
```

Value types: `Place` = past, today, ahead (the laptop's date at the reading decides) · `SegmentKind` = work, lunch, eveningPause, eveningUse · `LunchView` = 001's (pause from–to or
none, deducted, basis).\
**Invariants:** segments are `Workday`'s spans, never cut, joined or summed — a pause counted as work lies inside a work segment (001 P2); a row's figures are those `week.get` answered
before this feature; today's open use ends at the reading (001 `PresenceReader`), so `running` marks it; the clock holds every segment on the screen and now.

### Component Diagram

```mermaid
flowchart TB
  subgraph laptop [Windows 11 laptop]
    ui[UI: today card, seven timelines, key · step keys · contrast styles]
    host[App host: week.get with places, segments, today and clock · instance lock · window placement]
    second[A second start of the App]
    appl[Application: week and today at one clock reading]
    dom[Domain: workday rules, unchanged]
    infra[Infrastructure: SQLite store, unchanged]
    rec[Recorder: unchanged]
    subgraph folder [Data folder]
      db[(wtt.db, schema 2 unchanged)]
      win[window.json]
    end
  end
  ui -- week.get --> host
  second -. signal: come forward .-> host
  host --> appl --> dom
  appl -. ports .-> infra
  infra --> db
  rec --> infra
  host -- read at start, written at close --> win
```

### Dependency View

001's rings and 002's adapters, unchanged (002 §3); the architecture test is untouched. The instance lock and the placement file belong to the App host; Domain and Application gain no
Windows or I/O reference.

### Solution Structure

002's tree, unchanged in shape. The week-and-today query joins `Wtt.Application/Queries`; the week answer's views, the instance lock, the placement and the window's first colours join `Wtt.App`;
`Wtt.Infrastructure`'s `DataFolder` names the lock and the file; the week screen,
today card, answer hook, step keys, contrast styles and the new texts with their probe join `src/ui`. The data folder holds `wtt.db`, the error log, the WebView2 profile and now `window.json`.

## 4. Behavioral Specification

### UC-010 and UC-004 — opening on today, staying current, stepping through weeks

```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host
  participant Q as Application and domain
  P->>U: opens the app at 14:56 on Fr 04.12 (invented)
  U->>H: week.get {}
  H->>Q: week and today at one reading — 14:56
  Q-->>H: seven workdays, today's with its use open up to 14:56, now
  H-->>U: rows with place, segments, lunch · today {row, now 14:56} · clock 06:00–24:00
  U-->>P: card «6:17 bisher, seit 07:57, Pause 0:42», timeline to «jetzt 14:56» · Fr «07:57 – läuft» · Sa, So empty
  loop every 30 s while visible, and on focus
    U->>H: week.get {the shown Monday}
    H-->>U: the same at the new reading — total and «jetzt» move on
  end
  P->>U: ← (focus wherever it was)
  U->>H: week.get {previous Monday}
  Note over U: the shown week stays and focus stays until the answer arrives
  H-->>U: the previous week, today's card unchanged
  P->>U: «Diese Woche»
  U->>H: week.get {}
  H-->>U: the current week
```

### UC-011 — a second start, and reopening where it was left

```mermaid
sequenceDiagram
  actor P as Person
  participant N as New App process
  participant O as Open App
  participant F as Data folder
  P->>N: starts the app (Start menu)
  N->>N: instance lock for this session and data folder — already held
  N->>O: any process may take the foreground · signal «come forward»
  O-->>N: acknowledged within 1 s
  Note over N: none → lock tried in 0.5 s rounds, signalled again after each · lock taken → starts as the first · none after 10 s of rounds → a lone window (ADR-011)
  N-->>P: exits: no window, no data file opened
  O-->>P: window restored as before it was minimized, activated; a stopped Recorder started again
  P->>O: moves, resizes or maximizes, then closes the window
  O->>O: stops answering signals
  O->>F: window.json — normal bounds, maximized
  O->>O: lock released — a start meanwhile waited for it and reads this window.json
  P->>N: starts the app the next morning
  N->>F: window.json (missing or unreadable → 001's size · off every screen → its size · both centred on the primary screen)
  N-->>P: the window where and as large as it was left
```

## 5. Interfaces & Contracts

### Bridge messages (UI ↔ App host, ADR-006, ADR-010)

```text
week.get   { monday? }   (changed; without monday the week holding today) → as 002, and:
  clock      { from, to }                      minutes; 06:00–24:00, from the earlier whole hour where a segment on the screen or now lies before 06:00
  today      { row, now }                      today's day row (as below) and now as 001's ClockReading — always, whatever week is shown
  each day row also:
    place      past | today | ahead            the laptop's date at the reading decides
    segments   [ { kind, start, end, running } ] kind: work | lunch | eveningPause | eveningUse, in time order; running on today's span that reaches now
    lunch      { pause, deducted, basis }      as day.get's: the lunch pause from–to or null, the minutes deducted, none | pauseWhole | tierMinimum
```

- **Contract:** as 001 — C# records registered once per message, one serializer; `Wtt.BridgeTypes` writes the UI's declarations, so a renamed field or enum value fails verify. No new
  message type and no new refusal code.
- **Values:** as 001: minutes after the day's midnight at the fact's offset (1440 = 24:00), now at the laptop's current offset. The UI places segments and «jetzt» on the clock and
  formats values; it never compares dates, finds today, decides a raised minimum or picks the clock.
- **Display rules in the UI, from host values only:** `place: today` → the row marked (`aria-current="date"`) and «läuft» in place of the end, or the end once the row carries an `eveningPause` segment; `place: ahead` → no times, pause, total
  or timeline, the marks of FR-010 kept; `basis: tierMinimum` → «Mindestpause» beside the deducted amount, the span only where `pause` is not null; `running` → «jetzt» drawn at that
  segment's end (else at `now`) and «jetzt» as its end in the key.
- **Today's end** (owner): before any evening pause today reads «07:57 – läuft» and the card «seit 07:57»; once BR-012 has ended the day where an evening pause began, row and card
  read «07:57 – 17:00» like a finished day, and the use after the pause still adds to the total.
- **Keys and focus:** on the week screen only, ← and → ask for the previous and next week the answer names and do nothing where it names none; the planner keeps its own arrow keys (002 H20).
  A change of week keeps the shown answer until the new one arrives — «Wird geladen …» shows only where there is none yet — and moves no focus.
- **Refresh:** as 001 — every 30 s while visible, and when shown again or focused.
- **Layout:** the week screen follows its own width (container queries). From 60.75rem the figures stand beside each timeline in columns, a long mark wrapping in the 10.25rem
  marks column; narrower, each day's figures go under its timeline; below 34rem the day's name stands above it; below 40rem the week's heading takes a line of its own. Hour labels
  thin to every third, sixth, then twelfth hour as the timeline narrows, by rules keyed on the clock's start — one per whole hour from 00:00 to 06:00, the starts the host sends.

### Service Interfaces

```csharp
public sealed record WeekAt(WorkWeek Week, Workday Today, DateTimeOffset Now);   // presence read up to Now once; Today taken from Week when it lies inside
public interface IWorkTimeQueries { Task<WeekAt> GetWeekAtAsync(DateOnly? monday); /* without a Monday the week holding today; 001's GetWeekAsync, GetDayAsync, GetRecordingStatusAsync unchanged */ }
internal interface IAppInstance : IDisposable { bool IsFirst { get; } bool HandOver(); event Action? ComeForward; void StopAnswering(); void Release(); }   // per session and data folder; HandOver lets any process take the foreground and signals the holder: true once acknowledged within 1 s, false once this start holds the lock or its wait ended (a lone window); at close StopAnswering before window.json, Release after it
internal interface IWindowPlacements { WindowPlacement? Read(); void Save(WindowPlacement placement); }   // window.json in the data folder; unreadable → null, the reason to the error log
internal sealed record WindowPlacement(Rectangle Normal, bool Maximized);   // the window's outer bounds in screen pixels
```

## 6. Implementation Strategy

**Verify command:** `pwsh tools/verify.ps1`, unchanged (ADR-005): 20 rule tests, the architecture test, the UI type check with its locale probes (one more: a locale lacking a new text),
the hygiene check. No other tests: the QA live check proves every AC on the built programs. **QA setup:** a scratch data file with synthetic history imported by `wtt-cli import-xml`,
the Debug App opened on it with `wtt --data <scratch>` and driven over CDP; the prefilled lunch rule (window 11:30–14:00; tiers over 5:30 → 0:15, over 7:00 → 0:30, over 9:00 → 1:00).
For AC-1.6 the QA agent switches Windows' contrast theme on the development machine (Settings › Accessibility › Contrast themes) and restores the theme it found before it reports.

**Week W** (Mon 30.11. – Sun 06.12.2026) and **today T** (QA's run date, between 13:00 and 16:59, Monday to Saturday), invented. Each day is one sign-in session: its first span
begins with the sign-in at that minute (a sign-in starts use, BR-001), every later span with an unlock; every span ends with a lock, the day's last followed by a sign-out — T's open span by nothing.

| Day | Use | Expected row |
|-----|-----|--------------|
| Mo 30.11. | 08:06–12:09, 12:51–17:26 | 08:06 – 17:26 · 12:09 – 12:51 0:42 · 8:38 |
| Di 01.12. | 07:39–12:25, 13:10–18:21 | 07:39 – 18:21 · 12:25 – 13:10 1:00 «Mindestpause» · 9:42 |
| Mi 02.12. | 08:03–12:14, 12:44–17:08, 22:05–23:10 | 08:03 – 17:08 · 12:14 – 12:44 1:00 «Mindestpause» · 9:10 |
| Do 03.12. | 07:51–10:00, 10:20–12:02, 12:46–16:49 | 07:51 – 16:49 · 12:02 – 12:46 0:44 · 8:14 |
| Fr 04.12. | 07:30–15:30 | 07:30 – 15:30 · 0:30 «Mindestpause», no span · 7:30 |
| Sa, So | none | – |
| T | 07:57–12:06, 12:48 – open | 07:57 – «läuft» · 12:06 – 12:48 0:42 · (now − 07:57) − 0:42 |

W's total is 43:14. One more day, Mon 16.11.2026 08:00–12:00, makes week 47 the oldest kept. **T′** (a second scratch file, for AC-1.4): 07:00–10:00, 12:30 – open — the
pause 10:00–12:30 starts before the lunch window and lasts over 2 h, so BR-012 ends the day at 10:00.

### Cross-cutting concerns

| # | Concern | Answer |
|---|---------|--------|
| 1, 2, 11 | Repository, CI/CD, tests | No new project or package; verify unchanged but one locale probe; ACs by the QA live check. Phase-2 — release on tag (ADR-005) |
| 3–5, 8, 13 | IaC, identity, auth, config, cutover | Out of scope — no cloud, account or secret; the placement file holds window bounds only, nothing about the person's time |
| 6, 7, 12 | Health, observability, operations | Phase-2 — an unreadable placement file or a failed hand-over writes its reason to the errors-only log, and the App opens as on a fresh folder; a lock that cannot be opened writes its reason, and the App runs alone (ADR-011) |
| 9, 10 | Data, integration | No schema step (ADR-004); `window.json` beside the data file, removed at uninstall — Phase-2 (ADR-011). Between two App processes of one session only named kernel objects |
| 14 | Network silence | Phase-2 — 1 h probe on the installed release (NFR-001) |
| 16 | Accessibility | Phase-1 — arrow keys with focus kept, today marked for screen readers, contrast themes (FR-013, FR-014) |
| 17 | Display scaling | Phase-2 — the placement at 150 % (the brief's evidence line; the owner's look) |

### Human dependencies

| Dependency | Who | Gates |
|------------|-----|-------|
| The target laptop with the .NET SDK and Node.js as for 001 and 002, the installed app's window closed while M1's build runs | Owner | M1, end of Phase-1 |
| One display at 150 % scaling for one look at the reopened window | Owner | Phase-2 (AC-2.3) |
| A GitHub account to submit to `microsoft/winget-pkgs` | Owner | Phase-2 |
| Outside: 0.6.0's winget listing, still waiting for a winget-pkgs moderator — 003 does not wait for it (owner); tracked at the done gate | winget-pkgs | Done gate, not Phase-2 |

### Decisions taken at the gate (owner, 2026-12-07)

1. **Nothing hard to undo, on cost or on security:** no schema step, no new connection, no new package; `window.json` is deleted with the data folder.
2. **Section 7:** T1–T5 kept.
3. **Today's end:** «läuft» until an evening pause begins, then the end like a finished day (§5, AC-1.4).
4. **Days ahead:** no times, pause, total or timeline; 002's marks stay.
5. **Release order:** 003 releases as the next version without waiting for 0.6.0's winget listing; «validated» is Phase-2's bar.

### Phase 1: Today and the week

**Goal:** The person opens the app on today, running, above the week drawn as seven timelines on one clock with every figure for the timesheet beside each day; the keyboard steps
through weeks and every timeline reads in a contrast theme — outcomes 1–6 on one screen, the riskiest premise (one answer agreeing to the minute with today's week view) first.\
**Stop point:** The owner reads today and the week off the new screen in the app they use every day — or the picture changes before the window work is built.\
**Rides along:** the new texts with their probe; the answer hook keeping the shown week; the contrast styles, shared with the day view's timeline.\
**Milestone:** M1 — on the target laptop the owner uses the new screen on their own data for a few working days, with the build from source: `pwsh tools/run.ps1`. Phase-2 waits until they have.\
**Scope:** the week-and-today query; `week.get`'s places, segments, lunch, today and clock (§5); the today card with its key; the week as timelines with figures, its key, «läuft» or today's end,
and days ahead with marks only; ← → and «Diese Woche» with focus kept; forced-colors styles for every timeline.\
**Constraints:** no business rule and no domain type changes; the UI computes nothing (ADR-010); no text or format outside a locale (NFR-005); CSP stays `'self'`; the day screen looks
as before outside a contrast theme; no new package.\
**References:** ADR-006 (web UI), ADR-010 (week answer) · FR-004 (week view), FR-010 (day marks), FR-011 (today), FR-012 (week picture), FR-013 (keyboard steps), FR-014 (contrast), UC-004, UC-010, BR-005, BR-007, BR-008, BR-010, BR-012

**Acceptance Criteria:**

| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-1.1 | With W and T imported, the App started at a minute N between 13:00 and 16:56 shows as its first screen today's card above the current week: today's date, start «07:57», «Pause 0:42», total (N − 07:57) − 0:42, a timeline with work 07:57–12:06, lunch pause 12:06–12:48, work 12:48 to «jetzt» at N, and the key «Arbeit 07:57 – 12:06, 12:48 – jetzt», «Mittagspause 12:06 – 12:48». Read at N + 1, N + 2 and N + 3 with no input to the window, total and «jetzt» equal the expected values at that minute ± 1 min | FR-011, UC-010, BR-007 |
| AC-1.2 | On W every day's timeline shows exactly the spans of the table as work, Do's 10:00–10:20 inside work, each lunch pause as lunch, Mi's evening pause 17:08–22:05 and the use after it 22:05–23:10 as their own kinds; Sa and So show an empty track; the key under the week names work, lunch pause, evening pause and use after it; the clock reads 06:00–24:00, and the 12:00 position lies within 1 px in every row and in the today card | FR-012, UC-004, BR-007, BR-012 |
| AC-1.3 | On W each row reads as the table — e.g. «Di 01.12.2026  07:39 – 18:21  12:25 – 13:10  1:00 Mindestpause  9:42», Fr «0:30 Mindestpause» without a span — and the week total «43:14»; every start, end, break, total and the week total equal `wtt-cli weeks --db <scratch> --no-import` for W, each lunch span equals that day's lunch pause in the day view, and the rebuilt marks show as before | FR-012, UC-004, BR-005, BR-007, BR-008, BR-010, BR-012 |
| AC-1.4 | In the current week, T's row is marked as today (`aria-current="date"`) and reads «07:57 – läuft» with its figures equal to the today card's; on T′'s file today's row reads «07:00 – 10:00» and the card «07:00 – 10:00», the total still growing each minute with the use since 12:30; every day after T shows no times, pause, total or timeline, and a holiday booked on one of them still shows its mark | FR-012, FR-010, UC-004, UC-010 |
| AC-1.5 | From W, → steps one week per press up to the current week and then does nothing; ← steps back to week 47 and then does nothing; «Diese Woche» from week 47 shows the current week; the same by clicking «‹» and «›». After every step the focused element is the one focused before it — a step control, also where it can step no further, or a day row, then the same weekday's row — no «Wird geladen …» appears between two weeks, and the today card stays above every week shown. On the day screen, the planner and the settings, ← and → step no week, and the planner's arrow keys still move between days | FR-013, UC-004 |
| AC-1.6 | With Windows' contrast themes «Nachthimmel» and «Wüste» applied in turn: in the today card and W's rows each kind shown — work, lunch pause, evening pause, use after it, «jetzt» — and in the day view of 001 AC-1.1's Tuesday also night pause and ignored Windows wake — differs in colour or pattern from every other kind and from the empty track on a screenshot, and each key entry shows its kind's look; outside a contrast theme the day view's screenshot equals 0.6.0's | FR-014, UC-004, UC-010 |
| AC-1.7 | Every new text is German with Swiss formats; a copy of the de-CH texts lacking «läuft» or «Mindestpause» fails verify | FR-011, FR-012, FR-013 |
| AC-1.8 | A click on W's Mi row, and Enter on it, opens Mi's day view, and its way back returns to W; the day view shows 001 AC-3.2's synthetic days with the same figures, timeline, legend and explanation as 0.6.0; `wtt-cli weeks` prints W as 0.6.0 does; verify passes its 20 rule tests unchanged | FR-004, FR-012, UC-004, BR-007, BR-008, BR-012 |

### Phase 2: One window, shipped

**Goal:** A second start brings the open window forward, the window reopens where and as large as it was left, and the release reaches colleagues through winget with the data file
unchanged — outcome 7 and the brief's «same data file».\
**Stop point:** Release candidate published and its winget submission validated; the merge is winget-pkgs' moderators' (Human dependencies).\
**Rides along:** the release workflow and winget submission (ADR-002, ADR-005).\
**Scope:** the instance lock and hand-over, with the Recorder restart and the lock released at close; the placement read before first show and written at close; fallbacks for a missing, unreadable or off-screen placement; the background before the first paint (T3); network probe; tag-built release; upgrade from 0.6.0.\
**Constraints:** no schema step and nothing written to the data file (ADR-004, ADR-011); no network code (NFR-001); the Recorder untouched.\
**References:** ADR-002 (distribution), ADR-004 (store), ADR-005 (CI), ADR-011 (one window) · FR-011 (today), FR-012 (week picture), FR-015 (one window), UC-004, UC-011

**Acceptance Criteria:**

| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-2.1 | With the App open on a data folder, minimized or behind another window, a second `wtt --data <same folder>` — and, installed, the Start-menu shortcut — shows the open window restored and in the foreground within 2 s; 5 s later one App process runs for that folder and no second window was shown; a Recorder ended before that second start runs again within 60 s; a start within 1 s of closing the window opens a window; `wtt --data <another folder>` opens a window of its own | FR-015, UC-011 |
| AC-2.2 | Moved to left 200, top 150 and sized 1300 × 800 (outer bounds, `GetWindowRect`), closed and started again: the same rectangle. Closed maximized: reopens maximized on that screen, and restoring gives the last normal rectangle. Minimized from the normal state and closed: reopens at the last normal rectangle; maximized, minimized and closed: reopens maximized, as Windows restores such a window. A `window.json` naming a rectangle on no attached screen: opens at that size wholly on the primary screen; one holding no valid placement, or none at all: client area 1100 × 720, centred, as 0.6.0. In Windows' dark app mode a 60 fps screen recording of a start shows no white frame in the window before the page paints | FR-015, UC-011 |
| AC-2.3 | On a display at 150 % scaling, AC-2.2's first three cases give the same rectangles; the owner looks once and confirms the window reopens where and as large as it was left | FR-015, UC-011 |
| AC-2.4 | After a day of use the data file's schema version is unchanged and the placement is only in `window.json`; the 0.6.0 build opens the file and shows every week as this build does; uninstalling removes `window.json` with the data folder | FR-012, FR-015, UC-004 |
| AC-2.5 | On the installed release, 1 h awake with today and the week shown, refreshed, stepped through and a second start made: no outbound connection from the app's process tree but NFR-001's exceptions | FR-011, FR-015, UC-011 |
| AC-2.6 | A version tag publishes installer and CLI with SHA-256 hashes on a GitHub Release; the winget-pkgs pull request passes validation; as for 002, in Windows Sandbox with 0.6.0 installed, `winget install -m <local manifest>` upgrades in place and the app opens on today, every week as before, the plan and the lunch rules kept | FR-011, FR-012, UC-004 |

## 7. Agent-introduced in this version

| # | Item | Why | From | Decision |
|---|------|-----|------|----------|
| T1 | A key under the week names each kind drawn (work, lunch pause, evening pause, use after it), worded as the day view's legend | The week's kinds read without opening a day, in every theme | v1.0.0 | Keep (owner) |
| T2 | The today card stays above the week while another week is shown | Today stays in view while looking back | v1.0.0 | Keep (owner) |
| T3 | The window shows the theme's background colour before the page paints | No white flash at start in a dark theme | v1.0.0 | Keep (owner) |
| T4 | Under today's timeline a key naming each kind and its spans («Arbeit 07:57 – 12:06, 12:48 – jetzt») | Shown in the approved sketch, not in the brief; it is also the timeline's text equivalent for screen readers | design review v1.0.0 | Keep (owner) |
| T5 | The contrast-theme styles also in the day view's timeline (night pause, Windows wakes) | The brief's outcome 6 names timelines, the repairs line «this screen»; the styles are shared by every timeline | design review v1.0.0 | Keep (owner) |
