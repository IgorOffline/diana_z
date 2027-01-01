package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * << \context Voice = "alto" { c''4 } \\ { e'4 } >> inside the voice "alto": that one goes on in
 * the first { }, which is written in a simpler way before the parser
 */
final class VoiceGoesOn {
  /** Those of the second, third and fourth part of a << \\ >> */
  private static final List<String> NUMBERS =
      Arrays.asList("\\voiceTwo", "\\voiceThree", "\\voiceFour");

  /**
   * What the \new Voice of a part that was between \\ is written as, so that a << >> right after it
   * can tell it from one written by hand, and go on with it
   */
  static final String UNNAMED = "\\context";

  private final VoiceContext words;
  private final List<Token> all;

  VoiceGoesOn(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i + 1 < all.size(); i++) {
      if (type(i) == LunaLexer.SIM_START && words.isContext(i + 1) && isInVoice(i)) {
        take(i + 1);
      }
    }
  }

  private int type(int place) {
    return place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /** Whether the << here is in the voice that the \context after it goes on with */
  private boolean isInVoice(int place) {
    String name = words.name(place + 1);
    int voice = place - 1;
    while (voice >= 0 && !(words.isVoice(voice) && end(voice) > place)) {
      voice--;
    }
    if (name.isEmpty() || voice < 0 || !words.name(voice).equals(name)) {
      return false;
    }
    // Between two \\ it would be in another voice, without a name
    for (int i = words.afterName(voice + 2); i < place; i++) {
      if (type(i) == LunaLexer.SIM_START && words.afterMusic(i) > place && hasNextVoice(i)) {
        return false;
      }
    }
    return true;
  }

  private int end(int voice) {
    return words.afterMusic(words.afterName(voice + 2));
  }

  private boolean hasNextVoice(int start) {
    int depth = 0;
    for (int i = start; i < words.afterMusic(start); i++) {
      depth += TokenCheck.depthChange(all.get(i));
      if (depth == 1 && type(i) == LunaLexer.NEXT_VOICE) {
        return true;
      }
    }
    return false;
  }

  /**
   * \context Voice = "alto" { c''4 } \\ { e'4 } -> { c''4 } \new Voice = "2" { \voiceTwo { e'4 } }
   */
  private void take(int voice) {
    int music = words.afterName(voice + 2);
    List<Integer> nexts = new ArrayList<Integer>();
    int place = words.afterMusic(music);
    if (place == music) {
      return;
    }
    while (type(place) == LunaLexer.NEXT_VOICE && nexts.size() < NUMBERS.size()) {
      nexts.add(place);
      int end = words.afterMusic(place + 1);
      if (end == place + 1) {
        return;
      }
      place = end;
    }
    if (type(place) != LunaLexer.SIM_END && !(nexts.isEmpty() && words.isVoice(place))) {
      return;
    }
    for (int i = nexts.size() - 1; i >= 0; i--) {
      int next = nexts.get(i);
      Token start = all.get(next);
      all.add(words.afterMusic(next + 1), VoiceContext.as(start, LunaLexer.RBRACE, "}"));
      all.remove(next);
      all.addAll(
          next,
          Arrays.asList(
              VoiceContext.as(start, LunaLexer.NEW, UNNAMED),
              VoiceContext.as(start, LunaLexer.VOICE, "Voice"),
              VoiceContext.as(start, LunaLexer.EQUALS, "="),
              VoiceContext.as(start, LunaLexer.STRING, "\"" + (i + 2) + "\""),
              VoiceContext.as(start, LunaLexer.MUSIC_LBRACE, "{"),
              VoiceContext.as(start, LunaLexer.VOICE_NUMBER, NUMBERS.get(i))));
    }
    all.subList(voice, music).clear();
  }
}
