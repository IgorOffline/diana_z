package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/** The beam of a chord that is written at one of its notes: <c[ e>8 d] is <c e>8[ d] */
final class ChordBeam {
  private static final List<Integer> LENGTH =
      Arrays.asList(
          LunaLexer.NUMBER,
          LunaLexer.BREVE,
          LunaLexer.LONGA,
          LunaLexer.DOT,
          LunaLexer.MULTIPLY,
          LunaLexer.FRACTION);

  private ChordBeam() {}

  /** Puts each [ and ] in a chord after it and its length */
  static void moveAll(List<Token> tokens) {
    List<Token> moved = new ArrayList<Token>();
    boolean isInChord = false;
    for (int i = 0; i < tokens.size(); i++) {
      int type = tokens.get(i).getType();
      if (type == LunaLexer.CHORD_START) {
        isInChord = true;
      } else if (isInChord && (type == LunaLexer.BEAM_START || type == LunaLexer.BEAM_END)) {
        moved.add(tokens.remove(i));
        i--;
      } else if (type == LunaLexer.CHORD_END) {
        isInChord = false;
        int end = i + 1;
        while (LENGTH.contains(tokens.get(end).getType())) {
          end++;
        }
        tokens.addAll(end, moved);
        moved.clear();
      }
    }
  }
}
