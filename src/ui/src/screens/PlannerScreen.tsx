import type { RefObject } from 'preact';
import { useEffect, useRef, useState } from 'preact/hooks';
import { ask, refusalCodeOf } from '../bridge/client';
import type { EditView, Layer, Part, PreviewView, RefusalCode, RestoreRequest, SuggestionView, YearLayout } from '../bridge/contract';
import { useWords, type Words } from '../locale/context';
import { CalendarFile } from './CalendarFile';
import { CountsBar } from './CountsBar';
import { LoadLine } from './LoadLine';
import { MyYear } from './MyYear';
import { Pending } from './Notice';
import { keyOf, Suggestions, type SuggestionKey } from './Suggestions';
import { usePlanner, type Changed } from './usePlanner';
import { markedByPreview, markedBySuggestion, YearGrid, type Marked } from './YearGrid';

/** How long the message after a change stays, unless the pointer or the focus rests on it. */
const ToastShown = 8_000;

interface Toast {
  readonly text: string;
  readonly refused: boolean;
  /** The request that reverses the change the message names; null where there is nothing to undo. */
  readonly reverse: RestoreRequest | null;
}

/** The message after an edit sent in the given layer: the layer tells a removed booking from a removed Brückentag. */
function editText(edit: EditView, words: Words, layer: Layer): string {
  const { planner } = words.language;
  const { entry } = planner;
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
      return layer === 'employerDays'
        ? entry.edits.removed(words.dates(from, to), from.date === to.date)
        : planner.edits.removed(words.dates(from, to), days);
    case 'bookedWhole':
      return planner.edits.bookedWhole(formats.date(from));
    case 'bookedHalf':
      return planner.edits.bookedHalf(formats.date(from));
    case 'ticked':
      return planner.edits.ticked(edit.holiday ?? words.language.empty, formats.date(from));
    case 'unticked':
      return planner.edits.unticked(edit.holiday ?? words.language.empty, formats.date(from));
    case 'set':
      return entry.edits.set(words.dates(from, to));
    case 'setWhole':
      return entry.edits.setWhole(formats.date(from));
    case 'setHalf':
      return entry.edits.setHalf(formats.date(from));
    case 'nothing':
      return '';
  }
}

/**
 * The «Ferien» screen: the year with its counts always in view, the year switch, the layout, «Mein Jahr», the load state
 * of the public holidays, the year grid and its legend, and a message after each change with the way to undo the last.
 * «Brückentage eintragen» turns every gesture on the grid to the Brückentage until «Fertig» or Escape ends it; meanwhile
 * nothing is booked from «Vorschläge». A suggestion pointed at marks in the year what booking it would book, unless a
 * drag is under way; one the host no longer offers is refused, and the year is asked for again.
 * Only the request that reverses the last change is kept; a saved «Mein Jahr», a reload, another year, or the start or
 * end of «Brückentage eintragen» drops it.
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
  const [entering, setEntering] = useState(false);
  const [pointed, setPointed] = useState<SuggestionKey | null>(null);
  const drag = useRef(0);
  const previewsSent = useRef(0);
  const previewShown = useRef(0);
  const entryStart = useRef<HTMLButtonElement>(null);
  const entryDone = useRef<HTMLButtonElement>(null);
  const entryShown = useRef(false);
  const layerNow = useRef<Layer>('bookings');

  useEffect(() => {
    if (!entering) {
      return undefined;
    }

    // On the window, so the grid's own Escape — dropping a drag under way — goes first and is not also taken as «Fertig».
    const escape = (event: KeyboardEvent): void => {
      if (event.key === 'Escape' && !event.defaultPrevented) {
        event.preventDefault();
        setEntering(false);
      }
    };
    window.addEventListener('keydown', escape);
    return () => window.removeEventListener('keydown', escape);
  }, [entering]);

  useEffect(() => {
    if (entering === entryShown.current) {
      return;
    }

    // The undo on offer is always of a change in the gestures' current layer, so a booking is never undone while the
    // mode is on, nor a Brückentag after it.
    entryShown.current = entering;
    drag.current++;
    setPreview(null);
    setToast(null);
    if (entering) {
      entryDone.current?.focus();
    } else {
      entryStart.current?.focus();
    }
  }, [entering]);

  const { planned } = planner;
  if (planned.kind !== 'answered') {
    return <Pending answer={planned} />;
  }

  const view = planned.view;
  const layer: Layer = entering ? 'employerDays' : 'bookings';
  layerNow.current = layer;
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

  const edited = (answer: Changed<EditView>, sentIn: Layer): void => {
    if (answer === null) {
      return;
    }

    setRevision((value) => value + 1);
    if (typeof answer === 'string') {
      refused(answer);
    } else if (answer.outcome !== 'nothing' && sentIn === layerNow.current) {
      setToast({ text: editText(answer, words, sentIn), refused: false, reverse: answer.reverse });
    }
  };

  const sendEdit = (send: () => Promise<EditView>, sentIn: Layer = 'bookings'): void => {
    planner.change(send, (answer) => answer.year).then((answer) => edited(answer, sentIn));
  };

  const previewTo = (anchor: string, to: string): void => {
    const current = drag.current;
    const sent = ++previewsSent.current;
    ask('planner.preview', { year: view.year, anchor, to, layer }).then(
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

  const bookSuggestion = (suggestion: SuggestionView): void => {
    endDrag();
    const request = { year: view.year, from: suggestion.from.date, to: suggestion.to.date };
    planner.change(() => ask('planner.suggestion.book', request), (answer) => answer.year).then((answer) => {
      edited(answer, 'bookings');
      if (answer === 'suggestionGone') {
        planner.refresh();
      }
    });
  };

  const pointedSuggestion = pointed === null ? undefined : view.suggestions.find((suggestion) => keyOf(suggestion) === pointed);
  const marked: Marked | null =
    preview !== null ? markedByPreview(preview) : pointedSuggestion !== undefined ? markedBySuggestion(pointedSuggestion) : null;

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
        <div class="plan-head">
          <LoadLine load={view.load} />
          {entering ? (
            <EntryBanner preview={preview} done={entryDone} onDone={() => setEntering(false)} />
          ) : (
            <button type="button" class="quiet entry-start" ref={entryStart} onClick={() => setEntering(true)}>
              {language.planner.entry.start}
            </button>
          )}
          <CalendarFile year={view.year} />
        </div>
        <Suggestions suggestions={view.suggestions} bookable={!entering} onPoint={setPointed} onBook={bookSuggestion} />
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
          layer={layer}
          marked={marked}
          onPreview={previewTo}
          onDrag={(anchor, to) => {
            endDrag();
            sendEdit(() => ask('planner.drag', { year: view.year, anchor, to, layer }), layer);
          }}
          onDragDropped={endDrag}
          onClick={(date) => {
            endDrag();
            sendEdit(() => ask('planner.click', { year: view.year, date, layer }), layer);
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
      <li class="employer-day">{legend.employerDay}</li>
      <li class="offered">{legend.offered}</li>
      <li class="free-day">{legend.freeDay}</li>
      <li class="weekend">{legend.weekend}</li>
      <li class="tip">{legend.tip}</li>
    </ul>
  );
}

interface EntryBannerProps {
  /** The latest preview of the drag under way, or null. */
  readonly preview: PreviewView | null;
  readonly done: RefObject<HTMLButtonElement>;
  readonly onDone: () => void;
}

/** While «Brückentage eintragen» is on: what a click and a drag do, the Brückentage the drag under way changes, and «Fertig». */
function EntryBanner({ preview, done, onDone }: EntryBannerProps) {
  const words = useWords();
  const { entry } = words.language.planner;
  return (
    <div class="entry-banner" role="region" aria-labelledby="entry-heading">
      <strong id="entry-heading">{entry.heading}</strong>
      <span id="entry-instruction" class="entry-instruction">
        {entry.instruction}
      </span>
      <span class="entry-live" role="status">
        {preview !== null &&
          entry.live(words.dates(preview.from, preview.to), preview.employerDays.length, preview.mode === 'erase')}
      </span>
      <button
        type="button"
        class="primary entry-done"
        ref={done}
        title={entry.doneHint}
        aria-describedby="entry-instruction"
        aria-keyshortcuts="Escape"
        onClick={onDone}
      >
        {entry.done}
      </button>
    </div>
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
