import { useEffect, useRef, useState } from 'preact/hooks';
import { ask, refusalCodeOf } from '../bridge/client';
import type { CalendarView } from '../bridge/contract';
import { useWords, type Words } from '../locale/context';

interface Note {
  readonly text: string;
  readonly refused: boolean;
}

/** What the answer says to the person; a cancelled dialog says nothing. */
function noteOf(answer: CalendarView, year: number, words: Words): Note | null {
  const { calendarFile } = words.language.planner;
  const yearText = words.formats.year(year);
  switch (answer.outcome) {
    case 'saved':
      return { text: calendarFile.saved(answer.fileName ?? words.language.empty, answer.entries, yearText), refused: false };
    case 'empty':
      return { text: calendarFile.empty(yearText), refused: false };
    case 'cancelled':
      return null;
  }
}

/**
 * «Kalenderdatei»: asks the host to save the year's booked holidays as a calendar file. The page sends only the year; the
 * host builds the file, opens Windows' save dialog over the window — none for a year with nothing booked — and answers
 * with the file's name. The message after it stays until closed or another year is shown.
 */
export function CalendarFile({ year }: { year: number }) {
  const words = useWords();
  const { calendarFile } = words.language.planner;
  const [note, setNote] = useState<Note | null>(null);
  const [saving, setSaving] = useState(false);
  const shownYear = useRef(year);

  useEffect(() => {
    shownYear.current = year;
    setNote(null);
  }, [year]);

  const save = (): void => {
    setSaving(true);
    setNote(null);
    ask('planner.calendar.save', { year }).then(
      (answer) => {
        if (shownYear.current === year) {
          setNote(noteOf(answer, year, words));
        }
      },
      (failure: unknown) => {
        if (shownYear.current === year) {
          setNote({ text: words.language.refusals[refusalCodeOf(failure)], refused: true });
        }
      },
    ).finally(() => setSaving(false));
  };

  return (
    <div class="calendar-file">
      <button type="button" class="quiet" title={calendarFile.hint(words.formats.year(year))} disabled={saving} onClick={save}>
        {calendarFile.button}
      </button>
      <div class="calendar-note" role="status" data-refused={note?.refused || undefined}>
        {note !== null && (
          <>
            <span>{note.text}</span>
            <button type="button" class="calendar-note-close" onClick={() => setNote(null)}>
              {calendarFile.close}
            </button>
          </>
        )}
      </div>
    </div>
  );
}
