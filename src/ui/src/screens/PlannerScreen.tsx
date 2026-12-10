import { useEffect, useRef, useState } from 'preact/hooks';
import { ask, refusalCodeOf } from '../bridge/client';
import type { EditView, Part, PreviewView, RefusalCode, RestoreRequest, YearLayout } from '../bridge/contract';
import { useWords, type Words } from '../locale/context';
import { CountsBar } from './CountsBar';
import { LoadLine } from './LoadLine';
import { MyYear } from './MyYear';
import { Pending } from './Notice';
import { usePlanner, type Changed } from './usePlanner';
import { YearGrid } from './YearGrid';

/** How long the message after a change stays, unless the pointer or the focus rests on it. */
const ToastShown = 8_000;

interface Toast {
  readonly text: string;
  readonly refused: boolean;
  /** The request that reverses the change the message names; null where there is nothing to undo. */
  readonly reverse: RestoreRequest | null;
}

function editText(edit: EditView, words: Words): string {
  const { planner } = words.language;
  const { formats } = words;
  const days = planner.days(formats.halfDaysAmount(edit.change), edit.change);
  const from = edit.from;
  const to = edit.to ?? from;
  if (from === null || to === null) {
    return '';
  }

  switch (edit.outcome) {
    case 'booked':
      return planner.edits.booked(words.dates(from, to), days);
    case 'removed':
      return planner.edits.removed(words.dates(from, to), days);
    case 'bookedWhole':
      return planner.edits.bookedWhole(formats.date(from));
    case 'bookedHalf':
      return planner.edits.bookedHalf(formats.date(from));
    case 'ticked':
      return planner.edits.ticked(edit.holiday ?? words.language.empty, formats.date(from));
    case 'unticked':
      return planner.edits.unticked(edit.holiday ?? words.language.empty, formats.date(from));
    case 'set':
    case 'setWhole':
    case 'setHalf':
    case 'nothing':
      return '';
  }
}

/**
 * The «Ferien» screen: the year with its counts always in view, the year switch, the layout, «Mein Jahr», the load state
 * of the public holidays, the year grid and its legend, and a message after each change with the way to undo the last.
 * Only the request that reverses the last change is kept; a saved «Mein Jahr», a reload or another year drops it.
 */
export function PlannerScreen({ tick }: { tick: number }) {
  const words = useWords();
  const { language } = words;
  const [year, setYear] = useState<number | null>(null);
  const planner = usePlanner(year, tick);
  const [preview, setPreview] = useState<PreviewView | null>(null);
  const [toast, setToast] = useState<Toast | null>(null);
  const [myYearOpen, setMyYearOpen] = useState(false);
  const [revision, setRevision] = useState(0);
  const drag = useRef(0);
  const previewsSent = useRef(0);
  const previewShown = useRef(0);

  const { planned } = planner;
  if (planned.kind !== 'answered') {
    return <Pending answer={planned} />;
  }

  const view = planned.view;
  const endDrag = (): void => {
    drag.current++;
    setPreview(null);
  };

  const showYear = (other: number | null): void => {
    if (other !== null) {
      endDrag();
      setYear(other);
      setToast(null);
    }
  };

  const refused = (code: RefusalCode): void => setToast({ text: language.refusals[code], refused: true, reverse: null });

  const edited = (answer: Changed<EditView>): void => {
    if (answer === null) {
      return;
    }

    setRevision((value) => value + 1);
    if (typeof answer === 'string') {
      refused(answer);
    } else if (answer.outcome !== 'nothing') {
      setToast({ text: editText(answer, words), refused: false, reverse: answer.reverse });
    }
  };

  const sendEdit = (send: () => Promise<EditView>): void => {
    planner.change(send, (answer) => answer.year).then(edited);
  };

  const previewTo = (anchor: string, to: string): void => {
    const current = drag.current;
    const sent = ++previewsSent.current;
    ask('planner.preview', { year: view.year, anchor, to, layer: 'bookings' }).then(
      (answer) => {
        if (current === drag.current && sent > previewShown.current) {
          previewShown.current = sent;
          setPreview(answer);
        }
      },
      () => undefined,
    );
  };

  const undo = (reverse: RestoreRequest): void => {
    setToast(null);
    planner.change(() => ask('planner.restore', reverse), (answer) => answer).then((answer) => {
      if (answer === null) {
        return;
      }

      setRevision((value) => value + 1);
      if (typeof answer === 'string') {
        refused(answer);
      } else {
        setToast({ text: language.planner.undone, refused: false, reverse: null });
      }
    });
  };

  const tickHoliday = (date: string, share: Part, ticked: boolean): void =>
    sendEdit(() => ask('planner.tick', { year: view.year, date, share, ticked }));

  const changedOutside = (): void => {
    setToast(null);
    setRevision((value) => value + 1);
    planner.refresh();
  };

  const chooseLayout = (layout: YearLayout): void => {
    ask('planner.layout.save', { layout }).then(
      (answer) => planner.showLayout(answer.layout),
      (failure: unknown) => refused(refusalCodeOf(failure)),
    );
  };

  return (
    <section class="planner" aria-labelledby="planner-year">
      <CountsBar
        view={view}
        preview={preview}
        myYearOpen={myYearOpen}
        onYear={showYear}
        onLayout={chooseLayout}
        onMyYear={() => setMyYearOpen((open) => !open)}
      />
      <div class="planner-body">
        <LoadLine load={view.load} />
        {myYearOpen && (
          <MyYear
            year={view.year}
            revision={revision}
            load={view.load}
            onClose={() => setMyYearOpen(false)}
            onChanged={changedOutside}
            onTick={tickHoliday}
          />
        )}
        <YearGrid
          view={view}
          preview={preview}
          onPreview={previewTo}
          onDrag={(anchor, to) => {
            endDrag();
            sendEdit(() => ask('planner.drag', { year: view.year, anchor, to, layer: 'bookings' }));
          }}
          onDragDropped={endDrag}
          onClick={(date) => {
            endDrag();
            sendEdit(() => ask('planner.click', { year: view.year, date, layer: 'bookings' }));
          }}
        />
        <Legend words={words} />
      </div>
      {toast !== null && <ToastMessage toast={toast} onUndo={undo} onGone={() => setToast(null)} />}
    </section>
  );
}

function Legend({ words }: { words: Words }) {
  const { legend } = words.language.planner;
  return (
    <ul class="plan-legend">
      <li class="holiday">{legend.holiday}</li>
      <li class="half-holiday">{legend.halfHoliday}</li>
      <li class="public-holiday">{legend.publicHoliday}</li>
      <li class="offered">{legend.offered}</li>
      <li class="free-day">{legend.freeDay}</li>
      <li class="weekend">{legend.weekend}</li>
      <li class="tip">{legend.tip}</li>
    </ul>
  );
}

interface ToastProps {
  readonly toast: Toast;
  readonly onUndo: (reverse: RestoreRequest) => void;
  readonly onGone: () => void;
}

/** The message after a change, with «Rückgängig» for the last one; it goes after a while unless the pointer or focus rests on it. */
function ToastMessage({ toast, onUndo, onGone }: ToastProps) {
  const { language } = useWords();
  const [resting, setResting] = useState(false);
  const gone = useRef(onGone);
  gone.current = onGone;

  useEffect(() => {
    if (resting) {
      return undefined;
    }

    const timer = window.setTimeout(() => gone.current(), ToastShown);
    return () => window.clearTimeout(timer);
  }, [toast, resting]);

  return (
    <div
      class="toast"
      data-refused={toast.refused || undefined}
      role={toast.refused ? 'alert' : 'status'}
      onPointerEnter={() => setResting(true)}
      onPointerLeave={() => setResting(false)}
      onFocusIn={() => setResting(true)}
      onFocusOut={() => setResting(false)}
    >
      <span>{toast.text}</span>
      {toast.reverse !== null && (
        <button type="button" class="undo" onClick={() => toast.reverse !== null && onUndo(toast.reverse)}>
          {language.planner.undo}
        </button>
      )}
    </div>
  );
}
