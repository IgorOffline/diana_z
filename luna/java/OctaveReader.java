package luna;

import java.util.List;
import java.util.Optional;
import luna.Music.Interval;
import luna.Music.Pitch;

/** Reads for ItemReader what changes the octaves or pitches of the notes in it */
final class OctaveReader {
  /**
   * \relative without a start pitch starts from f (F3), so its first note means what it does in
   * absolute octaves
   */
  private static final Pitch RELATIVE_DEFAULT_START =
      new Pitch.Builder()
          .letter("F")
          .accidental("Natural")
          .octave(SymbolReader.OCTAVE_WITHOUT_MARKS)
          .build();

  private final ItemReader reader;

  OctaveReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * \relative c' { ... }: each note is put in the octave nearest the previous one (at most a fourth
   * away), then moved by its own ' and , marks; the start pitch is written in absolute octaves, f
   * (F3) when none is given
   */
  List<Item> relative(LunaParser.RelativeContext ctx) {
    reader.checkNotForDrums(ctx);
    reader.retrogradeReader.checkOctaves(ctx);
    // A \transpose in it is not \relative, and does not go by a \fixed around it either
    reader.octavesAround++;
    Optional<Integer> start = start(Optional.ofNullable(ctx.pitch()));
    List<Item> items = reader.items(ctx.body(), start, SymbolReader.OCTAVE_WITHOUT_MARKS);
    reader.octavesAround--;
    return items;
  }

  /** What the first note of a \relative is near to, in steps */
  private static Optional<Integer> start(Optional<LunaParser.PitchContext> written) {
    Pitch pitch =
        written.isPresent() ? SymbolReader.absolute(written.get()) : RELATIVE_DEFAULT_START;
    return Optional.of(pitch.steps());
  }

  /** \fixed c' { ... }: only the octave of this pitch counts, so fis' would do the same */
  List<Item> fixed(LunaParser.FixedContext ctx) {
    reader.checkNotForDrums(ctx);
    reader.retrogradeReader.checkOctaves(ctx);
    reader.octavesAround++;
    int octave = SymbolReader.absolute(ctx.pitch()).octave;
    List<Item> items = reader.items(ctx.body(), Optional.<Integer>empty(), octave);
    reader.octavesAround--;
    return items;
  }

  /** \transpose c d { c4 e } -> D3 and F#3 */
  List<Item> transpose(LunaParser.TransposeContext ctx) {
    reader.checkNotForDrums(ctx);
    Interval around = reader.transposed;
    reader.transposed =
        around.plus(
            Interval.between(SymbolReader.absolute(ctx.from), SymbolReader.absolute(ctx.to)));
    List<Item> items =
        reader.items(ctx.body(), Optional.<Integer>empty(), reader.octaveWithoutMarks);
    reader.transposed = around;
    return items;
  }

  /**
   * What is in a staff in \relative c' << \new Staff { } \new Staff { } >>
   *
   * @param before the last note of the staff before it in there, in steps; empty for the first one
   */
  List<Item> relativeItems(
      LunaParser.StaffContext ctx,
      LunaParser.RelativeStavesContext relative,
      Optional<Integer> before) {
    reader.previous = before.isPresent() ? before : start(Optional.ofNullable(relative.pitch()));
    reader.octavesAround++;
    List<Item> items = reader.items(ctx);
    reader.octavesAround--;
    return items;
  }
}
