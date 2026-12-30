package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Marking.MarkGroup;
import luna.Music.Note;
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
    if (reader.isInDrumMode || reader.staff != null && StaffReader.isForDrums(reader.staff)) {
      throw CompileError.at(ctx, "drums have no chords, so there is no \\chordmode for them");
    }
    return chords(ctx.chordEvent());
  }

  List<Item> chords(List<LunaParser.ChordEventContext> written) {
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.ChordEventContext chord : written) {
      if (chord.BAR_CHECK() != null) {
        items.add(Item.barCheck(chord.BAR_CHECK().getSymbol()));
        continue;
      }
      if (chord.chordStyle() != null) {
        if (!reader.isInChordNames) {
          throw noChordNames(chord.start);
        }
        items.add(Item.chordStyle(chord.start));
        continue;
      }
      ParserRuleContext root = chord.pitch() == null ? chord : chord.pitch();
      Length length = reader.pitchReader.length(chord.length(), root, root.start.getText());
      MarkTokenGroup tokens = new MarkTokenGroup();
      tokens.start = chord.start;
      if (chord.REST() != null) {
        items.add(Item.event(new Rest(length, null, new MarkGroup()), tokens));
      } else if (chord.SKIP_REST() != null) {
        items.add(Item.event(new Skip(length, new MarkGroup()), tokens));
      } else {
        items.add(chordOf(chord, length, tokens));
      }
    }
    return items;
  }

  private Item chordOf(LunaParser.ChordEventContext ctx, Length length, MarkTokenGroup tokens) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    for (Pitch pitch : ChordReader.pitches(ctx)) {
      pitches.add(reader.pitchReader.transposed(pitch, ctx.pitch().NOTE_NAME().getSymbol()));
    }
    reader.lastChord = pitches;
    reader.lastNotes = pitches;
    reader.lastChordMarks = new MarkGroup();
    reader.lastNotesMarks = reader.lastChordMarks;
    MarkGroup marks = reader.lastChordMarks;
    marks.namedNotes = new ArrayList<Pitch>();
    for (Pitch pitch : ChordReader.named(ctx)) {
      marks.namedNotes.add(reader.pitchReader.transposed(pitch, ctx.pitch().start));
    }
    Pitch bass = ChordReader.namedBass(ctx);
    marks.namedBass = bass == null ? null : reader.pitchReader.transposed(bass, ctx.pitch().start);
    Item item = Item.event(new Note(pitches, length, marks), tokens);
    item.isChord = true;
    return item;
  }

  /** What has a place among the names of chords, in which a repeat is only written out */
  static void checkInChordNames(LunaParser.EventContext event) {
    ParserRuleContext what = (ParserRuleContext) event.getChild(0);
    List<LunaParser.MarkContext> marks = what.getRuleContexts(LunaParser.MarkContext.class);
    if (!marks.isEmpty()) {
      throw CompileError.at(
          marks.get(0), "the names of chords have no signs: write this one at a note of a staff");
    }
    if (event.repeat() != null && event.repeat().UNFOLD() == null) {
      throw CompileError.at(
          event,
          "the names of chords follow the repeats of the staves: write them once here, or use"
              + " \\repeat unfold");
    }
    boolean isChord =
        event.note() != null
            || event.sameNote() != null
            || event.chord() != null
            || event.sameChord() != null
            || event.rest() != null
            || event.skipRest() != null
            || event.skipLength() != null
            || event.chordMode() != null;
    boolean isAround =
        event.repeat() != null
            || event.relative() != null
            || event.fixed() != null
            || event.transpose() != null
            || event.tuplet() != null
            || event.scaled() != null
            || event.named() != null;
    if (!isChord && !isAround && event.barCheck() == null && event.chordStyle() == null) {
      throw CompileError.at(
          event,
          "a \\new ChordNames has only chords such as <c e g>1 or \\chordmode { c1 g:7 }, notes, r"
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
