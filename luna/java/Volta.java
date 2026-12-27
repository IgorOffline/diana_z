package luna;

import java.util.ArrayList;
import java.util.List;

/** Where a \repeat volta is, in ticks after the start of the music */
final class Volta {
  final LunaParser.RepeatContext ctx;
  final int start;
  int end;

  /** Where each of its endings starts */
  final List<Integer> endings = new ArrayList<Integer>();

  Volta(LunaParser.RepeatContext ctx, int start) {
    this.ctx = ctx;
    this.start = start;
  }

  /** Where the last ending starts, after which nothing is repeated; the end when it has none */
  int lastPart() {
    return endings.isEmpty() ? end : endings.get(endings.size() - 1);
  }

  boolean isSame(Volta other) {
    return start == other.start
        && end == other.end
        && RepeatReader.passes(ctx) == RepeatReader.passes(other.ctx)
        && endings.equals(other.endings);
  }
}
