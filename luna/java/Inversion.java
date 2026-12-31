package luna;

import luna.Music.Interval;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/** \inversion c' d' { ... }: an e', a third over the c', is a third under the d' */
final class Inversion extends PitchTurn {
  private final Interval startToEnd;
  private final Pitch start;

  Inversion(Token command, ItemReader reader, ScaleMove move) {
    super(command, reader);
    this.start = move.from;
    this.startToEnd = Interval.between(move.from, move.to);
  }

  @Override
  Interval interval(Pitch written, Token name) {
    // To the start pitch, as far again, and from there on to the other one
    Interval back = Interval.between(written, start);
    return back.plus(back).plus(startToEnd);
  }
}
