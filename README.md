# Work Time Tracker

**Your working hours, without ever pressing start.** Your Windows 11 laptop already knows when you use it. Work
Time Tracker turns that into each day's start, end, lunch break and total, ready to type into your timesheet,
and plans your holidays for the year.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/week-dark.png">
  <img alt="Start screen: today's running total with its timeline, and below it the week from Monday to Sunday, each day as a timeline with start, end, lunch pause and total, and the week total" src="docs/images/week-light.png">
</picture>

Nothing to start or stop, no account, nothing sent anywhere. The screens are in German with Swiss formats; the
screenshots show invented data.

## Install

| How | What to do |
|-----|------------|
| **Download** | Get [`wtt-setup.exe`](https://github.com/Valem/work-time-tracker/releases/latest/download/wtt-setup.exe) and run it |
| **One line** | `irm https://github.com/Valem/work-time-tracker/releases/latest/download/wtt-setup.exe -OutFile $env:TEMP\wtt-setup.exe; & $env:TEMP\wtt-setup.exe` in PowerShell |
| **winget** | `winget install Valem.WorkTimeTracker`, once the package is listed there |

It installs for your user only, without admin rights. The installer is not code-signed, so Windows may warn:
choose «Weitere Informationen», then «Trotzdem ausführen». The file's hash is in
[`SHA256SUMS.txt`](https://github.com/Valem/work-time-tracker/releases/latest/download/SHA256SUMS.txt).

To update, run a newer installer over it. To remove it, use Settings > Apps > Installed apps; that removes your
recorded times too.

## Your week, already filled in

- **The past is already there.** On first start the app rebuilds earlier days from Windows' own sign-in, lock and
  sleep history, typically weeks to months back. Such days are marked «rekonstruiert».
- **Copy it as it stands.** Start, end, lunch pause and total per day, and the week total.
- **Always current.** «Heute» shows the running total; the top right says whether recording runs.

## Every day explained

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/day-dark.png">
  <img alt="Day view: a 24-hour timeline with work in blocks around the lunch pause, an evening pause and a short evening session, and the explanation of how the day's numbers came about" src="docs/images/day-light.png">
</picture>

Click a day to see where its numbers come from: work, lunch, the evening pause, and the moments Windows woke up
by itself, which never count.

<details>
<summary><b>How a day is counted</b></summary>

- **From first to last use.** Use starts when you unlock or sign in and ends when you lock, the laptop sleeps, or
  you sign out or shut down. Everything between the day's start and end is work, except the pauses below.
- **Lunch.** The longest pause that starts inside your lunch window is your lunch pause, and all of it is
  deducted. If it is shorter than the minimum break for the length of your day, or there is none, the minimum is
  deducted instead.
- **Other pauses count as work**: a coffee break, a locked screen during a meeting.
- **A long pause late in the day ends it.** If your last pause lasts 2 hours or more and is not lunch, the day
  ends where it begins; coming back in the evening adds only those minutes.
- **Work past midnight** counts up to 24:00 on the first day and goes on from 00:00 the next.
- **Windows waking up by itself never counts.**

The lunch window and the minimum breaks are set under «Einstellungen» and come prefilled: 11:30–14:00, and 0:15,
0:30 or 1:00 for days longer than 5:30, 7:00 or 9:00. A change applies from the day you save it.

</details>

## A planner that plans with you

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/planner-dark.png">
  <img alt="Year planner 2027 with months as rows under their weekdays: booked holidays, public holidays, the employer's Brückentage, calendar-week numbers, suggestions above the year and the counts of holiday days" src="docs/images/planner-light.png">
</picture>

- **The whole year on one screen.** Drag across days to book them, click for a whole or half day, undo with
  «Rückgängig». Taken, planned and left are always in view.
- **Your canton's public holidays** appear by themselves, for all 26 cantons.
- **«Vorschläge»** shows where a few holiday days give the most days off in a row; one click books a stretch.
- **«Übertrag»** adds the days left from last year.
- **«Kalenderdatei»** saves the booked year as a file that Outlook opens as its own calendar.
- **Two years ahead**, and your holidays show in the week view too.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/brueckentage-dark.png">
  <img alt="The planner in «Brückentage eintragen» mode: a banner with «Fertig» above the months, and days marked as Brückentag" src="docs/images/brueckentage-light.png">
</picture>

**Bridge days from your employer** («Brückentage») are clicked into the year in their own mode, whole or half.
They are days off that cost no holiday day.

<details>
<summary><b>Planner details</b></summary>

- **«Mein Jahr»** holds your Pensum, your free weekdays, the holiday days per year (empty means 20 × your
  Pensum), your canton, the optional public holidays your employer grants, and the carry-over.
- **Layouts.** Months as columns or as rows; in rows every month starts under its weekday, so weekends line up.
  Every Monday shows its calendar week («KW»).
- **«Tipp»** marks a single working day between two days off, at least one of them a public holiday or a
  Brückentag: one holiday day joins them up.
- **«Vorschläge»** lists stretches from today to 31 December that include a public holiday or Brückentag, cost
  no more than the days you have left, best first.
- **«Übertrag»** is proposed from last year's remaining days, never below 0; type another number in «Mein Jahr».
- **«Kalenderdatei»** is a copy, not a link: after changing your plan, delete that calendar in Outlook and import
  a new file.
- **Keyboard.** Tab and the arrow keys move between days; Enter or Space does what a click does. Every mark stays
  apart in Windows' contrast themes.
- **Public holidays** are loaded from last year to the year after next, as far as the year switch reaches;
  «Feiertage neu laden» in «Mein Jahr» loads them again.

</details>

## Privacy

- Your times stay on your laptop, in your own profile (`%LocalAppData%\WorkTimeTracker`), readable only by you.
- The only request the app makes fetches your canton's public holidays for a year from
  [OpenHolidays](https://www.openholidaysapi.org); it names the country, the canton and the year, nothing else.
  The Microsoft Edge WebView2 runtime that draws the screens makes its own update, time and configuration checks
  to Microsoft.
- «Kalenderdatei» writes your booked holidays only to the file you choose.
- No account, no telemetry, no update code.

## Before you rely on it

> A personal project, tested on one setup: Windows 11 Pro 25H2 (build 26200), x64. A day may come out wrong, or
> the app may not run on your laptop at all. Check the times against your own memory before you hand in a
> timesheet, and open an issue with your Windows version if something is off. No warranty (see the licence).

- **Lock your screen when you leave** (Win+L): on many laptops a screen that just turns off counts as in use
  until the laptop locks.
- German screens, Swiss formats and cantons only.

## Build from source

Needs the .NET 10 SDK, Node.js 24 and PowerShell 7.

```powershell
pwsh tools/verify.ps1     # build, tests, UI type check, hygiene
pwsh tools/run.ps1        # build and start the app
```

Bug reports and ideas are welcome as GitHub issues; please open one before a pull request. Never attach real
usage data or Windows event-log exports: they show when you work.

## Licence

[MIT](LICENSE). Public-holiday data © OpenHolidays contributors,
[ODbL 1.0](https://github.com/openpotato/openholidaysapi.data).
