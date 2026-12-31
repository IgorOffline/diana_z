package luna;

import compiler.CompileError;
import java.util.Optional;
import luna.Music.Interval;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/** A \modalTranspose or \modalInversion, which goes by the places of the notes in a scale */
final class ModalTurn extends PitchTurn {
  private final Scale scale;

  /** The place where a note at 0 goes */
  private final int start;

  private final boolean isInversion;

  ModalTurn(LunaParser.ModalContext ctx, ItemReader reader) {
    super(ctx.start, reader);
    scale = new Scale(ctx.scaleNote());
    isInversion = ctx.kind.getType() == LunaLexer.MODAL_INVERSION;
    int from = scale.place(SymbolReader.absolute(ctx.from), ctx.from, "this");
    int to = scale.place(SymbolReader.absolute(ctx.to), ctx.to, "this");
    start = isInversion ? to + from : to - from;
  }

  @Override
  Interval interval(Pitch written, Token name) {
    Optional<Integer> place = scale.place(written);
    if (!place.isPresent()) {
      throw CompileError.at(
          name,
          scale.notInScale(written, "this")
              + " of the "
              + command.getText()
              + " around it, so it has no place to go to");
    }
    Pitch turned = scale.at(isInversion ? start - place.get() : start + place.get());
    return Interval.between(written, turned);
  }
}
