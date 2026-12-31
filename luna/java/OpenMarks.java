package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.TreeMap;
import luna.Marking.SlurPoint;
import org.antlr.v4.runtime.Token;

/** The slurs, ties, lines and so on that are open after some notes, for a \partCombine */
final class OpenMarks {
  /** Those that a \partCombine looks at: where the parts are together, both have them */
  private final TreeMap<String, Token> shared = new TreeMap<String, Token>();

  /** Those that a \partCombine does not look at when it chooses the voices */
  private final TreeMap<String, Token> other = new TreeMap<String, Token>();

  void add(Item item) {
    MarkTokenGroup marks = item.marks;
    if (item.isNote()) {
      shared.remove("tie");
      other.remove("slide");
    }
    if (marks.dynamic.isPresent()) {
      shared.remove("hairpin");
    }
    change(shared, "hairpin", marks.hairpin, marks.hairpinEnd);
    change(shared, "beam", marks.beamStart, marks.beamEnd);
    change(shared, "tie", marks.anyTie(), Optional.<Token>empty());
    change(other, "slide", marks.slide, Optional.<Token>empty());
    change(other, "trill", marks.trill.start, marks.trill.end);
    change(other, "words", marks.words.start, marks.words.end);
    change(other, "melisma", marks.melismaStart, marks.melismaEnd);
    for (boolean isStart : new boolean[] {false, true}) {
      for (SlurToken slur : marks.slurs) {
        SlurPoint point = slur.point;
        TreeMap<String, Token> open = point.isPhrase ? other : shared;
        String name = "slur " + point.isPhrase + point.label;
        if (point.isStart && isStart) {
          open.put(name, slur.token);
        } else if (!point.isStart && !isStart) {
          open.remove(name);
        }
      }
    }
  }

  private static void change(
      TreeMap<String, Token> open, String name, Optional<Token> start, Optional<Token> end) {
    if (end.isPresent()) {
      open.remove(name);
    }
    if (start.isPresent()) {
      open.put(name, start.get());
    }
  }

  /** All that are open now, by the sign that started each one */
  List<Token> all() {
    List<Token> all = new ArrayList<Token>(shared.values());
    all.addAll(other.values());
    return all;
  }

  /** Whether it is one that a \partCombine looks at when it chooses the voices */
  boolean isShared(Token start) {
    return shared.containsValue(start);
  }
}
