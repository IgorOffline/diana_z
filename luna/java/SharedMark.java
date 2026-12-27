package luna;

import luna.Music.RehearsalMark;
import org.antlr.v4.runtime.Token;

/** The rehearsal mark at one tick, for all staves */
final class SharedMark {
  final RehearsalMark mark;

  /** Where it is written first */
  final Token start;

  /** How many times it is written */
  int count = 1;

  /** Whether grace notes come after it, in any staff */
  boolean isBeforeGrace = false;

  SharedMark(RehearsalMark mark, Token start) {
    this.mark = mark;
    this.start = start;
  }
}
