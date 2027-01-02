package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * << \new Staff { c'1 } \set Staff.midiInstrument = "violin" \new Lyrics ... >>: between the staves
 * of a score it is for the first one of them, if that is before it. Before the parser it goes to
 * the start of the music there
 */
final class FirstStaffSetting {
  private static final List<Integer> STAVES =
      Arrays.asList(
          LunaLexer.STAFF, LunaLexer.DRUM_STAFF, LunaLexer.RHYTHMIC_STAFF, LunaLexer.TAB_STAFF);

  /** \set Staff.midiInstrument, = and "violin" */
  private static final int LENGTH = 3;

  private final VoiceContext words;
  private final List<Token> all;

  FirstStaffSetting(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 1; i + 2 < all.size(); i++) {
      if (isSetting(i)) {
        move(i);
      }
    }
  }

  private boolean isSetting(int place) {
    int type = all.get(place).getType();
    return (type == LunaLexer.SET_INSTRUMENT || type == LunaLexer.SET_NAME)
        && all.get(place).getText().matches("(?s)\\\\set\\s+Staff\\s*\\..*")
        && all.get(place + 1).getType() == LunaLexer.EQUALS
        && all.get(place + 2).getType() == LunaLexer.STRING;
  }

  private void move(int place) {
    // Only << >> may be around it, up to those of the score
    int score = -1;
    int around = ContextAgain.around(all, place);
    while (around >= 0) {
      boolean isPlain =
          all.get(around).getType() == LunaLexer.SIM_START && words.kindBefore(around) == 0;
      if (!isPlain) {
        return;
      }
      score = around;
      around = ContextAgain.around(all, around);
    }
    int staff = score + 1;
    while (staff < place && !isStaff(staff)) {
      staff++;
    }
    if (score < 0 || staff == place) {
      return;
    }
    int start = startOfMusic(staff);
    if (!words.isOpen(start) || hasSame(start, words.afterMusic(start), all.get(place))) {
      return;
    }
    List<Token> setting = new ArrayList<Token>(all.subList(place, place + LENGTH));
    all.subList(place, place + LENGTH).clear();
    // Between the voices of << { } \\ { } >> there is no place for it, so the first one has it
    int voice = words.afterTurns(start + 1);
    boolean hasVoices =
        all.get(start).getType() == LunaLexer.SIM_START
            && all.get(voice).getType() == LunaLexer.MUSIC_LBRACE;
    all.addAll(hasVoices ? voice + 1 : start + 1, setting);
  }

  private boolean isStaff(int place) {
    int type = all.get(place).getType();
    return (type == LunaLexer.NEW || type == LunaLexer.CONTEXT)
        && STAVES.contains(all.get(place + 1).getType());
  }

  /** The { or << of a staff, after its name, its \with and a \relative */
  private int startOfMusic(int staff) {
    int music = words.afterName(staff + 2);
    if (all.get(music).getType() == LunaLexer.WITH) {
      music = words.afterMusic(music);
    }
    return words.afterTurns(music);
  }

  /** Whether the staff sets the same itself, which would count then, and not this one */
  private boolean hasSame(int start, int end, Token setting) {
    String name = property(setting);
    for (Token token : all.subList(start, end)) {
      if (token.getType() == setting.getType() && property(token).equals(name)) {
        return true;
      }
    }
    return false;
  }

  private static String property(Token setting) {
    return setting.getText().replaceAll("(?s).*\\.\\s*", "");
  }
}
