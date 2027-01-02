package luna;

import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * Finds each \context Voice = "alto" that plays at the same time as the "alto" itself: beside it in
 * \new Staff << \new Voice = "alto" { e'4 } \context Voice = "alto" { g'4 } >>, or in the music of
 * another voice there. Before the parser it gets a word of its own, as it starts no voice
 */
final class JoinedVoice {
  private final VoiceContext words;
  private final List<Token> all;

  JoinedVoice(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (words.isContext(i) && isJoined(i)) {
        all.set(i, VoiceContext.as(all.get(i), LunaLexer.JOINED, all.get(i).getText()));
      }
    }
  }

  private boolean isJoined(int place) {
    String name = words.name(place);
    boolean isPlain = all.get(place + 1).getType() == LunaLexer.VOICE;
    if (!isPlain || name.isEmpty()) {
      return false;
    }
    int around = ContextAgain.around(all, place);
    boolean isBeside = around >= 0 && isSimultaneous(around);
    if (isBeside && !isStaff(around)) {
      return false;
    }
    while (around >= 0 && !isSimultaneous(around)) {
      around = ContextAgain.around(all, around);
    }
    return around >= 0 && hasVoice(around, place, name, !isBeside);
  }

  private boolean isSimultaneous(int place) {
    return all.get(place).getType() == LunaLexer.SIM_START;
  }

  private boolean isStaff(int place) {
    return words.kindBefore(place) == LunaLexer.STAFF;
  }

  /** Whether the voice with this name is directly in the <<, and not around this place */
  private boolean hasVoice(int start, int place, String name, boolean canBeLater) {
    int depth = 0;
    boolean isFound = false;
    for (int i = start; i < words.afterMusic(start); i++) {
      depth += TokenCheck.depthChange(all.get(i));
      if (depth == 1 && all.get(i).getType() == LunaLexer.NEXT_VOICE) {
        return false;
      }
      if (depth == 1 && i != place && words.isVoice(i) && words.name(i).equals(name)) {
        isFound |= i > place ? canBeLater : words.afterBody(words.afterName(i + 2)) <= place;
      }
    }
    return isFound;
  }
}
