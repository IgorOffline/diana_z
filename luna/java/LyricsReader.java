package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.SlurPoint;
import luna.Music.Syllable;
import luna.Music.VerseNumber;
import org.antlr.v4.runtime.Token;

/**
 * Puts the syllables of \addlyrics or \lyricsto under the notes of a staff or voice: one under each
 * note, but none under a note that a tie or a slur holds on from the one before it, which is sung
 * to the same syllable
 */
final class LyricsReader {
  private static final String EXAMPLE = ", as in Twin -- kle or Ah __";

  static final String AFTER_STAFF =
      "\\new Lyrics comes right after the staff with its voice, as in \\new Staff { \\new Voice ="
          + " \"alto\" { e'4 f' } } \\new Lyrics \\lyricsto \"alto\" { Hel -- lo }";

  /**
   * Adds the syllables of each verse to the events that they are sung to
   *
   * @param lines each \new Lyrics for a voice of this staff, or null without any
   */
  static void add(
      LunaParser.StaffContext staff, List<LunaParser.LyricsLineContext> lines, List<Event> events) {
    boolean hasVoices = staff.voice().size() > 1;
    int verse = 0;
    for (LunaParser.LyricsContext lyrics : staff.lyrics()) {
      if (hasVoices) {
        throw CompileError.at(
            lyrics,
            "it is not clear which voice sings this \\addlyrics: give one a name, as in \\new Voice"
                + " = \"alto\" { }, and use \\new Lyrics \\lyricsto \"alto\" { }");
      }
      addVerse(verse, lyrics.syllable(), events, false);
      verse++;
    }
    if (lines == null) {
      return;
    }
    for (LunaParser.LyricsLineContext line : lines) {
      int voice = voicePlace(staff, line.LYRICS_TO().getSymbol());
      List<Event> sung = voice == 0 ? events : otherVoice(events, voice - 1);
      addVerse(verse, line.syllable(), sung, hasVoices);
      verse++;
    }
  }

  /** \lyricsto "alto" { -> the place of that voice in the staff, from 0 */
  private static int voicePlace(LunaParser.StaffContext staff, Token lyricsTo) {
    String text = lyricsTo.getText();
    String name = text.substring(text.indexOf('"'), text.lastIndexOf('"') + 1);
    for (int i = 0; i < staff.voice().size(); i++) {
      Token voice = staff.voice(i).name;
      if (voice != null && voice.getText().equals(name)) {
        return i;
      }
    }
    throw CompileError.at(
        lyricsTo, "the staff before this has no \\new Voice = " + name + ": " + AFTER_STAFF);
  }

  /** The events of a voice next to the first one, which may be cut into parts at repeat signs */
  private static List<Event> otherVoice(List<Event> events, int place) {
    List<Event> voice = new ArrayList<Event>();
    for (Event event : events) {
      if (!event.changes.otherVoices.isEmpty()) {
        voice.addAll(event.changes.otherVoices.get(place));
      }
    }
    return voice;
  }

  /**
   * The places of the notes that get a syllable: not those in a slur after its first note, nor
   * those that a tie comes into, nor, after \autoBeamOff, those under a beam after its first note
   *
   * @param hasVoices whether these are all of one \new Voice next to others; if not, nothing is
   *     sung to the voices in << >>
   */
  private static List<Integer> sungNotes(List<Event> events, boolean hasVoices) {
    List<Integer> sung = new ArrayList<Integer>();
    // Those that are open, by their signs, such as LabeledSlur(1)
    List<String> slurs = new ArrayList<String>();
    boolean isTiedIn = false;
    for (int i = 0; i < events.size(); i++) {
      Event event = events.get(i);
      if (!(event instanceof Note)) {
        isTiedIn = false;
        continue;
      }
      boolean isSung = hasVoices || !event.isInVoices;
      List<String> slursBefore = new ArrayList<String>(slurs);
      if (event.changes.grace != null) {
        for (Event note : event.changes.grace.notes) {
          // A slur that starts at a grace note does not take the syllable of the note after it
          endSlurs(note, slursBefore);
          followSlurs(note, slurs);
        }
      }
      if (isSung && slursBefore.isEmpty() && !isTiedIn && !event.isHeldByBeam) {
        sung.add(i);
      }
      followSlurs(event, slurs);
      if (event.changes.afterGrace != null) {
        for (Event note : event.changes.afterGrace.notes) {
          followSlurs(note, slurs);
        }
      }
      isTiedIn = event.marks.hasTie();
    }
    return sung;
  }

  /** Takes the slurs that end at this note out of those that are open, and adds those it starts */
  private static void followSlurs(Event note, List<String> open) {
    endSlurs(note, open);
    for (SlurPoint point : note.marks.slurs) {
      if (point.isStart && !point.isPhrase) {
        open.add(point.sign());
      }
    }
  }

  private static void endSlurs(Event note, List<String> open) {
    for (SlurPoint point : note.marks.slurs) {
      if (!point.isStart) {
        open.remove(point.sign());
      }
    }
  }

  private static void addVerse(
      int verse, List<LunaParser.SyllableContext> written, List<Event> events, boolean hasVoices) {
    List<Integer> sung = sungNotes(events, hasVoices);
    // The place of the note of each syllable, and of each _, in the order they are written
    List<Integer> places = new ArrayList<Integer>();
    List<Syllable> syllables = new ArrayList<Syllable>();
    Syllable last = null;
    Token lastLine = null;
    LunaParser.VerseNumberContext number = null;
    for (LunaParser.SyllableContext syllable : written) {
      Token token = syllable.start;
      if (syllable.verseNumber() != null) {
        number = syllable.verseNumber();
        continue;
      }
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
      int note = sung.get(places.size());
      places.add(note);
      if (number != null) {
        String words = SymbolReader.words(number.STRING().getSymbol());
        events.get(note).verseNumbers.add(new VerseNumber(verse, words));
        number = null;
      }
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
    if (number != null) {
      throw CompileError.at(
          number,
          "the number of a verse goes in front of a syllable, as in \\set stanza = \"1.\" Twin");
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
      events.get(place).syllables.add(syllable);
      if ("Extender".equals(syllable.end)
          && !hold(verse, events, place, sung, places, syllables, hasVoices)) {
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
      List<Syllable> syllables,
      boolean hasVoices) {
    boolean isHeld = false;
    for (int i = place + 1; i < events.size(); i++) {
      Event event = events.get(i);
      if (!(event instanceof Note) || event.isInVoices && !hasVoices) {
        break;
      }
      // A note that the verse has no syllable for, as it ended before it, ends the line too
      int written = places.indexOf(i);
      boolean isSkip = written >= 0 && syllables.get(written) == null;
      if (written >= 0 && !isSkip || written < 0 && sung.contains(i)) {
        break;
      }
      event.heldVerses.add(verse);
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
