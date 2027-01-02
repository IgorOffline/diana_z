package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.Marking.MarkGroup;
import luna.Music.Event;
import luna.Music.Interval;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.Skip;
import luna.Sheet.ChordName;
import org.antlr.v4.runtime.Token;

/**
 * Reads \chordmode { c1 g:7 a:m/c }, in a staff or in a line of chord names: the notes of each
 * chord from the root up, a root without ' or , being in the octave of middle C
 */
final class ChordReader {
  private static final int ROOT_OCTAVE = 4;

  /**
   * The chords of a line of names, rests and skips, which last as long as the music of the staves
   * at most
   *
   * @param items what ItemReader.java reads in this line
   * @param bars the bars of the staves, which the bar checks must agree with
   * @param staffTicks how long the staves are
   * @param nearest the events of the staff that they are over or under
   */
  static List<Event> events(
      LunaParser.ChordNamesContext ctx,
      List<Item> items,
      BarCounter bars,
      int staffTicks,
      List<Event> nearest) {
    boolean isInFretBoards = Tree.has(ctx.FRET_BOARDS());
    List<Optional<FretDiagram>> diagrams = new ArrayList<Optional<FretDiagram>>();
    if (isInFretBoards) {
      diagrams = FretBoardReader.diagrams(ctx, items);
    }
    Set<Integer> starts = new HashSet<Integer>();
    // After these events it is where the staff ends: later chords may start anywhere
    int start = bars.start;
    for (Event event : nearest) {
      starts.add(start);
      start += event.ticks();
    }
    int position = bars.start;
    String style = "\\englishChords";
    List<Event> events = new ArrayList<Event>();
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (item.chordStyle.isPresent()) {
        style = item.chordStyle.get().getText();
      }
      if (!item.event.isPresent()) {
        continue;
      }
      Token at = item.marks.start.isPresent() ? item.marks.start.get() : ctx.start;
      if (!item.marks.noteTies.isEmpty()) {
        throw CompileError.at(
            item.marks.noteTies.get(0),
            (isInFretBoards ? "the grids" : "the names")
                + " of chords have no ties: leave out this ~");
      }
      MarkGroup marks = new MarkGroup();
      Event event;
      if (item.isNote() && isInFretBoards) {
        // A skip, as a grid is not played
        marks.diagram = diagrams.get(i);
        event = new Skip(item.event.get().length, marks);
      } else if (item.isNote()) {
        Note note = (Note) item.event.get();
        marks.chordName = Optional.of(ChordNamer.name(note, style, at));
        event = new Note(note.pitches, note.length, marks);
      } else if (item.isRest() && !isInFretBoards) {
        marks.chordName = Optional.of(new ChordName.Builder().build());
        event = new Rest(item.event.get().length, Optional.<Pitch>empty(), marks);
      } else {
        event = new Skip(item.event.get().length, marks);
      }
      if ((marks.chordName.isPresent() || marks.diagram.isPresent())
          && position < start
          && !starts.contains(position)
          && bars.intoBar(position) != 0) {
        throw CompileError.at(
            at,
            "this chord starts inside a note or rest of the staff next to it: "
                + (isInFretBoards ? "its grid" : "a chord name")
                + " starts where one of them does, or at a barline, so write that note as tied"
                + " notes, as in c2~ c");
      }
      position += event.ticks();
      events.add(event);
    }
    BarCheck.checkBars(items, bars, bars.start);
    if (position - bars.start > staffTicks) {
      throw CompileError.at(
          ctx,
          (isInFretBoards ? "these grids" : "these chord names")
              + " last longer than the music of the staves");
    }
    return events;
  }

  /** The notes that its name is made of, from the root up, without that of a / once more */
  static List<Pitch> named(LunaParser.ChordEventContext ctx) {
    Pitch root = root(ctx);
    List<ChordStep> steps = ChordSteps.of(ctx.kind, ctx.removed);
    if (!ctx.bass.isEmpty() && !isAdded(ctx.bass.get(0))) {
      steps = withoutSecond(steps, root, bass(ctx.bass.get(0), root));
    }
    List<Pitch> pitches = new ArrayList<Pitch>();
    for (ChordStep step : steps) {
      pitches.add(root.movedBy(step.interval()));
    }
    return pitches;
  }

  /** The note after its / or /+, if any */
  static Optional<Pitch> namedBass(LunaParser.ChordEventContext ctx) {
    if (ctx.bass.isEmpty()) {
      return Optional.empty();
    }
    return Optional.of(bass(ctx.bass.get(0), root(ctx)));
  }

  /** The steps without one that is this note again: the 8 of c:7.8/c is neither played nor named */
  private static List<ChordStep> withoutSecond(List<ChordStep> steps, Pitch root, Pitch bass) {
    List<ChordStep> kept = new ArrayList<ChordStep>();
    boolean isFound = false;
    for (ChordStep step : steps) {
      boolean isBass = hasSameName(root.movedBy(step.interval()), bass);
      if (!isBass || !isFound) {
        kept.add(step);
      }
      isFound = isFound || isBass;
    }
    return kept;
  }

  /** Its notes, from the bass up to the highest one */
  static List<Pitch> pitches(LunaParser.ChordEventContext ctx) {
    checkBasses(ctx.bass);
    Pitch root = root(ctx);
    List<Pitch> pitches = new ArrayList<Pitch>();
    for (ChordStep step : ChordSteps.of(ctx.kind, ctx.removed)) {
      pitches.add(moved(root, step.interval(), ctx.pitch().start));
    }
    if (ctx.bass.size() > 1 && !find(pitches, bass(ctx.bass.get(0), root)).isPresent()) {
      throw CompileError.at(
          ctx.bass.get(1),
          "the note after the / is not in this chord, so it is added under it already: leave out"
              + " this "
              + ctx.bass.get(1).getText());
    }
    for (Token bass : ctx.bass) {
      pitches = withBass(pitches, root, bass);
    }
    return pitches;
  }

  private static Pitch root(LunaParser.ChordEventContext ctx) {
    int octave = ROOT_OCTAVE + SymbolReader.marks(ctx.pitch().octave());
    return SymbolReader.pitch(ctx.pitch(), octave);
  }

  /** At most one /e, and then at most one /+e */
  private static void checkBasses(List<Token> basses) {
    for (int i = 1; i < basses.size(); i++) {
      if (i > 1 || isAdded(basses.get(0)) || !isAdded(basses.get(1))) {
        throw CompileError.at(
            basses.get(i),
            "a chord has one note after a /, and after that one more after a /+, as in c/e/+d");
      }
    }
  }

  private static boolean isAdded(Token bass) {
    return bass.getText().startsWith("/+");
  }

  /** The pitch this far above the root, which can have no more than two sharps or flats */
  private static Pitch moved(Pitch root, Interval interval, Token rootName) {
    int accidental = root.accidentalAfter(interval);
    if (Math.abs(accidental) > Music.MOST_QUARTER_TONES) {
      throw CompileError.at(
          rootName,
          "a note of this chord would have "
              + Pitch.signs(accidental)
              + ": write its root by another name, such as des for cis");
    }
    return root.movedBy(interval);
  }

  /**
   * /e: a note of the chord goes under the root, together with those over it that are under the
   * root an octave lower too; /f or /+e: this note is added under the root
   */
  private static List<Pitch> withBass(List<Pitch> chord, Pitch root, Token bass) {
    Pitch lowest = bass(bass, root);
    Optional<Pitch> found = isAdded(bass) ? Optional.<Pitch>empty() : find(chord, lowest);
    List<Pitch> pitches = new ArrayList<Pitch>();
    if (!found.isPresent()) {
      if (SpanCheck.isIn(chord, lowest)) {
        throw CompileError.at(bass, lowest + " is already in this chord");
      }
      pitches.add(lowest);
      pitches.addAll(chord);
      return pitches;
    }
    Pitch inChord = found.get();
    Interval down = Interval.between(inChord, lowest);
    pitches.add(lowest);
    List<Pitch> others = new ArrayList<Pitch>();
    for (Pitch pitch : chord) {
      if (hasSameName(pitch, lowest)) {
        continue;
      }
      boolean isOver = pitch.steps() > inChord.steps();
      if (isOver && inChord != chord.get(0) && isLower(pitch.movedBy(down), root)) {
        pitches.add(pitch.movedBy(down));
      } else {
        others.add(pitch);
      }
    }
    pitches.addAll(others);
    return pitches;
  }

  static boolean isLower(Pitch pitch, Pitch other) {
    return pitch.steps() < other.steps()
        || pitch.steps() == other.steps() && pitch.quarterTones() < other.quarterTones();
  }

  private static boolean hasSameName(Pitch pitch, Pitch other) {
    return pitch.letter.equals(other.letter) && pitch.accidental.equals(other.accidental);
  }

  /** The lowest note of the chord with the same name, if any */
  private static Optional<Pitch> find(List<Pitch> chord, Pitch named) {
    for (Pitch pitch : chord) {
      if (hasSameName(pitch, named)) {
        return Optional.of(pitch);
      }
    }
    return Optional.empty();
  }

  /** The note after the / or /+, nearest under the root; one with its letter is an octave lower */
  private static Pitch bass(Token bass, Pitch root) {
    String[] found = NoteName.find(bass.getText().substring(isAdded(bass) ? 2 : 1), bass);
    Pitch near =
        new Pitch.Builder().letter(found[0]).accidental(found[1]).octave(root.octave).build();
    if (near.steps() < root.steps()) {
      return near;
    }
    return new Pitch.Builder()
        .letter(near.letter)
        .accidental(near.accidental)
        .octave(root.octave - 1)
        .build();
  }
}
