package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.Marking.TextPart;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * How each \< from here on is written, or each \>: as a wedge, or as a word and a line after it,
 * which may be one's own, as in \set crescendoText = \markup { \italic "molto" }
 */
final class HairpinText {
  /** A \set crescendoText, with its words */
  private static final class WordToken extends CommonToken {
    private final List<TextPart> words;

    WordToken(Token start, List<TextPart> words) {
      super(start);
      this.words = words;
    }
  }

  /** The HairpinWord that it is without words of one's own */
  private final String usual;

  private final boolean isWord;

  /** Empty for the usual word */
  private final List<TextPart> words;

  private HairpinText(String usual, boolean isWord, List<TextPart> words) {
    this.usual = usual;
    this.isWord = isWord;
    this.words = words;
  }

  static HairpinText wedge(String usual) {
    return new HairpinText(usual, false, new ArrayList<TextPart>());
  }

  /** The HairpinWord that it is now; empty for a wedge */
  Optional<String> word() {
    return isWord ? Optional.of(usual) : Optional.<String>empty();
  }

  List<TextPart> words() {
    return isWord ? words : new ArrayList<TextPart>();
  }

  /** The direction with the words of a \set crescendoText = "poco" */
  static Token read(LunaParser.HairpinTextContext ctx) {
    checkOwner(ctx.start);
    TextStyle style = TextStyle.ofDynamics();
    return new WordToken(
        ctx.start,
        Tree.has(ctx.STRING())
            ? MarkupReader.plain(ctx.STRING().getSymbol(), style)
            : MarkupReader.parts(ctx.markup(), style));
  }

  /** Whether this direction is for each \<, and not for each \> */
  static boolean isLouder(Token direction) {
    return direction.getText().matches("(?s)\\\\cresc.*|\\\\(un)?set.*\\bcrescendo.*");
  }

  /** Two directions of the same kind end each other */
  static String kind(Token direction) {
    String sign = isLouder(direction) ? "\\< " : "\\> ";
    if (!direction.getText().matches("(?s)\\\\(un)?set.*")) {
      return sign + "style";
    }
    return sign + (isForWords(direction) ? "words" : "spanner");
  }

  /** The same after a \crescTextCresc, a \set crescendoText or the like */
  HairpinText with(Token direction) {
    String text = direction.getText();
    if (direction instanceof WordToken) {
      return new HairpinText(usual, isWord, ((WordToken) direction).words);
    }
    if (text.matches("(?s)\\\\(un)?set.*")) {
      checkOwner(direction);
      return isForWords(direction)
          ? new HairpinText(usual, isWord, new ArrayList<TextPart>())
          : new HairpinText(usual, text.endsWith("text"), words);
    }
    return named(text);
  }

  private HairpinText named(String command) {
    switch (command) {
      case "\\crescTextCresc":
        return usualWord("Crescendo");
      case "\\dimTextDecresc":
        return usualWord("Decrescendo");
      case "\\dimTextDecr":
        return usualWord("ShortDecrescendo");
      case "\\dimTextDim":
        return usualWord("Diminuendo");
      default:
        return wedge(usual);
    }
  }

  private static HairpinText usualWord(String word) {
    return new HairpinText(word, true, new ArrayList<TextPart>());
  }

  private static boolean isForWords(Token direction) {
    return direction.getText().matches("(?s).*crescendoText.*");
  }

  /** Refuses a \set crescendoSpanner = #'text in a file that never says with which words */
  static void checkWords(List<Token> tokens) {
    Set<Boolean> withWords = new HashSet<Boolean>();
    for (Token token : tokens) {
      boolean isText = token.getText().matches("\\\\(crescText|dimText).*");
      if (DirectionRule.isForHairpins(token) && (isText || isForWords(token))) {
        withWords.add(isLouder(token));
      }
    }
    for (Token token : tokens) {
      boolean isSpanner =
          DirectionRule.isForHairpins(token) && token.getText().matches("(?s).*Spanner.*text");
      if (isSpanner && !withWords.contains(isLouder(token))) {
        String name = isLouder(token) ? "crescendoText" : "decrescendoText";
        throw CompileError.at(
            token,
            "this needs the words that are written: write a \\set "
                + name
                + " = \"...\" too, or only "
                + (isLouder(token) ? "\\crescTextCresc" : "\\dimTextDim"));
      }
    }
  }

  private static void checkOwner(Token direction) {
    String text = direction.getText();
    if (text.contains(".") && !text.matches("(?s)\\\\(un)?set\\s+(Voice|Dynamics)\\s*\\..*")) {
      throw CompileError.at(
          direction,
          "the words of a \\< or \\> are only for one voice here: write this in each voice, without"
              + " a name, as in \\set crescendoText = \"molto\"");
    }
  }
}
