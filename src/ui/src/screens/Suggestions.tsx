import { useEffect, useRef, useState } from 'preact/hooks';
import type { SuggestionView } from '../bridge/contract';
import { useWords } from '../locale/context';

/** A suggestion by its first and last date — what the host books it by. */
export type SuggestionKey = string;

export function keyOf(suggestion: SuggestionView): SuggestionKey {
  return `${suggestion.from.date}/${suggestion.to.date}`;
}

interface SuggestionsProps {
  /** The year's suggestions, best first, as the host sent them. */
  readonly suggestions: readonly SuggestionView[];
  /** False while «Brückentage eintragen» is on: nothing is booked from the list then. */
  readonly bookable: boolean;
  /** The suggestion under the pointer, else the one the keyboard focused, else null. */
  readonly onPoint: (key: SuggestionKey | null) => void;
  readonly onBook: (suggestion: SuggestionView) => void;
}

/**
 * «Vorschläge»: each stretch the host suggests with its dates, its days off and its cost, in the host's order. Pointing at
 * one, or reaching it with the keyboard, shows it in the year; a click or Enter books it. When the booked suggestion leaves
 * the list and takes the focus with it, the focus moves to the list's first suggestion.
 */
export function Suggestions({ suggestions, bookable, onPoint, onBook }: SuggestionsProps) {
  const words = useWords();
  const texts = words.language.planner.suggestions;
  const list = useRef<HTMLUListElement>(null);
  const [hovered, setHovered] = useState<SuggestionKey | null>(null);
  const [focused, setFocused] = useState<SuggestionKey | null>(null);
  const keepFocus = useRef(false);
  const point = useRef(onPoint);
  point.current = onPoint;

  const pointed = bookable ? (hovered ?? focused) : null;
  useEffect(() => point.current(pointed), [pointed]);

  useEffect(() => {
    if (!keepFocus.current) {
      return;
    }

    keepFocus.current = false;
    const lost = document.activeElement === null || document.activeElement === document.body;
    if (lost) {
      list.current?.querySelector<HTMLButtonElement>('button:not(:disabled)')?.focus();
    }
  }, [suggestions]);

  const book = (suggestion: SuggestionView): void => {
    setHovered(null);
    setFocused(null);
    keepFocus.current = true;
    onBook(suggestion);
  };

  return (
    <section class="suggestions" aria-labelledby="suggestions-heading">
      <h2 id="suggestions-heading">{texts.heading}</h2>
      {suggestions.length === 0 ? (
        <p class="suggestions-note">{texts.none}</p>
      ) : (
        <ul ref={list}>
          {suggestions.map((suggestion) => {
            const key = keyOf(suggestion);
            const span = words.dates(suggestion.from, suggestion.to);
            const offer = texts.offer(suggestion.daysOff, words.formats.halfDaysAmount(suggestion.cost), suggestion.cost);
            return (
              <li key={key}>
                <button
                  type="button"
                  class="suggestion"
                  disabled={!bookable}
                  title={texts.title(span, offer)}
                  aria-label={texts.title(span, offer)}
                  data-pointed={key === pointed || undefined}
                  onPointerEnter={() => setHovered(key)}
                  onPointerLeave={() => setHovered((current) => (current === key ? null : current))}
                  onFocus={(event) => setFocused(event.currentTarget.matches(':focus-visible') ? key : null)}
                  onBlur={() => setFocused((current) => (current === key ? null : current))}
                  onClick={() => book(suggestion)}
                >
                  <span class="suggestion-dates">{span}</span>
                  <span class="suggestion-offer">{offer}</span>
                </button>
              </li>
            );
          })}
        </ul>
      )}
      {!bookable && suggestions.length > 0 && <p class="suggestions-note">{texts.entering}</p>}
    </section>
  );
}
