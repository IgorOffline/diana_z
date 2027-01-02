package luna;

import java.util.ArrayList;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * << \new Staff = "up" { c''1 } \new Staff { c1 } \context Staff = "up" { e'1 } >>: both parts of
 * the staff "up" play at the same time, so before the parser they become \new Staff = "up" << {
 * c''1 } { e'1 } >>. In the staff "up" itself a \context Staff = "up" says nothing new
 */
final class StaffAgain {
  private final VoiceContext words;
  private final List<Token> all;

  StaffAgain(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (isStaff(i) && !words.name(i).isEmpty()) {
        takeInner(i);
      }
    }
    for (int i = 0; i < all.size(); i++) {
      if (type(i) == LunaLexer.CONTEXT && type(i + 1) == LunaLexer.STAFF && join(i)) {
        // What is at this place now is what came after it
        i--;
      }
    }
  }

  private int type(int place) {
    return place >= 0 && place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  private boolean isStaff(int place) {
    boolean isStart = type(place) == LunaLexer.NEW || type(place) == LunaLexer.CONTEXT;
    return isStart && type(place + 1) == LunaLexer.STAFF;
  }

  /** \new Staff = "up" << \context Staff = "up" { c''1 } >> -> \new Staff = "up" << { c''1 } >> */
  private void takeInner(int staff) {
    String name = words.name(staff);
    int start = words.afterName(staff + 2);
    if (type(start) == LunaLexer.WITH) {
      start = words.afterMusic(start);
    }
    int i = start;
    while (i < words.afterBody(start)) {
      if (!isStaff(i)) {
        i++;
        continue;
      }
      int music = words.afterName(i + 2);
      boolean isSame = type(i) == LunaLexer.CONTEXT && words.name(i).equals(name);
      if (isSame && type(music) != LunaLexer.WITH) {
        all.subList(i, music).clear();
      } else {
        // What is in another staff is not in this one
        i = Math.max(words.afterBody(music), i + 1);
      }
    }
  }

  private boolean join(int place) {
    String name = words.name(place);
    int around = ContextAgain.around(all, place);
    if (name.isEmpty() || type(around) != LunaLexer.SIM_START) {
      return false;
    }
    int first = -1;
    for (int i = around + 1; i < place; i++) {
      if (isStaff(i) && words.name(i).equals(name) && ContextAgain.around(all, i) == around) {
        first = i;
      }
    }
    int start = words.afterName(place + 2);
    int end = words.afterBody(start);
    // A \with or an \addlyrics would be for another part of the staff than the one it is at
    boolean isPlain = type(start) != LunaLexer.WITH && type(end) != LunaLexer.ADD_LYRICS;
    if (first < 0 || !isPlain || end <= start) {
      return false;
    }
    int firstStart = words.afterName(first + 2);
    if (type(firstStart) == LunaLexer.WITH) {
      firstStart = words.afterMusic(firstStart);
    }
    int firstEnd = words.afterBody(firstStart);
    if (firstEnd <= firstStart || firstEnd > place) {
      return false;
    }
    if (isNumbered(firstStart, firstEnd) || isNumbered(start, end)) {
      // Voices between \\ cannot be parts of a staff with others
      return false;
    }
    List<Token> parts = new ArrayList<Token>();
    parts.add(VoiceContext.as(all.get(firstStart), LunaLexer.SIM_START, "<<"));
    parts.addAll(partsOf(firstStart, firstEnd));
    parts.addAll(partsOf(start, end));
    parts.add(VoiceContext.as(all.get(end - 1), LunaLexer.SIM_END, ">>"));
    all.subList(place, end).clear();
    all.subList(firstStart, firstEnd).clear();
    all.addAll(firstStart, parts);
    return true;
  }

  /** Whether it is a << { } \\ { } >> */
  private boolean isNumbered(int start, int end) {
    int depth = 0;
    for (int i = start; i < end; i++) {
      depth += TokenCheck.depthChange(all.get(i));
      if (depth == 1 && type(i) == LunaLexer.NEXT_VOICE) {
        return type(start) == LunaLexer.SIM_START;
      }
    }
    return false;
  }

  /** What is in a << >>, and anything else as it is, as one part */
  private List<Token> partsOf(int start, int end) {
    boolean isOpen = type(start) == LunaLexer.SIM_START && words.afterMusic(start) == end;
    return new ArrayList<Token>(isOpen ? all.subList(start + 1, end - 1) : all.subList(start, end));
  }
}
