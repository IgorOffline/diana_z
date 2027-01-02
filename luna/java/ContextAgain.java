package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * A \context Staff inside that same staff, and a \context Voice = "alto" after the end of an
 * earlier "alto": both are written in a simpler way before the parser, where that means the same
 */
final class ContextAgain {
  /** What may be before a \context Staff in its staff, as no voice has notes there yet */
  private static final Set<Integer> SETTINGS =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.MUSIC_LBRACE,
              LunaLexer.SIM_START,
              LunaLexer.RBRACE,
              LunaLexer.SIM_END,
              LunaLexer.EQUALS,
              LunaLexer.STRING,
              LunaLexer.BARE_NAME,
              LunaLexer.NEW,
              LunaLexer.CONTEXT,
              LunaLexer.VOICE,
              LunaLexer.RELATIVE,
              LunaLexer.NOTE_NAME,
              LunaLexer.OCTAVE_UP,
              LunaLexer.OCTAVE_DOWN,
              LunaLexer.CLEF,
              LunaLexer.CLEF_NAME,
              LunaLexer.KEY,
              LunaLexer.SCALE,
              LunaLexer.TIME,
              LunaLexer.FRACTION,
              LunaLexer.HEAD_MERGE,
              LunaLexer.SET_INSTRUMENT,
              LunaLexer.LANGUAGE));

  /** What may be after its music, up to the end of the staff */
  private static final Set<Integer> ENDS =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.RBRACE,
              LunaLexer.SIM_END,
              LunaLexer.SET_INSTRUMENT,
              LunaLexer.EQUALS,
              LunaLexer.STRING));

  /** Music that leaves nothing behind for what comes later in the same voice */
  private static final Set<Integer> PLAIN =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.MUSIC_LBRACE,
              LunaLexer.RBRACE,
              LunaLexer.NOTE_NAME,
              LunaLexer.OCTAVE_UP,
              LunaLexer.OCTAVE_DOWN,
              LunaLexer.NUMBER,
              LunaLexer.DOT,
              LunaLexer.REST,
              LunaLexer.CHORD_START,
              LunaLexer.CHORD_END,
              LunaLexer.BEAM_START,
              LunaLexer.BEAM_END,
              LunaLexer.SLUR_START,
              LunaLexer.SLUR_END,
              LunaLexer.TUPLET,
              LunaLexer.FRACTION,
              LunaLexer.BAR_CHECK));

  private static final List<Integer> PLAYED =
      Arrays.asList(
          LunaLexer.NOTE_NAME,
          LunaLexer.REST,
          LunaLexer.SKIP_REST,
          LunaLexer.SKIP_LENGTH,
          LunaLexer.BAR_REST);

  private final VoiceContext words;
  private final List<Token> all;

  ContextAgain(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      takeStaff(i);
    }
    for (int i = 0; i < all.size(); i++) {
      unwrap(i);
    }
    // From the last one, as each of them goes by the name of the one before it
    for (int i = all.size() - 1; i > 0; i--) {
      renew(i);
    }
  }

  private int type(int place) {
    return place >= 0 && place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /**
   * \new Staff { \clef bass \context Staff << \new Voice { c4 } \new Voice { e4 } >> } -> \new
   * Staff { \clef bass << \new Voice { c4 } \new Voice { e4 } >> }
   */
  private void takeStaff(int place) {
    if (type(place) != LunaLexer.CONTEXT || type(place + 1) != LunaLexer.STAFF) {
      return;
    }
    int staff = place - 1;
    while (SETTINGS.contains(type(staff))) {
      staff--;
    }
    boolean isStart = type(staff - 1) == LunaLexer.NEW || type(staff - 1) == LunaLexer.CONTEXT;
    if (type(staff) != LunaLexer.STAFF || !isStart) {
      return;
    }
    String name = words.name(place);
    int depth = depthIn(staff, place);
    boolean isSame = name.isEmpty() || name.equals(words.name(staff - 1));
    int music = words.afterName(place + 2);
    if (depth > 0 && isSame && hasOwnVoices(music) && endsStaff(words.afterMusic(music), depth)) {
      all.subList(place, music).clear();
    }
  }

  /** How many { and << of the staff are open at this place; 0 when its music is over */
  private int depthIn(int staff, int place) {
    int depth = 0;
    for (int i = staff; i < place; i++) {
      int change = TokenCheck.depthChange(all.get(i));
      depth += change;
      if (change < 0 && depth == 0) {
        return 0;
      }
    }
    return depth;
  }

  /** Whether it is a { }, or a << >> where each part has a \new Voice */
  private boolean hasOwnVoices(int music) {
    if (type(words.afterTurns(music)) == LunaLexer.MUSIC_LBRACE) {
      return true;
    }
    if (type(music) != LunaLexer.SIM_START) {
      return false;
    }
    int place = music + 1;
    while (type(place) != LunaLexer.SIM_END) {
      if (!words.isVoice(place)) {
        return false;
      }
      int start = words.afterName(place + 2);
      place = words.afterMusic(start);
      if (place == start) {
        return false;
      }
    }
    return true;
  }

  private boolean endsStaff(int place, int depth) {
    int left = depth;
    for (int i = place; left > 0; i++) {
      if (!ENDS.contains(type(i))) {
        return false;
      }
      left += TokenCheck.depthChange(all.get(i));
    }
    return true;
  }

  /** << { c''4 } { \new Voice { e'4 } } >> -> << { c''4 } \new Voice { e'4 } >> */
  private void unwrap(int place) {
    int before = type(place - 1);
    boolean isPart =
        before == LunaLexer.SIM_START
            || before == LunaLexer.SIM_END
            || before == LunaLexer.RBRACE && words.kindBefore(place) == 0;
    if (type(place) != LunaLexer.MUSIC_LBRACE || !isPart || !words.isVoice(place + 1)) {
      return;
    }
    int around = around(place);
    int end = words.afterMusic(words.afterName(place + 3));
    if (type(around) == LunaLexer.SIM_START
        && !hasNextVoice(around)
        && type(end) == LunaLexer.RBRACE) {
      all.remove(end);
      all.remove(place);
    }
  }

  private int around(int place) {
    return around(all, place);
  }

  /** The { or << that this place is directly in, or -1 */
  static int around(List<Token> all, int place) {
    int depth = 0;
    for (int i = place - 1; i >= 0; i--) {
      depth += TokenCheck.depthChange(all.get(i));
      if (depth > 0) {
        return i;
      }
    }
    return -1;
  }

  /** Whether there is a \\ directly in this << >> */
  private boolean hasNextVoice(int start) {
    int depth = 0;
    for (int i = start; i < all.size(); i++) {
      depth += TokenCheck.depthChange(all.get(i));
      if (depth == 0) {
        return false;
      }
      if (depth == 1 && type(i) == LunaLexer.NEXT_VOICE) {
        return true;
      }
    }
    return false;
  }

  /**
   * << { } \new Voice = "alto" { } >> c4 << { } \context Voice = "alto" { } >>: the first "alto"
   * has ended, so the other one is a \new Voice
   */
  private void renew(int place) {
    String name = words.isContext(place) ? words.name(place) : "";
    if (name.isEmpty() || type(around(place)) != LunaLexer.SIM_START || isSung(name)) {
      return;
    }
    int before = place - 1;
    while (before > 0 && !(words.isVoice(before) && words.name(before).equals(name))) {
      before--;
    }
    if (before <= 0 || !hasEnded(before, place)) {
      return;
    }
    CommonToken start = new CommonToken(all.get(place));
    start.setType(LunaLexer.NEW);
    start.setText("\\new");
    all.subList(place + 2, words.afterName(place + 2)).clear();
    all.set(place, start);
  }

  /** Whether a \lyricsto looks for the voice with this name */
  private boolean isSung(String name) {
    for (Token token : all) {
      if (token.getType() == LunaLexer.LYRICS_TO
          && token.getText().matches("\\\\lyricsto\\s*\"?\\Q" + name + "\\E(\\W[\\s\\S]*)?")) {
        return true;
      }
    }
    return false;
  }

  /** Whether the voice at the first place is over at the other one, or leaves nothing for it */
  private boolean hasEnded(int voice, int next) {
    int start = words.afterName(voice + 2);
    int around = around(voice);
    if (type(around) != LunaLexer.SIM_START || words.afterMusic(around) > next) {
      return false;
    }
    // Whether notes are played in the music around both, and then in each { or << that is open
    List<Boolean> arePlayed = new ArrayList<Boolean>();
    List<Integer> opened = new ArrayList<Integer>();
    arePlayed.add(false);
    boolean isGrace = false;
    boolean hasBarCheck = false;
    for (int i = words.afterMusic(around); i < next; i++) {
      int type = type(i);
      int last = opened.size();
      int change = TokenCheck.depthChange(all.get(i));
      isGrace |= type == LunaLexer.GRACE || type == LunaLexer.AFTER_GRACE;
      if (type == LunaLexer.STAFF || type == LunaLexer.VARIABLE || type == LunaLexer.MUSIC) {
        return false;
      }
      if (change > 0) {
        opened.add(type);
        arePlayed.add(false);
      } else if (change < 0 && last > 0) {
        opened.remove(last - 1);
        boolean isPlayed = arePlayed.remove(last);
        arePlayed.set(last - 1, arePlayed.get(last - 1) || isPlayed);
      } else if (change < 0 && type == LunaLexer.SIM_END) {
        // What comes next may be at the same time
        return false;
      } else if (PLAYED.contains(type) && type(i - 1) != LunaLexer.KEY && !isGrace) {
        arePlayed.set(last, true);
      }
      hasBarCheck |= type == LunaLexer.BAR_CHECK;
    }
    boolean isPlayed = arePlayed.get(0);
    for (int i = 0; i < opened.size(); i++) {
      isPlayed |= opened.get(i) == LunaLexer.MUSIC_LBRACE && arePlayed.get(i + 1);
    }
    return isPlayed || hasBarCheck && leavesNothing(start, words.afterName(next + 2));
  }

  /**
   * Whether the music of a voice that goes on right after a barline looks the same in a new one: it
   * starts with its own \stemDown, for example, and nothing else is in force
   */
  private boolean leavesNothing(int start, int next) {
    int first = next + 1;
    boolean isNumbered = type(first) == LunaLexer.VOICE_NUMBER;
    if (type(next) != LunaLexer.MUSIC_LBRACE || !isNumbered && !isStem(first)) {
      return false;
    }
    if (!isNumbered && all.get(first).getText().endsWith("Neutral")) {
      return false;
    }
    for (int i = start; i < words.afterMusic(start); i++) {
      boolean isNumber = isNumbered && type(i) == LunaLexer.VOICE_NUMBER;
      if (!PLAIN.contains(type(i)) && !isNumber && !isStem(i)) {
        return false;
      }
    }
    return true;
  }

  private boolean isStem(int place) {
    return type(place) == LunaLexer.DIRECTION && all.get(place).getText().startsWith("\\stem");
  }
}
