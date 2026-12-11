import type { JSX } from 'preact';
import { useEffect, useRef } from 'preact/hooks';
import type { CalendarDay, Clock, DayMark, DayRow, Segment, SegmentKind, TodayView, WeekView } from '../bridge/contract';
import { useAnswer } from '../bridge/useAnswer';
import { useWords, type Words } from '../locale/context';
import { Pending } from './Notice';

interface HourMark {
  readonly at: number;
  /** The labels a narrowing timeline keeps: every third hour's, then every sixth's, then every twelfth's. */
  readonly every: 3 | 6 | 12;
}

/** Where hour marks may sit, in minutes after midnight; those on the clock are shown. The clock always ends at 24:00. */
const HourMarks: readonly HourMark[] = [
  { at: 0, every: 12 },
  { at: 180, every: 3 },
  { at: 360, every: 6 },
  { at: 540, every: 3 },
  { at: 720, every: 12 },
  { at: 900, every: 3 },
  { at: 1080, every: 6 },
  { at: 1260, every: 3 },
  { at: 1440, every: 12 },
];

/** The kinds in the order their keys name them. */
const KindOrder: readonly SegmentKind[] = ['work', 'lunch', 'eveningPause', 'eveningUse'];

/** The day view's class of each kind, so every timeline draws a kind alike, in every theme. */
const KindClass: Readonly<Record<SegmentKind, string>> = {
  work: 'work',
  lunch: 'pause-lunch',
  eveningPause: 'pause-evening',
  eveningUse: 'evening-use',
};

type ShowWeek = (monday: string | null) => void;

interface WeekScreenProps {
  /** The week's Monday as yyyy-MM-dd, or none for the current week. */
  readonly monday: string | null;
  readonly tick: number;
  readonly onShowWeek: ShowWeek;
  readonly onOpenDay: (date: string) => void;
}

/**
 * Today running on top, and below it Monday to Sunday as timelines on one clock with start – end, the lunch pause, the
 * amount deducted, the total and the marks of what counts on each day, the week total, and the way to the weeks around
 * it — by the step controls and by ← and →. The shown week stays in view until the next one arrives.
 */
export function WeekScreen({ monday, tick, onShowWeek, onOpenDay }: WeekScreenProps) {
  const words = useWords();
  const { language, formats } = words;
  const answer = useAnswer('week.get', { monday }, monday ?? 'current', tick, true);
  useWeekKeys(answer.kind === 'answered' ? answer.result : null, onShowWeek);
  if (answer.kind !== 'answered') {
    return <Pending answer={answer} />;
  }

  const week = answer.result;
  const first = week.days[0];
  const last = week.days[week.days.length - 1];
  const heading =
    first && last ? language.week.heading(formats.week(week.week), words.day(first.day), words.day(last.day)) : '';
  return (
    <div class="week-screen" style={clockStyle(week.clock)}>
      <TodayCard today={week.today} clock={week.clock} />
      <section class="week" aria-labelledby="week-heading">
        <header class="week-head">
          <StepButton
            step="previous"
            target={week.previous}
            text={language.week.previous}
            hint={language.week.previousHint}
            shortcut="ArrowLeft"
            onShowWeek={onShowWeek}
          />
          <h1 id="week-heading">{heading}</h1>
          <button
            type="button"
            class="this-week"
            data-step="current"
            aria-disabled={week.next === null}
            onClick={() => week.next && onShowWeek(null)}
          >
            {language.week.thisWeek}
          </button>
          <StepButton
            step="next"
            target={week.next}
            text={language.week.next}
            hint={language.week.nextHint}
            shortcut="ArrowRight"
            onShowWeek={onShowWeek}
          />
        </header>
        <ol class="days">
          {week.days.map((row) => (
            <li key={row.day.weekday}>
              <WeekRow row={row} onOpen={() => onOpenDay(row.day.date)} />
            </li>
          ))}
        </ol>
        <div class="week-axis" aria-hidden="true">
          <span />
          <Hours clock={week.clock} />
        </div>
        <WeekKey week={week} />
        <p class="week-total">{language.week.total(formats.duration(week.total))}</p>
      </section>
    </div>
  );
}

/** ← and → ask for the week the shown answer names before or after it, wherever the focus is; nothing where it names none. */
function useWeekKeys(week: WeekView | null, onShowWeek: ShowWeek): void {
  const latest = useRef({ week, onShowWeek });
  latest.current = { week, onShowWeek };

  useEffect(() => {
    const step = (event: KeyboardEvent): void => {
      if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') {
        return;
      }

      if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey || typing(event)) {
        return;
      }

      event.preventDefault();
      const { week: shown, onShowWeek: show } = latest.current;
      const target = event.key === 'ArrowLeft' ? shown?.previous : shown?.next;
      if (target) {
        show(target.date);
      }
    };

    document.addEventListener('keydown', step);
    return () => document.removeEventListener('keydown', step);
  }, []);
}

function typing(event: KeyboardEvent): boolean {
  const target = event.target;
  return (
    target instanceof HTMLInputElement ||
    target instanceof HTMLTextAreaElement ||
    target instanceof HTMLSelectElement ||
    (target instanceof HTMLElement && target.isContentEditable)
  );
}

interface StepButtonProps {
  readonly step: 'previous' | 'next';
  readonly target: CalendarDay | null;
  readonly text: string;
  readonly hint: string;
  readonly shortcut: string;
  readonly onShowWeek: ShowWeek;
}

/** A step to a week; where there is none it stays focusable and does nothing, so the focus never jumps away. */
function StepButton({ step, target, text, hint, shortcut, onShowWeek }: StepButtonProps) {
  return (
    <button
      type="button"
      class="step"
      data-step={step}
      aria-disabled={target === null}
      aria-keyshortcuts={shortcut}
      title={hint}
      aria-label={hint}
      onClick={() => target && onShowWeek(target.date)}
    >
      {text}
    </button>
  );
}

function TodayCard({ today, clock }: { today: TodayView; clock: Clock }) {
  const words = useWords();
  const { language, formats } = words;
  const { row, now } = today;
  const running = row.segments.find((segment) => segment.running);
  const nowAt = running ? running.end : now.minutes;
  return (
    <section class="today-card" aria-labelledby="today-heading" data-date={row.day.date}>
      <div class="clock-row">
        <div class="today-label">
          <h2 id="today-heading">{language.today.heading}</h2>
          <span class="today-date">{words.day(row.day)}</span>
        </div>
        <div class="today-line">
          <div class="track-wrap">
            <Track row={row} big />
            <span class="now" data-at={nowAt} style={{ '--at': String(nowAt) }}>
              <span class="now-label">{language.today.nowAt(formats.time(nowAt))}</span>
            </span>
          </div>
          <Hours clock={clock} />
          <TodayKey row={row} />
        </div>
        <div class="today-figures">
          <p class="today-total">
            <strong>{formats.duration(row.total)}</strong> {language.today.soFar}
          </p>
          <p class="today-facts">
            <span class="today-span">{todaySpan(row, words)}</span>
            <span class="today-pause">{language.week.pause(formats.duration(row.break))}</span>
          </p>
        </div>
      </div>
    </section>
  );
}

/** «seit 07:57» while the day runs; its start and end like a finished day once an evening pause has ended it. */
function todaySpan(row: DayRow, words: Words): string {
  const { language, formats } = words;
  if (row.start === null) {
    return language.empty;
  }

  return endedByEveningPause(row) && row.end !== null
    ? language.span(formats.time(row.start), formats.time(row.end))
    : language.today.since(formats.time(row.start));
}

function endedByEveningPause(row: DayRow): boolean {
  return row.segments.some((segment) => segment.kind === 'eveningPause');
}

/** Each kind on today's timeline with its spans, the running one ending «jetzt»: the timeline in words. */
function TodayKey({ row }: { row: DayRow }) {
  const { language, formats } = useWords();
  const spanOf = (segment: Segment): string =>
    language.span(formats.time(segment.start), segment.running ? language.today.now : formats.time(segment.end));
  const entries = KindOrder.map((kind) => ({
    kind,
    times: row.segments.filter((segment) => segment.kind === kind).map(spanOf),
  })).filter((entry) => entry.times.length > 0);
  if (entries.length === 0) {
    return null;
  }

  return (
    <ul class="legend today-key">
      {entries.map((entry) => (
        <li key={entry.kind} class={`legend-${KindClass[entry.kind]}`} data-kind={entry.kind}>
          {language.day.legendEntry(language.segments[entry.kind], entry.times)}
        </li>
      ))}
    </ul>
  );
}

/** The kinds the week's timelines draw, each with its look. */
function WeekKey({ week }: { week: WeekView }) {
  const { language } = useWords();
  const drawn = KindOrder.filter((kind) =>
    week.days.some((row) => row.place !== 'ahead' && row.segments.some((segment) => segment.kind === kind)),
  );
  if (drawn.length === 0) {
    return null;
  }

  return (
    <ul class="legend week-key" aria-label={language.week.key}>
      {drawn.map((kind) => (
        <li key={kind} class={`legend-${KindClass[kind]}`} data-kind={kind}>
          {language.segments[kind]}
        </li>
      ))}
    </ul>
  );
}

function WeekRow({ row, onOpen }: { row: DayRow; onOpen: () => void }) {
  const words = useWords();
  const { language, formats } = words;
  const ahead = row.place === 'ahead';
  const used = row.start !== null && row.end !== null;
  const label = words.day(row.day);
  return (
    <button
      type="button"
      class="day-row"
      data-date={row.day.date}
      data-place={row.place}
      data-used={used}
      aria-current={row.place === 'today' ? 'date' : undefined}
      title={language.week.openDay(label)}
      onClick={onOpen}
    >
      <span class="cell day-label">{label}</span>
      <span class="cell line">{!ahead && <Track row={row} />}</span>
      <span class="facts">
        <span class="cell span">{ahead ? '' : rowSpan(row, words)}</span>
        <span class="cell pause">{ahead ? '' : <LunchCell row={row} />}</span>
      </span>
      <span class="cell total">{ahead ? '' : formats.duration(row.total)}</span>
      <span class="cell mark">
        {row.marks.map((mark) => (
          <span key={mark.kind} class="day-mark" data-kind={mark.kind}>
            {markText(mark, words)}
          </span>
        ))}
        {row.rebuilt && (
          <span class="rebuilt" title={language.week.rebuiltHint}>
            {language.week.rebuilt}
          </span>
        )}
      </span>
    </button>
  );
}

/** Start – end, or start – «läuft» for today until an evening pause has ended it. */
function rowSpan(row: DayRow, words: Words): string {
  const { language, formats } = words;
  if (row.start === null || row.end === null) {
    return language.empty;
  }

  const end = row.place === 'today' && !endedByEveningPause(row) ? language.week.running : formats.time(row.end);
  return language.span(formats.time(row.start), end);
}

/** The lunch pause from – to where there was one, the amount deducted, and «Mindestpause» where the minimum was more. */
function LunchCell({ row }: { row: DayRow }) {
  const words = useWords();
  const { language, formats } = words;
  if (row.start === null) {
    return <>{language.empty}</>;
  }

  const { pause, deducted, basis } = row.lunch;
  return (
    <>
      {pause !== null && <span class="lunch-span">{words.span(pause)}</span>}
      <span class="deducted">{formats.duration(deducted)}</span>
      {basis === 'tierMinimum' && <span class="minimum">{language.week.minimum}</span>}
    </>
  );
}

/** A day's segments on the screen's clock; the stylesheet turns the minutes into positions. */
function Track({ row, big = false }: { row: DayRow; big?: boolean }) {
  const { language, formats } = useWords();
  return (
    <span class="track clocked" data-size={big ? 'big' : undefined}>
      {row.segments.map((segment) => (
        <span
          key={`${segment.kind}-${segment.start}`}
          class={`segment ${KindClass[segment.kind]}`}
          data-kind={segment.kind}
          data-start={segment.start}
          data-end={segment.end}
          data-running={segment.running || undefined}
          style={{ '--from': String(segment.start), '--to': String(segment.end) }}
          title={`${language.segments[segment.kind]} ${language.span(formats.time(segment.start), segment.running ? language.today.now : formats.time(segment.end))}`}
        />
      ))}
    </span>
  );
}

function Hours({ clock }: { clock: Clock }) {
  const { formats } = useWords();
  const shown = HourMarks.filter(({ at }) => at >= clock.from && at <= clock.to);
  return (
    <span class="hours clocked" data-from={clock.from} aria-hidden="true">
      {shown.map(({ at, every }) => (
        <span
          key={at}
          data-edge={at === clock.from ? 'from' : at === clock.to ? 'to' : undefined}
          data-every={every}
          style={{ '--at': String(at) }}
        >
          {formats.time(at)}
        </span>
      ))}
    </span>
  );
}

function clockStyle(clock: Clock): JSX.CSSProperties {
  return { '--clock-from': String(clock.from), '--clock-to': String(clock.to) };
}

function markText(mark: DayMark, words: Words): string {
  const { marks } = words.language;
  switch (mark.kind) {
    case 'booked':
      return marks.booked;
    case 'halfBooked':
      return marks.halfBooked;
    case 'publicHoliday':
      return marks.publicHoliday(mark.names);
    case 'halfPublicHoliday':
      return marks.halfPublicHoliday(mark.names);
    case 'employerDay':
      return marks.employerDay;
    case 'halfEmployerDay':
      return marks.halfEmployerDay;
    case 'freeWeekday':
      return marks.freeWeekday;
  }
}
