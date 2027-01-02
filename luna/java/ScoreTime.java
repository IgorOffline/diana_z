package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * << { \time 3/4 \partial 4 } \new Staff { c'4 } >>: a part of a score that has no notes and no
 * staff, only what is for all staves. Before the parser it goes to the start of the first staff
 */
final class ScoreTime {
  private static final List<Integer> STAVES =
      Arrays.asList(LunaLexer.STAFF, LunaLexer.DRUM_STAFF, LunaLexer.RHYTHMIC_STAFF);

  private final VoiceContext words;
  private final List<Token> all;

  ScoreTime(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (type(i) == LunaLexer.SCORE) {
        int open = i;
        while (open < all.size() && type(open) != LunaLexer.SIM_START) {
          open = words.isOpen(open) ? words.afterMusic(open) : open + 1;
        }
        // A score may have a second << >> in its own
        while (type(open + 1) == LunaLexer.SIM_START) {
          open++;
        }
        placeIn(open + 1);
      }
    }
  }

  private int type(int place) {
    return place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  private void placeIn(int start) {
    int end = words.afterMusic(start);
    if (type(start) != LunaLexer.MUSIC_LBRACE || !hasOnlyTimes(start + 1, end - 1)) {
      return;
    }
    int staff = end;
    while (staff < all.size() && !isStaff(staff)) {
      boolean isOfGroup = type(staff) != LunaLexer.SCORE && type(staff) != LunaLexer.MUSIC;
      if (!isOfGroup) {
        return;
      }
      staff++;
    }
    if (staff == all.size()) {
      return;
    }
    int music = words.afterName(staff + 2);
    if (type(music) == LunaLexer.WITH) {
      music = words.afterMusic(music);
    }
    if (type(music) != LunaLexer.MUSIC_LBRACE && type(music) != LunaLexer.SIM_START) {
      return;
    }
    List<Token> times = new ArrayList<Token>(all.subList(start + 1, end - 1));
    all.addAll(music + 1, times);
    all.subList(start, end).clear();
  }

  private boolean isStaff(int place) {
    boolean isStart = type(place) == LunaLexer.NEW || type(place) == LunaLexer.CONTEXT;
    return isStart && STAVES.contains(type(place + 1));
  }

  /** Whether each of these is a \time or a \partial with its length; a \key is for one staff */
  private boolean hasOnlyTimes(int start, int end) {
    boolean isInTime = false;
    for (int i = start; i < end; i++) {
      boolean isTime = type(i) == LunaLexer.TIME || type(i) == LunaLexer.PARTIAL;
      if (!isTime && !isInTime || words.isOpen(i)) {
        return false;
      }
      boolean isValue = all.get(i).getText().matches("[0-9/,.*]+");
      if (!isTime && !isValue) {
        return false;
      }
      isInTime = true;
    }
    return end > start;
  }
}
