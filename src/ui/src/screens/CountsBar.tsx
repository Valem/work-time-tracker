import type { PreviewView, YearCounts, YearLayout, YearView } from '../bridge/contract';
import { useWords } from '../locale/context';

export interface CountsBarProps {
  readonly view: YearView;
  readonly preview: PreviewView | null;
  readonly myYearOpen: boolean;
  readonly onYear: (year: number | null) => void;
  readonly onLayout: (layout: YearLayout) => void;
  readonly onMyYear: () => void;
}

/** The year switch, yearly, taken, planned and left with their meter, the live change while dragging, the layout and «Mein Jahr». */
export function CountsBar({ view, preview, myYearOpen, onYear, onLayout, onMyYear }: CountsBarProps) {
  const words = useWords();
  const { language, formats } = words;
  const { planner } = language;
  const counts: YearCounts = view.counts;
  return (
    <header class="counts-bar">
      <div class="year-switch">
        <button
          type="button"
          class="step"
          disabled={view.previous === null}
          title={view.previous === null ? undefined : planner.previousYear(formats.year(view.previous))}
          aria-label={view.previous === null ? undefined : planner.previousYear(formats.year(view.previous))}
          onClick={() => onYear(view.previous)}
        >
          {language.week.previous}
        </button>
        <h1 id="planner-year">{formats.year(view.year)}</h1>
        <button
          type="button"
          class="step"
          disabled={view.next === null}
          title={view.next === null ? undefined : planner.nextYear(formats.year(view.next))}
          aria-label={view.next === null ? undefined : planner.nextYear(formats.year(view.next))}
          onClick={() => onYear(view.next)}
        >
          {language.week.next}
        </button>
      </div>
      <dl class="counts">
        <Figure label={planner.yearly} value={formats.halfDays(counts.yearly)} />
        <Figure label={planner.taken} value={formats.halfDays(counts.taken)} />
        <Figure label={planner.planned} value={formats.halfDays(counts.planned)} />
        <Figure label={planner.left} value={formats.halfDays(counts.left)} strong negative={counts.left < 0} />
      </dl>
      <div
        class="meter"
        role="img"
        aria-label={planner.meter(formats.halfDays(counts.taken), formats.halfDays(counts.planned), formats.halfDays(counts.yearly))}
      >
        <i class="taken" style={{ '--permille': String(counts.takenPermille) }} />
        <i class="planned" style={{ '--permille': String(counts.plannedPermille) }} />
      </div>
      <p class="live" role="status">
        {preview !== null &&
          planner.live(
            words.dates(preview.from, preview.to),
            formats.signedHalfDays(preview.change),
            formats.halfDays(preview.countsAfter.left),
          )}
      </p>
      <div class="tools">
        <div class="segmented" role="group" aria-label={planner.layout}>
          <button type="button" aria-pressed={view.layout === 'columns'} onClick={() => onLayout('columns')}>
            {planner.columns}
          </button>
          <button type="button" aria-pressed={view.layout === 'rows'} onClick={() => onLayout('rows')}>
            {planner.rows}
          </button>
        </div>
        <button type="button" class="quiet" aria-expanded={myYearOpen} onClick={onMyYear}>
          {planner.myYear}
        </button>
      </div>
    </header>
  );
}

function Figure({ label, value, strong = false, negative = false }: { label: string; value: string; strong?: boolean; negative?: boolean }) {
  return (
    <div class="count" data-strong={strong || undefined} data-negative={negative || undefined}>
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  );
}
