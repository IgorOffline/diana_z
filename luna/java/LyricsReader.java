package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Syllable;
import org.antlr.v4.runtime.Token;

/**
 * Puts the syllables of \addlyrics under the notes of a staff: one under each note, but none under
 * a note that a tie or a slur holds on from the one before it, which is sung to the same syllable
 */
final class LyricsReader {
  private static final String EXAMPLE = ", as in Twin -- kle or Ah __";

  /** Adds the syllables of each verse to the marks of the events that they are sung to */
  static void add(List<LunaParser.LyricsContext> verses, List<Event> events) {
    List<Integer> sung = sungNotes(events);
    for (int verse = 0; verse < verses.size(); verse++) {
      addVerse(verse, verses.get(verse), events, sung);
    }
  }

  /**
   * The places of the notes that get a syllable: not those of the voices in << >>, nor those in a
   * slur after its first note, nor those that a tie comes into
   */
  private static List<Integer> sungNotes(List<Event> events) {
    List<Integer> sung = new ArrayList<Integer>();
    boolean isInSlur = false;
    boolean isTiedIn = false;
    for (int i = 0; i < events.size(); i++) {
      Event event = events.get(i);
      if (!(event instanceof Note)) {
        isTiedIn = false;
        continue;
      }
      if (!isInSlur && !isTiedIn && !event.isInVoices) {
        sung.add(i);
      }
      if (event.marks.endsSlur) {
        isInSlur = false;
      }
      if (event.marks.startsSlur) {
        isInSlur = true;
      }
      isTiedIn = event.marks.isTied;
    }
    return sung;
  }

  private static void addVerse(
      int verse, LunaParser.LyricsContext lyrics, List<Event> events, List<Integer> sung) {
    // The place of the note of each syllable, and of each _, in the order they are written
    List<Integer> places = new ArrayList<Integer>();
    List<Syllable> syllables = new ArrayList<Syllable>();
    Syllable last = null;
    Token lastLine = null;
    for (LunaParser.SyllableContext syllable : lyrics.syllable()) {
      Token token = syllable.start;
      if (syllable.HYPHEN() != null || syllable.EXTENDER() != null) {
        if (last == null || lastLine != null) {
          throw CompileError.at(
              token, "a " + token.getText() + " comes after a syllable" + EXAMPLE);
        }
        last.end = syllable.HYPHEN() != null ? "Hyphen" : "Extender";
        lastLine = token;
        continue;
      }
      if (places.size() == sung.size()) {
        throw CompileError.at(
            token,
            "the staff has no note left for this syllable: each one is sung to a note, but not to a"
                + " rest, nor to a note that a tie or slur holds on");
      }
      places.add(sung.get(places.size()));
      lastLine = null;
      if (syllable.LYRICS_SKIP() != null) {
        syllables.add(null);
        if (last != null && "Hyphen".equals(last.end)) {
          throw CompileError.at(token, "a -- goes between two syllables, not before a _");
        }
        continue;
      }
      last = new Syllable(verse, text(syllable));
      syllables.add(last);
    }
    if (lastLine != null && lastLine.getText().equals("--")) {
      throw CompileError.at(lastLine, "a -- goes between two syllables: one must come after it");
    }
    for (int i = 0; i < places.size(); i++) {
      Syllable syllable = syllables.get(i);
      if (syllable == null) {
        continue;
      }
      int place = places.get(i);
      events.get(place).marks.syllables.add(syllable);
      if ("Extender".equals(syllable.end) && !hold(verse, events, place, sung, places, syllables)) {
        // As nothing holds it on, there is no line to draw
        syllable.end = "Plain";
      }
    }
  }

  /**
   * Marks the notes after the one at `place` that its syllable is held over: those that are sung to
   * no syllable of their own, or to a _; returns whether there is one
   */
  private static boolean hold(
      int verse,
      List<Event> events,
      int place,
      List<Integer> sung,
      List<Integer> places,
      List<Syllable> syllables) {
    boolean isHeld = false;
    for (int i = place + 1; i < events.size(); i++) {
      Event event = events.get(i);
      if (!(event instanceof Note) || event.isInVoices) {
        break;
      }
      // A note that the verse has no syllable for, as it ended before it, ends the line too
      int written = places.indexOf(i);
      boolean isSkip = written >= 0 && syllables.get(written) == null;
      if (written >= 0 && !isSkip || written < 0 && sung.contains(i)) {
        break;
      }
      event.marks.heldVerses.add(verse);
      isHeld = true;
    }
    return isHeld;
  }

  /** "a_b" is a b, and quotes keep what is between them */
  private static String text(LunaParser.SyllableContext syllable) {
    if (syllable.STRING() != null) {
      return SymbolReader.words(syllable.STRING().getSymbol());
    }
    return syllable.getText().replace('_', ' ');
  }
}
