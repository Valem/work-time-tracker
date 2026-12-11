# Planner Suggestions — Intent Brief

**Version:** v1.1.0 — approved 2026-12-11 · **Feature:** 005-planner-suggestions

```text
Type:            feature in Work Time Tracker                                        [you]
Goal:            The planner plans with me: it knows my employer's Brückentage and   [you]
                 last year's leftover days, shows where a few holiday days buy many
                 days off, hands the booked year to my calendar as a file, and lets
                 me plan two years ahead.
Actors & story:  Me / a colleague → clicks the year's Brückentage into the calendar  [you]
                 once → sees the suggestions in the year and books some → saves the
                 calendar file and imports it into Outlook.
Inputs/Outputs:  in: the year's Brückentage (dates, whole or half), a carry-over    [you | repo]
                 number; as today: Pensum, free weekdays, yearly days, canton,
                 bookings. out: marks in year and week, suggestions, counts with
                 «Übertrag», a calendar file. unchanged: recorded use, every hour.
NOT:             no list for a leave request; no link, sign-in or sync to Outlook —  [you]
                 the file is a copy; no expiry of the carry-over; Brückentage are
                 typed in, never fetched; a suggestion never books itself; no
                 school holidays.
Drivers:         zero daily effort — a few entries a year · nothing about hours or   [you]
                 holidays is sent anywhere; a file leaves the app only when I save
                 it · free (vision) · the screens compute nothing.
Outcome:         1 I switch the year to «Brückentage eintragen», click the days —     [you]
                   whole → half → none, a drag takes several — and end with
                   «Fertig»; undoable. In year and week they are days off that cost
                   no holiday day and cannot be booked — the working half of a half
                   one can
                 2 the app's own hint on a single working day between days off is    [you]
                   called «Tipp», no longer «Brückentag», and also appears beside a
                   Brückentag
                 3 «Vorschläge» lists, from today on, the stretches where few        [you]
                   holiday days give many days off in a row, with days off and
                   cost; pointing at one shows it in the year, a click books it,
                   undoable; none costs more than the days left, none costs nothing
                 4 «Übertrag»: last year's remaining days are added to this year's   [you]
                   count as their own figure; I can overwrite the number
                 5 in «Monate als Zeilen» every month starts under its weekday, so   [you]
                   weekends line up; calendar-week numbers show in both layouts
                 6 the planner's marks and dim text are readable, in a Windows       [repo]
                   contrast theme too
                 7 «Kalenderdatei» saves one file holding every booked stretch of    [you]
                   the year as an all-day entry; imported into Outlook as its own
                   calendar it shows the holiday year; the app says it is a copy
                 8 a year without Brückentage and carry-over counts as before        [repo]
                 9 the year switch reaches from last year to two years ahead; every  [you]
                   year in reach shows its public holidays, Tipp and Vorschläge like
                   any other, and its «Übertrag» follows from the year before
Constraints:     Windows 11; same app and data file; German, Swiss formats           [repo]
Budget:          L — ≤ 7 phases, ≤ 2 review rounds per phase, ≤ 10 FRs, concept ≤ 700 [you]
Evidence:        does Outlook update or duplicate on a second import → Microsoft's   [agent]
                 documents: not promised, so the file goes in as its own calendar →
                 a live import in classic and new Outlook → agent
                 how long suggestions for a year take → a measured run → agent
```

## Decision log

| # | Question | Decision | Decided by |
|---|----------|----------|------------|
| 1 | Next feature | Planner suggestions, ahead of 004-month-and-year (2026-12-09) | you |
| 2 | Employer Brückentage | Fixed dates the employer announces each year (about 9); days off that cost no holiday day; entered beside the holiday days | you |
| 3 | Half Brückentage | A Brückentag is whole or half | you |
| 4 | Parts of the idea taken up | «Vorschläge», «Übertrag», aligned rows with week numbers, calendar file | you |
| 5 | The app's own «Brückentag» mark | Stays, under another name | you |
| 6 | New name of that mark | «Tipp» — no noun for the day; the hint reads «Tipp: 1 Ferientag verbindet freie Tage» | you |
| 7 | Way into a calendar | A calendar file only; no text list, no direct writing into Outlook | you |
| 8 | Carry-over | No expiry; the app proposes last year's remaining days, the person can overwrite the number | you |
| 9 | What a suggestion is | A run of days off from today on that includes at least one public holiday or Brückentag, costs at least half a holiday day and no more than the days left, ordered by days off per holiday day | agent-introduced, you kept |
| 10 | What the calendar file holds | Booked holidays only — no public holidays, no Brückentage; a half day as an all-day entry marked «½ Tag»; shown as out of office, no reminder | agent-introduced, you kept |
| 11 | Vision | v1.5.0: the driver «data never leaves the laptop» gains: a file the person saves themselves is theirs to move | agent-introduced, you kept |
| 12 | Repair riding along | Planner contrast and dim text (docs/ideas/repairs.md) | you (2026-12-04) |
| 13 | Feature number | 005; 004 stays with the drafted month-and-year brief | agent (how) |
| 14 | Way of working | Parallel agents wherever the work allows | you |
| 15 | Entering Brückentage | In the year itself, in a mode switched on and off: a click sets a day whole → half → none | you |
| 16 | In that mode | A drag takes several days, as for holidays; every change can be undone | agent-introduced |
| 17 | Budget | M | you |
| 18 | Reach of the planner (at the done gate, 2026-12-11) | From last year to two years ahead, instead of to next year | you |
| 19 | Public holidays of the further year | Requested like the others; vision v1.6.0: last year, this year and the next two years | you |
| 20 | Where the longer reach goes | Into 005 as a fifth phase; budget raised from M to L | you |
