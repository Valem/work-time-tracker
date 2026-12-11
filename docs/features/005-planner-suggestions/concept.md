# Planner Suggestions — Technical Concept

**Version:** v1.2.1 · **Feature:** 005-planner-suggestions · **Brief:** [brief.md](brief.md) v1.1.0 (approved) · **Vision:** [vision.md](../../vision.md) v1.6.0 · **Builds on:** [002 concept](../002-holiday-planner/concept.md) v1.1.7, [003 concept](../003-today-and-week/concept.md) v1.2.1

## 1. Executive Context

* **Goal:** The planner learns a third kind of day off — the employer's Brückentage, typed into the year — counts last year's remaining days as «Übertrag», proposes the stretches where few holiday
  days buy many days off, lines the months up under their weekdays with week numbers, saves the booked year as a calendar file the person imports into Outlook, and reaches two years ahead. Every day, count, suggestion
  and calendar entry is derived by the domain from the person's inputs; the screens compute nothing and nothing leaves the laptop but the file the person saves.
* **Built for the next changes:** "a day off and why" is one derived model (`DayOff` inside `DayStatus`), read by the year grid, the week marks, the Tipp, the suggestions and the calendar file alike,
  so a month or year overview (`docs/ideas/month-and-year.md`), «So wird gezählt» (`explains-itself.md`) or today's status in a tray glance (`tray-glance.md`) reads the same statuses and adds no rule;
  a further export (the vision's CSV idea) follows ADR-015's path: the host builds the content, the person picks the place.
* **Not riding along:** the repair «keep a copy of the data file at upgrade» stays in `docs/ideas/repairs.md` (owner, 2026-12-10), and so do the planner in Windows' real contrast themes and the README's
  0.7.0 screenshots (owner, 2026-12-11; K25, K26); the planner's contrast and dim-text repair rides along (NFR-008).

### Use Case Inventory
| UC | Actor | Goal | Outcomes |
|----|-------|------|----------|
| UC-006 | Person | (002, extended) Plan the year: counts with «Übertrag», the Tipp, aligned rows and week numbers, from last year to two years ahead | 2, 4, 5, 6, 8, 9 |
| UC-007 | Person | (002, extended) «Mein Jahr» also proposes the carry-over and takes a typed number | 4 |
| UC-009 | Person | (002, extended) Read the week with Brückentag marks | 1 |
| UC-012 | Person | Enter the employer's Brückentage: switch the year to «Brückentage eintragen», click or drag the days, undo, «Fertig» | 1 |
| UC-013 | Person | Read «Vorschläge», point at one to see it in the year, book it with a click, undo | 3 |
| UC-014 | Person | Save «Kalenderdatei» and import it into Outlook as its own calendar | 7 |

### Functional Requirements & Technical Solutions
| FR | Description | Technical Solution |
|----|-------------|--------------------|
| FR-016 | Brückentage: in «Brückentage eintragen» a click on a Monday–Friday date cycles whole → half → none, or half → none where only half a working day is left, a drag sets or removes several, each change undoable, «Fertig» ends it; while it is on, holidays cannot be changed. In year and week they are days off that cost no holiday day and cannot be booked; the working half of a half one can. The app's own hint on a single working day between days off reads «Tipp: 1 Ferientag verbindet freie Tage» and also appears beside a Brückentag; «Brückentag» in the UI names only the employer's days (outcomes 1, 2, 8) | Employer days stored per date beside the bookings (ADR-008, ADR-012); the gesture messages carry a layer (ADR-009); `DayOff` takes their share (BR-015, BR-021, BR-022); the hint becomes `Tip` (BR-020) |
| FR-017 | «Übertrag»: last year's remaining days, never below 0, are proposed for this year and added to its count as their own figure; the person can type any number in «Mein Jahr» or empty the field to return to the proposal; the figure is hidden while 0 and not typed, and marked «vorläufig» while last year's public holidays are missing (outcomes 4, 8) | Derived (BR-023), a typed number stored per year (ADR-013); the year counts add it (BR-017) |
| FR-018 | «Vorschläge» lists, from today on and up to 31.12., separate stretches where few holiday days give many days off in a row, each with its days off and its cost, best first; pointing at one or focusing it marks its dates in the year; a click or Enter books it, undoable; none costs nothing, none more than the days left (outcome 3) | A domain rule over the day statuses (BR-024), answered with every year and edit (ADR-014); booking one is BR-018's book mode |
| FR-019 | In «Monate als Zeilen» every month starts under its weekday, so weekends line up below a weekday header row; the calendar-week number shows in each Monday cell in both layouts; every day still shows without scrolling at 1536 × 864 (outcome 5) | Each planner day carries its ISO week; CSS places day 1 by its weekday (ADR-016) |
| FR-020 | «Kalenderdatei» saves, through Windows' save dialog, one file «Ferien 2027.ics» holding every booked run of the year as an all-day entry «Ferien», a half day as «Ferien ½ Tag», out of office, no reminder; imported into Outlook it opens as its own calendar «Ferien 2027»; after saving the app says the file is a copy and that to renew it the person deletes that calendar in Outlook and imports again (outcome 7) | Domain entries (BR-025), iCalendar text in Application, dialog and write in the App host; the bridge carries the year only (ADR-015) |
| FR-021 | The year switch reaches from last year — or the oldest kept fact's year, if earlier — to two years ahead (this year + 2: 2025…2028 on 11.12.2026); the year after is not offered. Every year in reach shows its public holidays, Tipp and «Vorschläge» like any other, takes bookings and Brückentage, and its «Übertrag» follows from the year before (outcome 9) | `YearSwitch` ends at this year + 2, and the public-holiday allowance reads the same span (ADR-018, ADR-007, NFR-001); showing a year still needs it and the year before (ADR-013); no rule changes — BR-017, BR-020, BR-023 and BR-024 hold for any year; the UI takes the year before and after from the host |
| FR-007 | (002, cited) The year planner — extended by FR-016…FR-019; its reach by FR-021 | — |
| FR-008 | (002, cited) «Mein Jahr» — extended by FR-017 | — |
| FR-010 | (002, cited) The week's day marks — extended by FR-016 | — |
| NFR-001 | **(restated for the allowance, owner 2026-12-11)** 002 §1's exception holds as written there — the App host's request naming only country, canton and year, only while the App runs and after a canton is chosen; once per click on «Feiertage neu laden», none while that canton-year loads; after a failure once more at the next App start or a need at least 1 h later; the CLI's `holidays` only by hand; the Recorder never — but for its allowance: once per canton and year for **last year, this year and the next two years** when not stored (vision v1.6.0, ADR-007). Showing a year also requests the year before's when not stored, inside that allowance (K18). Saving the calendar file opens no connection | — |
| NFR-005 | **(extended)** The de-CH locale also supplies the entry mode's texts, «Brückentag», «½ Brückentag», «Tipp», «Übertrag», «vorläufig», «Vorschläge» with days off and cost, «Kalenderdatei» and its messages, the weekday header and the week-number label, and the load line naming the allowance (last year to the year after next); the host's resources the file name, calendar name and entry titles | — |
| NFR-008 | Planner readable (repair, outcome 6): every planner text — dim weekday letters and past days included — has a contrast of at least 4.5:1 against its cell in the light and dark looks; in each Windows 11 contrast theme every planner mark (booked whole and half, public holiday whole and half, offered, Brückentag whole and half, Tipp, today, past, preview, suggestion) differs from every other and from an unmarked workday | — |
| NFR-009 | The suggestions of a year take at most 50 ms on the target laptop: a Release build, a stopwatch around the suggestions rule only, one warm-up run discarded, then 100 runs on a worst-case plan — Brückentage, bookings, two free weekdays (brief Evidence); NFR-007's 100 ms preview holds, previews computing no suggestions | — |

### Business Rules
BR-001…BR-020 stay as 001 and 002 wrote them ([002 concept §1](../002-holiday-planner/concept.md)) except three amended; five are added (owner decisions 2026-12-09/10 marked). Each has exactly one rule test.

| BR | Rule |
|----|------|
| BR-015 | **Work share (amended):** a date's work share is its weekday's share in the settings in force — none on Saturday and Sunday — less what its days off take: the largest share of the public holidays that count on it plus the share of its Brückentag (a half and a half add up to a whole, owner), never below none; a half public holiday on a date with no work share left beside it shows as a whole one — except where a half Brückentag takes the other half: then each shows as its own half, in year and week. Only a date with a share above none can be booked |
| BR-017 | **Year counts (amended):** yearly days = the yearly days in force on 1 January, else 20 × the Pensum in force then, to the nearest half day; carried over = BR-023; taken = counted days of the year before today; planned = counted days from today on; left = yearly + carried over − taken − planned, negative allowed; taken and planned in ‰ of yearly + carried over, both 0 where that sum is 0 or less (a typed negative number) |
| BR-020 | **Tipp (amended, was bridge day):** a bookable, unbooked date of whole work share whose two neighbours both have no work share, at least one of them because of a day off — a public holiday that counts or a Brückentag — that takes a working weekday's share |
| BR-021 | **Brückentag:** the employer's day off on a Monday–Friday date, whole or half. It takes its share of the date's weekday share (BR-015); on a free weekday it takes nothing. It counts no holiday day; a booking on it counts as BR-016 says |
| BR-022 | **Entering Brückentage (amended, owner, M1):** a click on a Monday–Friday date cycles its Brückentag none → whole → half → none; where only half a working day is left beside the public holidays that count on it — its weekday's share in the settings less their largest share — none → half → none, a whole one going to none, and each half shows as its own (BR-015); on Saturday or Sunday it changes nothing. A drag covers its anchor to its end, both included: when the anchor holds a Brückentag it removes those on the dates covered, otherwise it sets every Monday–Friday date covered whole, or half where only half a working day is left. It never changes a booking or a tick |
| BR-023 | **Carry-over:** the carry-over into a year is the number typed for it; else the proposal: last year's left (BR-017, its own carry-over included), never below 0 (owner); 0 where no earlier year holds a booking or a typed number. A proposal is provisional while last year holds a booking and had a canton in force on its 1 January whose public holidays of that year are not stored, or while last year's own carry-over is a provisional proposal |
| BR-024 | **Suggestion:** an *off block* is a run of consecutive dates from today on with no work left (no share, or a booking counting the whole share); a block that began before today starts today. A candidate runs from the first date of one off block to the last date of the same or a later one, all its dates in the year and today or later; it holds a public holiday that counts or a Brückentag on a working weekday; its cost — the work share left on its dates — is at least half a day and at most the year's left. Candidates rank by days in the run ÷ cost, then the earlier start, then the lower cost, and are taken in that order; one overlapping a candidate already taken is dropped (owner). Booking one books its dates as BR-018's book mode does |
| BR-025 | **Calendar entry:** a year's calendar file holds one whole-day entry per run of consecutive dates of the year whose bookings each count a whole day — a date counting anything else ends the run (owner) — and one half-day entry per date whose booking counts a half day; public holidays, Brückentage and bookings counting nothing make no entry |

### Traceability Matrix
| Phase | FR | UC | BR |
|-------|----|----|----|
| Phase-1 | FR-016, FR-017, FR-018, FR-020 | UC-006, UC-012, UC-013, UC-014 | BR-015, BR-017, BR-020…BR-025 |
| Phase-2 | FR-008, FR-010, FR-016, FR-017, FR-020 | UC-006, UC-007, UC-009, UC-012, UC-014 | BR-015, BR-017, BR-020…BR-023 |
| Phase-3 | FR-018, FR-020 | UC-013, UC-014 | BR-024, BR-025 |
| Phase-4 | FR-007, FR-019 | UC-006 | — |
| Phase-5 | FR-007, FR-021 | UC-006 | BR-017, BR-020, BR-021, BR-023, BR-024 (unchanged, read for a further year) |

## 2. Architecture Decision Records (ADRs)

Project-wide ones live in `docs/decisions/`. **Owner** = hard to undo, cost or security: the owner's at the gate.

**ADR-001** [Stack](../../decisions/ADR-001-stack.md) — unchanged; no new package (ADR-015 writes iCalendar by hand).\
**ADR-004** [Data store](../../decisions/ADR-004-data-store.md) — schema 3 adds the employer days and the typed carry-over numbers; the Recorder migrates; forward-only. Amended. **Owner** (forward-only; accepted 2026-12-10).\
**ADR-005** [CI](../../decisions/ADR-005-ci.md) — unchanged verify: 25 rule tests (BR-001…BR-025, one each) and the architecture test, unchanged.\
**ADR-006** [Web UI](../../decisions/ADR-006-web-ui.md) — unchanged lockdown: downloads, new windows and external schemes stay cancelled; the calendar file goes through the host's dialog (ADR-015).\
**ADR-007** [Public holidays](../../decisions/ADR-007-public-holidays.md) — amended: the allowance runs from last year to this year + 2 (vision v1.6.0), the span ADR-018 names; a shown year also needs the year before, inside it. **Owner** (privacy: more requests, each still naming only country, canton and year; approved in vision v1.6.0 and brief v1.1.0, decision 19).\
**ADR-008** [Plan data](../../decisions/ADR-008-plan-data.md) — the person's inputs gain Brückentage per date and typed carry-over numbers per year; suggestions, carry-over proposals and calendar entries are derived. Amended. **Owner** (schema 3; accepted 2026-12-10).\
**ADR-009** [Gestures to the domain](../002-holiday-planner/concept.md) — extended: drag, click and preview name their layer (bookings or Brückentage); booking a suggestion is an edit with its reversing request; the host still keeps nothing between messages.

### ADR-012: A day off and why — one derived model; Brückentage as the person's entries (feature only)
**Context:** A date's share is reduced in one place (`PlanRules.Day`); 002 knew public holidays only, named `DayStatus.Holiday`/`DayHoliday` while `HolidayPlan` means the bookings; the brief adds the employer's days (decisions 2, 3) and the next features (month and year, tray glance) read the same statuses.\
**Decision:** `DayStatus` carries `Off : DayOff` — the public-holiday entries as judged (BR-014), the Brückentag, and what they take together (BR-015). Brückentage are stored one per date (whole, half) in the person's `HolidayPlan` beside bookings and ticks, changed only by the entry mode's gestures or an undo (`PlanChange` gains them). `DayKind`: public holiday, else Brückentag, else weekend, else free weekday, else workday; the marks list every reason. Names follow the roles: see §3, Names.\
**Rejected alternatives:** Brückentage as synthetic public-holiday entries — a reload replaces a year whole, the years belong to the source and its licence, and a canton change would drop them · Brückentage in the dated «Mein Jahr» settings — settings carry into later years, Brückentage are dates of one year · a separate Brückentag status beside `DayStatus` — two models of one day, every consumer joining them.\
**Consequences:** the Tipp, suggestions and calendar file read `Share` and `Counted` only; the bridge contract renames `bridge` → `tip`, `freeDay` → `freeWeekday`, mark `holiday` → `booked`, `MonthLayout` → `YearLayout`; the UI follows the generated declarations.

### ADR-013: Carry-over derived, a typed number per year (feature only)
**Context:** The brief wants last year's remaining days proposed and overwritable, never expiring (decision 8); yearly days live on dated settings that carry into later years.\
**Decision:** The proposal is derived (BR-023) from the inputs since the first year holding a booking or a typed number, so the planner reads all plan inputs from that year on (a few hundred rows). A typed number lives per year in its own table, saved with «Mein Jahr» in one write and removed when the field is emptied. Showing a year also requests the year before's public holidays when not stored (NFR-001's allowance, K18); while they are missing, or last year's own proposal is provisional, the proposal is provisional; while they load, the year's load state reads `loading`, so the page asks again and «vorläufig» settles without a reload.\
**Rejected alternatives:** the number in the dated settings — it would carry into every later year · a snapshot taken on 1 January — stale as soon as last year's bookings change, and a write nobody asked for.\
**Consequences:** changing last year's bookings changes this year's proposal until a number is typed; a year before the first booking carries nothing.

### ADR-014: Suggestions are a domain rule answered with the year (feature only)
**Context:** The UI computes nothing; a suggestion must vanish once booked and never cost more than the days left (outcome 3).\
**Decision:** `IPlanRules.Suggestions` (BR-024) runs for the shown year from today on (none for past years) and travels in every year and edit answer, each with its dates and the booking each would get, so pointing at one reuses the grid's drag preview; the UI subtracts nothing. `planner.suggestion.book {year, from, to}` recomputes the year's suggestions and books one exactly matching, else refuses with `suggestionGone`.\
**Rejected alternatives:** computing in the UI — the UI would hold a rule · a separate `planner.suggestions.get` — a second round trip that can disagree with the year shown · sending the booking as `planner.drag` — a booked first date would turn the drag into erasing · an optimiser over the whole year — an answer to a question nobody asked.\
**Consequences:** each year answer computes the suggestions once (NFR-009); the list changes after every edit.

### ADR-015: The calendar file — host-built text, the person's dialog (feature only)
**Context:** The person saves the booked year and imports it into Outlook as its own calendar (decisions 7, 10, vision v1.5.0). Outlook opens a file with X-WR-CALNAME as its own calendar, promises no update of plain appointments on a second import, wants DATE values with an exclusive end for all-day entries and X-MICROSOFT-CDO-BUSYSTATUS:OOF for out of office; the new Outlook has no COM. The page may not download, and Domain and Application use no files.\
**Decision:** The domain gives the entries (BR-025). Application's `HolidayCalendar` writes the text: VCALENDAR 2.0 with PRODID and X-WR-CALNAME «Ferien 2027»; per entry a VEVENT with UID built from the year and dates only, DTSTAMP, SUMMARY «Ferien» or «Ferien ½ Tag», DTSTART/DTEND;VALUE=DATE (end exclusive), TRANSP:OPAQUE, X-MICROSOFT-CDO-BUSYSTATUS:OOF, X-MICROSOFT-CDO-ALLDAYEVENT:TRUE; no VALARM; RFC 5545 escaping, lines folded at 75 octets, CRLF, UTF-8 without BOM. Texts come from `HostMessages.resx`. The App host shows the save dialog owned by the window («Ferien 2027.ics», `*.ics`, overwrite prompt) and writes the file. `planner.calendar.save {year}` carries the year only and answers the outcome (saved, cancelled, empty), the entry count and the file name, never the path.\
**Rejected alternatives:** Ical.Net — a package and its transitive dependencies for ten fixed fields (ADR-001) · a WebView2 download — reopens the lockdown (ADR-006) · clipboard or COM into Outlook — cut by the owner; no COM in the new Outlook · text built in the UI and written by the host — the page would choose a file's content.\
**Consequences:** the page can neither name a path nor put a byte into the file. The format subset is ours to keep; its proof is the owner's live Outlook import at M1 (AC-2.7), as no unit test exists beside the rule tests. **Owner** (security: the app writes a file outside its data folder, only where the person chooses — vision v1.5.0; accepted 2026-12-10).

### ADR-016: The year grid — weekday placement, week numbers, the keyboard kept (feature only)
**Context:** Rows auto-flow day 1 into column 1; no week number is sent; the grid is buttons in month groups with a hand-written roving-tabindex keyboard (002 AC-2.3).\
**Decision:** Rows layout: a label column and 37 day columns, day 1 placed under its weekday by CSS from the weekday the host already sends, a weekday header row above the months. Each planner day carries its ISO week; Monday cells show it in both layouts. The keyboard model stays — each day a button, Tab and arrows, Enter or Space; in rows Up and Down move to the same column in the next or previous month, or that month's nearest day.\
**Rejected alternatives:** an ARIA `grid` or a table — the columns layout is months as columns, so two DOM structures; screen readers would announce row and column numbers that say less than each day's label · the UI deriving week numbers — a date computation outside the domain's host.\
**Consequences:** cells in rows are about 15 % narrower; names in them stay truncated with their title.

### ADR-017: The planner in a contrast theme (feature only)
**Context:** In a Windows contrast theme the planner loses every mark; dim text sits below the readable minimum (repairs). 003 solved the timelines with system colours.\
**Decision:** Under `forced-colors: active` the planner's cells set `forced-color-adjust: none` and paint only with CSS system colours (Canvas, CanvasText, Highlight, HighlightText, Mark, MarkText, GrayText, LinkText); every mark also carries a cue beyond colour — the «½» sign, a Tipp sign, solid or dashed edges — in every theme. Past days and dim text use a colour token of at least 4.5:1 instead of opacity.\
**Rejected alternatives:** the browser's own forced colours — every background mark vanishes · a separate high-contrast stylesheet — a second set to keep in step.\
**Consequences:** the normal looks change only in the dimmed colours and the two signs.

### ADR-018: Reach and allowance — one span (feature only)
**Context:** The switch's end (`YearSwitch`, Domain) and the public-holiday allowance (`PublicHolidayLoads`, Application) each name "next year" as their own literal; outcome 9 widens both, and a year in reach shows its public holidays only while the allowance covers it.\
**Decision:** The domain names the span once: `YearSwitch` carries the years ahead (2) and ends at this year + 2; the allowance — last year to this year + those years — reads the same value. The lower ends stay apart: the switch reaches back to the oldest kept fact's year, the allowance stops at last year (NFR-001). The App's needs of a shown year (it and the year before) move from the App to Application and are asked only for a year in reach, so the CLI's dry run (Phase-5) asks exactly what the App would.\
**Rejected alternatives:** two literals, as 0.8.0 has them — the next change of the reach would move one: a year in reach without its public holidays, or requests for years nobody sees · the span as a setting — a person could widen what the app sends.\
**Consequences:** a year beyond the reach is refused before its needs are asked, so it requests nothing — not even the year before; a year in reach needs nothing beyond the allowance, since the allowance stops where the reach does; changing the reach changes NFR-001's allowance — a privacy decision, the owner's (vision driver).

## 3. Static Architecture

### Domain Model
```mermaid
classDiagram
  HolidayPlan : stored: the person's entries — bookings, ticks, employerDays — each per date, whole or half
  CarryOverNumber : stored: typed, per year — int year, HalfDays amount
  DayStatus : derived — DayKind kind, WorkShare weekdayShare, share, DayPart? booking, HalfDays counted, bool tip
  DayOff : derived: why the date is off — publicHolidays as judged, DayPart? employerDay, WorkShare takes
  CarryOver : derived — HalfDays amount, bool typed, bool provisional
  YearLedger : derived — HalfDays yearly, carriedOver, taken, planned, left
  Suggestion : derived — DateOnly from, to, int daysOff, HalfDays cost, bookings it would make
  CalendarEntry : derived — DateOnly from, to, bool half
  HolidayPlan --> DayStatus : with settings and public-holiday years
  DayStatus *-- DayOff
  CarryOverNumber --> CarryOver : replaces the proposal
  DayStatus "*" --> CarryOver : last year's left
  CarryOver --> YearLedger
  DayStatus "*" --> YearLedger : one year
  DayStatus "*" --> Suggestion : off blocks, cost
  DayStatus "*" --> CalendarEntry : counted bookings
```

Value types as 002 §3; `DayKind` = public holiday, Brückentag, weekend, free weekday, workday (that precedence). **Invariants:** a Brückentag lies on Monday–Friday and changes only by the entry
mode's gestures or an undo; a typed carry-over number lies within −366…366 days; `DayStatus`, `YearLedger`, `CarryOver`, suggestions and calendar entries are pure functions of settings,
public-holiday years, plan, typed numbers and today; `Workday` and `WorkWeek` are untouched.

**Names** (incumbent findings, decided): `DayHoliday` → `DayOff` and `DayStatus.Holiday` → `DayStatus.Off` (now any day off, not only public holidays) · `Bridge` → `Tip` (the bridge is the UI↔host
channel, «Brückentag» the employer's day) · `FreeDay` → `FreeWeekday` (every day off is free) · bridge `MonthLayout` → `YearLayout` (one name for one setting) · `HolidayPlan` kept (the whole plan) ·
"holiday" alone never names a type: `PublicHoliday`, `EmployerDay`, `Booking`.

### Component Diagram
```mermaid
flowchart TB
  ui["src/ui — year grid (aligned, week numbers), day cell, counts bar with Übertrag, entry mode, Vorschläge, Kalenderdatei, Mein Jahr, week marks"]
  ph["Wtt.App — planner handlers (layers, suggestion.book), plan views"]
  ch["Wtt.App — calendar handler: save dialog, file write"]
  hp["Wtt.Application — HolidayPlanner"]
  hc["Wtt.Application — HolidayCalendar: iCalendar text"]
  pr["Wtt.Domain — PlanRules: Day, Tip, CarryInto, Suggestions, CalendarEntries"]
  store["Wtt.Infrastructure — SqlitePlanStore, schema 3"]
  file[("Ferien 2027.ics where the person saves it")]
  outlook["Outlook — imported by the person"]
  ui -->|bridge messages| ph & ch
  ph --> hp
  ch --> hc --> hp --> pr
  hp -.->|IPlanStore| store
  ch --> file -.-> outlook
```

### Dependency View
002 §3's view and its architecture test hold unchanged: `HolidayCalendar` builds a string with `System.Text` and `System.Globalization` only; hosts write files (the App's dialog, `wtt-cli calendar --out`).

### Solution Structure
002's tree. New: `Wtt.Domain/Planning` — day off, suggestions, calendar entries, carry-over; `Wtt.Application/Planning` — the calendar text; `Wtt.Infrastructure/Storage` — schema step 3;
`Wtt.App/Bridge` — the calendar handler; `src/ui/src/screens` — the day cell split from the grid, the suggestions panel; `tests/Wtt.Rules.Tests` — BR-021…BR-025, one file each;
`Wtt.Application/PublicHolidays` — the needs of a shown year, moved from `Wtt.App/Data` (ADR-018).

## 4. Behavioral Specification

### UC-012 — entering Brückentage
```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host and planner
  P->>U: «Brückentage eintragen» on 2027 — holidays cannot be changed now
  P->>U: click Fri 07.05
  U->>H: planner.click {2027, 07.05, layer employerDays}
  H-->>U: BR-022 whole · BR-015 no work share · BR-020 Tipp gone — edit, reversing request, the year
  P->>U: drag Wed 22.12 → Sun 26.12
  U->>H: planner.preview per day, then planner.drag {…, layer employerDays}
  H-->>U: 22.–24.12 whole, weekend unchanged; «Rückgängig» sends planner.restore
  P->>U: «Fertig» — gestures book holidays again
```

### UC-013 — a suggestion booked and undone
```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host and planner
  U->>H: planner.year.get {2027}
  H-->>U: the year, counts with Übertrag (BR-017, BR-023), Vorschläge (BR-024)
  P->>U: points at «20.–29.03 · 10 Tage frei · 4 Ferientage» — its dates marked as a drag preview
  P->>U: click
  U->>H: planner.suggestion.book {2027, 20.03, 29.03}
  alt still a suggestion
    H-->>U: 22.–25.03 booked whole (BR-018 book mode) — edit +4, reversing request, new suggestions
  else no longer one
    H-->>U: refusal suggestionGone; the UI asks for the year again
  end
```

### UC-014 — the calendar file
```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host
  participant C as HolidayCalendar and domain
  P->>U: «Kalenderdatei» on 2027
  U->>H: planner.calendar.save {2027}
  H->>C: entries (BR-025) and their text
  alt no entry
    H-->>U: empty — no dialog
  else entries
    H->>P: save dialog «Ferien 2027.ics»
    H-->>U: saved (UTF-8, CRLF written), 5 entries, file name — or cancelled, nothing written
    U-->>P: a copy; to renew, delete «Ferien 2027» in Outlook and import again
  end
  P->>P: imports the file into Outlook as its own calendar
```

UC-006, UC-007 and UC-009 follow 002 §4: their answers carry the new figures and marks; «Mein Jahr» saves a typed carry-over number with the settings in one write, an empty field removes it.

## 5. Interfaces & Contracts

### Bridge messages (changed and new)
```text
planner.year.get        (changed) counts add carriedOver; carryOver {amount, typed, provisional}; suggestions [{from, to, daysOff, cost, days [{date, booking}]}];
                        each day: kind adds employerDay (freeDay → freeWeekday), employerDay (whole, half or null), week (ISO number), tip (was bridge),
                        onEmployerClick (set whole, set half, removed, nothing) beside onClick; load reads loading also while last year's public holidays load
planner.preview, planner.drag, planner.click   (changed) + layer: bookings | employerDays
planner.restore         (changed) + employerDays [{date, before, after}]
planner.suggestion.book { year, from, to }     → an edit, or refusal suggestionGone
planner.settings.get    (changed) + carryOver: typed number or null, the proposal, provisional
planner.settings.save   (changed) + carryOver: number of half days or null (null: the proposal)
planner.calendar.save   { year }               → { outcome: saved | cancelled | empty, entries, fileName? }
week.get                (changed) marks: booked, halfBooked, publicHoliday, halfPublicHoliday, employerDay, halfEmployerDay, freeWeekday (a half and a half: both halves)
```

- **Contract:** as 002 — C# records registered once, one serializer, `Wtt.BridgeTypes` writes the declarations, so a renamed field fails verify. Edit outcomes add the entry mode's (set, set whole,
  set half, removed). **Refusals:** new `suggestionGone`, `fileNotWritten` (the save failed; nothing half-written stays); a typed carry-over outside −366…366 days → `valueOutOfRange`.
- **Values:** amounts in half days; the UI marks a suggestion's dates from its `days`, formats counts and week numbers, and never ranks, sums, subtracts or places a date by computation.
- **Undo:** as 002 — the reversing request of the last edit, Brückentage included; starting or ending («Fertig») the entry mode, another year or a saved «Mein Jahr» drops it.

### Service Interfaces
```csharp
public interface IPlanRules {   // domain, pure — 002's members, with drag, click and preview naming their layer, plus:
    PlanChange Drag(PlanFacts facts, DateOnly anchor, DateOnly to, PlanLayer layer);   PlanChange Click(PlanFacts facts, DateOnly date, PlanLayer layer);   // BR-018, BR-019, BR-022
    CarryOver CarryInto(int year, PlanFacts facts);   IReadOnlyList<Suggestion> Suggestions(int year, DateOnly today, PlanFacts facts);   // BR-023, BR-024
    PlanChange Book(PlanFacts facts, Suggestion suggestion);   IReadOnlyList<CalendarEntry> CalendarEntries(int year, PlanFacts facts); }   // BR-018 book mode; BR-025
public interface IHolidayPlanner {   // 002's, gestures with their layer, plus:
    Task<PlanEdit> BookSuggestionAsync(int year, DateOnly from, DateOnly to);   // refuses suggestionGone
    Task<CalendarFile> CalendarAsync(int year, CalendarTexts texts); }           // entries and their iCalendar text; the host writes it
public interface IPlanStore {   // 002's; PlanInputs add employer days and typed carry-over numbers
    Task<int?> FirstEntryYearAsync();                                           // the earliest year holding a booking or a typed number
    Task SaveSettingsAsync(PlanSettings settings, PlanChange ticksCleared, CarryOverInput carryOver); }   // one write
```

## 6. Implementation Strategy

**Verify command:** `pwsh tools/verify.ps1`, unchanged (ADR-005): 25 rule tests (BR-001…BR-025, one each; BR-015, BR-017, BR-020 and BR-022's rewritten to their amended text), the architecture test,
the UI type check with its locale probes, the hygiene check. No other tests: QA live checks prove every AC on the built programs, with gestures, Brückentage, typed numbers and calendar files
through `wtt-cli plan` and `wtt-cli calendar` on scratch data files (both require `--db` and refuse a file in `%LocalAppData%\WorkTimeTracker`).

### Cross-cutting concerns
| # | Concern | Answer |
|---|---------|--------|
| 1, 2, 11 | Repository, CI/CD, tests | Phase-1 — rule tests BR-021…BR-025 and the three amended; Phase-4 — release by tag (ADR-005) |
| 6, 7, 12 | Observability, operations | Phase-3 — a failed file write goes to the error log, the UI says it was not saved; rows 3–5, 8 and 13 out of scope (no cloud, account or secret) |
| 9, 10 | Data, integration | Phase-1 — schema 3 forward-only (ADR-004, ADR-008); the iCalendar subset (ADR-015) |
| 14 | Network silence, security | Phase-3 — no connection while saving; the page names no path or content (ADR-015). Phase-4 — the network probe (NFR-001). Phase-5 — the allowance widened to this year + 2, no new endpoint, header or parameter; the requests a shown year makes counted by `wtt-cli plan --dry-run` (NFR-001, ADR-007, ADR-018) |
| 16 | Accessibility | Phase-4 — keyboard in aligned rows, contrast themes, dim text (ADR-016, ADR-017, NFR-008) |

### Human dependencies
| Dependency | Who | Gates |
|------------|-----|-------|
| The employer's 2027 Brückentage at hand, and classic and new Outlook on the target laptop for the import (Outlook there runs only under the owner's own mailbox, where a QA agent may not create a calendar) | Owner | M1 |
| A time agreed for live checks that open the app on the target laptop | Owner | Phases 2–4 |
| A sitting on the target laptop to install the build and plan a day in 2028 (Phase-5's checks open no window) | Owner | M3 |

### Decisions the owner took at the gate (2026-12-10)
1. **Schema 3 is forward-only** (ADR-004, ADR-008), accepted: once the 0.8.0 Recorder has migrated the data file, 0.7.0 refuses it as newer; going back means an empty data file.
2. **The app writes a file outside its data folder** (ADR-015, security), accepted: only through Windows' save dialog, where the person chooses, with content the host builds; the page can name neither. The keep/cut table (§7) is decided.

### Decisions for the owner at the gate (v1.2.0)
3. **More public-holiday requests** (NFR-001, ADR-007, ADR-018; privacy) — already approved in vision v1.6.0 and brief v1.1.0 (decision 19); the gate confirms the wording: once per canton and year for last year, this year and the next two years when not stored, each still naming only country, canton and year, the retry rules unchanged. ADR-018 ties the allowance to the reach, so any later change of the reach comes back to the owner as a change of NFR-001.

### Phase 1: The core knows three kinds of day off
**Goal:** Every new rule holds on synthetic plans, a calendar file is written from them in the agreed format, and suggestions are measured fast enough — the riskiest premises (the rules,
the file, the cost of suggestions) proven before any screen, Outlook's import following at M1 before Phase-3 builds the dialog; the bridge contract lands here so the screens build against it.\
**Stop point:** `wtt-cli` shows a year with Brückentage, Tipp, Übertrag and suggestions, and writes its calendar file — or the rules or the file change before a screen is built on them.\
**Rides along:** schema step 3; the renames (§3) through domain, bridge and UI, the UI only adapted to compile, with the locale texts the renamed keys carry (Tipp, the Brückentag click, week marks, `suggestionGone`); `wtt-cli plan --employer-click/--employer-drag/--carry-over/--book-suggestion` with its suggestions and their timing; `wtt-cli calendar --out <file>` with the file's texts from `HostMessages.resx`.\
**Parallel:** three tracks — domain model and rules with their tests ∥ schema step 3 and the store ∥ calendar text and CLI against BR-025's entry shape; the bridge contract once the domain shapes stand.\
**Scope:** `DayOff`, Brückentage, Tipp, carry-over, suggestions, calendar entries in the domain; planner and calendar text in Application; store and migration; bridge records, views and planner
handlers (the calendar handler is Phase-3's); the App host's need for the year before's public holidays.\
**Constraints:** Domain and Application use no files (the architecture test unchanged); no new package; stored rows in the domain's terms (ADR-008); `Workday`, `WorkWeek` untouched.\
**References:** ADR-004 (store), ADR-008 (plan data), ADR-009 (gestures), ADR-012 (day off), ADR-013 (carry-over), ADR-014 (suggestions), ADR-015 (calendar file) · FR-016 (Brückentage),
FR-017 (Übertrag), FR-018 (Vorschläge), FR-020 (Kalenderdatei), UC-006, UC-012, UC-013, UC-014, BR-015, BR-017, BR-020, BR-021, BR-022, BR-023, BR-024, BR-025

**Acceptance Criteria:**
| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-1.1 | `wtt-cli plan --db <scratch> --year 2027 --today 2027-01-04`, ZH 2027 imported, 100 %: a Brückentag set on Fri 07.05 leaves it no work share, a click books nothing, yearly stays 20; a half one on Fri 24.12 leaves half bookable and a click books ½ (counts 0.5); a half one on Mon 19.04 with Sechseläuten ticked leaves no share; with 80 % and Friday free, one on Fri 07.05 changes no count | FR-016, BR-015, BR-021 |
| AC-1.2 | Clicks on Fri 07.05 in the Brückentage layer go none → whole → half → none; a click on Sat 08.05 changes nothing; a drag Wed 22.12 → Sun 26.12 sets 22.–24.12 whole, then a drag from 23.12 to 24.12 removes 23.–24.12; bookings and ticks before and after are equal; `--undo` restores each change | FR-016, BR-022 |
| AC-1.3 | ZH 2027, 100 %: Fri 07.05 is a Tipp; with a Brückentag on Thu 11.11, Fri 12.11 is a Tipp; with Friday free, Fri 12.11 is a free weekday and no Tipp | FR-016, BR-020 |
| AC-1.4 | No canton, 100 %, 2026 bookings of 17 days: 2027 shows Übertrag 3, yearly 20, left 23 with nothing booked; 22 days booked in 2026: Übertrag 0, 2026 left −2; `--carry-over 5`: Übertrag 5 typed; a file whose first booking lies in 2027 shows Übertrag 0; with canton ZH in 2026 and its year not stored, 2027's proposal is provisional. | FR-017, BR-017, BR-023 |
| AC-1.5 | ZH 2027, 100 %, 25 days, today 04.01.2027, nothing booked: the suggestions are exactly 06.–09.05 (4 days for 1), 20.–29.03 (10 for 4), 15.–23.05 (9 for 4), in that order; with a Brückentag on Fri 07.05: 01.–09.05 (9 for 3), 20.–29.03, 15.–23.05; with yearly 2: only 06.–09.05; with today 2026-12-10, 01.–10.01 (10 for 5) follows the three as fourth; for 2026 shown with today 2027-01-04: none. On the target laptop 100 runs of the year's suggestions take at most 50 ms each | FR-018, BR-024 |
| AC-1.6 | `--book-suggestion 2027-03-20:2027-03-29` books 22.–25.03 whole (+4, left 21) and `--undo` restores it; a second booking of the same range is refused `suggestionGone` and changes nothing | FR-018, BR-024, BR-018 |
| AC-1.7 | ZH 2027 with 30.03–02.04 and 05.04 booked whole, 19.04 booked with Sechseläuten ticked, 05.05 and 07.05 booked: `wtt-cli calendar --year 2027 --out f.ics` writes 5 VEVENTs — 30.03–02.04 (DTEND 20270403), 05.04, 19.04 «Ferien ½ Tag», 05.05, 07.05 — with X-WR-CALNAME «Ferien 2027», OOF, TRANSP:OPAQUE, no VALARM; every line ends in CRLF and is at most 75 octets; the file holds no SID, user name or path | FR-020, BR-025 |
| AC-1.8 | A copy of a 0.7.0 data file opened by the new Recorder is at schema 3 within 60 s; `wtt-cli weeks --no-import` prints exactly as 0.7.0 does for that file, and `wtt-cli plan` does too, but for the hint's name («Tipp»), for every year whose year before leaves no days; where it leaves days, the year differs only by its Übertrag and what is left (outcome 8); a 0.7.0 build then refuses the file as newer and leaves it unchanged | FR-016, FR-017, BR-015, BR-017 |
| AC-1.9 | Verify passes with 25 rule tests and the architecture test; the UI type check passes against the renamed contract | FR-016, FR-018, BR-021, BR-024 |

### Phase 2: Brückentage and Übertrag in the app
**Goal:** The person enters the employer's Brückentage in the year, sees them as days off in year and week with the Tipp beside them, and reads and types the Übertrag.\
**Stop point:** The owner's real Brückentage and carry-over are in the planner they use.\
**Rides along:** the day cell split out of the grid; the locale's other new texts with their probe; `tools/run.ps1 -Trial`, which takes a consistent copy of the default data file (SQLite's own backup,
never a file copy) into a trial folder under `%TEMP%`, outside the repository, writes AC-1.7's synthetic calendar file there and starts Recorder and App on it; the real file stays at schema 2 until the release.\
**Parallel:** inside, entry mode and marks ∥ Übertrag in bar and «Mein Jahr»; beside it only Phase-4's parts that touch neither the grid nor the day cell (dim-text colour, 002's marks in contrast themes); `styles.css` and the locale files are shared, each phase editing its own section.\
**Milestone:** M1 — in one sitting on the target laptop the owner enters the employer's 2027 Brückentage, checks the Übertrag on a trial copy of their own data, and imports the trial folder's synthetic «Ferien 2027.ics» into classic and new Outlook: `pwsh tools/run.ps1 -Trial`. Phase-3 waits until they have.\
**Scope:** «Brückentage eintragen» with «Fertig», undo and its live preview; Brückentag and Tipp marks in the year, week marks; Übertrag in the counts bar and «Mein Jahr».\
**Constraints:** the UI computes nothing (ADR-009); no text outside a locale (NFR-005); CSP `'self'`.\
**References:** ADR-009 (gestures), ADR-012 (day off), ADR-013 (carry-over), ADR-015 (file) · FR-008 (Mein Jahr), FR-010 (week marks), FR-016 (Brückentage), FR-017 (Übertrag), FR-020 (file), UC-006, UC-007, UC-009, UC-012, UC-014, BR-015, BR-017, BR-020, BR-021, BR-022, BR-023

**Acceptance Criteria:**
| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-2.1 | ZH 2027: «Brückentage eintragen» → clicks on Fri 07.05 show «Brückentag», «½ Brückentag», none, and Enter on the focused day does the same; with Knabenschiessen ticked, clicks on Mon 13.09 show «½ Brückentag», none, and a drag over 13.–14.09 marks 13.09 «½ Brückentag» and 14.09 «Brückentag»; a drag over 22.–26.12 marks 22.–24.12; «Rückgängig» restores each; while on, no click, key or drag changes a booking; «Fertig», reached by Tab, or Escape returns to booking | FR-016, UC-012, BR-022 |
| AC-2.2 | In year and week, Fri 07.05 marked «Brückentag» cannot be booked; Fri 24.12 marked «½ Brückentag» takes a click as «½ Ferien»; the recorded week of 11.05.2026, with a Brückentag on Fri 15.05.2026, marks Do «Feiertag · Auffahrt», Fr «Brückentag» beside unchanged times | FR-010, FR-016, UC-009, BR-015, BR-021 |
| AC-2.3 | Fri 07.05 without a Brückentag is marked as a Tipp, its title «Tipp: 1 Ferientag verbindet freie Tage»; with one on Thu 11.11, Fri 12.11 is too; no hint, legend or title says «Brückentag» for it | FR-016, BR-020 |
| AC-2.4 | AC-1.4's 2026 bookings: the bar shows «Übertrag 3» beside yearly, taken, planned and left; «Mein Jahr» proposes 3, typing 5 shows 5, emptying returns to 3; with 0 and nothing typed the figure is absent; with canton ZH in 2026, a 2026 booking, 2026's public holidays not stored and their request failing (source blocked) it reads «vorläufig». Under a network probe, with this year C, a scratch data file holding ZH saved for C−1 (`wtt-cli plan`) and only ZH C stored (`wtt-cli import-holidays`), the App opened in a week inside C: showing C in the planner makes exactly one request, for ZH C−1; then showing C−1 makes none (C−2 lies outside the allowance); showing C+1 makes one, for ZH C+1 | FR-008, FR-017, UC-007, BR-017, BR-023 |
| AC-2.5 | A trial copy of a data file without Brückentage or typed numbers and nothing booked last year shows the same four figures, marks and counts in year and week as 0.7.0 (screenshots side by side) | FR-016, FR-017, UC-006 |
| AC-2.6 | Every new text is German with Swiss formats; a de-CH copy lacking «Brückentag» or «Übertrag» fails verify | FR-016, FR-017 |
| AC-2.7 | At M1, AC-1.7's file from the trial folder, imported by the owner into classic and into new Outlook on the target laptop, opens as its own calendar «Ferien 2027» with the 5 all-day entries shown as out of office and no reminder; screenshots recorded by QA | FR-020, UC-014 |

### Phase 3: Vorschläge and Kalenderdatei
**Goal:** The planner shows its suggestions, books one with a click and saves the booked year as the calendar file.\
**Stop point:** The owner books from the list and imports their own year into Outlook.\
**Rides along:** the outcome messages. The calendar handler with Windows' save dialog is built here.\
**Parallel:** after Phase-2 (both change the planner screen and its bar); inside, suggestions panel ∥ calendar handler and its button; beside it, Phase-4's grid work; `styles.css` and the locale files shared, each phase in its own section.\
**Scope:** «Vorschläge» panel with pointing and booking; «Kalenderdatei» with the save dialog and its messages.\
**Constraints:** the page names no path or content (ADR-015); no connection while saving (NFR-001).\
**References:** ADR-014 (suggestions), ADR-015 (calendar file) · FR-018 (Vorschläge), FR-020 (Kalenderdatei), UC-013, UC-014, BR-024, BR-025

**Acceptance Criteria:**
| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-3.1 | AC-1.5's plan in the app, 2027 shown while today lies in 2026, lists its four stretches in AC-1.5's order, each with its dates, days off and cost («10 Tage frei für 4 Ferientage»); pointing at 20.–29.03, or focusing it by Tab, marks its dates in the year; a click or Enter books 22.–25.03, the list changes, «Rückgängig» restores bookings and list | FR-018, UC-013, BR-024 |
| AC-3.2 | Last year lists none; this year lists only stretches from today on; with yearly days 2 in 2027, only 06.–09.05; no entry shows a cost of 0 or above the days left | FR-018, BR-024 |
| AC-3.3 | With the year booked through `wtt-cli plan` on the same file while the app shows it, a click on a stretch no longer offered says so, books nothing and shows the current list | FR-018, UC-013 |
| AC-3.4 | «Kalenderdatei» for AC-1.7's plan opens Windows' save dialog with «Ferien 2027.ics»; the saved file equals the CLI's but for DTSTAMP; the message says it is a copy and how to renew it; cancelling writes nothing; a year with nothing booked says so without a dialog; a network probe sees no connection meanwhile | FR-020, UC-014, BR-025 |
| AC-3.5 | The generated `contract.ts` shows `planner.calendar.save` taking only `{ year }`; its answer names the file, never a folder | FR-020 |

### Phase 4: Aligned, numbered, readable — released
**Goal:** Rows line up under their weekdays with week numbers in both layouts, the planner reads in every theme, and 0.8.0 reaches the target laptop.\
**Stop point:** Release 0.8.0 installed over 0.7.0.\
**Rides along:** `tools/run.ps1 -Install` (runs the built per-user installer over the installed app); the tag-built release and winget manifest (ADR-005); at close the README (Tipp text, screenshots,
new screens), `docs/architecture.md`, CLAUDE.md (test count, `wtt-cli calendar`, the new `run.ps1` switches) and `docs/ideas/repairs.md` (contrast row done, the data-file-copy row reworded).\
**Parallel:** the parts beside the grid with Phase-2; grid and keyboard after Phase-2's day-cell split, beside Phase-3; each phase styles its own new marks for contrast themes, AC-4.4 is proven last over all of them; `styles.css` and the locale files shared, each phase in its own section; the release once Phase-3 has closed.\
**Milestone:** M2 — the owner upgrades the installed app to 0.8.0 on the target laptop, then enters the real Brückentage, books from «Vorschläge» and imports «Ferien 2027.ics» into their Outlook: `pwsh tools/run.ps1 -Installer -Install -Version 0.8.0`. Phase-5 follows.\
**Scope:** aligned rows with the weekday header, week numbers, the keyboard in aligned rows, contrast themes and dim text; network probe; upgrade; release.\
**Constraints:** CSS and markup only for layout and themes; no update code in the app.\
**References:** ADR-016 (grid), ADR-017 (contrast), ADR-004 (store) · FR-007 (year planner), FR-019 (aligned, week numbers), UC-006

**Acceptance Criteria:**
| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-4.1 | In «Monate als Zeilen» 2027, every Saturday and Sunday of the 12 months sits in the same two columns under the weekday header; at 1536 × 864 every day shows without scrolling in both layouts | FR-019, UC-006 |
| AC-4.2 | Mon 04.01.2027 shows week 1, Mon 27.12.2027 week 52, Mon 29.12.2025 (2025 shown) week 1; only Mondays show a number, in both layouts | FR-019 |
| AC-4.3 | Rows layout: ↓ from Wed 17.03.2027 reaches Wed 14.04, ↑ from Mon 01.03 reaches Mon 01.02; columns layout keeps 002's keys; Enter or Space on a day still does a click | FR-007, FR-019 |
| AC-4.4 | Each planner text measures at least 4.5:1 against its cell in the light and dark looks; in Windows 11's contrast themes Aquatic and Desert, screenshots show every NFR-008 mark distinct, the «½» and Tipp signs visible | FR-007, UC-006 |
| AC-4.5 | Installed 0.8.0 over 0.7.0 migrates the data file to schema 3 within 60 s, every week and year shows as before; for 1 h with planner, suggestions and a saved file, only NFR-001's connections occur | FR-007, FR-019 |
| AC-4.6 | A version tag publishes installer and CLI with SHA-256 hashes; the winget-pkgs pull request passes validation | FR-007 |

### Phase 5: Two years ahead
**Goal:** The year switch reaches from last year to this year + 2, and the furthest year plans like any other — its public holidays load, Tipp, «Vorschläge», bookings and Brückentage count, its
«Übertrag» follows from the year before — while no request goes beyond the widened allowance. One phase: the reach without the allowance shows a year without its public holidays, the allowance
without the reach requests a year nobody sees (ADR-018).\
**Stop point:** The owner plans a day in the furthest year (2028 while in 2026) on the installed app.\
**Rides along:** `wtt-cli plan` names the year before and after as the year answer carries them, and `plan --dry-run` prints each public-holiday request the App would send to show the year — through
the App's own needs and loads over the data file, the source swapped for one that prints the request and sends, stores and logs nothing; the load line's out-of-range text in the de-CH locale and the
CLI; at close the README's reach and allowance sentences and `docs/architecture.md` (the load states, the network table); CLAUDE.md is the coordinator's.\
**Parallel:** none — one developer's small change across Domain, Application, the CLI and one locale text; the QA's checks follow the build, none opening a window.\
**Milestone:** M3 — the owner installs the build over 0.8.0 on the target laptop, switches the planner to the furthest year, sees its public holidays, Tipp and «Vorschläge», and plans a day there:
`pwsh tools/run.ps1 -Installer -Install -Version 0.8.0`. The done gate follows.\
**Scope:** the span in the domain and the allowance read from it; the needs of a shown year in Application, asked only for a year in reach; the CLI's dry run and year header; every text naming the
old span — the reload refusal (`HolidayPlanner`), the out-of-range load line (CLI, de-CH) and the comments of `YearSwitch`, `LoadState`, `PublicHolidayLoads`, `PlanRefusedException`,
`PublicHolidayNeeds` and the bridge's refusal code.\
**Constraints:** no business rule changes — BR-017, BR-020, BR-021, BR-023 and BR-024 hold as written for any year in reach, and the 25 rule tests stay as they are; the UI computes nothing — the
year before and after come from the host; no new package; Domain and Application open no connection (the architecture test unchanged).\
**References:** ADR-007 (allowance), ADR-013 (year before), ADR-014 (suggestions), ADR-018 (one span) · FR-007 (year planner), FR-021 (two years ahead), UC-006, BR-017, BR-020, BR-021, BR-023,
BR-024, NFR-001 (requests)

**Acceptance Criteria:**
| AC | Criteria | Traces To |
|----|----------|-----------|
| AC-5.1 | A scratch data file with synthetic history from 05.01.2026 on (`import-xml`), `wtt-cli plan --today 2026-12-11`: `--year 2025` shows with no year before, `--year 2028` with year before 2027 and none after; `--year 2024` and `--year 2029` are refused `yearOutOfRange`, naming 2025 to 2028; with history from 2024 on, `--year 2024` shows. With `--today 2027-01-01`: 2026 and 2029 show, 2025 and 2030 are refused, naming 2026 to 2029 | FR-021, FR-007 |
| AC-5.2 | A scratch file with «Mein Jahr» saved for 2025 with canton ZH and only ZH 2026 stored, `--today 2026-12-11`: `plan --year 2028 --dry-run` prints exactly two requests, ZH 2027 and ZH 2028, each identical to what `wtt-cli holidays --canton ZH --year <year> --dry-run` prints; `--year 2029 --dry-run` prints none and is refused `yearOutOfRange`. On the same file with `--today 2027-01-01`: `--year 2029` prints ZH 2028 and ZH 2029; `--year 2026` prints none (2025 lies outside the allowance, 2026 is stored). Then, with ZH 2027 imported, `--year 2028 --today 2026-12-11` prints only ZH 2028; with ZH 2028 imported too, none. A network probe sees no connection during these runs | FR-021 |
| AC-5.3 | `plan --year 2028 --today 2026-12-11` with ZH in force and 2028 not stored reads "not loaded; counts may change", never "outside"; with history from 2024 and ZH saved for 2024, `--year 2024` reads "not loaded, outside last year to the year after next"; the de-CH locale's out-of-range line reads «Feiertage nicht geladen: sie werden nur vom letzten bis zum übernächsten Jahr geladen.»; no text under `src/` (outside `node_modules` and build output) names the span as last, this and next year | FR-021 |
| AC-5.4 | «Mein Jahr» saved for 2027: ZH, 100 %, 20 days; ZH 2028 stored, nothing booked, `plan --year 2028 --today 2026-12-11 --suggestions`: Fri 26.05 and Mon 31.07 are Tipps; the first four suggestions are 25.–28.05 (4 days for 1), 29.07.–01.08. (4 for 1), 23.–31.12. (9 for 3), 08.–17.04. (10 for 4), in that order. On a fresh copy, `--employer-click 2028-05-26` leaves yearly 20 and Fri 26.05 with no work share and no Tipp; 25.–28.05 is no longer listed, 20.–28.05 (9 for 3) is. On another, `--click 2028-07-31` books it whole: planned 1, left 19, and 29.07.–01.08. is no longer listed | FR-021, BR-020, BR-021, BR-024 |
| AC-5.5 | AC-5.4's first file with 17 days booked on 2027 workdays: 2028's Übertrag is provisional; with ZH 2027 imported, 2028 shows Übertrag 3, not provisional, yearly 20, left 23; `--carry-over 5` saved for 2027 then makes 2028's Übertrag 8 | FR-021, BR-017, BR-023 |
| AC-5.6 | Verify passes as before: 25 rule tests, BR-001…BR-025 each as written, and the architecture test; the UI type check passes with no change to the bridge contract | FR-021, BR-017, BR-023, BR-024 |
| AC-5.7 | At M3, on the installed build on the target laptop, the owner's planner steps with › to this year + 2 (2028 while in 2026) and offers no year after it; that year shows the public holidays of the canton in force as loaded, the Friday after Auffahrt as a Tipp unless booked or a Brückentag, and its «Vorschläge»; a day the owner books there counts in that year's figures; ‹ steps back to last year or the oldest kept fact's year | FR-021, UC-006 |

## 7. Agent-introduced in this version

| # | Item | Why | From | Decision |
|---|------|-----|------|----------|
| K1 | A suggestion: a run of days off from today on holding a public holiday or Brückentag, costing ≥ ½ and ≤ the days left, ordered by days off per holiday day | What «Vorschläge» means | brief v1.0.0, decision 9 | Keep (owner) |
| K2 | Stretches costing nothing are not listed | A stretch already off needs no suggestion | brief gate | Keep (owner) |
| K3 | The calendar file holds booked holidays only, a half day as an all-day entry «½ Tag», out of office, no reminder | What the file is for | brief v1.0.0, decision 10 | Keep (owner) |
| K4 | Vision v1.5.0: a file the person saves is theirs to move | The driver allows the file | brief v1.0.0, decision 11 | Keep (owner) |
| K5 | Drag and undo in «Brückentage eintragen» | As for holidays | brief v1.0.0, decision 16 | Keep (owner) |
| K6 | Brückentage on Monday–Friday only; on a free weekday nothing comes back | Employers announce working days | design A | Keep (owner) |
| K7 | «Übertrag» hidden while 0 and not typed | A year without carry-over counts as before | design A | Keep (owner) |
| K8 | «vorläufig» while last year's public holidays are missing | The proposal may change once they load | design A | Keep (owner) |
| K9 | File «Ferien 2027.ics», calendar «Ferien 2027», entries «Ferien» / «Ferien ½ Tag» | Named for what it holds | design A | Keep (owner) |
| K10 | After saving: a copy; to renew, delete that calendar in Outlook and import again | Outlook promises no update on a second import | design A | Keep (owner) |
| K11 | Weekday header row in the rows layout; week number in each Monday cell in both layouts | Weekends line up visibly; week numbers in both layouts | design A | Keep (owner) |
| K12 | «½» sign and Tipp sign in every theme; past days dimmed by a readable colour | Marks beyond colour (NFR-008) | design A | Keep (owner) |
| K13 | Separate stretches only — a candidate overlapping one already taken is dropped | A list of alternatives, not variations | design A | Keep (owner) |
| K14 | Calendar entries joined across weekends, public holidays, Brückentage and free weekdays | One entry per absence | design A | Cut (owner): one entry per booked run of working days, a half day alone (BR-025) |
| K15 | Suggestions across New Year | Christmas to early January | design A | Cut (owner): they stop at 31.12. |
| K16 | Alternatives around one holiday (e.g. the 9-day Auffahrt week beside 06.–09.05) | More choice | design A | Cut (owner) |
| K17 | A suggestion no longer offered is refused with a message and the list refreshed | The list may be older than the plan | agent (how) | Keep (owner) |
| K18 | Showing a year also requests the year before's public holidays when not stored (more requests than 002, inside NFR-001's allowance) | The Übertrag counts them | agent (how) | Keep (owner) |
| K19 | Years before the first booking or typed number carry nothing | A year never planned in the app would carry all its days | agent (how) | Keep (owner) |
| K20 | «Kalenderdatei» on a year with nothing booked says so and opens no dialog | An empty calendar helps nobody | agent (how) | Keep (owner) |
| K21 | Each suggestion shows the days left after booking it | Cost against what remains, before the click | agent (how) | Cut (owner): a suggestion shows its dates, days off and cost |
| K22 | «Fertig» ends the entry mode and with it the undo of its last change | Undo keeps only the last change of the mode in view | agent (how) | Keep (owner) |
| K23 | BR-022 amended: a date with only half a working day left beside its public holidays (Knabenschiessen, Mon 13.09.2027) takes a half Brückentag only — click none → half → none, a drag sets it half | A whole one would claim a half already off | owner, M1 | Keep (owner) |
| K24 | The «Brückentage eintragen» banner shows the year's total of Brückentage | Needs a host field | Phase-2 (how) | Cut (owner, M1): the banner counts the running drag's days |
| K25 | The planner's marks checked in Windows' real contrast themes (Aquatic, Desert) — only emulated so far; in Aquatic a suggestion and a drag preview differ by edge style only | Low debt found at Phase-4 | Phase-4 (M2) | To `docs/ideas/repairs.md` (owner, 2026-12-11) |
| K26 | The README's screenshots (`docs/images/year-planner.png`, `week.png`) renewed — they show 0.7.0 | Low debt found at Phase-4 | Phase-4 (M2) | To `docs/ideas/repairs.md` (owner, 2026-12-11) |
