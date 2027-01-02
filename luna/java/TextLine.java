package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Pattern;
import luna.Marking.TextPart;
import luna.Music.Event;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * The words and the line of each \startTextSpan, by an \override before it such as
 * TextSpanner.dash-fraction = #0.5 or TextSpanner.bound-details.left.text = \markup \bold "rit.";
 * it may also be for all voices of a staff, with a Staff. in front, or of a score, with a Score.
 */
final class TextLine {
  private static final String SIGN = "TextSpanner.";
  private static final String WORDS = SIGN + "bound-details.left.text";
  private static final String START = SIGN + "bound-details.left.padding";
  private static final String MIDDLE = SIGN + "bound-details.left.stencil-align-dir-y";
  private static final String END = SIGN + "bound-details.right.padding";
  private static final String PERIOD = SIGN + "dash-period";
  private static final String FRACTION = SIGN + "dash-fraction";
  private static final String SIZE = SIGN + "font-size";
  private static final String SHAPE = SIGN + "font-shape";
  private static final String STAFF_PADDING = SIGN + "staff-padding";
  private static final String STYLE = SIGN + "style";

  private static final String STAFF = "Staff.";
  static final String SCORE = "Score.";

  private static final Pattern QUOTED = Pattern.compile("#?\"[^\"]*\"");

  private static final double MOST_PADDING = 100;
  private static final double MOST_SIZE = 20;

  /** An \override of the words with a \markup */
  private static final class WordsToken extends CommonToken {
    private final LunaParser.MarkupContext markup;

    WordsToken(Token start, LunaParser.MarkupContext markup) {
      super(start);
      this.markup = markup;
    }
  }

  /**
   * What is written in place of the words of a \tweak; empty when those are used, or when there are
   * none
   */
  List<TextPart> text = new ArrayList<TextPart>();

  /** The words that an \override has for a line without its own */
  Optional<String> words = Optional.empty();

  /** The fields of a diana_music LineLook that are not as usual, such as period: 100 */
  final List<String> fields = new ArrayList<String>();

  static boolean is(String name) {
    String own = own(name);
    return own.equals(WORDS)
        || own.equals(START)
        || own.equals(MIDDLE)
        || own.equals(END)
        || own.equals(PERIOD)
        || own.equals(FRACTION)
        || own.equals(SIZE)
        || own.equals(SHAPE)
        || own.equals(STAFF_PADDING)
        || own.equals(STYLE);
  }

  /** Whether it is for the lines of all staves, of words or of a trill */
  static boolean isForScore(String name) {
    return name.startsWith(SCORE) && (is(name) || LinePlace.is(name));
  }

  /** The same property for only one voice */
  private static String own(String name) {
    return name.replaceFirst("^(Staff|Score)\\.", "");
  }

  /** The \override TextSpanner.bound-details.left.text as a token that carries its words */
  static Token read(LunaParser.LineTextContext ctx) {
    String start = String.join(" ", ctx.start.getText().split("\\s+")).replace("Voice.", "");
    CommonToken direction;
    if (Tree.has(ctx.STRING())) {
      direction = new CommonToken(ctx.start);
      direction.setText(start + " = " + ctx.STRING().getText());
    } else {
      // Read now, so that its mistakes are found even where no line starts
      MarkupReader.parts(ctx.markup(), TextStyle.ofDynamics());
      direction = new WordsToken(ctx.start, ctx.markup());
      direction.setText(start + " = \"\"");
    }
    direction.setType(LunaLexer.SIGN_LOOK);
    return direction;
  }

  static void check(String name, Token token) {
    String value = DirectionRule.value(token);
    String own = own(name);
    String example = ", as in \\override " + name + " = ";
    if (own.equals(WORDS) && !QUOTED.matcher(value).matches()) {
      throw CompileError.at(token, "the words of a line are between quotes" + example + "\"rit.\"");
    }
    boolean isPadding = own.equals(START) || own.equals(END);
    if (isPadding && !SignLook.isNumberUpTo(value, MOST_PADDING)) {
      throw CompileError.at(
          token,
          "this is how far a line "
              + (own.equals(START) ? "starts after" : "ends before")
              + " its note, in spaces between staff lines"
              + example
              + "#1.5, and at most 100 of them");
    }
    if (own.equals(MIDDLE) && !value.equals("#CENTER") && !value.equals("#0")) {
      throw CompileError.at(
          token, "only the middle of the words can be at their line" + example + "#CENTER");
    }
    if (own.equals(PERIOD) && !SignLook.isNumberUpTo(value, MOST_PADDING)) {
      throw CompileError.at(
          token,
          "this is how far it is from one dash to the next, in spaces between staff lines"
              + example
              + "#2, and at most 100 of them; below 0 there is no line");
    }
    boolean isShare = SignLook.isNumberUpTo(value, 1) && SignLook.hundredths(value) >= 0;
    if (own.equals(FRACTION) && !isShare) {
      throw CompileError.at(
          token,
          "this is how much of a line is dashes, from 0 to 1, and the rest is between them"
              + example
              + "#0.5");
    }
    if (own.equals(SIZE) && !SignLook.isNumberUpTo(value, MOST_SIZE)) {
      throw CompileError.at(
          token,
          "the font-size of these words is 0 as usual, and six steps more make them twice as large"
              + example
              + "#-2: write a number from -20 to 20");
    }
    if (own.equals(SHAPE) && !value.matches("#'(upright|italic)")) {
      throw CompileError.at(token, "these words are #'italic or #'upright" + example + "#'upright");
    }
    if (own.equals(STAFF_PADDING) && !SignLook.isDistance(value)) {
      throw CompileError.at(
          token,
          "this padding is how far a line is from the staff at least, in spaces between staff lines"
              + example
              + "#3, and at most 100 of them");
    }
  }

  /** The \override of this property that counts: that for the voice, for the staff or for all */
  private static Optional<Token> find(Map<String, Token> all, String name) {
    for (String full : new String[] {name, STAFF + name, SCORE + name}) {
      Optional<Token> change = Optional.ofNullable(all.get(full));
      if (change.isPresent()) {
        return change;
      }
    }
    return Optional.empty();
  }

  /** Gives the line that starts at this event, if any, the look that these say */
  static void addTo(Event event, Map<String, Token> all) {
    if (!event.marks.wordsWithLine.isPresent()) {
      return;
    }
    TextLine line = new TextLine();
    line.addWords(event.marks.wordsWithLine.get(), all);
    line.addHundredths("period", find(all, PERIOD), 300);
    line.addHundredths("fraction", find(all, FRACTION), 20);
    line.addHundredths("size", find(all, SIZE), 0);
    line.addHundredths("start_padding", find(all, START), 25);
    line.addHundredths("end_padding", find(all, END), 25);
    Optional<Token> padding = find(all, STAFF_PADDING);
    if (padding.isPresent()) {
      line.fields.add("staff_padding: Some(" + SignLook.padding(padding.get()) + ")");
    }
    if (find(all, MIDDLE).isPresent()) {
      line.fields.add("is_centered: true");
    }
    Optional<Token> style = find(all, STYLE);
    event.wordsLineStyle = style.isPresent() ? SignLook.style(style.get()) : "Dashed";
    event.textLine = line;
  }

  private void addHundredths(String field, Optional<Token> direction, long usual) {
    if (direction.isPresent()) {
      long number = SignLook.hundredths(direction.get());
      if (number != usual) {
        fields.add(field + ": " + number);
      }
    }
  }

  /**
   * @param tweaked the words of a \tweak in front of the line, which count more; empty without one
   */
  private void addWords(String tweaked, Map<String, Token> all) {
    Optional<Token> shape = find(all, SHAPE);
    boolean isUpright = shape.isPresent() && DirectionRule.value(shape.get()).endsWith("upright");
    TextStyle style = isUpright ? new TextStyle() : TextStyle.ofDynamics();
    Optional<Token> direction = find(all, WORDS);
    if (!tweaked.isEmpty()) {
      if (isUpright) {
        text.add(style.part(tweaked));
      }
      return;
    }
    if (!direction.isPresent()) {
      return;
    }
    if (direction.get() instanceof WordsToken) {
      text = MarkupReader.parts(((WordsToken) direction.get()).markup, style);
      return;
    }
    String value = DirectionRule.value(direction.get()).replaceFirst("^#", "");
    String written = value.substring(1, value.length() - 1);
    if (written.trim().isEmpty()) {
      return;
    }
    SymbolReader.drawable(written, direction.get());
    if (isUpright) {
      text.add(style.part(written));
    } else {
      words = Optional.of(written);
    }
  }
}
