import type { DragKind, Layer, PlanDay } from '../bridge/contract';
import type { Words } from '../locale/context';

/** A day's passing mark: what the drag under way does to it, or that booking the suggestion pointed at would book it. */
export type CellMark = DragKind | 'suggestion';

/** The names on a date: of the public holidays that count, then of those offered, each once. */
function namesOn(day: PlanDay): string[] {
  const ordered = [...day.publicHolidays.filter((holiday) => holiday.counts), ...day.publicHolidays.filter((holiday) => !holiday.counts)];
  return [...new Set(ordered.map((holiday) => holiday.name))];
}

/** «Brückentag» or «½ Brückentag» for the date's Brückentag; null where it has none. */
function employerDayText(day: PlanDay, words: Words): string | null {
  const { marks } = words.language;
  switch (day.employerDay) {
    case 'whole':
      return marks.employerDay;
    case 'half':
      return marks.halfEmployerDay;
    case null:
      return null;
  }
}

/** The ISO week number the host sent with the day, shown on Mondays only; null on every other day. */
function weekShown(day: PlanDay): number | null {
  return day.day.weekday === 1 ? day.week : null;
}

/**
 * Everything the day's title says: a Monday's week number, what it is, its Brückentag, what is booked and counts, the
 * holidays on it, and what a click does in the layer the gestures change.
 */
function titleOf(day: PlanDay, words: Words, layer: Layer): string {
  const { planner, marks } = words.language;
  const byItself = [...new Set(day.publicHolidays.filter((holiday) => holiday.counts && !holiday.offered).map((holiday) => holiday.name))];
  const half = day.publicHolidayShare === 'half';
  const employerDay = employerDayText(day, words);
  const week = weekShown(day);
  const parts: string[] = week === null ? [] : [planner.weekNumber(week)];
  if (day.kind === 'publicHoliday' && byItself.length > 0) {
    parts.push(half ? marks.halfPublicHoliday(byItself) : marks.publicHoliday(byItself));
  } else if (day.kind === 'publicHoliday') {
    parts.push(half ? planner.halfPublicHoliday : planner.kinds.publicHoliday);
  } else if (day.kind !== 'employerDay') {
    parts.push(planner.kinds[day.kind]);
  }

  if (employerDay !== null) {
    parts.push(employerDay);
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

  parts.push(layer === 'employerDays' ? planner.onEmployerClick[day.onEmployerClick] : planner.onClick[day.onClick]);
  return planner.dayTitle(words.day(day.day), parts);
}

export interface DayCellProps {
  readonly day: PlanDay;
  readonly words: Words;
  /** The layer the grid's gestures change: what a click does, as the title and the pointer say. */
  readonly layer: Layer;
  readonly focused: boolean;
  readonly marked: CellMark | undefined;
}

/** Whether the day carries a half mark — a half public holiday, a half Brückentag or half a day counted — and so the «½» sign. */
function halfMarked(day: PlanDay): boolean {
  return day.publicHolidayShare === 'half' || day.employerDay === 'half' || day.counted === 1;
}

/**
 * One day of the year grid as a button carrying its date, kind and marks for the grid's gestures and the styles, with a
 * title that says everything about the day.
 */
export function DayCell({ day, words, layer, focused, marked }: DayCellProps) {
  const title = titleOf(day, words, layer);
  const week = weekShown(day);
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
      data-employer={day.employerDay ?? undefined}
      data-counted={day.counted}
      data-stale={(day.booking !== null && day.counted === 0) || undefined}
      data-offered={offered || undefined}
      data-tip={day.tip || undefined}
      data-past={day.past || undefined}
      data-today={day.today || undefined}
      data-click={layer === 'employerDays' ? day.onEmployerClick : day.onClick}
      data-preview={marked}
    >
      <span class="weekday">{words.weekday(day.day)}</span>
      <span class="date">{words.formats.dayOfMonth(day.day)}</span>
      {halfMarked(day) && (
        <span class="half-sign" aria-hidden="true">
          {words.language.planner.halfSign}
        </span>
      )}
      <span class="names">{namesOn(day).join(', ')}</span>
      {week !== null && <span class="week">{words.language.planner.weekNumber(week)}</span>}
    </button>
  );
}
