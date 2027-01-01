package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Event;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;

/** The voice that sings a verse, and the events that its syllables are written at */
final class Singer {
  final List<Event> events = new ArrayList<Event>();

  /** How many ticks after the start of the music each of them starts */
  final List<Integer> positions = new ArrayList<Integer>();

  /**
   * What gets the syllable of each of them: the same event, or a silence in place of it until
   * `moveTo` when the lyrics are at another staff
   */
  final List<Event> shownAt = new ArrayList<Event>();

  /** Whether these are all of one \new Voice next to others, so that all in it are sung */
  final boolean isOneOfSeveral;

  private Singer(boolean isOneOfSeveral) {
    this.isOneOfSeveral = isOneOfSeveral;
  }

  static Singer first(List<Event> staff, boolean isOneOfSeveral) {
    Singer singer = new Singer(isOneOfSeveral);
    singer.addAll(staff, 0);
    return singer;
  }

  /** One of the other voices, by its place, which may be cut into parts at repeat signs */
  static Singer other(List<Event> staff, int place) {
    Singer singer = new Singer(true);
    int position = 0;
    for (Event event : staff) {
      if (!event.changes.otherVoices.isEmpty()) {
        singer.addAll(event.changes.otherVoices.get(place - 1), position);
      }
      position += event.ticks();
    }
    return singer;
  }

  /** The voice with this name in << { } \new Voice = "alto" { } >> inside the music of a staff */
  static Singer named(List<Event> staff, String name) {
    Singer singer = new Singer(true);
    singer.addNamed(staff, name, 0);
    return singer;
  }

  private void addAll(List<Event> voice, int start) {
    int position = start;
    for (Event event : voice) {
      add(event, position);
      position += event.ticks();
    }
  }

  private void addNamed(List<Event> voice, String name, int start) {
    int position = start;
    for (Event event : voice) {
      if (event.voiceName.equals(Optional.of(name))) {
        add(event, position);
      }
      for (List<Event> other : event.changes.otherVoices) {
        addNamed(other, name, position);
      }
      position += event.ticks();
    }
  }

  private void add(Event event, int position) {
    events.add(event);
    positions.add(position);
    shownAt.add(event);
  }

  /** For lyrics that are at another staff */
  void useSilences() {
    for (int i = 0; i < shownAt.size(); i++) {
      shownAt.set(i, silence());
    }
  }

  /**
   * Puts what the silences got at the same time in the events of another staff
   *
   * @param lyrics for the error when that staff ends too early
   */
  void moveTo(List<Event> staff, int verse, ParserRuleContext lyrics) {
    int lastPosition = 0;
    for (int i = 0; i < shownAt.size(); i++) {
      Event silence = shownAt.get(i);
      boolean isHeld = !silence.heldVerses.isEmpty();
      if (silence.syllables.isEmpty() && silence.verseNumbers.isEmpty() && !isHeld) {
        continue;
      }
      int position = positions.get(i);
      if (isHeld) {
        holdBetween(staff, verse, lastPosition, position);
      }
      Optional<Event> found = at(staff, position);
      if (!found.isPresent()) {
        throw CompileError.at(
            lyrics,
            "the staff that these lyrics are at ends before they do: fill it up with rests, or with"
                + " s for silence");
      }
      found.get().syllables.addAll(silence.syllables);
      found.get().verseNumbers.addAll(silence.verseNumbers);
      found.get().heldVerses.addAll(silence.heldVerses);
      lastPosition = position;
    }
  }

  /** The line of a held syllable goes on under all that starts between these two */
  private static void holdBetween(List<Event> staff, int verse, int from, int to) {
    int position = 0;
    for (Event event : staff) {
      if (position > from && position < to) {
        event.heldVerses.add(verse);
      }
      position += event.ticks();
    }
  }

  /** The event that starts here, or what comes here while one goes on; empty after the last one */
  private static Optional<Event> at(List<Event> staff, int position) {
    int start = 0;
    for (Event event : staff) {
      if (position == start) {
        return Optional.of(event);
      }
      if (position < start + event.ticks()) {
        return Optional.of(later(event, position - start));
      }
      start += event.ticks();
    }
    return Optional.empty();
  }

  /** The silence with what is sung so many ticks after the start of this event */
  static Event later(Event event, int ticks) {
    if (!event.sungLater.containsKey(ticks)) {
      event.sungLater.put(ticks, silence());
    }
    return event.sungLater.get(ticks);
  }

  private static Skip silence() {
    return new Skip(new Length("Quarter", 0), new MarkGroup());
  }
}
