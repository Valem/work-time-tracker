import type { PlanDay } from '../bridge/contract';
import type { Words } from '../locale/context';

/** The names on a date: of the public holidays that count, then of those offered, each once. */
function namesOn(day: PlanDay): string[] {
  const ordered = [...day.publicHolidays.filter((holiday) => holiday.counts), ...day.publicHolidays.filter((holiday) => !holiday.counts)];
  return [...new Set(ordered.map((holiday) => holiday.name))];
}

/** Everything the day's title says: what it is, what is booked and counts, the holidays on it, and what a click does. */
function titleOf(day: PlanDay, words: Words): string {
  const { planner, marks } = words.language;
  const byItself = [...new Set(day.publicHolidays.filter((holiday) => holiday.counts && !holiday.offered).map((holiday) => holiday.name))];
  const half = day.publicHolidayShare === 'half';
  const parts: string[] = [];
  if (day.kind === 'publicHoliday' && byItself.length > 0) {
    parts.push(half ? marks.halfPublicHoliday(byItself) : marks.publicHoliday(byItself));
  } else if (day.kind === 'publicHoliday') {
    parts.push(half ? planner.halfPublicHoliday : planner.kinds.publicHoliday);
  } else {
    parts.push(planner.kinds[day.kind]);
  }

  if (day.counted === 2) {
    parts.push(planner.holiday);
  } else if (day.counted === 1) {
    parts.push(planner.halfHoliday);
  } else if (day.booking !== null) {
    parts.push(planner.countsNothing);
  }

  for (const holiday of day.publicHolidays.filter((entry) => entry.offered)) {
    parts.push(holiday.ticked ? planner.granted(holiday.name) : planner.offered(holiday.name));
  }

  if (day.tip) {
    parts.push(planner.tip);
  }

  if (day.today) {
    parts.push(planner.today);
  }

  parts.push(planner.onClick[day.onClick]);
  return planner.dayTitle(words.day(day.day), parts);
}

export interface DayCellProps {
  readonly day: PlanDay;
  readonly words: Words;
  readonly focused: boolean;
  readonly previewed: 'book' | 'erase' | undefined;
}

/**
 * One day of the year grid as a button carrying its date, kind and marks for the grid's gestures and the styles, with a
 * title that says everything about the day.
 */
export function DayCell({ day, words, focused, previewed }: DayCellProps) {
  const title = titleOf(day, words);
  const offered = day.publicHolidays.some((holiday) => holiday.offered && !holiday.counts);
  return (
    <button
      type="button"
      class="plan-day"
      tabIndex={focused ? 0 : -1}
      title={title}
      aria-label={title}
      data-date={day.day.date}
      data-weekday={day.day.weekday}
      data-kind={day.kind}
      data-public={day.publicHolidayShare}
      data-counted={day.counted}
      data-stale={(day.booking !== null && day.counted === 0) || undefined}
      data-offered={offered || undefined}
      data-tip={day.tip || undefined}
      data-past={day.past || undefined}
      data-today={day.today || undefined}
      data-click={day.onClick}
      data-preview={previewed}
    >
      <span class="weekday">{words.weekday(day.day)}</span>
      <span class="date">{words.formats.dayOfMonth(day.day)}</span>
      <span class="names">{namesOn(day).join(', ')}</span>
    </button>
  );
}
