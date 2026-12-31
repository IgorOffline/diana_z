package luna;

import compiler.CompileError;
import java.util.List;
import java.util.Optional;
import luna.Music.Interval;
import org.antlr.v4.runtime.ParserRuleContext;

/** Reads an \inversion, \modalTranspose or \modalInversion for ItemReader */
final class TurnReader {

  private final ItemReader reader;

  TurnReader(ItemReader reader) {
    this.reader = reader;
  }

  /** \inversion c' d' { c'4 e' } -> D4 and Bb3 */
  List<Item> inversion(LunaParser.InversionContext ctx) {
    check(ctx);
    ScaleMove move =
        new ScaleMove.Builder()
            .from(SymbolReader.absolute(ctx.around))
            .to(SymbolReader.absolute(ctx.to))
            .build();
    return items(new Inversion(ctx.start, reader, move), ctx.body());
  }

  /** \modalTranspose c d { c d e f g a b } { c'4 e' } -> D4 and F4 */
  List<Item> modal(LunaParser.ModalContext ctx) {
    check(ctx);
    return items(new ModalTurn(ctx, reader), ctx.body());
  }

  private void check(ParserRuleContext ctx) {
    reader.checkNotForDrums(ctx);
    checkNotRelative(reader, ctx);
  }

  /** In a \relative, a note depends on the one before it, which is another one after these */
  static void checkNotRelative(ItemReader reader, ParserRuleContext ctx) {
    if (reader.previous.isPresent()) {
      String command = ctx.start.getText();
      throw CompileError.at(
          ctx,
          "a "
              + command
              + " inside \\relative is not supported: write the \\relative inside of it, as in "
              + command
              + (command.equals("\\retrograde") ? "" : " ...")
              + " \\relative { c'4 d }");
    }
  }

  private List<Item> items(PitchTurn turn, LunaParser.BodyContext body) {
    Optional<PitchTurn> turnAround = reader.turn;
    Interval transposedAround = reader.transposed;
    reader.turn = Optional.of(turn);
    reader.transposed = Interval.NONE;
    List<Item> items =
        reader.items(body, Optional.<Integer>empty(), SymbolReader.OCTAVE_WITHOUT_MARKS);
    reader.turn = turnAround;
    reader.transposed = transposedAround;
    return items;
  }
}
