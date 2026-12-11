# Work Time Tracker — Architecture

**Version:** v1.1.0 · **As of:** v0.8.0 — 005-planner-suggestions done 2026-12-11, on 001-foundation, 002-holiday-planner and 003-today-and-week

What runs today, as a map. The reasons live in the decisions ([Decisions in force](#decisions-in-force)), the rules
and the planned detail in the four concepts under [`features/`](features/), the why in [`vision.md`](vision.md).

## Use cases

| UC | Actor | Goal | Defined in |
|----|-------|------|------------|
| UC-001 | Person | Install with winget, open once, optionally adjust lunch window and break tiers | 001 |
| UC-002 | Recorder | Record the person's use without any action, across restarts and standby | 001 |
| UC-003 | Recorder | Rebuild days from Windows history on first start and after recording gaps | 001 |
| UC-004 | Person | Read off a day or the week for the timesheet: seven timelines with each day's figures, stepped by keyboard | 001, 003 |
| UC-005 | Person | Change the lunch window or the break tiers | 001 |
| UC-006 | Person | Plan the year: drag, click, undo the last change, read the counts with «Übertrag» and the Tipp, in rows aligned under their weekdays with week numbers | 002, 005 |
| UC-007 | Person | Set up «Mein Jahr»: Pensum, free weekdays, yearly days, canton, granted optional public holidays, the carry-over proposed or typed | 002, 005 |
| UC-008 | App | Load the canton's public holidays of a year once; keep working without them | 002 |
| UC-009 | Person | Read the week with each day's public-holiday, Brückentag and booking marks | 002, 005 |
| UC-010 | Person | Glance at today while it runs | 003 |
| UC-011 | Person | Start the app again: the open window comes forward, or reopens where it was left | 003 |
| UC-012 | Person | Enter the employer's Brückentage: «Brückentage eintragen», click or drag the days, undo, «Fertig» | 005 |
| UC-013 | Person | Read «Vorschläge», point at one to see it in the year, book it with a click, undo | 005 |
| UC-014 | Person | Save «Kalenderdatei» and import it into Outlook as its own calendar | 005 |

The business rules are BR-001…BR-012 ([001 concept §1](features/001-foundation/concept.md)) for workdays,
BR-013…BR-020 ([002 concept §1](features/002-holiday-planner/concept.md)) for the holiday plan — BR-015, BR-017 and
BR-020 in the wording of [005 concept §1](features/005-planner-suggestions/concept.md) — and BR-021…BR-025 (005 concept
§1) for Brückentage, carry-over, suggestions and calendar entries; 003 adds none.

## Static architecture

### System in context

```mermaid
flowchart LR
  person([Person])
  subgraph laptop["Windows 11 laptop — one user's profile"]
    windows["Windows: session and power notifications, last input, event logs"]
    setup["Installer wtt-setup.exe — per user"]
    rec["Recorder wtt-recorder.exe — headless"]
    app["App wtt.exe — Windows Forms + WebView2"]
    folder[("Data folder in LocalAppData")]
    ics[("Calendar file — where the person saves it")]
  end
  oh["openholidaysapi.org"]
  ms["Microsoft — the WebView2 runtime's own checks"]
  gh["GitHub Releases — winget package submitted per release"]
  outlook["Outlook — the person imports the file"]
  person -->|reads days and weeks, plans the year| app
  windows -->|live signals and history| rec
  rec -->|facts, coverage| folder
  app -->|reads facts, writes settings and plan| folder
  app -->|through the Windows save dialog| ics
  ics -.-> outlook
  app -.->|starts it, checks its mutex| rec
  app -->|one GET per canton and year| oh
  app -.->|runtime update, time, configuration| ms
  gh -->|installer| setup
  setup -->|program, Run value, starts it| rec
  setup -->|program, Start-menu shortcut| app
```

Two programs run for the person. The **Recorder** starts at every sign-in from the per-user `Run` value, turns what
Windows signals into facts and imports Windows' event-log history; it knows nothing about days and never connects to
the network. The **App** is the one window: it derives every day, week, holiday count, suggestion and calendar entry
from the stored facts and the person's inputs, and shows them in a web UI. The two meet only in the data folder; beyond
it the App starts a stopped Recorder and reads whether this session's Recorder holds its mutex. The one thing that
leaves the app is the calendar file the App host writes where the person chooses in Windows' save dialog (ADR-015). The
developer CLI `wtt-cli` composes the same libraries on a data file of its own and is not installed.

### Components and dependency view

```mermaid
flowchart TB
  subgraph hosts["Hosts — compose the layers below"]
    App["Wtt.App — wtt.exe: window, WebView2, bridge, save dialog, instance lock"]
    Rec["Wtt.Recorder — wtt-recorder.exe: signals, heartbeat, imports"]
    Cli["Wtt.Cli — wtt-cli.exe: developer tool"]
  end
  BT["Wtt.BridgeTypes — build time only"]
  UI["src/ui — Preact + TypeScript, bundled into wwwroot"]
  subgraph adapters["Adapters — implement Application's ports, never reference each other"]
    Infra["Wtt.Infrastructure — SQLite store, event-log reader, Win32 signals, error log"]
    PH["Wtt.PublicHolidays — OpenHolidays adapter, the only System.Net"]
  end
  Appl["Wtt.Application — queries, history import, live recording, planner, calendar text, public-holiday loads, ports"]
  Dom["Wtt.Domain — facts, presence, workdays, lunch rules, planning rules: days off, Tipp, carry-over, suggestions, calendar entries"]
  App --> Infra & PH
  Cli --> Infra & PH
  Rec --> Infra
  BT --> App
  Infra --> Appl
  PH --> Appl
  Appl --> Dom
  BT -.->|writes contract.ts| UI
  UI -.->|bridge messages| App
```

Solid arrows are project references; dashed ones the build step and the bridge. `tests/Wtt.Architecture.Tests` enforces the view, each check first proven on a
violating sample: the allowed references per project (the Recorder never references `Wtt.PublicHolidays`, BridgeTypes
only the App); Domain and Application use no namespace beyond a short allow-list — no files, streams, network,
registry, interop, Windows, environment or machine clock — with Application admitting only `CancellationToken` and
`Lock`; and no project but `Wtt.PublicHolidays` uses `System.Net`. Application's `HolidayCalendar` builds the calendar
file's text as a string; only hosts write files (the App's save dialog, `wtt-cli calendar --out`). Domain, Application
and `Wtt.PublicHolidays` target `net10.0`; the rest `net10.0-windows`.

What the structure keeps:

- **Facts are stored, days are derived.** The Recorder and the importers store facts without judging them, the planner
  the person's entries; every day, week, day status, count, carry-over proposal, suggestion and calendar entry is
  computed on read by the domain (ADR-004, ADR-008).
- **Time comes from an injected `TimeProvider`.** A fact keeps the UTC offset in force when it happened and belongs to
  the local date at that offset. The App drops the cached time zone when Windows announces a time or zone change; the
  Recorder reads the zone in force at each import.
- **The UI computes nothing.** The host sends minutes after the day's midnight at the fact's offset (1440 = 24:00),
  dates, ISO week numbers, navigation, the clock of the timelines, every flag and each suggestion's dates; the UI places
  and formats them with its locale (ADR-006, ADR-009, ADR-010, ADR-014, ADR-016).

### Domain model

```mermaid
classDiagram
  direction LR
  class ActivityFact {
    <<stored, append-only>>
    at with its UTC offset
    kind, source, sourceKey, detail
  }
  class CoverageSpan {
    <<stored>>
    from, to
  }
  class LunchRule {
    <<stored, applies from a date>>
    window, tiers
  }
  class PresenceTimeline {
    <<derived>>
    uses, pauses, wakes of Windows alone
  }
  class Workday {
    <<derived>>
    blocks, night, lunch and evening pause
    attendance, break, total, precision
  }
  class WorkWeek {
    <<derived>>
    monday, 7 days, total
  }
  class PlanSettings {
    <<stored, applies from 1 January>>
    pensum, weekday shares, yearly days, canton
  }
  class HolidayPlan {
    <<stored>>
    bookings, ticks, Brückentage — each per date
  }
  class CarryOverNumber {
    <<stored, typed per year>>
    year, amount
  }
  class PublicHolidayYear {
    <<stored, replaced whole>>
    canton, year, entries, source, loadedAt
  }
  class DayStatus {
    <<derived>>
    kind, weekday share, share, booking, counted, tip
  }
  class DayOff {
    <<derived>>
    public holidays as judged, Brückentag, what they take
  }
  class CarryOver {
    <<derived>>
    amount, typed, provisional
  }
  class YearLedger {
    <<derived>>
    yearly, carriedOver, taken, planned, left
  }
  class Suggestion {
    <<derived>>
    from, to, daysOff, cost, bookings it would make
  }
  class CalendarEntry {
    <<derived>>
    from, to, half
  }
  ActivityFact "*" --> PresenceTimeline : built into
  CoverageSpan "*" --> PresenceTimeline : live wins inside
  PresenceTimeline --> Workday : per local date
  LunchRule --> Workday : rule in force
  WorkWeek o-- "7" Workday
  PlanSettings "*" --> DayStatus : in force on the date
  PublicHolidayYear "*" --> DayStatus : canton in force
  HolidayPlan --> DayStatus
  DayStatus *-- DayOff
  CarryOverNumber --> CarryOver : replaces the proposal
  DayStatus "*" --> CarryOver : last year's left
  CarryOver --> YearLedger
  DayStatus "*" --> YearLedger : one year
  DayStatus "*" --> Suggestion : off blocks, cost
  DayStatus "*" --> CalendarEntry : counted bookings
```

Fact kinds and sources: `Wtt.Domain/Facts`. Shapes, value types and invariants: 001 concept §3 (facts to
weeks), 002 concept §3 and 005 concept §3 (planning). `DayKind` = public holiday, Brückentag, weekend, free weekday,
workday, in that precedence; "holiday" alone names no type — `PublicHolidayEntry`, a Brückentag (`EmployerDay`), a
booking. A day's marks never change its times; the week's timelines are `Workday`'s own spans (003 concept §3).

### Solution structure

```text
src/Wtt.Domain/           facts → presence → workday → week; planning rules: days off, Tipp, carry-over, suggestions, calendar entries (net10.0)
src/Wtt.Application/      queries, history import and catch-up, live recording, holiday planner and calendar text, public-holiday loads, reports; ports (net10.0)
src/Wtt.Infrastructure/   SQLite store and migrations, event-log history reader, live session/power/input signals, error log, data folder
src/Wtt.PublicHolidays/   OpenHolidays adapter and its file source for wtt-cli (net10.0)
src/Wtt.Recorder/         headless per-user process: signal window, one worker for signals and heartbeat, one for imports
src/Wtt.App/              Windows Forms host: WebView2 lockdown, bridge and calendar handler (Bridge/), instance lock, placement and save dialog (Windowing/)
src/Wtt.Cli/              wtt-cli: weeks, start-test, import-xml, holidays, import-holidays, plan, calendar
src/Wtt.BridgeTypes/      build time: writes the bridge's TypeScript declarations into src/ui
src/ui/                   screens (week, day, planner with its day cell, counts bar, «Vorschläge» and «Kalenderdatei», settings), locales (de-CH), bridge client; probes/
installer/                Inno Setup script, winget manifest templates
tests/                    Wtt.Rules.Tests (one test per business rule), Wtt.Architecture.Tests
tools/                    verify, hygiene, run (with -Trial and -Install), preconnect check, read-only laptop check, icon
```

## Behavior

### Recording and history

```mermaid
sequenceDiagram
  participant W as Windows
  participant R as Recorder
  participant D as wtt.db
  Note over R: started by the Run key at sign-in, by the installer or by the App — one per session and data folder
  R->>D: open, migrate forward-only to this build's schema
  R->>W: this session's sign-in time
  R->>D: coverage from the sign-in when started within 5 min of it, else from now
  R->>W: event logs since the history cursor (import worker)
  R->>D: facts of this user's own sessions, deduplicated by source key, and the cursor
  loop every minute
    R->>D: extend coverage
  end
  W->>R: lock, unlock, suspend, resume, sign-out, shutdown
  R->>W: last input and the idle timers in force
  R->>D: live fact with its end cause
  Note over R,D: a heartbeat or resume after a gap in coverage asks for another import, never more than one waiting
```

Inside the Recorder's coverage only live facts count, outside it history facts (BR-004); which facts make use, and where
a day starts, pauses and ends, is the domain's (BR-001…BR-012). History reads `Winlogon/Operational` 811 and from the
System log Kernel-General 12/13, Kernel-Power 42/107/506/507, Power-Troubleshooter 1, Winlogon 7001/7002, User32 1074
and EventLog 6008. At sign-out and shutdown the signal window waits up to 4 s for the last write.

### Reading today and the week

```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host
  participant Q as Queries and domain
  participant L as Public-holiday loads
  participant D as wtt.db
  P->>U: opens the app, steps a week, or 30 s pass
  U->>H: week.get with the Monday shown, or none
  H->>Q: week and today at one clock reading
  Q->>D: facts, coverage, lunch rule in force per day
  Q-->>H: seven workdays, today's workday, now
  H->>L: need the canton-years of the week not yet stored
  H->>D: plan inputs, then the domain's day statuses as marks
  H-->>U: rows with place, segments, lunch and marks, today and now, one clock
  U-->>P: today's card above seven timelines on one clock
```

The UI asks and the host answers; it never pushes. The week, the day, the planner and the status line ask again every
30 s while the window is visible and whenever it is shown or focused; the settings ask once when opened. `status.get` says whether this session's Recorder holds its mutex and coverage
reached within 2 min. The day view (`day.get`), the planner (`planner.*`) and the settings (`lunchRule.*`) follow the
same path. A planner gesture names its layer — bookings, or Brückentage while «Brückentage eintragen» is on — goes to
the domain and comes back with the request that reverses it (ADR-009); booking a suggestion is such an edit. Every year
and edit answer carries the year's suggestions from today on, computed once per answer (ADR-014).

### Saving the calendar file

```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host
  participant C as HolidayPlanner, HolidayCalendar and domain
  P->>U: «Kalenderdatei» on a year
  U->>H: planner.calendar.save with the year only
  H->>C: the year's calendar entries (BR-025) and their iCalendar text
  alt no entry
    H-->>U: empty — no dialog
  else entries
    H->>P: Windows' save dialog over the window, «Ferien 2027.ics» for 2027
    H->>H: draft beside the chosen file, moved over it
    H-->>U: saved with the entry count and the file name, or cancelled — never the path
  end
```

The page can neither name a path nor put a byte into the file; the host builds the text and the person picks the place
(ADR-015). A write that fails leaves the file as it was, goes to the error log and answers `fileNotWritten`. Saving opens
no connection.

### App start, one window, placement

```mermaid
sequenceDiagram
  actor P as Person
  participant N as New App process
  participant O as Open App holding the lock
  participant R as Recorder
  participant F as Data folder
  P->>N: starts wtt.exe
  N->>N: instance lock for this session and data folder
  alt lock held
    N->>O: come forward, acknowledged within 1 s
    O->>O: window restored and activated
    O->>R: started if stopped
    N-->>P: exits without a window
  else lock taken
    N->>R: started if stopped
    N->>F: wtt.db in the background — at this schema, else wait up to 30 s for a running Recorder, or migrate when none runs
    N->>F: window.json, read before the window first shows
    N-->>P: window where it was left, page on today
  end
  P->>N: closes the window
  N->>N: stops answering, writes window.json, releases the lock
```

A holder that does not acknowledge is closing: the new start tries for the lock in 0.5 s rounds for 10 s, then opens a
lone window at the first size that neither reads nor writes `window.json`. Where the lock's kernel objects cannot be
opened, the App runs on its own and keeps its placement (ADR-011). A data file that is newer, damaged, locked or fails
mid-session replaces the page with the host's message naming the error log; a missing WebView2 runtime or a crashed
page also replaces it with a host message, and the window stays so until the app is restarted.

### Public holidays of a canton and year

```mermaid
stateDiagram-v2
  [*] --> NoCanton: no canton in force
  [*] --> OutOfRange: not stored, outside last year to the year after next
  [*] --> NotLoaded: canton chosen, year requestable
  NotLoaded --> Loading: need, unless failed in this run less than 1 h ago, or reload click
  Loading --> Loaded: valid answer stored whole, or failure with a year already stored
  Loading --> NotLoaded: failure, reason kept for this run
  Loaded --> Loading: reload click
```

Needs come from App start (today's year), the week, the planner showing a year — and the year before, whose public
holidays the «Übertrag» counts; while they load the proposal reads «vorläufig» (ADR-013) — and a «Mein Jahr» save. Only the App
host requests, through `Wtt.PublicHolidays`; failures write their reason, never the answer, to the error log (ADR-007).

## Interfaces

### Bridge (UI ↔ App host)

| Message | Answers |
|---------|---------|
| `week.get { monday? }` | the ISO week, previous and next Monday, seven rows (figures, place, segments, lunch, marks: booked, public holiday, Brückentag — each whole or half — and free weekday), week total, today's row and now, the clock |
| `day.get { date }` | one day: start, end, work spans, pauses not worked with their role, Windows' own wakes, lunch and its basis, evening use, total |
| `status.get` | whether it records, and when it last recorded |
| `lunchRule.get`, `lunchRule.save` | the rule in force today, prefilled or saved, and the date it applies from |
| `planner.year.get`, `planner.preview`, `planner.drag`, `planner.click`, `planner.tick`, `planner.restore` | the year with its days (kind, Brückentag, ISO week, Tipp), counts with the carry-over, and suggestions; a gesture names its layer, bookings or Brückentage; an edit with what changed and the request that reverses it |
| `planner.suggestion.book { year, from, to }` | an edit booking the suggestion that still matches, else `suggestionGone` |
| `planner.calendar.save { year }` | saved, cancelled or empty, the entry count, the file name — never its folder |
| `planner.settings.get`, `planner.settings.save`, `planner.reload`, `planner.layout.save` | «Mein Jahr» with its offered holidays and the carry-over typed or proposed, the load state, the layout |

`{ id, type, payload }` → `{ id, result }` or `{ id, error: { code } }`. Defined once in `Wtt.App/Bridge`
(`BridgeContract`: each type registered with its request record, result record and handler; one strict
`JsonSerializerOptions`); `Wtt.BridgeTypes` writes `src/ui/src/bridge/contract.ts` from it at every build, so a renamed
field or code fails the UI type check. Refusal codes: `RefusalCode` in `Wtt.App/Bridge/BridgeContract.cs`. Only messages
from the app's own origin are answered. Payload detail: 001 §5, 002 §5, 003 §5, 005 §5.

### Ports and service interfaces

| Port | Implemented by | Used by |
|------|----------------|---------|
| `IFactJournal`, `ICoverageLog` | Infrastructure (SQLite) | Recorder writes; wtt-cli writes facts to its own file (`weeks`, `import-xml`); App reads |
| `IHistoryCursorStore` | Infrastructure (SQLite) | Recorder, CLI |
| `ILunchRules`, `IPlanStore`, `IPublicHolidayStore` | Infrastructure (SQLite) | App, CLI |
| `IHistorySource` | Infrastructure (`EventLogHistorySource`: live logs, or an event-XML file for `wtt-cli import-xml`) | Recorder, CLI |
| `IDesktop` | Infrastructure (`WindowsDesktop`) | Recorder |
| `IErrorLog` | Infrastructure (`ErrorLog`) | all three hosts |
| `IPublicHolidaySource` | `Wtt.PublicHolidays` (`OpenHolidaysSource`; a file source for `wtt-cli import-holidays`) | App, CLI |
| `IPresenceBuilder`, `IWorkdayCalculator`, `IPlanRules` | Domain, pure | Application |
| `IHistoryCatchUp` | Application (`HistoryCatchUp`), queued by the Recorder (`QueuedCatchUp`) | `LiveRecorder` |
| `IWorkTimeQueries`, `IHolidayPlanner`, `IPublicHolidayLoads` | Application | App, wtt-cli |
| `HolidayCalendar` (static: entries to iCalendar text) | Application | `IHolidayPlanner.CalendarAsync`, for the App and wtt-cli |
| `ISaveDialog` | App (`WindowSaveDialog`) | the App's `CalendarHandlers` |

Signatures: 001 §5, 002 §5, 003 §5, 005 §5.

### Outside boundaries

| Boundary | What crosses it |
|----------|-----------------|
| Windows → Recorder | session notifications (WTS), power broadcasts, `GetLastInputInfo`, idle timers, end-of-session messages to a hidden top-level window; the event logs above, read-only |
| App → OpenHolidays | `GET https://openholidaysapi.org/PublicHolidays?countryIsoCode=CH&subdivisionCode=CH-<canton>&validFrom=<year>-01-01&validTo=<year>-12-31`, `Accept: application/json` only; no redirect, no decompression, ≤ 256 KiB in ≤ 15 s; system proxy without credentials |
| App → calendar file | `Ferien <year>.ics`, written by the App host only where the person picks in Windows' save dialog: iCalendar 2.0 with X-WR-CALNAME «Ferien <year>», one all-day VEVENT per entry, out of office (TRANSP:OPAQUE, X-MICROSOFT-CDO-BUSYSTATUS:OOF), no VALARM, UID from year and dates only, lines folded at 75 octets, CRLF, UTF-8 without BOM; texts from `HostMessages.resx` (ADR-015) |
| Command line | `wtt --data <folder>`, `wtt-recorder --data <folder>`: another data folder, with its own mutexes |
| `wtt-cli` | `weeks`, `start-test`, `import-xml`, `holidays`, `import-holidays`, `plan` (with Brückentag gestures, `--carry-over`, `--book-suggestion`, `--suggestions`), `calendar --out <file>` — `import-xml`, `import-holidays`, `plan` and `calendar` require `--db` and refuse a file in `%LocalAppData%\WorkTimeTracker` |

## Delivery and operations

### Data kept, and where

Everything the app keeps lives in the person's non-roaming profile, readable by them only; no fact, setting or plan is
ever pruned, and nothing is sent. The one thing that leaves the app is the calendar file the person saves where they
choose, theirs to move (NFR-001, NFR-002, ADR-015).

| Item | Where | Written by | Removed |
|------|-------|-----------|---------|
| Facts, coverage, history cursor, install date | `wtt.db` (SQLite, WAL, schema 3, forward-only) | Recorder (wtt-cli on its own file); the install date by whichever program creates the file | at uninstall |
| Lunch rules, «Mein Jahr», bookings, ticks, Brückentage, typed carry-over numbers, layout, loaded public-holiday years | `wtt.db` | App | at uninstall |
| Window bounds and maximized flag | `window.json` beside `wtt.db` | App, at close | at uninstall |
| Errors only, each entry naming its program, capped at 1 MB | `errors.log` | App, Recorder, wtt-cli | at uninstall |
| WebView2 profile, its local crash dumps included | `WebView2\` | WebView2 runtime | at uninstall |
| CLI's own data file | `wtt-cli.db` | wtt-cli | at uninstall |
| Calendar file «Ferien <year>.ics» | where the person saves it | App, through the save dialog (`wtt-cli calendar --out`) | by the person, never by the app |

The folder is `%LocalAppData%\WorkTimeTracker` (`DataFolder`), or the one `--data` names. Outside it: the `Run` value
`WorkTimeTracker` (HKCU; HKLM in the per-machine fallback) and the Windows Error Reporting exclusions of both programs,
both set by the installer and removed by the uninstaller. Named kernel objects in the session's namespace —
`Local\WorkTimeTracker.Recorder`, `Local\WorkTimeTracker.App` with its hand-over events, `Local\WorkTimeTracker.ErrorLog`
— coordinate the processes; for any folder but the default, the first two carry a fingerprint of its path.

### Outside parties and network (NFR-001)

| Party | Who connects | When |
|-------|-------------|------|
| openholidaysapi.org | the App host only (and `wtt-cli holidays`, run by hand) | once per canton and year from last year to the year after next (the planner's reach, ADR-018) when not stored; once per reload click; after a failure, at the next start or a need 1 h later |
| Microsoft | the WebView2 runtime | its own update, time and configuration checks (NFR-001) |
| GitHub Releases, winget | the person downloading `wtt-setup.exe`; winget for the package `Valem.WorkTimeTracker`, submitted from each release's manifest | install and upgrade; the app holds no update code |

Nothing else may connect: the Recorder makes no connection, the page's Content-Security-Policy is `default-src 'self'`,
navigation outside the virtual host `app.wtt.example` is cancelled, and network prediction is turned off in the
WebView2 profile before the runtime starts (ADR-006). The page cannot download a file or open a window or an external
scheme; the calendar file goes through the host's save dialog and opens no connection (ADR-015). In a Release build DevTools, the context menu, browser shortcut keys and
the `WEBVIEW2_*` environment overrides are off.

### Install, upgrade, uninstall

| Step | What happens |
|------|--------------|
| Install | `wtt-setup.exe` from the GitHub Release (`/VERYSILENT /CURRENTUSER`): no admin rights, `%LocalAppData%\Programs\WorkTimeTracker`, Start-menu shortcut, `Run` value, WER exclusions, Recorder started; an interactive install offers to open the app; the winget package `Valem.WorkTimeTracker` is submitted from each release's manifest |
| Per-machine fallback | `/ALLUSERS` with admin rights: Program Files, `Run` value under HKLM (ADR-002) |
| Upgrade | the installer stops this user's Recorder, replaces the program and its `wwwroot` whole, starts the new Recorder, which migrates the data file forward-only — the release before then refuses it as newer (ADR-004) |
| Uninstall | stops App and Recorder, removes the program, the `Run` value, the WER exclusions and the data folder |

The installer is Inno Setup, self-contained `win-x64` publishes of App and Recorder, unsigned, Windows 11, x64 (Arm64 through emulation).

### Repository, pipeline and release

```mermaid
flowchart LR
  push["push or pull request"] --> verify["verify.yml — tools/verify.ps1 on windows-latest"]
  tag["tag v*.*.*"] --> build["release.yml — verify, App and Recorder publish, installer, CLI, SHA256SUMS"]
  build --> release["GitHub Release — wtt-setup.exe, wtt-cli.exe, SHA256SUMS.txt"]
  build --> manifest["winget manifest as a workflow artifact"]
  manifest --> pr["owner submits to microsoft/winget-pkgs"]
```

Public repository; packages pinned in `Directory.Packages.props` and exactly in `src/ui/package.json` with its lockfile
(registry pinned, install scripts off); Node in `src/ui/.nvmrc`. Started by hand, the release workflow is a dry run.
Before each tag, `tools/check-preconnect.ps1` runs by hand on a machine with the WebView2 runtime (ADR-005).
Locally, `tools/run.ps1` builds and starts Recorder and App, and starts nothing on the own data folder while the build's
schema is newer than its `wtt.db`; `-Trial` runs the build on a copy taken with SQLite's backup into
`%TEMP%\wtt-trial`, beside a synthetic «Ferien 2027.ics»; `-Installer -Install` runs the built per-user installer over
the installed app after saying whether the data file will be converted for good.

### Tests, configuration, observability

- **Verify** (`pwsh tools/verify.ps1`, CI on every push and pull request): .NET build with warnings as errors (it also
  bundles the UI and writes the bridge declarations) → 26 tests: one per business rule BR-001…BR-025 and the
  architecture test → UI type check with the locale probes → hygiene check of the public repository.
- **Everything else** is proven by live checks of the built programs, synthetic history, public-holiday answers and
  plans replayed through the product's own commands (`wtt-cli import-xml`, `import-holidays`, `plan`, `calendar`); test
  fixtures are synthetic only.
- **Configuration:** none to set up. The locale is decided in one place (`AppLocale`: de-CH, the only one); texts and
  formats come from `src/ui/src/locale`, the host's few messages and the calendar file's names and titles from
  `HostMessages.resx`, which wtt-cli embeds too. No secrets exist.
- **Observability:** the recording status line in the window; `errors.log` in the data folder; the host's own
  message, naming that log, in place of the page when the data file or the pages fail; a calendar file not written is
  logged there and the page says it was not saved. Nothing is reported anywhere.
- **Accessibility:** the planner is a button per day with Tab, arrows, Enter and Space, Up and Down keeping the column in
  aligned rows; its text holds 4.5:1 in the light and dark looks, and in Windows' contrast themes every mark paints in
  system colours with a cue beyond colour (ADR-016, ADR-017, NFR-008).
- **Power and load:** the Recorder holds no power request, so it never keeps the laptop awake (NFR-003); imports run on
  a worker of their own so the heartbeat never waits behind one.

## Decisions in force

| Key | Hint | Where |
|-----|------|-------|
| ADR-001 | .NET 10 + WinForms/WebView2 | [decisions/ADR-001-stack.md](decisions/ADR-001-stack.md) |
| ADR-002 | per-user installer, winget | [decisions/ADR-002-distribution.md](decisions/ADR-002-distribution.md) |
| ADR-003 | live Recorder, history second | [decisions/ADR-003-activity-source.md](decisions/ADR-003-activity-source.md) |
| ADR-004 | one SQLite file, schema 3 | [decisions/ADR-004-data-store.md](decisions/ADR-004-data-store.md) |
| ADR-005 | GitHub Actions, verify | [decisions/ADR-005-ci.md](decisions/ADR-005-ci.md) |
| ADR-006 | Preact, bridge, lockdown | [decisions/ADR-006-web-ui.md](decisions/ADR-006-web-ui.md) |
| ADR-007 | OpenHolidays behind port | [decisions/ADR-007-public-holidays.md](decisions/ADR-007-public-holidays.md) |
| ADR-008 | plan inputs stored | [decisions/ADR-008-plan-data.md](decisions/ADR-008-plan-data.md) |
| ADR-009 | gestures to the domain, by layer | [002 concept §2](features/002-holiday-planner/concept.md), extended in [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-010 | week answer carries picture | [003 concept §2](features/003-today-and-week/concept.md) |
| ADR-011 | one window, `window.json` | [003 concept §2](features/003-today-and-week/concept.md) |
| ADR-012 | one day-off model, Brückentage | [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-013 | carry-over derived, typed | [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-014 | suggestions with the year | [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-015 | calendar file, host dialog | [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-016 | aligned grid, week numbers | [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-017 | planner in contrast themes | [005 concept §2](features/005-planner-suggestions/concept.md) |
| ADR-018 | reach and allowance, one span | [005 concept §2](features/005-planner-suggestions/concept.md) |

Requirements in force: FR-001…FR-021, NFR-001…NFR-009 — FR-001…006, NFR-002…004 in 001; FR-007…010, NFR-001 as
amended, NFR-006, NFR-007 in 002, with FR-007, FR-008 and FR-010 extended in 005; FR-011…015 in 003; FR-016…021,
NFR-008, NFR-009 in 005; NFR-005 in all four.
