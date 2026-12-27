package luna;

import luna.Music.RehearsalMark;
import org.antlr.v4.runtime.Token;

/** The rehearsal mark at one tick, for all staves */
final class SharedMark {
  final RehearsalMark mark;

  final Token start;

  int count = 1;

  boolean isBeforeGrace = false;

  SharedMark(RehearsalMark mark, Token start) {
    this.mark = mark;
    this.start = start;
  }
}
