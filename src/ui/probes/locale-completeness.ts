// Compile-time probes, checked by the UI type check and never bundled. Each sample below is a copy of the German texts
// with one text removed; the type check must reject it. Should a sample ever compile, its @ts-expect-error is unused,
// which is itself an error, and verify fails: a language can no longer lack a text unnoticed.
import { german } from '../src/locale/de';
import type { Language } from '../src/locale/types';

const { total: _weekTotal, ...weekWithoutTotal } = german.week;
// @ts-expect-error A language lacking one screen text is no language.
export const lacksScreenText: Language = { ...german, week: weekWithoutTotal };

const { notMonday: _notMonday, ...refusalsWithoutOne } = german.refusals;
// @ts-expect-error A language lacking the text of one refusal code is no language.
export const lacksRefusalText: Language = { ...german, refusals: refusalsWithoutOne };

const [january, february, march, april, may, june, july, august, september, october, november] = german.months;
export const lacksMonthName: Language = {
  ...german,
  // @ts-expect-error A language lacking one month name is no language.
  months: [january, february, march, april, may, june, july, august, september, october, november],
};

const { zh: _zurich, ...cantonsWithoutOne } = german.cantons;
// @ts-expect-error A language lacking the name of one canton is no language.
export const lacksCantonName: Language = { ...german, cantons: cantonsWithoutOne };

const { running: _running, ...weekWithoutRunning } = german.week;
// @ts-expect-error A language lacking «läuft» for today's end is no language.
export const lacksRunningText: Language = { ...german, week: weekWithoutRunning };

const { minimum: _minimum, ...weekWithoutMinimum } = german.week;
// @ts-expect-error A language lacking «Mindestpause» beside a raised deduction is no language.
export const lacksMinimumText: Language = { ...german, week: weekWithoutMinimum };

const { eveningUse: _eveningUse, ...segmentsWithoutOne } = german.segments;
// @ts-expect-error A language lacking the name of one kind on a timeline is no language.
export const lacksSegmentName: Language = { ...german, segments: segmentsWithoutOne };

const { carriedOver: _carriedOver, ...plannerWithoutCarriedOver } = german.planner;
// @ts-expect-error A language lacking «Übertrag» in the counts is no language.
export const lacksCarriedOverText: Language = { ...german, planner: plannerWithoutCarriedOver };

const { employerDay: _employerDay, ...marksWithoutBrueckentag } = german.marks;
// @ts-expect-error A language lacking «Brückentag» for the employer's day off is no language.
export const lacksBrueckentagText: Language = { ...german, marks: marksWithoutBrueckentag };

const { entry: _entry, ...plannerWithoutEntry } = german.planner;
// @ts-expect-error A language lacking the texts of «Brückentage eintragen» is no language.
export const lacksEntryTexts: Language = { ...german, planner: plannerWithoutEntry };
