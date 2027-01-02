package luna;

import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/**
 * Finds each voice that starts inside one of the voices of a \new Staff << >>, as in { c'2 \new
 * Voice { d' } }: before the parser it gets a word of its own, and PassingVoiceReader.java reads it
 */
final class VoiceInside {
  /** What a \context Voice between << >> is written as when one of that name was there before */
  static final String AGAIN = "\\context Voice";

  private final VoiceContext words;
  private final List<Token> all;

  VoiceInside(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      boolean isStaff = type(i) == LunaLexer.SIM_START && words.kindBefore(i) == LunaLexer.STAFF;
      if (isStaff && hasVoices(i)) {
        placeIn(i);
      }
    }
  }

  private int type(int place) {
    return place >= 0 && place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /** Whether it has more than one part, and no \\ between them */
  private boolean hasVoices(int start) {
    int end = words.afterMusic(start) - 1;
    int parts = 0;
    for (int i = start + 1; i < end; ) {
      if (type(i) == LunaLexer.NEXT_VOICE) {
        return false;
      }
      int next = words.isVoice(i) ? words.afterBody(words.afterName(i + 2)) : words.afterMusic(i);
      parts += next > i ? 1 : 0;
      i = Math.max(next, i + 1);
    }
    return parts > 1;
  }

  private void placeIn(int start) {
    Set<String> names = new HashSet<String>();
    List<Integer> around = new ArrayList<Integer>();
    for (int i = start; i < words.afterMusic(start); i++) {
      boolean isInside = around.size() > 1 && type(i + 1) == LunaLexer.VOICE && words.isVoice(i);
      int open = isInside ? around.get(around.size() - 1) : -1;
      if (isInside && type(open) == LunaLexer.MUSIC_LBRACE) {
        all.set(i, VoiceContext.as(all.get(i), LunaLexer.PASSING, all.get(i).getText()));
      } else if (isInside && type(open) == LunaLexer.SIM_START) {
        if (words.isContext(i) && names.contains(words.name(i))) {
          all.set(i, VoiceContext.as(all.get(i), LunaLexer.NEW, AGAIN));
        }
        if (isOneNote(open + 1, i)) {
          all.add(i, VoiceContext.as(all.get(i - 1), LunaLexer.RBRACE, "}"));
          all.add(open + 1, VoiceContext.as(all.get(open + 1), LunaLexer.MUSIC_LBRACE, "{"));
          i += 2;
        }
      }
      if (isInside) {
        names.add(words.name(i));
      }
      int change = TokenCheck.depthChange(all.get(i));
      if (change > 0) {
        around.add(i);
      } else if (change < 0) {
        around.remove(around.size() - 1);
      }
    }
  }

  /** Whether it is the c'2( of << c'2( \new Voice { e' } >>, without braces */
  private boolean isOneNote(int start, int end) {
    boolean isChord = type(start) == LunaLexer.CHORD_START;
    if (!isChord && type(start) != LunaLexer.NOTE_NAME) {
      return false;
    }
    int place = start + 1;
    while (isChord && place < end && type(place - 1) != LunaLexer.CHORD_END) {
      place++;
    }
    for (int i = place; i < end; i++) {
      boolean isOther =
          type(i) == LunaLexer.NOTE_NAME
              || type(i) == LunaLexer.CHORD_START
              || type(i) == LunaLexer.REST
              || TokenCheck.depthChange(all.get(i)) != 0;
      if (isOther) {
        return false;
      }
    }
    return true;
  }
}
