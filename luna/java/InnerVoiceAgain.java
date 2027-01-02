package luna;

import java.util.ArrayList;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * { << { c''2 } \new Voice = "low" { e'2 } >> \context Voice = "low" { f'2 } } inside the music of
 * a staff: before the parser the "low" gets all of its music in the << >>, where the voice beside
 * it is silent for the rest
 */
final class InnerVoiceAgain {
  private final VoiceContext words;
  private final List<Token> all;

  InnerVoiceAgain(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (type(i) == LunaLexer.SIM_END) {
        int close = i;
        while (words.isContext(close + 1) && close > 0) {
          close = join(close);
        }
      }
    }
  }

  private int type(int place) {
    return place >= 0 && place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /**
   * Takes what is after this >> into the last voice before it
   *
   * @return where the >> is then; -1 when it stays there
   */
  private int join(int close) {
    int again = close + 1;
    String name = words.name(again);
    int open = ContextAgain.around(all, close);
    if (name.isEmpty() || type(ContextAgain.around(all, open)) != LunaLexer.MUSIC_LBRACE) {
      return -1;
    }
    // In any other place than the last one, the notes of the others would be read after these
    int voice = -1;
    for (int i = open + 1; i < close; i++) {
      boolean isHere = ContextAgain.around(all, i) == open;
      if (isHere && type(i) == LunaLexer.NEXT_VOICE) {
        return -1;
      }
      voice = isHere && words.isVoice(i) ? i : voice;
    }
    if (voice < 0 || !words.name(voice).equals(name)) {
      return -1;
    }
    int start = words.afterName(voice + 2);
    int next = words.afterName(again + 2);
    int end = words.afterBody(next);
    if (words.afterBody(start) != close || end <= next) {
      return -1;
    }
    List<Token> music = new ArrayList<Token>();
    music.add(VoiceContext.as(all.get(start), LunaLexer.MUSIC_LBRACE, "{"));
    music.addAll(words.inBraces(start, close));
    music.add(VoiceContext.as(all.get(again), LunaLexer.MEETING, all.get(again).getText()));
    music.addAll(words.inBraces(next, end));
    music.add(VoiceContext.as(all.get(end - 1), LunaLexer.RBRACE, "}"));
    music.add(all.get(close));
    all.subList(start, end).clear();
    all.addAll(start, music);
    return start + music.size() - 1;
  }
}
