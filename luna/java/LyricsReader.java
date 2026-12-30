package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Marking.MarkGroup;
import luna.Marking.SlurPoint;
import luna.Marking.Syllable;
import luna.Marking.TextPart;
import luna.Marking.VerseNumber;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Puts the syllables of \addlyrics or \lyricsto under the notes of a staff or voice: one under each
 * note, but none under a note that a tie or a slur holds on from the one before it, which is sung
 * to the same syllable; those of a \lyricmode are where their own lengths say
 */
final class LyricsReader {
  static final String EXAMPLE = ", as in Twin -- kle or Ah __";

  static final String AFTER_STAFF =
      "\\new Lyrics comes right after the staff with its voice, as in \\new Staff { \\new Voice ="
          + " \"alto\" { e'4 f' } } \\new Lyrics \\lyricsto \"alto\" { Hel -- lo }";

  /**
   * Adds the syllables of each verse to the events that they are sung to
   *
   * @param lines each \new Lyrics for this staff, those over it first
   */
  static void add(
      LunaParser.StaffContext staff, List<LyricsLine> lines, List<Event> events, BarCounter bars) {
    boolean hasVoices = staff.voice().size() > 1;
    int verse = 0;
    for (LyricsLine line : lines) {
      if (line.isOver) {
        addLine(verse, line, events, hasVoices, bars);
        verse++;
      }
    }
    for (LunaParser.LyricsContext lyrics : staff.lyrics()) {
      if (hasVoices) {
        throw CompileError.at(
            lyrics,
            "it is not clear which voice sings this \\addlyrics: give one a name, as in \\new Voice"
                + " = \"alto\" { }, and use \\new Lyrics \\lyricsto \"alto\" { }");
      }
      addVerse(verse, lyrics.syllable(), events, false, bars);
      verse++;
    }
    for (LyricsLine line : lines) {
      if (!line.isOver) {
        addLine(verse, line, events, hasVoices, bars);
        verse++;
      }
    }
  }

  /** How many of these lines are over their staff */
  static int countOver(List<LyricsLine> lines) {
    int count = 0;
    for (LyricsLine line : lines) {
      count += line.isOver ? 1 : 0;
    }
    return count;
  }

  private static void addLine(
      int verse, LyricsLine line, List<Event> events, boolean hasVoices, BarCounter bars) {
    if (line.voice < 0) {
      addTimed(verse, line.written, events, bars);
      return;
    }
    List<Event> sung = line.voice == 0 ? events : otherVoice(events, line.voice - 1);
    addVerse(verse, line.written.syllable(), sung, hasVoices, bars);
  }

  /**
   * \new Lyrics \lyricmode { la4 lo2 }: each syllable is where its length says, at the start of an
   * event or while one goes on
   */
  private static void addTimed(
      int verse, LunaParser.LyricsLineContext line, List<Event> events, BarCounter bars) {
    int total = 0;
    for (Event event : events) {
      total += event.ticks();
    }
    // The event that goes on at the next syllable, and when it starts
    int place = 0;
    int start = 0;
    int position = 0;
    Length length = null;
    Syllable last = null;
    Token hyphen = null;
    Token lineAfter = null;
    // Whether the last one was a skip or a |, which no line comes after
    boolean isAfterSkip = false;
    LunaParser.VerseNumberContext number = null;
    for (LunaParser.SyllableContext syllable : new SyllableList(line.syllable()).all) {
      if (syllable.verseNumber() != null) {
        number = syllable.verseNumber();
        continue;
      }
      if (syllable.LYRICS_BAR_CHECK() != null) {
        BarCheck.checkBar(syllable.start, bars.start + position, bars);
        isAfterSkip = true;
        continue;
      }
      if (syllable.HYPHEN() != null || syllable.EXTENDER() != null) {
        checkLine(syllable.start, last == null || lineAfter != null || isAfterSkip);
        lineAfter = syllable.start;
        // No line is drawn for a syllable that has a length and not a note
        if (syllable.HYPHEN() != null) {
          last.end = "Hyphen";
          hyphen = syllable.start;
        }
        continue;
      }
      SyllableList.checkSkip(syllable);
      if (syllable.SYLLABLE_SKIP() == null) {
        length = SyllableList.length(syllable, length);
      }
      if (position >= total) {
        throw CompileError.at(
            syllable,
            "the staff ends before this syllable: these lyrics last longer than its music");
      }
      while (start + events.get(place).ticks() <= position) {
        start += events.get(place).ticks();
        place++;
      }
      Event event = events.get(place);
      isAfterSkip = SyllableList.isSkip(syllable);
      if (position > start && (number != null || !isAfterSkip)) {
        event = later(event, position - start);
      }
      if (number != null) {
        event.verseNumbers.add(verseNumber(verse, number));
        number = null;
      }
      lineAfter = null;
      if (!isAfterSkip) {
        last = new Syllable(verse, parts(syllable));
        event.syllables.add(last);
        hyphen = null;
      }
      Length lasts = length;
      if (syllable.SYLLABLE_SKIP() != null) {
        lasts = SyllableList.length(syllable, null);
      }
      position += lasts.ticks();
    }
    checkEnd(number, hyphen);
    if (position > total) {
      throw CompileError.at(line, "these lyrics last longer than the music of their staff");
    }
  }

  /** The silence with what is sung so many ticks after the start of this event */
  private static Event later(Event event, int ticks) {
    if (!event.sungLater.containsKey(ticks)) {
      event.sungLater.put(ticks, new Skip(new Length("Quarter", 0), new MarkGroup()));
    }
    return event.sungLater.get(ticks);
  }

  private static VerseNumber verseNumber(int verse, LunaParser.VerseNumberContext number) {
    return new VerseNumber(verse, SymbolReader.words(number.STRING().getSymbol()));
  }

  /** Refuses a -- or __ without a syllable right before it */
  private static void checkLine(Token token, boolean isAlone) {
    if (isAlone) {
      throw CompileError.at(token, "a " + token.getText() + " comes after a syllable" + EXAMPLE);
    }
  }

  /**
   * Refuses what is still open at the end of a verse
   *
   * @param number the number of a verse without a syllable after it, or null
   * @param hyphen a -- without one, or null
   */
  private static void checkEnd(LunaParser.VerseNumberContext number, Token hyphen) {
    if (number != null) {
      throw CompileError.at(
          number,
          "the number of a verse goes in front of a syllable, as in \\set stanza = \"1.\" Twin");
    }
    if (hyphen != null) {
      throw CompileError.at(hyphen, "a -- goes between two syllables: one must come after it");
    }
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
   * The places of the notes that get a syllable: not those in a slur or \melisma after its first
   * note, nor those that a tie comes into, nor, after \autoBeamOff, those under a beam after its
   * first note
   *
   * @param hasVoices whether these are all of one \new Voice next to others; if not, nothing is
   *     sung to the voices in << >>
   */
  private static List<Integer> sungNotes(List<Event> events, boolean hasVoices) {
    List<Integer> sung = new ArrayList<Integer>();
    // Those that are open, by their signs, such as LabeledSlur(1)
    List<String> slurs = new ArrayList<String>();
    boolean isTiedIn = false;
    boolean isInMelisma = false;
    for (int i = 0; i < events.size(); i++) {
      Event event = events.get(i);
      boolean wasInMelisma = isInMelisma;
      isInMelisma = !event.marks.endsMelisma && (isInMelisma || event.marks.startsMelisma);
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
      boolean isHeld = !slursBefore.isEmpty() || isTiedIn || wasInMelisma || event.isHeldByBeam;
      if (isSung && !isHeld) {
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
      int verse,
      List<LunaParser.SyllableContext> written,
      List<Event> events,
      boolean hasVoices,
      BarCounter bars) {
    List<Integer> sung = sungNotes(events, hasVoices);
    // The place of the note of each syllable, and of each _, in the order they are written
    List<Integer> places = new ArrayList<Integer>();
    List<Syllable> syllables = new ArrayList<Syllable>();
    Syllable last = null;
    // Whether the last one was a skip or a |, which no line comes after
    boolean isAfterSkip = false;
    // The -- or __ right before, and a -- that waits for its second syllable
    Token lastLine = null;
    Token hyphen = null;
    LunaParser.VerseNumberContext number = null;
    for (LunaParser.SyllableContext syllable : new SyllableList(written).all) {
      Token token = syllable.start;
      if (syllable.verseNumber() != null) {
        number = syllable.verseNumber();
        continue;
      }
      if (syllable.LYRICS_BAR_CHECK() != null) {
        // The bar starts at the next note that is sung, if any
        if (places.size() < sung.size()) {
          BarCheck.checkBar(token, startOf(events, sung.get(places.size()), bars), bars);
        }
        isAfterSkip = true;
        continue;
      }
      if (syllable.HYPHEN() != null || syllable.EXTENDER() != null) {
        checkLine(token, last == null || lastLine != null || isAfterSkip);
        last.end = syllable.HYPHEN() != null ? "Hyphen" : "Extender";
        hyphen = syllable.HYPHEN() != null ? token : hyphen;
        lastLine = token;
        continue;
      }
      SyllableList.refuseLength(syllable);
      SyllableList.checkSkip(syllable);
      if (places.size() == sung.size()) {
        throw CompileError.at(
            token,
            "the staff has no note left for this syllable: each one is sung to a note, but not to a"
                + " rest, nor to a note that a tie or slur holds on");
      }
      int note = sung.get(places.size());
      places.add(note);
      if (number != null) {
        events.get(note).verseNumbers.add(verseNumber(verse, number));
        number = null;
      }
      lastLine = null;
      isAfterSkip = SyllableList.isSkip(syllable);
      if (isAfterSkip) {
        syllables.add(null);
        continue;
      }
      hyphen = null;
      last = new Syllable(verse, parts(syllable));
      syllables.add(last);
    }
    checkEnd(number, hyphen);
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

  /** The position in the music of the event at this place */
  private static int startOf(List<Event> events, int place, BarCounter bars) {
    int position = bars.start;
    for (Event event : events.subList(0, place)) {
      position += event.ticks();
    }
    return position;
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
    // The rests since the last note that holds it on: the line goes on under them to a later one
    List<Event> rests = new ArrayList<Event>();
    for (int i = place + 1; i < events.size(); i++) {
      Event event = events.get(i);
      if (event.isInVoices && !hasVoices) {
        break;
      }
      if (!(event instanceof Note)) {
        rests.add(event);
        continue;
      }
      // A note that the verse has no syllable for, as it ended before it, ends the line too
      int written = places.indexOf(i);
      boolean isSkip = written >= 0 && syllables.get(written) == null;
      if (written >= 0 && !isSkip || written < 0 && sung.contains(i)) {
        break;
      }
      rests.add(event);
      for (Event held : rests) {
        held.heldVerses.add(verse);
      }
      rests.clear();
      isHeld = true;
    }
    return isHeld;
  }

  /** "a_b" is a b, quotes keep what is between them, and a \markup may have styles */
  private static List<TextPart> parts(LunaParser.SyllableContext syllable) {
    if (syllable.markup() != null) {
      return MarkupReader.parts(syllable.markup(), new TextStyle());
    }
    if (syllable.STRING() != null) {
      return MarkupReader.plain(syllable.STRING().getSymbol(), new TextStyle());
    }
    List<TextPart> parts = new ArrayList<TextPart>();
    parts.add(new TextStyle().part(syllable.SYLLABLE().getText().replace('_', ' ')));
    return parts;
  }
}
