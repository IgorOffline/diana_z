package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.regex.Pattern;
import luna.Music.TextPart;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.TerminalNode;

/** Reads words over or under a note: c4^"pizz.", or with styles as in c4^\markup \italic "dolce" */
final class MarkupReader {
  private static final String EXAMPLE = ", as in c4^\\markup \\italic \"dolce\"";

  /** The letters that dynamics are written with */
  private static final String DYNAMIC_LETTERS = "fmnprsz";

  /** \markup \bold \italic, for example, up to the first words */
  private static final Pattern COMMANDS = Pattern.compile("^\\\\markup(\\s*\\\\[a-zA-Z-]+)*\\s*");

  private final List<TextPart> parts = new ArrayList<TextPart>();

  /** Each part of the words has a style of its own; those of one style are only one part */
  static List<TextPart> parts(LunaParser.TextContext ctx) {
    MarkupReader reader = new MarkupReader();
    if (ctx.STRING() != null) {
      Token string = ctx.STRING().getSymbol();
      reader.add(SymbolReader.words(string), string, new TextStyle());
      return reader.parts;
    }
    LunaParser.MarkupContext markup = ctx.markup();
    if (markup.MARKUP_WORDS() != null) {
      reader.addWords(markup.MARKUP_WORDS().getSymbol());
    } else {
      Token start = markup.MARKUP_START().getSymbol();
      String text = start.getText();
      TextStyle style = styles(text.substring(0, text.length() - 1), start);
      reader.addParts(markup.markupPart(), style);
    }
    if (reader.parts.isEmpty()) {
      throw CompileError.at(markup, "this \\markup has no words" + EXAMPLE);
    }
    return reader.parts;
  }

  /** \markup \bold \italic "dolce", or the same without quotes */
  private void addWords(Token token) {
    String text = token.getText();
    String words = COMMANDS.matcher(text).replaceFirst("");
    String commands = text.substring(0, text.length() - words.length());
    if (words.startsWith("\"")) {
      words = words.substring(1, words.length() - 1);
    }
    if (words.trim().isEmpty()) {
      throw CompileError.at(token, "this \\markup has no words" + EXAMPLE);
    }
    add(SymbolReader.drawable(words, token), token, styles(commands, token));
  }

  /** The style after \markup \bold \italic, for example */
  private static TextStyle styles(String text, Token token) {
    TextStyle style = new TextStyle();
    String[] commands = text.substring("\\markup".length()).split("\\\\");
    for (int i = 1; i < commands.length; i++) {
      style = style.with("\\" + commands[i].trim(), token);
    }
    return style;
  }

  private void addParts(List<LunaParser.MarkupPartContext> written, TextStyle around) {
    for (LunaParser.MarkupPartContext part : written) {
      TextStyle style = around;
      for (TerminalNode command : part.MARKUP_COMMAND()) {
        style = style.with(command.getText(), command.getSymbol());
      }
      if (part.STRING() != null) {
        Token string = part.STRING().getSymbol();
        add(SymbolReader.words(string), string, style);
      } else if (part.MARKUP_WORD() != null) {
        Token word = part.MARKUP_WORD().getSymbol();
        add(SymbolReader.drawable(word.getText(), word), word, style);
      } else {
        addParts(part.markupPart(), style);
      }
    }
  }

  private void add(String words, Token token, TextStyle style) {
    if (style.isDynamic) {
      for (char letter : words.toCharArray()) {
        if (DYNAMIC_LETTERS.indexOf(letter) < 0) {
          throw CompileError.at(
              token,
              "a \\dynamic has only the letters f, m, n, p, r, s and z, as in \\dynamic sfz");
        }
      }
    }
    TextPart last = parts.isEmpty() ? null : parts.get(parts.size() - 1);
    if (last != null && !style.isDynamic && style.isThatOf(last)) {
      parts.remove(parts.size() - 1);
      words = last.words + " " + words;
    }
    parts.add(style.part(words));
  }
}
