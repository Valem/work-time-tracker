import { useEffect, useRef, useState } from 'preact/hooks';
import type { Layer, MonthView, PreviewView, SuggestionView, YearView } from '../bridge/contract';
import { useWords } from '../locale/context';
import { DayCell, type CellMark } from './DayCell';

/** Dates the year marks for the moment, all with one mark. */
export interface Marked {
  readonly mark: CellMark;
  readonly dates: readonly string[];
}

/** The dates the drag under way would change, as its latest preview lists them. */
export function markedByPreview(preview: PreviewView): Marked {
  return { mark: preview.mode, dates: [...preview.days, ...preview.employerDays].map((day) => day.date) };
}

/** The dates booking the suggestion would book, as the host listed them with it. */
export function markedBySuggestion(suggestion: SuggestionView): Marked {
  return { mark: 'suggestion', dates: suggestion.days.map((day) => day.date) };
}

interface YearGridProps {
  readonly view: YearView;
  /** What the gestures change: the bookings, or the Brückentage while «Brückentage eintragen» is on. */
  readonly layer: Layer;
  /** The dates marked for the moment — by a drag under way or a suggestion pointed at — or null. */
  readonly marked: Marked | null;
  readonly onPreview: (anchor: string, to: string) => void;
  readonly onDrag: (anchor: string, to: string) => void;
  readonly onDragDropped: () => void;
  readonly onClick: (date: string) => void;
}

interface Drag {
  readonly anchor: string;
  to: string;
  moved: boolean;
}

type Gestures = Pick<YearGridProps, 'onPreview' | 'onDrag' | 'onDragDropped' | 'onClick'>;

/** Which arrow keys move along the days and which across the months, in each layout. */
const Arrows = {
  columns: { next: 'ArrowDown', previous: 'ArrowUp', nextMonth: 'ArrowRight', previousMonth: 'ArrowLeft' },
  rows: { next: 'ArrowRight', previous: 'ArrowLeft', nextMonth: 'ArrowDown', previousMonth: 'ArrowUp' },
} as const;

function dateAt(target: EventTarget | null): string | undefined {
  return target instanceof Element ? target.closest<HTMLElement>('[data-date]')?.dataset['date'] : undefined;
}

/** The day columns in rows: a month of 31 days starting on a Sunday leaves 6 free before its day 1. */
const RowColumns = 37;

function firstFocus(view: YearView): string {
  const days = view.months.flatMap((month) => month.days);
  return (days.find((day) => day.today) ?? days[0])?.day.date ?? '';
}

/** In rows, the columns left free before the month's day 1, which stands under its weekday as the host sent it. */
function leadOf(month: MonthView): number {
  return (month.days[0]?.day.weekday ?? 1) - 1;
}

/**
 * The day the key moves to, by the days' places in the grid as the host laid them out: along the month to the next or
 * previous day, across to the same place in the next or previous month — in columns the same day of the month, in rows
 * the same column, or the month's day nearest to it — Home and End to the month's first and last day.
 */
function dayAfterKey(view: YearView, date: string, key: string): string | undefined {
  const arrows = Arrows[view.layout];
  const months = view.months;
  const month = months.findIndex((candidate) => candidate.days.some((day) => day.day.date === date));
  const current = months[month];
  const days = current?.days ?? [];
  const place = days.findIndex((day) => day.day.date === date);
  const all = months.flatMap((candidate) => candidate.days);
  const at = all.findIndex((day) => day.day.date === date);
  const column = view.layout === 'rows' && current !== undefined ? leadOf(current) + place : place;
  const inMonth = (other: MonthView | undefined): string | undefined => {
    if (other === undefined) {
      return undefined;
    }

    const wanted = view.layout === 'rows' ? column - leadOf(other) : column;
    return other.days[Math.max(0, Math.min(wanted, other.days.length - 1))]?.day.date;
  };
  switch (key) {
    case arrows.next:
      return all[at + 1]?.day.date;
    case arrows.previous:
      return all[at - 1]?.day.date;
    case arrows.nextMonth:
      return inMonth(months[month + 1]);
    case arrows.previousMonth:
      return inMonth(months[month - 1]);
    case 'Home':
      return days[0]?.day.date;
    case 'End':
      return days[days.length - 1]?.day.date;
    default:
      return undefined;
  }
}

/**
 * The year, each month in its own panel, as columns or as rows under a head of weekdays. Each day is a button: a press
 * and release on one day is a click; reaching another day while pressed starts a drag, previewed at each new day and sent
 * on release; Escape drops it. The keyboard reaches each day with Tab and the arrow keys, and Enter or Space does what a click does.
 */
export function YearGrid({ view, layer, marked, onPreview, onDrag, onDragDropped, onClick }: YearGridProps) {
  const words = useWords();
  const grid = useRef<HTMLDivElement>(null);
  const drag = useRef<Drag | null>(null);
  const gestures = useRef<Gestures>({ onPreview, onDrag, onDragDropped, onClick });
  gestures.current = { onPreview, onDrag, onDragDropped, onClick };
  const [focusDate, setFocusDate] = useState(() => firstFocus(view));

  useEffect(() => setFocusDate(firstFocus(view)), [view.year]);

  useEffect(() => {
    const release = (): void => {
      const ended = drag.current;
      drag.current = null;
      if (ended === null) {
        return;
      }

      if (ended.moved) {
        gestures.current.onDrag(ended.anchor, ended.to);
      } else {
        gestures.current.onClick(ended.anchor);
      }
    };
    const drop = (): void => {
      if (drag.current !== null) {
        drag.current = null;
        gestures.current.onDragDropped();
      }
    };
    const escape = (event: KeyboardEvent): void => {
      if (event.key === 'Escape' && drag.current !== null) {
        event.preventDefault();
        drop();
      }
    };

    document.addEventListener('pointerup', release);
    document.addEventListener('pointercancel', drop);
    document.addEventListener('keydown', escape);
    window.addEventListener('blur', drop);
    return () => {
      document.removeEventListener('pointerup', release);
      document.removeEventListener('pointercancel', drop);
      document.removeEventListener('keydown', escape);
      window.removeEventListener('blur', drop);
    };
  }, []);

  const moveFocus = (date: string): void => {
    setFocusDate(date);
    grid.current?.querySelector<HTMLElement>(`[data-date="${date}"]`)?.focus();
  };

  const pointerDown = (event: PointerEvent): void => {
    const date = dateAt(event.target);
    if (event.button !== 0 || date === undefined) {
      return;
    }

    event.preventDefault();
    moveFocus(date);
    drag.current = { anchor: date, to: date, moved: false };
  };

  const pointerOver = (event: PointerEvent): void => {
    const current = drag.current;
    const date = dateAt(event.target);
    if (current === null || date === undefined || date === current.to) {
      return;
    }

    current.to = date;
    current.moved = true;
    gestures.current.onPreview(current.anchor, date);
  };

  const keyDown = (event: KeyboardEvent): void => {
    const date = dateAt(event.target);
    if (date === undefined) {
      return;
    }

    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      if (!event.repeat && drag.current === null) {
        gestures.current.onClick(date);
      }

      return;
    }

    const next = dayAfterKey(view, date, event.key);
    if (next !== undefined) {
      event.preventDefault();
      moveFocus(next);
    }
  };

  const markedDates = new Set(marked?.dates);
  const { language } = words;
  return (
    <div
      ref={grid}
      class="year-grid"
      data-layout={view.layout}
      data-layer={layer}
      aria-label={language.planner.grid(words.formats.year(view.year))}
      onPointerDown={pointerDown}
      onPointerOver={pointerOver}
      onKeyDown={keyDown}
    >
      {view.layout === 'rows' && <WeekdayHead weekdays={language.weekdays} />}
      {view.months.map((month) => (
        <div class="month" role="group" key={month.month} aria-label={language.months[month.month - 1]}>
          <div class="month-name" aria-hidden="true">
            {view.layout === 'columns' ? language.months[month.month - 1] : language.monthsShort[month.month - 1]}
          </div>
          {month.days.map((day) => (
            <DayCell
              key={day.day.date}
              day={day}
              words={words}
              layer={layer}
              focused={day.day.date === focusDate}
              marked={markedDates.has(day.day.date) ? marked?.mark : undefined}
            />
          ))}
        </div>
      ))}
    </div>
  );
}

/** Above the months in rows: the weekday of each day column, Monday to Sunday repeating, for the eye only. */
function WeekdayHead({ weekdays }: { weekdays: readonly string[] }) {
  return (
    <div class="month weekday-head" aria-hidden="true">
      <div class="month-name" />
      {Array.from({ length: RowColumns }, (_, column) => (
        <span key={column} class="weekday-name" data-weekday={(column % 7) + 1}>
          {weekdays[column % 7]}
        </span>
      ))}
    </div>
  );
}
