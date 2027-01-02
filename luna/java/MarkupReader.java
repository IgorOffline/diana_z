package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Marking.TextPart;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Reads words over or under a note, of a \mark or of a \tempo: c4^"pizz.", or with commands as in
 * c4^\markup \italic "dolce"
 *
 * <p>A command in front of braces is for each thing in them, so \box { a b } is two boxes; only
 * those such as \column take all of them together
 */
final class MarkupReader {
  private static final String EXAMPLE = ", as in c4^\\markup \\italic \"dolce\"";

  private static final String NOTE_EXAMPLE = ", as in c4^\\markup \\note { 4. } #1";

  private static final String GLYPHS =
      ": use \"scripts.segno\", \"scripts.coda\", \"scripts.trill\", \"scripts.turn\","
          + " \"scripts.reverseturn\", \"scripts.prall\", \"scripts.mordent\","
          + " \"scripts.prallprall\", \"scripts.prallmordent\", \"scripts.upprall\","
          + " \"scripts.downprall\", \"scripts.prallup\", \"scripts.pralldown\","
          + " \"scripts.lineprall\", \"scripts.upmordent\", \"scripts.downmordent\","
          + " \"scripts.ufermata\", \"accidentals.flat\", \"accidentals.natural\","
          + " \"accidentals.sharp\", \"accidentals.flatflat\", \"accidentals.doublesharp\","
          + " \"clefs.G\", \"clefs.C\", \"clefs.F\", \"timesig.C44\", \"timesig.C22\","
          + " \"pedal.Ped\" or \"pedal.*\"";

  /** What is in the braces of a \note, and the side of its stem */
  private static final Pattern NOTE =
      Pattern.compile("\\\\note\\s*\\{\\s*(\\\\?[a-z0-9]+)(\\.*)\\s*\\}\\s*#(1|-1|UP|DOWN)");

  private static final Pattern FINGER_WORDS = Pattern.compile("[-0-9 +.,\u2013]*");

  private static final String DYNAMIC_LETTERS = "fmnprsz";

  /** How far boxes, columns and the like can be inside each other */
  private static final int MOST_INSIDE = 8;

  private MarkupReader() {}

  /** Each part of the words has a style of its own; those of one style are only one part */
  static List<TextPart> parts(LunaParser.TextContext ctx, boolean isItalic) {
    TextStyle usual = isItalic ? TextStyle.ofDynamics() : new TextStyle();
    if (Tree.has(ctx.STRING())) {
      return plain(ctx.STRING().getSymbol(), usual);
    }
    return parts(ctx.markup(), usual);
  }

  /** Words between quotes, all in this style */
  static List<TextPart> plain(Token string, TextStyle style) {
    List<TextPart> parts = new ArrayList<TextPart>();
    parts.add(style.part(SymbolReader.words(string)));
    return parts;
  }

  /** The words of a \markup, where `usual` is the style of words without commands */
  static List<TextPart> parts(LunaParser.MarkupContext markup, TextStyle usual) {
    List<TextPart> parts = partOf(markup.markupPart(), usual, Optional.of(markup.start));
    if (!hasInk(parts)) {
      throw noWords(markup.start);
    }
    return joined(parts, " ");
  }

  /** Whether there is more than spaces */
  private static boolean hasInk(List<TextPart> parts) {
    for (TextPart part : parts) {
      boolean isInk = part.parts.isEmpty() && !part.isWords() && !part.isSpace();
      if (isInk || !part.words.trim().isEmpty() || hasInk(part.parts)) {
        return true;
      }
    }
    return false;
  }

  private static CompileError noWords(Token token) {
    return CompileError.at(token, "this \\markup has no words" + EXAMPLE);
  }

  /**
   * One part, which is several ones when it has braces
   *
   * @param at where its mistakes are; empty for at each of its own tokens
   */
  private static List<TextPart> partOf(
      LunaParser.MarkupPartContext part, TextStyle style, Optional<Token> at) {
    List<MarkupCommand> commands = new ArrayList<MarkupCommand>();
    for (LunaParser.MarkupCommandContext command : part.markupCommand()) {
      commands.add(new MarkupCommand(command.getText(), at.orElse(command.start)));
    }
    return commanded(commands, 0, part, at, style);
  }

  /** What the commands from this one on make of the words, sign or braces after them */
  private static List<TextPart> commanded(
      List<MarkupCommand> commands,
      int next,
      LunaParser.MarkupPartContext part,
      Optional<Token> at,
      TextStyle style) {
    if (next == commands.size()) {
      return plainPart(part, at, style);
    }
    MarkupCommand command = commands.get(next);
    if (command.text.startsWith("#")) {
      throw CompileError.at(
          command.token,
          "a # is only for the whole number after a \\fontsize, as in \\fontsize #3: write words"
              + " that have one between quotes");
    }
    if (command.text.equals("\\note")) {
      throw CompileError.at(command.token, "a \\note has its length in braces" + NOTE_EXAMPLE);
    }
    if (command.text.equals("\\musicglyph")) {
      throw CompileError.at(command.token, "a \\musicglyph needs the name of a sign" + GLYPHS);
    }
    if (command.text.equals("\\fontsize")) {
      String steps = next + 1 < commands.size() ? commands.get(next + 1).text : "";
      return commanded(commands, next + 2, part, at, style.larger(steps, command.token));
    }
    if (command.text.equals("\\with-color")) {
      throw CompileError.at(
          command.token,
          "a \\with-color needs a color in quotes after it, as in \\with-color \"red\" \"dolce\"");
    }
    if (command.text.startsWith("\\with-color")) {
      return commanded(commands, next + 1, part, at, style.withColor(command));
    }
    if (DiagramReader.isCommand(command.text)) {
      throw DiagramReader.withoutString(command.text, command.token);
    }
    if (!command.kind().isPresent()) {
      TextStyle changed = style.with(command.text, command.token);
      return commanded(commands, next + 1, part, at, changed);
    }
    String kind = command.kind().get();
    if (command.isForList()) {
      checkList(commands, next, Tree.has(part.MARKUP_LBRACE()));
      List<TextPart> inside = commanded(commands, next + 1, part, at, style);
      if (inside.isEmpty()) {
        throw noWords(command.token);
      }
      if (kind.equals("Line")) {
        inside = joined(inside, " ");
      } else if (kind.equals("Joined")) {
        inside = joined(inside, "");
      }
      List<TextPart> only = new ArrayList<TextPart>();
      only.add(group(kind, inside, style.distance, command.token).colored(style.color));
      return only;
    }
    boolean isSmaller = kind.equals("Raised") || kind.equals("Lowered");
    TextStyle inner = isSmaller ? style.forRaised(command.token) : style;
    List<TextPart> all = new ArrayList<TextPart>();
    for (TextPart each : commanded(commands, next + 1, part, at, inner)) {
      List<TextPart> inside = new ArrayList<TextPart>();
      inside.add(each);
      all.add(group(kind, inside, style.size, command.token).colored(style.color));
    }
    return all;
  }

  /** \column { a b }, or \column \bold { a b }, but not \column a or \column \line { a b } */
  private static void checkList(List<MarkupCommand> commands, int at, boolean hasBraces) {
    boolean hasList = hasBraces;
    for (int i = at + 1; i < commands.size(); i++) {
      hasList = hasList && !commands.get(i).isForList();
    }
    if (!hasList) {
      String name = commands.get(at).text;
      throw CompileError.at(
          commands.get(at).token,
          "a " + name + " has its words in braces right after it, as in " + name + " { a b }");
    }
  }

  private static TextPart group(String kind, List<TextPart> inside, int size, Token token) {
    TextPart group = new TextPart(kind, inside, size);
    if (group.depth() > MOST_INSIDE) {
      throw CompileError.at(
          token,
          "these are too many commands such as \\box or \\column inside each other: at most "
              + MOST_INSIDE);
    }
    if (kind.equals("Underline") && hasUnderline(inside)) {
      throw CompileError.at(token, "these words have a line under them already");
    }
    return group;
  }

  private static boolean hasUnderline(List<TextPart> parts) {
    for (TextPart part : parts) {
      if (part.kind.equals("Underline") || hasUnderline(part.parts)) {
        return true;
      }
    }
    return false;
  }

  private static List<TextPart> plainPart(
      LunaParser.MarkupPartContext part, Optional<Token> at, TextStyle style) {
    List<TextPart> parts = new ArrayList<TextPart>();
    if (Tree.has(part.MARKUP_LBRACE())) {
      for (LunaParser.MarkupPartContext inside : part.markupPart()) {
        parts.addAll(partOf(inside, style, Optional.<Token>empty()));
      }
      return parts;
    }
    Token token = part.stop;
    if (Tree.has(part.MARKUP_SIGN())) {
      parts.add(TextPart.sign(accidental(token.getText()), style.size).colored(style.color));
    } else if (Tree.has(part.MARKUP_GLYPH())) {
      parts.add(TextPart.sign(glyph(token), style.size).colored(style.color));
    } else if (Tree.has(part.MARKUP_DIAGRAM())) {
      parts.add(TextPart.diagram(DiagramReader.read(token)).colored(style.color));
    } else if (Tree.has(part.MARKUP_SPACE())) {
      parts.add(TextPart.space(MarkupMove.kind(token.getText(), token)));
    } else if (Tree.has(part.MARKUP_NOTE())) {
      parts.add(note(token, style).colored(style.color));
    } else {
      parts.addAll(wordsOf(token.getText(), at.orElse(token), style));
    }
    return parts;
  }

  /** \sharp -> the diana_music TextSign for it */
  private static String accidental(String command) {
    switch (command) {
      case "\\flat":
        return "Accidental(Accidental::Flat)";
      case "\\natural":
        return "Accidental(Accidental::Natural)";
      case "\\sharp":
        return "Accidental(Accidental::Sharp)";
      case "\\doubleflat":
        return "Accidental(Accidental::DoubleFlat)";
      case "\\doublesharp":
        return "Accidental(Accidental::DoubleSharp)";
      case "\\semiflat":
        return "Accidental(Accidental::HalfFlat)";
      case "\\sesquiflat":
        return "Accidental(Accidental::FlatAndHalf)";
      case "\\semisharp":
        return "Accidental(Accidental::HalfSharp)";
      default:
        return "Accidental(Accidental::SharpAndHalf)";
    }
  }

  /** The name in the quotes, as in \musicglyph "scripts.segno" */
  private static String quoted(String text) {
    return text.substring(text.indexOf('"') + 1, text.length() - 1);
  }

  private static String glyph(Token token) {
    switch (quoted(token.getText())) {
      case "accidentals.flat":
        return accidental("\\flat");
      case "accidentals.natural":
        return accidental("\\natural");
      case "accidentals.sharp":
        return accidental("\\sharp");
      case "accidentals.flatflat":
        return accidental("\\doubleflat");
      case "accidentals.doublesharp":
        return accidental("\\doublesharp");
      case "scripts.segno":
        return "Technique(Technique::Segno)";
      case "scripts.coda":
        return "Technique(Technique::Coda)";
      case "scripts.trill":
        return "Technique(Technique::Trill)";
      case "scripts.turn":
        return "Technique(Technique::Turn)";
      case "scripts.reverseturn":
        return "Technique(Technique::InvertedTurn)";
      case "scripts.prall":
        return "Technique(Technique::ShortTrill)";
      case "scripts.mordent":
        return "Technique(Technique::Mordent)";
      case "scripts.prallprall":
        return "Technique(Technique::LongerTrill)";
      case "scripts.prallmordent":
        return "Technique(Technique::TrillAndMordent)";
      case "scripts.upprall":
        return "Technique(Technique::TrillFromBelow)";
      case "scripts.downprall":
        return "Technique(Technique::TrillFromAbove)";
      case "scripts.prallup":
        return "Technique(Technique::TrillThenUp)";
      case "scripts.pralldown":
        return "Technique(Technique::TrillThenDown)";
      case "scripts.lineprall":
        return "Technique(Technique::TrillAfterLongNote)";
      case "scripts.upmordent":
        return "Technique(Technique::MordentFromBelow)";
      case "scripts.downmordent":
        return "Technique(Technique::MordentFromAbove)";
      case "scripts.ufermata":
        return "Fermata";
      case "clefs.G":
        return "TrebleClef";
      case "clefs.C":
        return "AltoClef";
      case "clefs.F":
        return "BassClef";
      case "timesig.C44":
        return "CommonTime";
      case "timesig.C22":
        return "CutTime";
      case "pedal.Ped":
        return "PedalDown";
      case "pedal.*":
        return "PedalUp";
      default:
        throw CompileError.at(token, "there is no such sign" + GLYPHS);
    }
  }

  /** \note { 4. } #1 -> a dotted quarter with its stem up */
  private static TextPart note(Token token, TextStyle style) {
    Matcher note = NOTE.matcher(token.getText());
    if (!note.matches()) {
      throw CompileError.at(
          token,
          "a \\note has one length in its braces, and #1 after them for a stem that goes up or #-1"
              + " for one that goes down"
              + NOTE_EXAMPLE);
    }
    List<Token> dots = Collections.nCopies(note.group(2).length(), token);
    Length length = SymbolReader.written(token, note.group(1), dots);
    boolean isStemUp = note.group(3).equals("1") || note.group(3).equals("UP");
    return TextPart.note(length, isStemUp, style.size);
  }

  /** dolce or "poco a poco", in one part */
  private static List<TextPart> wordsOf(String text, Token token, TextStyle style) {
    boolean hasQuotes = text.startsWith("\"");
    String words = hasQuotes ? text.substring(1, text.length() - 1) : text;
    if (words.isEmpty()) {
      // It takes no room, so it is as if it were not there
      return new ArrayList<TextPart>();
    }
    if (!hasQuotes && (words.indexOf('#') >= 0 || words.indexOf('$') >= 0)) {
      throw CompileError.at(token, "words with a # or $ need quotes, as in \"" + words + "\"");
    }
    checkDynamic(words, token, style);
    if (style.isFinger && !FINGER_WORDS.matcher(words).matches()) {
      throw CompileError.at(
          token,
          "a \\finger or \\number has only digits, spaces and the signs - + . and , as in \\finger"
              + " \"1 - 2\"");
    }
    String drawable = SymbolReader.drawable(words, token);
    if (style.isSmallCapitals && !style.isDynamic) {
      return smallCapitals(drawable, token, style);
    }
    List<TextPart> parts = new ArrayList<TextPart>();
    parts.add(style.part(drawable));
    return parts;
  }

  /** Fine -> a large F, and then a small INE right after it */
  private static List<TextPart> smallCapitals(String words, Token token, TextStyle style) {
    TextStyle small = style.forSmallCapital(token);
    List<TextPart> parts = new ArrayList<TextPart>();
    int start = 0;
    for (int at = 1; at <= words.length(); at++) {
      boolean isSmall = Character.isLowerCase(words.charAt(start));
      if (at == words.length() || Character.isLowerCase(words.charAt(at)) != isSmall) {
        String capitals = "";
        for (char letter : words.substring(start, at).toCharArray()) {
          capitals += Character.toUpperCase(letter);
        }
        parts.add((isSmall ? small : style).part(capitals));
        start = at;
      }
    }
    if (parts.size() > 1) {
      TextPart joined = new TextPart("Joined", parts, style.distance);
      parts = new ArrayList<TextPart>();
      parts.add(joined);
    }
    return parts;
  }

  private static void checkDynamic(String words, Token token, TextStyle style) {
    if (!style.isDynamic) {
      return;
    }
    for (char letter : words.toCharArray()) {
      if (DYNAMIC_LETTERS.indexOf(letter) < 0) {
        throw CompileError.at(
            token,
            style.isLoudness
                ? "the words of a make-dynamic-script are in letters of dynamics, which are only f,"
                    + " m, n, p, r, s and z: write #:normal-text in front of other words"
                : "a \\dynamic has only the letters f, m, n, p, r, s and z, as in \\dynamic sfz");
      }
    }
  }

  /** The same parts, but words of one style that follow each other are one, with this in between */
  private static List<TextPart> joined(List<TextPart> parts, String between) {
    List<TextPart> all = new ArrayList<TextPart>();
    for (TextPart part : parts) {
      if (!all.isEmpty() && !part.isDynamic && all.get(all.size() - 1).hasSameStyle(part)) {
        TextPart last = all.remove(all.size() - 1);
        part = part.withWords(last.words + between + part.words);
      }
      all.add(part);
    }
    return all;
  }
}
