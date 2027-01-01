package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import java.util.Optional;
import luna.Marking.TextPart;
import luna.Music.Interval;
import luna.Music.Pitch;
import luna.Sheet.Key;
import luna.Timing.Length;
import luna.Timing.Tempo;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Reads pitches, lengths and tempos for ItemReader, with what \relative, \fixed and \transpose do
 * to them
 */
final class PitchReader {

  private final ItemReader reader;

  PitchReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * fis' -> F#4, or inside \relative the F# nearest the note before it, and an octave up; then
   * moved by the \transpose around it; or sn -> the snare, which nothing around it moves
   */
  Pitch pitch(LunaParser.PitchContext ctx) {
    return pitch(ctx, Optional.<LunaParser.OctaveEqualsContext>empty());
  }

  /** The same for a cis='', which is in the octave after the = or else a mistake */
  Pitch pitch(LunaParser.PitchContext ctx, Optional<LunaParser.OctaveEqualsContext> check) {
    checkName(ctx);
    if (DrumReader.isDrum(ctx)) {
      if (check.isPresent()) {
        throw CompileError.at(check.get(), "a drum has no octaves: leave out this =");
      }
      return DrumReader.drum(ctx, reader.staff);
    }
    int octave;
    if (!reader.previous.isPresent()) {
      octave = reader.octaveWithoutMarks + SymbolReader.marks(ctx.octave());
    } else {
      int previous = reader.previous.get();
      int up = Math.floorMod(SymbolReader.pitch(ctx, 0).steps() - previous, 7);
      if (up > 3) {
        up -= 7;
      }
      int nearest = previous + up + 7 * SymbolReader.marks(ctx.octave());
      reader.previous = Optional.of(nearest);
      octave = Math.floorDiv(nearest, 7);
    }
    if (check.isPresent()) {
      checkOctave(ctx, check.get(), octave);
    }
    return transposed(SymbolReader.pitch(ctx, octave), ctx.NOTE_NAME().getSymbol());
  }

  private static void checkOctave(
      LunaParser.PitchContext ctx, LunaParser.OctaveEqualsContext check, int octave) {
    int expected = SymbolReader.OCTAVE_WITHOUT_MARKS + SymbolReader.marks(check.octave());
    int away = Math.abs(octave - expected);
    if (away > 0) {
      throw CompileError.at(
          check,
          "this "
              + ctx.NOTE_NAME().getText()
              + " is "
              + away
              + (away == 1 ? " octave" : " octaves")
              + (octave < expected ? " lower" : " higher")
              + " than the "
              + check.getText()
              + " after it says");
    }
  }

  /** \octaveCheck c' in a \relative: a c without marks must be this one here; it moves nothing */
  void checkOctave(LunaParser.OctaveCheckContext ctx) {
    if (!reader.previous.isPresent()) {
      throw CompileError.at(
          ctx,
          "an \\octaveCheck is only for a \\relative, where the octave of a note depends on the one"
              + " before it");
    }
    Pitch expected = SymbolReader.absolute(ctx.pitch());
    int away = expected.steps() - reader.previous.get();
    if (Math.abs(away) > 3) {
      int marks = away > 0 ? (away + 3) / 7 : (3 - away) / 7;
      throw CompileError.at(
          ctx,
          "the notes before this "
              + TokenCheck.written(ctx)
              + " have gone to another octave: they are "
              + marks
              + (marks == 1 ? " octave" : " octaves")
              + (away > 0 ? " lower" : " higher")
              + " than it says");
    }
  }

  /** The names of drums are only in a \drummode, on a drum staff, and there are no others */
  private void checkName(LunaParser.PitchContext ctx) {
    boolean isDrum = DrumReader.isDrum(ctx);
    boolean isForDrums = reader.staff.isPresent() && StaffReader.isForDrums(reader.staff.get());
    if (!isDrum && (reader.isInDrumMode || isForDrums)) {
      throw CompileError.at(
          ctx,
          ctx.getText()
              + LunaError.DRUM_NAMES
              + (reader.isInDrumMode ? "" : ", in a \\drummode { }"));
    }
    if (isDrum && !reader.isInDrumMode) {
      throw CompileError.at(
          ctx,
          ctx.getText()
              + " is the name of a drum, which needs a \\drummode, as in \\new DrumStaff"
              + " \\drummode { bd4 sn }");
    }
    if (isDrum && reader.staff.isPresent() && !isForDrums) {
      throw CompileError.at(
          ctx, "drums need a staff of their own, as in \\new DrumStaff \\drummode { bd4 sn }");
    }
  }

  /** The pitch written there, moved by every \transpose, \inversion and so on around it */
  Pitch transposed(Pitch written, Token name) {
    Pitch moved = moved(written, reader.transposed, name, "\\transpose");
    Optional<PitchTurn> turn = reader.turn;
    while (turn.isPresent()) {
      moved = turn.get().turned(moved, name);
      turn = turn.get().around;
    }
    return moved;
  }

  /**
   * @param command what moves it, for the error when no accidental is enough
   */
  static Pitch moved(Pitch written, Interval interval, Token name, String command) {
    int accidental = written.accidentalAfter(interval);
    if (Math.abs(accidental) > Music.MOST_QUARTER_TONES) {
      throw CompileError.at(
          name,
          command
              + " gives this "
              + name.getText()
              + " "
              + Pitch.signs(accidental)
              + ", but a note has at most 2: transpose to the same pitch by another name, such as"
              + " des for cis");
    }
    return written.movedBy(interval);
  }

  /** The same for a note, which may be followed by others that are as long: c4*2/3 d e */
  Length length(LunaParser.NoteLengthContext given, ParserRuleContext noteOrRest, String text) {
    if (!Tree.has(given)) {
      return repeated(noteOrRest, text);
    }
    Length length = length(given.length(), noteOrRest, text);
    if (Tree.has(given.factor)) {
      length = SymbolReader.multiplied(length, given.factor);
      reader.times = length.times;
      reader.parts = length.parts;
    }
    return length;
  }

  /**
   * 4. -> a dotted quarter; a missing length repeats the one before, or is an error without one
   *
   * @param text the note, chord or rest as it is written, without a length
   */
  Length length(LunaParser.LengthContext given, ParserRuleContext noteOrRest, String text) {
    if (!Tree.has(given)) {
      return repeated(noteOrRest, text);
    }
    reader.isMultiplied = false;
    Length length = SymbolReader.written(given);
    reader.duration = Optional.of(length.duration);
    reader.dots = length.dots;
    reader.times = 1;
    reader.parts = 1;
    return new Length(reader.duration.get(), reader.dots).multiplied(reader.times, reader.parts);
  }

  /** The length before, for a note or rest without one of its own */
  private Length repeated(ParserRuleContext noteOrRest, String text) {
    if (!reader.duration.isPresent()) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: it is the first in its staff or music block, so there is no length to repeat");
    }
    if (reader.isMultiplied) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: the one before it has a *, which is not repeated");
    }
    reader.isMultiplied = false;
    return new Length(reader.duration.get(), reader.dots).multiplied(reader.times, reader.parts);
  }

  /** \tempo "Allegro" 4. = 60 -> the words, and 60 dotted quarters a minute */
  Item tempo(LunaParser.TempoContext ctx) {
    reader.lastTempoWords = Tree.has(ctx.speed()) ? Optional.<Token>empty() : Optional.of(ctx.stop);
    Optional<List<TextPart>> words = Optional.empty();
    if (Tree.has(ctx.words)) {
      words = Optional.of(MarkupReader.plain(ctx.words, TextStyle.ofTempo()));
    } else if (Tree.has(ctx.markup())) {
      words = Optional.of(MarkupReader.parts(ctx.markup(), TextStyle.ofTempo()));
    }
    Tempo tempo =
        Tree.has(ctx.speed())
            ? SymbolReader.tempo(words, ctx.speed())
            : new Tempo.Builder().words(words).perMinute(0).fastest(0).build();
    return Item.tempo(new TempoMark(tempo, ctx.start));
  }

  /** \key d \major inside \transpose c d -> E major */
  KeyMark transposedKey(LunaParser.KeySignatureContext ctx) {
    reader.checkNotForDrums(ctx);
    Key key = SymbolReader.key(ctx);
    Pitch tonic =
        new Pitch.Builder().letter(key.letter).accidental(key.accidental).octave(0).build();
    // Only a \transpose moves a key: an \inversion around it leaves it as it is
    Token name = ctx.NOTE_NAME().getSymbol();
    Pitch moved = moved(tonic, reader.transposed, name, "\\transpose");
    Optional<PitchTurn> turn = reader.turn;
    while (turn.isPresent()) {
      moved = moved(moved, turn.get().transposed, name, "\\transpose");
      turn = turn.get().around;
    }
    if (moved.isBetweenKeys()) {
      throw CompileError.at(
          ctx,
          "\\transpose gives this key a quarter tone, which no key signature has: leave the \\key"
              + " out, or transpose by semitones");
    }
    return new KeyMark(
        new Key.Builder().letter(moved.letter).accidental(moved.accidental).mode(key.mode).build(),
        ctx);
  }
}
