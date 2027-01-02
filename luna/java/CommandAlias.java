package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * Longer ways to write a command that Luna has: \override Stem.direction = #UP is \stemUp, and
 * \override TupletBracket.stencil = ##f is \omit TupletBracket. They become the short ones before
 * the parser, so that no one after it has to know of both
 */
final class CommandAlias {

  /** \once, \override or \revert, its sign with its context, the property, and the value if any */
  private static final Pattern OVERRIDE =
      Pattern.compile(
          "(\\\\once\\s+)?\\\\(override|revert)\\s+"
              + "([a-zA-Z.]+(?:\\.bound-details\\.(?:left|right))?)"
              + "(?:\\.|\\s+#')([a-zA-Z\\-]+)(?:\\s*=\\s*((?:#|\")[\\s\\S]*))?");

  private static final Pattern SWITCH =
      Pattern.compile("\\\\set\\s+(?:([a-zA-Z]+)\\s*\\.\\s*)?([a-zA-Z]+)\\s*=\\s*##([tf])");

  /** The first part of \stemUp, by the sign that it is for */
  private static final Map<String, String> SIDES = new HashMap<String, String>();

  static {
    SIDES.put("Stem", "\\stem");
    SIDES.put("Slur", "\\slur");
    SIDES.put("PhrasingSlur", "\\phrasingSlur");
    SIDES.put("Tie", "\\tie");
    SIDES.put("Dots", "\\dots");
    SIDES.put("TupletBracket", "\\tuplet");
    SIDES.put("TextSpanner", "\\textSpanner");
  }

  /** What a \repeat has after it */
  private static final Map<String, Integer> REPEATS = new HashMap<String, Integer>();

  static {
    REPEATS.put("unfold", LunaLexer.UNFOLD);
    REPEATS.put("volta", LunaLexer.VOLTA);
    REPEATS.put("segno", LunaLexer.SEGNO_REPEAT);
    REPEATS.put("percent", LunaLexer.PERCENT);
    REPEATS.put("tremolo", LunaLexer.TREMOLO_REPEAT);
  }

  private static final List<String> UP = Arrays.asList("#UP", "#up", "#1", "#+1");
  private static final List<String> DOWN = Arrays.asList("#DOWN", "#down", "#-1");

  private CommandAlias() {}

  static void replaceAll(List<Token> tokens) {
    for (int i = 0; i < tokens.size(); i++) {
      if (tokens.get(i).getType() == LunaLexer.SIMULTANEOUS) {
        replaceBraces(tokens, i);
      }
    }
    for (Token token : tokens) {
      // \once\tiny is the same as \once \tiny
      String text = token.getText();
      if (text.startsWith("\\once\\") || text.startsWith("\\undo\\")) {
        ((CommonToken) token).setText(text.substring(0, 5) + " " + text.substring(5));
      }
    }
    for (int i = 0; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      if (token.getType() == LunaLexer.HASH_STRING) {
        CommonToken string = (CommonToken) token;
        string.setType(LunaLexer.STRING);
        string.setText(token.getText().substring(token.getText().indexOf('"')));
      } else if (token.getType() == LunaLexer.SET_SWITCH) {
        replaceSwitch((CommonToken) token);
      } else if (token.getType() == LunaLexer.OVERRIDE) {
        replaceOverride((CommonToken) token);
      } else if (token.getType() == LunaLexer.SHAPE) {
        CurveShape.replace((CommonToken) token);
      }
    }
    for (int i = 1; i < tokens.size(); i++) {
      if (tokens.get(i - 1).getType() == LunaLexer.REPEAT) {
        replaceKind((CommonToken) tokens.get(i));
      }
      if (tokens.get(i - 1).getType() == LunaLexer.TEMPO) {
        quoteWord(tokens, i);
      }
    }
    HashValue.replaceAll(tokens);
    ChordBeam.moveAll(tokens);
    WithoutEffect.replaceAll(tokens);
    SignTweak.joinAll(tokens);
    SidedSign.joinAll(tokens);
  }

  /** \tempo Lento -> \tempo "Lento"; only one word, and not one that could be a note */
  private static void quoteWord(List<Token> tokens, int place) {
    CommonToken word = (CommonToken) tokens.get(place);
    if (!word.getText().matches("[a-zA-Z]+")) {
      return;
    }
    Token next = tokens.get(place + 1);
    boolean isOneWord = next.getStartIndex() > word.getStopIndex() + 1 || next.getType() < 0;
    boolean isNextWord = next.getType() == LunaLexer.WORD && !next.getText().startsWith("\\");
    if (word.getType() != LunaLexer.WORD || !isOneWord || isNextWord) {
      throw CompileError.at(
          word,
          "only a single word can be without quotes here, and not one that is a note: write them"
              + " in quotes, as in \\tempo \"Lento assai\"");
    }
    word.setType(LunaLexer.STRING);
    word.setText("\"" + word.getText() + "\"");
  }

  /** \simultaneous { c4 e } -> << c4 e >>; LunaError.java refuses braces that do not end */
  private static void replaceBraces(List<Token> tokens, int open) {
    replace((CommonToken) tokens.get(open), LunaLexer.SIM_START, "<<");
    int close = TokenCheck.end(tokens, open);
    if (close == tokens.size()) {
      return;
    }
    if (tokens.get(close).getType() != LunaLexer.RBRACE) {
      throw CompileError.at(tokens.get(close), "the { of a \\simultaneous ends with a }");
    }
    replace((CommonToken) tokens.get(close), LunaLexer.SIM_END, ">>");
  }

  private static void replace(CommonToken token, int type, String text) {
    token.setType(type);
    token.setText(text);
  }

  /** \repeat "volta" 2 -> \repeat volta 2; any other text stays, for the parser to refuse */
  private static void replaceKind(CommonToken token) {
    if (token.getType() != LunaLexer.STRING) {
      return;
    }
    String kind = token.getText().substring(1, token.getText().length() - 1);
    if (REPEATS.containsKey(kind)) {
      token.setType(REPEATS.get(kind));
      token.setText(kind);
    }
  }

  private static void replaceSwitch(CommonToken token) {
    Matcher parts = SWITCH.matcher(token.getText());
    parts.matches();
    // Without a name it is for the voice
    String owner = Optional.ofNullable(parts.group(1)).orElse("Voice");
    if (parts.group(2).equals("skipBars")) {
      replaceSkipBars(token, owner, parts.group(3).equals("t"));
      return;
    }
    boolean isForStaff = owner.equals("Staff");
    boolean isBeaming = parts.group(2).equals("autoBeaming");
    if (!isForStaff && !(isBeaming && owner.equals("Voice"))) {
      throw CompileError.at(
          token,
          "this is only supported for "
              + (isBeaming ? "a voice or a staff" : "a staff")
              + ": write \\set "
              + (isBeaming ? "" : "Staff.")
              + parts.group(2)
              + " = ##"
              + parts.group(3));
    }
    token.setType(isBeaming ? LunaLexer.AUTO_BEAM : LunaLexer.PART_TEXTS);
    token.setText(
        "\\set " + (isForStaff ? "Staff." : "") + parts.group(2) + " = ##" + parts.group(3));
  }

  /** \set Score.skipBars = ##t -> \compressEmptyMeasures */
  private static void replaceSkipBars(CommonToken token, String owner, boolean isOn) {
    String text = isOn ? "\\compressEmptyMeasures" : "\\expandEmptyMeasures";
    if (!owner.equals("Score")) {
      throw CompileError.at(
          token,
          "this is only supported for all staves together: write \\set Score.skipBars = ##"
              + (isOn ? "t" : "f")
              + " or "
              + text);
    }
    replace(token, LunaLexer.EMPTY_BARS, text);
  }

  /** Leaves all others as they are, for SignColor.java to refuse */
  private static void replaceOverride(CommonToken token) {
    Matcher parts = OVERRIDE.matcher(token.getText());
    if (!parts.matches()) {
      return;
    }
    boolean isRevert = parts.group(2).equals("revert");
    boolean isOnce = Optional.ofNullable(parts.group(1)).isPresent();
    Optional<String> value = Optional.ofNullable(parts.group(5));
    if (isRevert == value.isPresent() || isRevert && isOnce) {
      return;
    }
    // In a voice, \override Voice.Stem is the same as \override Stem
    String sign = parts.group(3).replaceFirst("^Voice\\.", "");
    String property = parts.group(4);
    if (sign.equals("Staff.TimeSignature") && property.equals("style")) {
      if (isOnce) {
        throw CompileError.at(
            token,
            "a \\once is not supported for the style of a time: write it without the \\once, and"
                + " \\revert Staff.TimeSignature.style after the \\time");
      }
      if (!isRevert) {
        TimeStyle.check(token, value.get());
      }
      token.setType(LunaLexer.STAFF_TIMES);
      return;
    }
    if (sign.equals("TupletBracket") && property.equals(BracketDirection.PROPERTY)) {
      token.setType(LunaLexer.TUPLET_LOOK);
      return;
    }
    if (sign.equals("NoteHead") && property.equals("style")) {
      token.setType(LunaLexer.HEAD_STYLE);
      return;
    }
    if ((sign + "." + property).equals(NumberPlace.PROPERTY)) {
      token.setType(LunaLexer.STAFF_LOOK);
      token.setText(
          (isOnce ? "\\once " : "")
              + (isRevert ? "\\revert " : "\\override ")
              + NumberPlace.PROPERTY
              + (isRevert ? "" : " = " + value.get()));
      return;
    }
    if (ChordLook.has(sign, property)) {
      token.setType(LunaLexer.CHORD_LOOK);
      return;
    }
    boolean isForMark = SignLook.isForMark(sign, property) || NoteSpacing.has(sign, property);
    isForMark |= OttavaPadding.has(sign, property);
    boolean isIdle = ForcedPlace.isIdleRevert(sign + "." + property, isRevert);
    if (isForMark || isIdle || SignLook.isForVoice(sign, property)) {
      token.setType(isForMark ? LunaLexer.MARK_LOOK : LunaLexer.SIGN_LOOK);
      token.setText(
          (isOnce ? "\\once " : "")
              + (isRevert ? "\\revert " : "\\override ")
              + sign
              + "."
              + property
              + (isRevert ? "" : " = " + value.get()));
      return;
    }
    Optional<String> command = command(sign, property, value);
    if (!command.isPresent()) {
      return;
    }
    String text = (isOnce ? "\\once " : "") + command.get();
    token.setType(VariableTable.typeInMusic(text));
    token.setText(text);
  }

  /** \override NoteColumn.horizontal-shift = #1 is \shiftOn; there are only three such places */
  private static Optional<String> shift(Optional<String> value) {
    List<String> names = Arrays.asList("\\shiftOff", "\\shiftOn", "\\shiftOnn", "\\shiftOnnn");
    String number = value.orElse("").replaceAll("[#\\s]", "");
    return number.matches("[0-3]")
        ? Optional.of(names.get(Integer.parseInt(number)))
        : Optional.<String>empty();
  }

  /** The short command for this value, or for a \revert without one; empty where there is none */
  private static Optional<String> command(String sign, String property, Optional<String> value) {
    if (sign.equals("NoteColumn") && property.equals("horizontal-shift")) {
      return shift(value);
    }
    boolean isTime = sign.equals("Timing.TimeSignature") || sign.equals("Score.TimeSignature");
    if (property.equals("direction") && SIDES.containsKey(sign)) {
      Optional<String> side = side(value);
      return side.isPresent()
          ? Optional.of(SIDES.get(sign) + side.get())
          : Optional.<String>empty();
    }
    if (property.equals("stencil") && (!value.isPresent() || value.get().equals("##f"))) {
      return Optional.of((value.isPresent() ? "" : "\\undo ") + "\\omit " + sign);
    }
    boolean isFlag = sign.equals("Flag") && property.equals("style");
    if (isFlag && (!value.isPresent() || value.get().equals("#'no-flag"))) {
      return Optional.of((value.isPresent() ? "" : "\\undo ") + "\\omit Flag");
    }
    if (property.equals("transparent")) {
      boolean isHidden = value.isPresent() && value.get().equals("##t");
      return Optional.of((isHidden ? "" : "\\undo ") + "\\hide " + sign);
    }
    if (property.startsWith("merge-differently-") && sign.equals("Staff.NoteCollision")) {
      boolean isMerged = value.isPresent() && value.get().equals("##t");
      String what = property.endsWith("headed") ? "Headed" : "Dotted";
      return Optional.of("\\mergeDifferently" + what + (isMerged ? "On" : "Off"));
    }
    if (property.equals("style") && isTime && !value.isPresent()) {
      return Optional.of("\\defaultTimeSignature");
    }
    if (property.equals("style") && isTime) {
      String style = TimeStyle.of(value.get()).orElse("");
      if (style.equals("Letters")) {
        return Optional.of("\\defaultTimeSignature");
      }
      return style.equals("Numbers")
          ? Optional.of("\\numericTimeSignature")
          : Optional.<String>empty();
    }
    return Optional.empty();
  }

  /** #UP -> Up, and nothing at all, as after a \revert, -> Neutral; empty for anything else */
  private static Optional<String> side(Optional<String> value) {
    String text = value.orElse("");
    if (text.isEmpty()) {
      return Optional.of("Neutral");
    }
    if (UP.contains(text)) {
      return Optional.of("Up");
    }
    return DOWN.contains(text) ? Optional.of("Down") : Optional.<String>empty();
  }
}
