# Today and Week — Intent Brief

**Version:** v1.1.0 — approved 2026-12-07 · **Feature:** 003-today-and-week

```text
Type:            feature in Work Time Tracker                                        [you]
Goal:            I open the app and see my day and my week as a picture, with the    [you]
                 figures for the timesheet beside it, the lunch pause included.
Actors & story:  Me / a colleague → opens the app during or after the day → sees     [you]          
                 today running and the week as timelines → reads off start, end,
                 pause from–to and total → types them into the timesheet.
Inputs/Outputs:  in: the recorded use and the lunch rule, as today. out: the first   [repo | you]
                 screen. unchanged: every rule and every total; the day screen.
NOT:             no daily target or «Feierabend» time, no copying or export, no      [you]
                 pause windows, no month or year view (ideas of their own).
Drivers:         zero daily effort · nothing leaves the laptop · free (vision) ·     [you]          
                 the screens compute nothing: every figure comes from the rules.
Outcome:         1 the app opens on today: running total, start, pause so far and    [you]          
                   a timeline up to «jetzt», current within a minute, untouched
                 2 the week shows each day as a timeline on one common clock: work,
                   lunch pause, evening pause and the use after it
                 3 beside each day: start – end, the lunch pause from – to, the
                   amount deducted (marked «Mindestpause» where the minimum is more
                   than the real pause, no span where there was no pause), total —
                   every figure equal to today's week view
                 4 today is marked and reads «läuft», or its end once an evening
                   pause has begun; days ahead show no times, only their holiday marks
                 5 the arrow keys step through weeks, «Diese Woche» returns, and
                   the keyboard keeps its place after each step
                 6 in a Windows contrast theme every kind in a timeline stays
                   distinguishable
                 7 a second start brings the open window forward; the window
                   reopens where and as large as it was left
Constraints:     Windows 11; German, Swiss formats; same data file, no new data     [repo]
Budget:          M — ≤ 4 phases, ≤ 2 review rounds per phase, ≤ 6 FRs, concept ≤ 400 [you]    
Evidence:        how the window behaves at 150 % scaling → one look on such a       [agent]
                 display → owner
```

## Decision log

| # | Question | Decision | Decided by |
|---|----------|----------|------------|
| 1 | Which improvement first | Today and week as a picture (move 01 of the improvement pass, 2026-12-04) | you |
| 2 | Pause in the week | Each day shows when the lunch pause started and ended, plus the amount deducted; a separate copy view is too much | you |
| 3 | Pause shorter than the minimum, or none | The real span beside the deducted amount, marked «Mindestpause»; no span where there was no pause | agent-introduced, you kept |
| 4 | «Feierabend» time from a daily target | Out | you |
| 5 | Repairs riding along | The ones on this screen and window: keyboard keeps its place, contrast theme, one window that remembers its size | agent-introduced, you kept |
| 6 | Evening pause in the week's figures | Drawn in the timeline only; it ends the day and is not a deducted pause | agent-introduced, you kept |
| 7 | Today's end after an evening pause | Shown like a finished day («07:57 – 17:00»); the minutes after the pause still add to the total; «läuft» before | you |
| 8 | Days ahead | No times, pause, total or timeline; their holiday marks (Ferien, Feiertag, frei) stay as in 0.6.0 | you |
| 9 | Additions in the concept | Keys under the timelines, the today card stays above earlier weeks, no white flash at start, the contrast theme in the day view too | agent-introduced, you kept |
| 10 | Release and the 0.6.0 winget listing | 003 releases as the next version without waiting for the 0.6.0 listing | you |
