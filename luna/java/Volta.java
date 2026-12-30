package luna;

import java.util.ArrayList;
import java.util.List;
import luna.Sheet.Ending;

/** Where a \repeat volta is, in ticks after the start of the music */
final class Volta {
  final LunaParser.RepeatContext ctx;
  final int start;
  int end;

  final List<Integer> endings = new ArrayList<Integer>();

  /** The passes of each of them */
  final List<Ending> passes = new ArrayList<Ending>();

  Volta(LunaParser.RepeatContext ctx, int start) {
    this.ctx = ctx;
    this.start = start;
  }

  /** Where the last ending starts, when nothing is repeated after it; otherwise the end */
  int lastPart() {
    return endings.isEmpty() || lastGoesBack() ? end : endings.get(endings.size() - 1);
  }

  /** Whether the ending that is written last is also for a pass before the last one */
  boolean lastGoesBack() {
    return passes.get(passes.size() - 1).goesBack();
  }

  boolean isSame(Volta other) {
    return start == other.start
        && end == other.end
        && RepeatReader.passes(ctx) == RepeatReader.passes(other.ctx)
        && endings.equals(other.endings)
        && hasSamePasses(other);
  }

  private boolean hasSamePasses(Volta other) {
    for (int i = 0; i < passes.size(); i++) {
      if (!passes.get(i).isSame(other.passes.get(i))) {
        return false;
      }
    }
    return true;
  }
}
