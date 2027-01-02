package luna;

import java.util.ArrayList;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * \new Staff = "top" << \new Dynamics \with { alignAboveContext = "top" } { s1\p } { c'1 } >>: a
 * row of dynamics is never in a staff, so before the parser it goes in front of that one
 */
final class DynamicsAbove {
  private final VoiceContext words;
  private final List<Token> all;

  DynamicsAbove(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      boolean isStart = type(i) == LunaLexer.NEW || type(i) == LunaLexer.CONTEXT;
      if (isStart && type(i + 1) == LunaLexer.STAFF && !words.name(i).isEmpty()) {
        i += placeOf(i);
      }
    }
  }

  private int type(int place) {
    return place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /**
   * @return how many words are in front of this staff now
   */
  private int placeOf(int staff) {
    int open = words.afterName(staff + 2);
    if (type(open) == LunaLexer.WITH) {
      open = words.afterMusic(open);
    }
    if (type(open) != LunaLexer.SIM_START) {
      return 0;
    }
    int moved = 0;
    int place = open + 1;
    while (place < words.afterMusic(open + moved) - 1) {
      int end = words.isOpen(place) ? words.afterMusic(place) : place + 1;
      int options = words.afterName(place + 2);
      boolean isRow = type(place) == LunaLexer.NEW && type(place + 1) == LunaLexer.DYNAMICS;
      if (isRow && isAbove(options, words.name(staff + moved))) {
        int music = words.afterMusic(options);
        end = words.afterBody(music);
        List<Token> row = new ArrayList<Token>(all.subList(place, options));
        row.addAll(all.subList(music, end));
        all.subList(place, end).clear();
        all.addAll(staff + moved, row);
        moved += row.size();
        end = place + row.size();
      }
      place = end;
    }
    return moved;
  }

  /** Whether it is a \with that only has the name of this staff as its alignAboveContext */
  private boolean isAbove(int options, String name) {
    if (type(options) != LunaLexer.WITH) {
      return false;
    }
    StringBuilder text = new StringBuilder();
    for (Token token : all.subList(options + 1, words.afterMusic(options) - 1)) {
      text.append(token.getText().replaceAll("[\\s\"#]", ""));
    }
    return text.toString().equals("alignAboveContext=" + name);
  }
}
