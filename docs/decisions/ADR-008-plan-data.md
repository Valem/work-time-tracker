# ADR-008: Holiday plan — the person's inputs stored, every day and count derived

**Status:** proposed · **Decided by:** owner (bookings survive a day becoming a day off; «Mein Jahr» carries into the
next year; a change applies to the whole planned year; a canton change clears the ticks; the carry-over never expires
and a typed number replaces the proposal) · agent (shape, units) · **Introduced by:** 002-holiday-planner ·
**Amended by:** 005-planner-suggestions

## Context

The planner takes Pensum, free weekdays, yearly holiday days, canton, ticked optional public holidays and whole or
half holiday days (002 brief); it shows the year, the counts and the week's marks. ADR-004 stores facts and derives
days. The next likely changes are a half free day (90 % Pensum), a canton move during a year, several years planned
and another public-holiday source. 005 adds the employer's days off (Brückentage, whole or half, entered per date) and
last year's remaining days carried into the next year, proposed by the app and overwritable (005 brief).

## Decision

- **Stored — the person's inputs, in the one data file (ADR-004):**
  - **Bookings:** one per date, the person's intent: whole or half. Only a drag, a click or an undo changes one.
  - **«Mein Jahr» settings:** Pensum, the work share of each weekday Monday–Friday (none, half or whole), the yearly
    holiday days or none (prefilled), the canton — each with the date it applies from, 1 January of the planned year;
    superseded, never edited. On a date, the settings with the latest start on or before it apply; of several with one
    start, the last saved. A year without its own settings so uses the last earlier one's. «Mein Jahr» offers each
    weekday as working or free; the half share is kept for a later half free day.
  - **Ticks:** the public-holiday entries that do not count by themselves — optional, part-canton or of a kind not
    known — that the person marked as granted, each by its date and share, so two entries of one date are ticked apart
    and a reload of the year keeps them. Settings saved with another canton — a canton where there was none, or none
    where there was one, included — clear the ticks on the dates those settings apply to.
  - **Public-holiday years:** per canton and year, the entries in the domain's terms (ADR-007), names in every
    language the source gave, the source and the load time; replaced only whole.
  - **Brückentage:** the employer's days off, one per Monday–Friday date, whole or half — the person's entries beside
    the bookings. Only a click, a drag or an undo in «Brückentage eintragen» changes one.
  - **Typed carry-over numbers:** per year, a number of half days that replaces the proposed carry-over; saved with
    «Mein Jahr», removed when the person empties the field.
  - **Layout:** the planner's chosen layout.
- **Derived, never stored:** each date's status (work share, its days off and why, booking, what it counts, Tipp), a
  year's counts, the proposed carry-over, the suggestions, the calendar file's entries and a week's marks — recomputed
  on read by the domain core from the inputs and today's date.
- **Unit:** whole half days (`HalfDays`); work shares and public holidays count in halves, nothing finer.
- **A day that becomes a day off keeps its booking:** a free weekday, a canton, a tick, a Brückentag or a newly loaded
  year makes it count 0 there until the date is a workday again.
- **Schema step 2** adds the plan's and public holidays' tables, **step 3** the Brückentage and the typed carry-over
  numbers; facts, coverage and lunch rules are untouched; migration as ADR-004.

## Rejected alternatives

| Option | Why not |
|--------|---------|
| Bookings as date ranges | A partial erase splits and merges ranges; every gesture works per day |
| Deleting bookings on a day that became a day off | A late public-holiday year or a weekday toggled back would destroy plans |
| One undated settings record | A canton or Pensum change would rewrite past years and their weeks |
| A journal of every plan change | More data about the person, and folding logic, for an undo that keeps only the last change |
| Stored counts or day statuses | Every rule fix would need a data migration (ADR-004) |
| Hundredths or decimals of a day | The brief knows whole and half days only |
| Brückentage as public-holiday entries | A reload replaces a public-holiday year whole and a canton change leaves it; Brückentage are the person's entries |
| The carry-over in the dated settings | Settings carry into later years; a carry-over belongs to one year |
| A carry-over stored on 1 January | Stale once last year's bookings change; the proposal is derived, only a typed number is stored |

## Consequences

- A half free day, a canton move with its own start date and a further year need no change to store or domain.
- In 002 a Pensum or weekday change applies to the whole planned year, days already taken included.
- A booking hidden by a day off reappears when the day is a workday again (owner).
- Forward-only: once migrated to schema 3, a 0.7.0 build refuses the file as newer (owner, 005 gate).
- Uninstall deletes the plans with the data folder (001 K3).
- **Hard to undo:** low (one versioned file).
