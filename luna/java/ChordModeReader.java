package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Event;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** Reads the chords of a \chordmode, in a staff or in a line of chord names, for ItemReader */
final class ChordModeReader {

  private final ItemReader reader;

  ChordModeReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * \chordmode { c2 g:7 } -> the notes of each chord. A \relative or \fixed around it does not
   * change them, and goes on after it as if they were not there
   */
  List<Item> chordMode(LunaParser.ChordModeContext ctx) {
    if (reader.isInDrumMode
        || reader.staff.isPresent() && StaffReader.isForDrums(reader.staff.get())) {
      throw CompileError.at(ctx, "drums have no chords, so there is no \\chordmode for them");
    }
    return chords(ctx.chordEvent());
  }

  List<Item> chords(List<LunaParser.ChordEventContext> written) {
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.ChordEventContext chord : written) {
      if (Tree.has(chord.BAR_CHECK())) {
        items.add(Item.barCheck(chord.BAR_CHECK().getSymbol()));
        continue;
      }
      if (Tree.has(chord.chordStyle())) {
        if (!reader.isInChordNames) {
          throw noChordNames(chord.start);
        }
        items.add(Item.chordStyle(chord.start));
        continue;
      }
      if (Tree.has(chord.tabChange())) {
        if (!reader.isInFretBoards) {
          throw ChordShape.onlyInFretBoards(chord.start);
        }
        items.add(Item.tabChange(chord.tabChange()));
        continue;
      }
      ParserRuleContext root = !Tree.has(chord.pitch()) ? chord : chord.pitch();
      Length length = reader.pitchReader.length(chord.length(), root, root.start.getText());
      checkNoSigns(chord.mark());
      if (!Tree.has(chord.pitch())) {
        boolean isDrawn = Tree.has(chord.REST());
        MarkTokenGroup tokens = MarkTokenReader.marksAfterRest(chord.mark(), isDrawn);
        tokens.start = Optional.of(chord.start);
        MarkGroup marks = MarkReader.marks(tokens);
        Event event =
            isDrawn ? new Rest(length, Optional.<Pitch>empty(), marks) : new Skip(length, marks);
        items.add(Item.event(event, tokens));
      } else {
        items.add(chordOf(chord, length));
      }
    }
    return items;
  }

  /** \chordmode { c1\p } is only for a staff: names and grids have no signs at all */
  private void checkNoSigns(List<LunaParser.MarkContext> marks) {
    if (!marks.isEmpty() && (reader.isInChordNames || reader.isInFretBoards)) {
      throw noSigns(marks.get(0));
    }
  }

  private static CompileError noSigns(LunaParser.MarkContext mark) {
    return CompileError.at(
        mark, "the names of chords have no signs: write this one at a note of a staff");
  }

  private Item chordOf(LunaParser.ChordEventContext ctx, Length length) {
    if (reader.turn.isPresent()) {
      throw CompileError.at(
          ctx,
          "a \\chordmode inside "
              + reader.turn.get().command.getText()
              + " is not supported: write out the notes of this chord, as in <c e g>4");
    }
    List<Pitch> pitches = new ArrayList<Pitch>();
    for (Pitch pitch : ChordReader.pitches(ctx)) {
      pitches.add(reader.pitchReader.transposed(pitch, ctx.pitch().NOTE_NAME().getSymbol()));
    }
    reader.lastChord = Optional.of(pitches);
    Item item = reader.noteReader.note(pitches, length, ctx.mark());
    item.marks.start = Optional.of(ctx.start);
    item.isChord = true;
    MarkGroup marks = item.event.get().marks;
    reader.lastChordMarks = marks;
    reader.lastNotesMarks = marks;
    List<Pitch> named = new ArrayList<Pitch>();
    for (Pitch pitch : ChordReader.named(ctx)) {
      named.add(reader.pitchReader.transposed(pitch, ctx.pitch().start));
    }
    marks.namedNotes = Optional.of(named);
    Optional<Pitch> bass = ChordReader.namedBass(ctx);
    if (bass.isPresent()) {
      marks.namedBass = Optional.of(reader.pitchReader.transposed(bass.get(), ctx.pitch().start));
    }
    return item;
  }

  /**
   * What has a place among the names of chords, in which a repeat is only written out
   *
   * @param isInFretBoards whether they are grids, which can have fingers and strings
   */
  static void checkInChordNames(LunaParser.EventContext event, boolean isInFretBoards) {
    ParserRuleContext what = (ParserRuleContext) event.getChild(0);
    List<LunaParser.MarkContext> marks = what.getRuleContexts(LunaParser.MarkContext.class);
    if (isInFretBoards) {
      FretBoardReader.checkMarks(marks);
    } else if (!marks.isEmpty()) {
      throw noSigns(marks.get(0));
    }
    if (Tree.has(event.repeat()) && !Tree.has(event.repeat().UNFOLD())) {
      throw CompileError.at(
          event,
          "the names of chords follow the repeats of the staves: write them once here, or use"
              + " \\repeat unfold");
    }
    if (Tree.has(event.tabChange()) && Tree.has(event.tabChange().SHAPES())) {
      if (!isInFretBoards) {
        throw ChordShape.onlyInFretBoards(event.start);
      }
      return;
    }
    boolean isChord =
        Tree.has(event.note())
            || Tree.has(event.sameNote())
            || Tree.has(event.chord())
            || Tree.has(event.sameChord())
            || Tree.has(event.rest())
            || Tree.has(event.skipRest())
            || Tree.has(event.skipLength())
            || Tree.has(event.chordMode());
    boolean isAround =
        Tree.has(event.repeat())
            || Tree.has(event.block())
            || Tree.has(event.relative())
            || Tree.has(event.fixed())
            || Tree.has(event.transpose())
            || Tree.has(event.tuplet())
            || Tree.has(event.scaled())
            || Tree.has(event.tagged())
            || Tree.has(event.filtered())
            || Tree.has(event.retrograde())
            || Tree.has(event.inversion())
            || Tree.has(event.modal())
            || Tree.has(event.named());
    if (!isChord && !isAround && !Tree.has(event.barCheck()) && !Tree.has(event.chordStyle())) {
      throw CompileError.at(
          event,
          "a \\new "
              + (isInFretBoards ? "FretBoards" : "ChordNames")
              + " has only chords such as <c e g>1 or \\chordmode { c1 g:7 }, notes, r"
              + " for no chord, s for nothing, and bar checks |: write anything else in a staff");
    }
  }

  static CompileError noChordNames(Token style) {
    return CompileError.at(
        style,
        "a "
            + style.getText()
            + " is for the names of chords: write it in a \\new ChordNames { } or \\chords { }");
  }
}
