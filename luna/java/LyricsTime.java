package luna;

import compiler.CompileError;
import luna.Timing.Length;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * A \time 3/4 or \partial 4 among syllables, which is for the whole score: it changes nothing where
 * the music has the same one there, and is refused anywhere else
 */
final class LyricsTime {
  private LyricsTime() {}

  static boolean is(LunaParser.SyllableContext syllable) {
    int type = syllable.start.getType();
    return type == LunaLexer.LYRICS_TIME || type == LunaLexer.LYRICS_PARTIAL;
  }

  static void check(Token token, int position, BarCounter bars) {
    String value = token.getText().replaceFirst("^\\\\[a-z]+\\s*", "");
    if (token.getType() == LunaLexer.LYRICS_TIME) {
      checkTime(token, value.replaceAll("\\s", ""), position, bars);
    } else {
      checkPartial(token, value, position, bars);
    }
  }

  private static void checkTime(Token token, String time, int position, BarCounter bars) {
    boolean isBarStart = position == bars.start || bars.intoBar(position) == 0;
    String inMusic = bars.time(position).toString();
    if (!isBarStart || !time.equals(inMusic)) {
      throw CompileError.at(
          token,
          "a \\time in lyrics only says again what the music has there, which is "
              + (isBarStart ? "a \\time " + inMusic : "no start of a bar")
              + ": write this one in a staff");
    }
  }

  private static void checkPartial(Token token, String written, int position, BarCounter bars) {
    CommonToken lengthOf = new CommonToken(token);
    lengthOf.setText(written);
    Length length = SymbolReader.ofSyllable(lengthOf);
    int end = position + length.ticks();
    boolean isInOneBar =
        bars.intoBar(end - 1) == bars.intoBar(position) + length.ticks() - 1
            && bars.intoBar(end) == 0;
    if (!isInOneBar) {
      throw CompileError.at(
          token,
          "a \\partial in lyrics only says again how much is left of the bar in the music, and a"
              + " bar does not end that much later there: write it in a staff");
    }
  }
}
