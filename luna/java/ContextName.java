package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * Names without quotes, as in \new Staff = left and \lyricsto alto { la }: they are put in quotes
 * before the parser, so that no one after it has to know of two ways to write a name
 */
final class ContextName {

  private ContextName() {}

  private static final List<Integer> NAMED =
      Arrays.asList(
          LunaLexer.STAFF,
          LunaLexer.DRUM_STAFF,
          LunaLexer.RHYTHMIC_STAFF,
          LunaLexer.TAB_STAFF,
          LunaLexer.DYNAMICS,
          LunaLexer.VOICE,
          LunaLexer.DRUM_VOICE,
          LunaLexer.NULL_VOICE,
          LunaLexer.TAB_VOICE,
          LunaLexer.LYRICS,
          LunaLexer.PIANO_STAFF,
          LunaLexer.GRAND_STAFF,
          LunaLexer.STAFF_GROUP,
          LunaLexer.CHOIR_STAFF,
          LunaLexer.CHORD_NAMES,
          LunaLexer.FRET_BOARDS,
          LunaLexer.FIGURED_BASS);

  /** Also refuses a name that is a note, a rest or the like when it is not in quotes */
  static void quoteAll(List<Token> tokens) {
    for (int i = 1; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      if (token.getType() != LunaLexer.BARE_NAME) {
        continue;
      }
      String name = token.getText().substring(1).trim();
      pointAt((CommonToken) token, name);
      if (NAMED.contains(tokens.get(i - 1).getType())) {
        checkIsWord(token, name);
        ((CommonToken) token).setText("\"" + name + "\"");
      }
    }
  }

  /** An error about the name is at the name, and not at the = before it */
  private static void pointAt(CommonToken token, String name) {
    boolean isOnOneLine = token.getText().indexOf('\n') < 0;
    if (isOnOneLine) {
      int spaces = token.getText().length() - name.length();
      token.setCharPositionInLine(token.getCharPositionInLine() + spaces);
    }
  }

  private static void checkIsWord(Token token, String name) {
    if (isInMusic(name)) {
      throw CompileError.at(
          token,
          "'"
              + name
              + "' is a note or rest here: write this name in quotes, as in \""
              + name
              + "\"");
    }
  }

  /** Whether it is a note, in any language, or a rest or the like */
  static boolean isInMusic(String name) {
    return Arrays.asList("r", "R", "s", "q").contains(name) || NoteName.isName(name);
  }

  /** \lyricsto "alto" { -> "alto", also where it is written without quotes */
  static String ofLyrics(Token lyricsTo) {
    String text = lyricsTo.getText();
    if (text.indexOf('"') >= 0) {
      return text.substring(text.indexOf('"'), text.lastIndexOf('"') + 1);
    }
    String name = text.substring("\\lyricsto".length()).trim().split("[^a-zA-Z_-]")[0];
    checkIsWord(lyricsTo, name);
    return "\"" + name + "\"";
  }
}
