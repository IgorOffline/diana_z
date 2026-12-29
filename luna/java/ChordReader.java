package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import luna.Music.ChordName;
import luna.Music.Event;
import luna.Music.Interval;
import luna.Music.Length;
import luna.Music.MarkGroup;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.Skip;
import org.antlr.v4.runtime.Token;

/**
 * Reads \chordmode { c1 g:7 a:m/c }: each chord with its name, and with its notes from the root up,
 * a root without ' or , being in the octave of middle C
 */
final class ChordReader {
  private static final int ROOT_OCTAVE = 4;
  private static final Interval OCTAVE_DOWN = Interval.of(-7, -12);
  private static final int MAX_SHARPS = 2;

  /** After the colon: the steps and semitones of each note above the root, and the name */
  private static final Map<String, int[]> NOTES = new HashMap<String, int[]>();

  private static final Map<String, String> QUALITIES = new HashMap<String, String>();

  private static final Map<String, String[]> RAISED = new HashMap<String, String[]>();

  private static final String KINDS =
      "m, 7, maj7, m7, 6, m6, 9, m9, maj9, dim, dim7, aug, m7.5-, sus2, sus4, 7sus4, 5, 11 and 1";

  static {
    kind("", "", new int[] {2, 4, 4, 7});
    kind("m", "m", new int[] {2, 3, 4, 7});
    kind("7", "", new int[] {2, 4, 4, 7, 6, 10}, "7");
    kind("maj7", "", new int[] {2, 4, 4, 7, 6, 11}, "MajorSeventh");
    kind("m7", "m", new int[] {2, 3, 4, 7, 6, 10}, "7");
    kind("6", "", new int[] {2, 4, 4, 7, 5, 9}, "6");
    kind("m6", "m", new int[] {2, 3, 4, 7, 5, 9}, "6");
    kind("9", "", new int[] {2, 4, 4, 7, 6, 10, 8, 14}, "9");
    kind("m9", "m", new int[] {2, 3, 4, 7, 6, 10, 8, 14}, "9");
    kind("maj9", "", new int[] {2, 4, 4, 7, 6, 11, 8, 14}, "MajorSeventh", "9");
    kind("dim", "", new int[] {2, 3, 4, 6}, "Diminished");
    kind("dim7", "", new int[] {2, 3, 4, 6, 6, 9}, "Diminished", "7");
    kind("aug", "+", new int[] {2, 4, 4, 8});
    kind("m7.5-", "", new int[] {2, 3, 4, 6, 6, 10}, "HalfDiminished");
    kind("sus2", "", new int[] {1, 2, 4, 7}, "sus2");
    kind("sus4", "", new int[] {3, 5, 4, 7}, "sus4");
    kind("7sus4", "", new int[] {3, 5, 4, 7, 6, 10}, "7", "sus4");
    kind("5", "", new int[] {4, 7}, "5");
    kind("11", "", new int[] {2, 4, 4, 7, 6, 10, 8, 14, 10, 17}, "11");
    kind("1", "", new int[] {});
  }

  private static void kind(String text, String quality, int[] notes, String... raised) {
    NOTES.put(text, notes);
    QUALITIES.put(text, quality);
    RAISED.put(text, raised);
  }

  /**
   * The chords, rests and skips, which last as long as the music of the staves at most
   *
   * @param bars the bars of the staves, which the bar checks must agree with
   * @param staffTicks how long the staves are
   * @param under the events of the staff that they are over
   */
  static List<Event> events(
      LunaParser.ChordNamesContext ctx, BarCounter bars, int staffTicks, List<Event> under) {
    Set<Integer> starts = new HashSet<Integer>();
    int start = bars.start;
    for (Event event : under) {
      starts.add(start);
      start += event.ticks();
    }
    int position = bars.start;
    List<Item> items = new ArrayList<Item>();
    List<Event> events = new ArrayList<Event>();
    Length length = null;
    for (LunaParser.ChordEventContext chord : ctx.chordEvent()) {
      if (chord.BAR_CHECK() != null) {
        items.add(Item.barCheck(chord.BAR_CHECK().getSymbol()));
        continue;
      }
      if (chord.length() != null) {
        length = SymbolReader.written(chord.length());
      } else if (length == null) {
        throw CompileError.at(chord, "the first chord needs a length, as in c1 or c2:m");
      }
      Event event;
      if (chord.REST() != null) {
        MarkGroup marks = new MarkGroup();
        marks.chordName = new ChordName(null, null);
        event = new Rest(length, null, marks);
      } else if (chord.SKIP_REST() != null) {
        event = new Skip(length, new MarkGroup());
      } else {
        event = chord(chord, length);
      }
      boolean isNamed = event.marks.chordName != null;
      if (isNamed && !starts.contains(position) && bars.intoBar(position) != 0) {
        throw CompileError.at(
            chord,
            "this chord starts inside a note or rest of the staff under it: a chord name starts"
                + " where one of them does, or at a barline, so write that note as tied notes, as"
                + " in c2~ c");
      }
      position += event.ticks();
      events.add(event);
      items.add(Item.event(event, new MarkTokenGroup()));
    }
    BarCheck.checkBars(items, bars, bars.start);
    if (Item.ticks(items) > staffTicks) {
      throw CompileError.at(ctx, "these chord names last longer than the music of the staves");
    }
    return events;
  }

  private static Note chord(LunaParser.ChordEventContext ctx, Length length) {
    Token rootName = ctx.pitch().NOTE_NAME().getSymbol();
    int octave = ROOT_OCTAVE + SymbolReader.marks(ctx.pitch().octave());
    Pitch root = SymbolReader.pitch(ctx.pitch(), octave);
    String kind = ctx.kind == null ? "" : ctx.kind.getText().substring(1);
    int[] steps = NOTES.get(kind);
    if (steps == null) {
      throw CompileError.at(ctx.kind, "chord :" + kind + " is not supported: use " + KINDS);
    }
    List<Pitch> pitches = new ArrayList<Pitch>();
    pitches.add(root);
    for (int i = 0; i < steps.length; i += 2) {
      pitches.add(moved(root, Interval.of(steps[i], steps[i + 1]), rootName));
    }
    MarkGroup marks = new MarkGroup();
    marks.chordName = new ChordName(root.letter, root.accidental);
    marks.chordName.quality = QUALITIES.get(kind);
    for (String raised : RAISED.get(kind)) {
      marks.chordName.raised.add(raised);
    }
    if (ctx.bass != null) {
      pitches = withBass(pitches, ctx.bass);
      marks.chordName.bass = pitches.get(0);
    }
    return new Note(pitches, length, marks);
  }

  /** The pitch this far above the root, which can have no more than two sharps or flats */
  private static Pitch moved(Pitch root, Interval interval, Token rootName) {
    int sharps = root.sharpsAfter(interval);
    if (Math.abs(sharps) > MAX_SHARPS) {
      throw CompileError.at(
          rootName,
          "a note of this chord would have "
              + Math.abs(sharps)
              + (sharps > 0 ? " sharps" : " flats")
              + ": write its root by another name, such as des for cis");
    }
    return root.movedBy(interval);
  }

  /**
   * /e: a note of the chord in the bass, with those under it an octave higher, and all of them an
   * octave lower; /f or /+e: this note added under the root, nearest to it
   */
  private static List<Pitch> withBass(List<Pitch> chord, Token bass) {
    String text = bass.getText();
    boolean isAdded = text.charAt(1) == '+';
    String name = text.substring(isAdded ? 2 : 1);
    String letter = name.substring(0, 1).toUpperCase();
    String accidental = Music.ACCIDENTALS.get(name.substring(1));
    List<Pitch> pitches = new ArrayList<Pitch>();
    int inChord = -1;
    for (int i = 0; i < chord.size(); i++) {
      Pitch pitch = chord.get(i);
      if (inChord < 0 && pitch.letter.equals(letter) && pitch.accidental.equals(accidental)) {
        inChord = i;
      }
    }
    if (!isAdded && inChord >= 0) {
      for (int i = inChord; i < chord.size(); i++) {
        pitches.add(chord.get(i).movedBy(OCTAVE_DOWN));
      }
      for (int i = 0; i < inChord; i++) {
        pitches.add(chord.get(i));
      }
      return pitches;
    }
    Pitch root = chord.get(0);
    Pitch added = new Pitch(letter, accidental, root.octave);
    if (added.semitones() >= root.semitones()) {
      added = added.movedBy(OCTAVE_DOWN);
    }
    pitches.add(added);
    pitches.addAll(chord);
    return pitches;
  }
}
