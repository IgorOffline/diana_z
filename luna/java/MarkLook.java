package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.RehearsalMark;
import org.antlr.v4.runtime.Token;

/**
 * Where the rehearsal marks of a score are drawn, by each \override Score.RehearsalMark... in any
 * of its staves, and how they are written, by each \set Score.rehearsalMarkFormatter: it holds for
 * the marks at its own time and after it, whichever staff has them
 */
final class MarkLook {

  /** Every such \override by the tick it is at, in order, and those of one tick as they are read */
  private final TreeMap<Integer, List<Token>> changes = new TreeMap<Integer, List<Token>>();

  void add(Token change, int position) {
    if (!changes.containsKey(position)) {
      changes.put(position, new ArrayList<Token>());
    }
    changes.get(position).add(change);
  }

  /** When all staves are read */
  void addTo(Map<Integer, SharedMark> marks) {
    for (Map.Entry<Integer, SharedMark> mark : marks.entrySet()) {
      SignLook look = new SignLook();
      for (Map.Entry<Integer, List<Token>> each : changes.headMap(mark.getKey(), true).entrySet()) {
        for (Token change : each.getValue()) {
          look.change(change, false);
        }
        if (each.getKey() < mark.getKey()) {
          // A \once is only for a mark at its own time
          look.endOnce();
        }
      }
      addTo(mark.getValue().mark, look);
    }
  }

  private static void addTo(RehearsalMark mark, SignLook look) {
    Optional<Token> offset = look.now(SignLook.MARK + "." + SignLook.OFFSET);
    if (offset.isPresent()) {
      mark.offset = SignLook.offset(offset.get());
    }
    mark.format = look.now(MarkFormat.NAME);
    Optional<Token> alignment = look.now(SignLook.MARK + "." + SignLook.ALIGNMENT);
    if (alignment.isPresent()) {
      mark.side = Optional.of(SignLook.side(alignment.get()));
    }
    Optional<Token> direction = look.now(SignLook.MARK + "." + SignLook.DIRECTION);
    if (direction.isPresent()) {
      mark.isUnder = DirectionRule.value(direction.get()).matches("#DOWN|#-1");
    }
    Optional<Token> visibility = look.now(SignLook.MARK + "." + SignLook.VISIBILITY);
    if (visibility.isPresent()) {
      mark.line = SignLook.line(visibility.get());
    }
    if (look.now(SignLook.MARK + "." + SignLook.SYMBOLS).isPresent()) {
      mark.atTime = Optional.of(SignLook.atTime(alignment));
    }
  }
}
