package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Music.BarRest;
import luna.Music.Event;
import luna.Music.Grace;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * Where the signs of a voice are drawn and how their lines look, by each \override
 * TextScript.extra-offset = #'(1 . 0), TextSpanner.style = #'none or Hairpin.to-barline = ##f
 * before them
 */
final class SignLook {
  static final String MARK = "Score.RehearsalMark";
  static final String OFFSET = "extra-offset";
  static final String ALIGNMENT = "self-alignment-X";
  static final String SYMBOLS = "break-align-symbols";
  static final String VISIBILITY = "break-visibility";
  static final String DIRECTION = "direction";

  /** These two do nothing to a mark here: its sign is a list with an s, and it has this width */
  private static final String SYMBOL = "break-align-symbol";

  private static final String WIDTH = "extra-spacing-width";
  private static final Pattern NO_WIDTH =
      Pattern.compile("#'\\(\\s*\\+inf\\.0\\s+\\.\\s+-inf\\.0\\s*\\)");

  private static final String STYLE = "style";
  private static final String HAIRPIN_LINE = "DynamicTextSpanner.style";
  private static final String TO_BARLINE = "Hairpin.to-barline";
  private static final String PADDING = "TextScript.padding";
  private static final String ROW_PADDING = "DynamicLineSpanner.padding";
  private static final String HAIRPIN_LENGTH = "Hairpin.minimum-length";

  private static final String FINGER_PADDING = "Fingering.padding";
  private static final String SCRIPT_PADDING = "Script.padding";
  private static final String SCRIPT_PRIORITY = "Script.script-priority";
  private static final String SLUR_SIDE = "Script.avoid-slur";
  private static final String FINGER_SIZE = "Fingering.font-size";
  private static final String DYNAMIC_ALIGNMENT = "DynamicText." + ALIGNMENT;
  private static final String DYNAMIC_START = "DynamicText.X-offset";
  private static final String FONT = "TextScript.font-name";
  private static final String STEM_LENGTH = "Stem.length-fraction";
  private static final String REST_LINE = "Rest.staff-position";
  private static final String TUPLET_TEXT = "TupletNumber.text";
  private static final String BAR_REST_LINE = "MultiMeasureRest.staff-position";

  /** In front of those that can be for all voices of a staff */
  private static final String STAFF = "Staff.";

  /** The signs that can be moved; a stem or a beam would come apart from its heads */
  private static final List<String> MOVED =
      Arrays.asList(
          "Rest",
          "Dots",
          "Accidental",
          "TupletNumber",
          "TupletBracket",
          "Slur",
          "PhrasingSlur",
          "Tie",
          "Script",
          "Fingering",
          "TextScript",
          "DynamicText",
          "Hairpin");

  private static final String NUMBER = "([-+]?(?:[0-9]+\\.?[0-9]*|\\.[0-9]+))";

  /** #'(1 . -0.5): to the right and up, in spaces between staff lines */
  private static final Pattern PAIR =
      Pattern.compile("#'\\(\\s*" + NUMBER + "\\s+\\.\\s+" + NUMBER + "\\s*\\)");

  /** #LEFT, #-0.5 or the like */
  private static final Pattern SHARE =
      Pattern.compile("#(?:(?i:LEFT|CENTER|RIGHT)|" + NUMBER + ")");

  /** #2.5, in spaces between staff lines */
  private static final Pattern DISTANCE = Pattern.compile("#" + NUMBER);

  /** Whether a mark is at the end of a line, in the middle of it, and at the start of it */
  private static final Pattern LAST_LINE =
      Pattern.compile("#begin-of-line-invisible|##\\(\\s*#t\\s+#t\\s+#f\\s*\\)");

  private static final Pattern BOTH_LINES =
      Pattern.compile("#all-visible|##\\(\\s*#t\\s+#t\\s+#t\\s*\\)");

  private static final Pattern NEXT_LINE =
      Pattern.compile("#end-of-line-invisible|##\\(\\s*#f\\s+#t\\s+#t\\s*\\)");

  /** Farther than any page is wide */
  private static final double MOST = 1000;

  private static final double MOST_PADDING = 100;

  /** Steps of size, six of which make something twice as large */
  private static final double SMALLEST_SIZE = -20;

  private static final double LARGEST_SIZE = 20;

  private static final double MOST_SHARE = 10;

  /** The \override for each property that has one, such as TextScript.extra-offset */
  private final Map<String, Token> always = new TreeMap<String, Token>();

  /** The same after a \once, only for the next note or rest */
  private final Map<String, Token> once = new TreeMap<String, Token>();

  /** Whether it is for one voice, and not one of the marks of a score */
  static boolean isForVoice(String sign, String property) {
    String name = sign + "." + property;
    boolean isLine = TextLine.is(name) || name.equals(HAIRPIN_LINE);
    boolean isOther = name.equals(TO_BARLINE) || name.equals(PADDING);
    boolean canBeForStaff =
        canBeForStaff(name.startsWith(STAFF) ? name.substring(STAFF.length()) : name);
    return isLine
        || isOther
        || canBeForStaff
        || name.equals(STEM_LENGTH)
        || name.equals(REST_LINE)
        || name.equals(SLUR_SIDE)
        || name.equals(FINGER_SIZE)
        || name.equals(DYNAMIC_ALIGNMENT)
        || name.equals(DYNAMIC_START)
        || PedalPlace.is(name)
        || name.equals(FONT)
        || LinePlace.is(name)
        || ForcedPlace.is(name)
        || name.equals(TUPLET_TEXT)
        || name.equals(BAR_REST_LINE)
        || property.equals(OFFSET) && MOVED.contains(sign);
  }

  /** Whether a \tweak can say this for one sign; a \tweak X-offset is in DynamicStart.java */
  static boolean canBeTweaked(String sign, String property) {
    String name = sign + "." + property;
    return property.equals(OFFSET) && MOVED.contains(sign)
        || name.equals(LinePlace.BEAM)
        || name.equals(PADDING)
        || name.equals(FINGER_PADDING)
        || name.equals(SCRIPT_PADDING)
        || name.equals(FINGER_SIZE)
        || name.equals(DYNAMIC_ALIGNMENT);
  }

  /** Whether it is an \override Staff.Hairpin.minimum-length = #8 or the like */
  static boolean isForStaff(Token direction) {
    return direction.getType() == LunaLexer.SIGN_LOOK && name(direction).startsWith(STAFF);
  }

  /** Whether there is a Staff.Hairpin.minimum-length, for example, next to the one for a voice */
  static boolean canBeForStaff(String name) {
    boolean isForRow = name.equals(ROW_PADDING) || name.equals(HAIRPIN_LENGTH);
    return isForRow
        || name.equals(FINGER_PADDING)
        || name.equals(SCRIPT_PADDING)
        || name.equals(SCRIPT_PRIORITY);
  }

  /** What an \override Fingering.padding = #0.2 in the \with of a staff says for all its voices */
  void startWith(LunaParser.FieldContext field) {
    CommonToken direction = new CommonToken(field.start);
    String name = STAFF + field.name.getText();
    direction.setType(LunaLexer.SIGN_LOOK);
    direction.setText(
        "\\override " + name + " = " + (Tree.has(field.code) ? field.code.getText() : ""));
    check(direction);
    always.put(name, direction);
  }

  static boolean isForMark(String sign, String property) {
    return sign.equals(MARK)
        && Arrays.asList(OFFSET, ALIGNMENT, SYMBOLS, SYMBOL, WIDTH, VISIBILITY, DIRECTION)
            .contains(property);
  }

  void takeAll(SignLook other) {
    always.putAll(other.always);
  }

  /** What an \override for the staff or the score says for a new voice too */
  void takeStaff(SignLook other) {
    for (Map.Entry<String, Token> one : other.always.entrySet()) {
      if (one.getKey().startsWith(STAFF) || TextLine.isForScore(one.getKey())) {
        always.put(one.getKey(), one.getValue());
      }
    }
  }

  void takeOnce(SignLook other) {
    once.putAll(other.once);
  }

  void endOnce() {
    once.clear();
  }

  void change(Token direction, boolean isInVoices) {
    String name = name(direction);
    if (TextLine.isForScore(name)) {
      throw CompileError.at(
          direction,
          "this is for the voices of all staves: write it between the staves, as in score s <<"
              + " \\new Staff { c'1 } \\override Score.TextSpanner.dash-period = #1 >>, or "
              + name.substring(TextLine.SCORE.length())
              + " for only this voice");
    }
    if (name.startsWith(STAFF) && (isInVoices || DirectionRule.isOnce(direction))) {
      String voiceName = name.substring(STAFF.length());
      throw CompileError.at(
          direction,
          "this is for all voices of the staff: write it before they start and without a \\once,"
              + " or "
              + voiceName
              + " for only this voice");
    }
    put(direction);
  }

  void put(Token direction) {
    String name = name(direction);
    if (DirectionRule.isOnce(direction)) {
      once.put(name, direction);
    } else if (DirectionRule.name(direction).equals("\\revert")) {
      // What a \once before it says still counts for the next note
      always.remove(name);
    } else {
      always.put(name, direction);
      once.remove(name);
    }
  }

  /** TextScript.extra-offset for an \override TextScript.extra-offset = #'(1 . 0) */
  static String name(Token direction) {
    String text = direction.getText().split("\\s*=")[0];
    String[] words = text.split("\\s+");
    return words[words.length - 1];
  }

  /** The \override that counts for what comes next */
  Optional<Token> now(String name) {
    return Optional.ofNullable(once.containsKey(name) ? once.get(name) : always.get(name));
  }

  void addTo(Event event) {
    event.laterLook.putAll(always);
    Map<String, Token> all = new TreeMap<String, Token>(always);
    all.putAll(once);
    addTo(event, all);
  }

  /**
   * @param changes each \override for the signs of the event; a \tweak in front of one of them
   *     counts more
   */
  static void addTo(Event event, Map<String, Token> changes) {
    Map<String, Token> all = new TreeMap<String, Token>(changes);
    for (Token tweak : event.marks.tweaks) {
      SignTweak.checkSign(event, tweak);
      all.put(name(tweak), tweak);
    }
    PedalPlace.addTo(event, all);
    TextLine.addTo(event, all);
    for (Map.Entry<String, Token> one : all.entrySet()) {
      Token direction = one.getValue();
      if (PedalPlace.is(one.getKey()) || TextLine.is(one.getKey()) || isHidden(one.getKey(), all)) {
        continue;
      }
      if (CurveShape.is(one.getKey())) {
        CurveShape.addTo(event, direction);
      } else if (one.getKey().equals(HAIRPIN_LINE)) {
        event.hairpinLineStyle = style(direction);
      } else if (one.getKey().equals(TO_BARLINE)) {
        event.hasHairpinOverBarline = DirectionRule.value(direction).equals("##f");
      } else if (LinePlace.is(one.getKey())) {
        LinePlace.addTo(event, one.getKey(), direction);
      } else if (ForcedPlace.is(one.getKey())) {
        ForcedPlace.addTo(event, one.getKey(), direction);
      } else if (one.getKey().equals(REST_LINE)) {
        boolean isRest = event instanceof Music.Rest;
        // One that is as high as a note says so itself
        if (isRest && !((Music.Rest) event).pitch.isPresent()) {
          event.restPlace = Optional.of(Integer.valueOf(restLine(direction)));
        }
      } else if (one.getKey().equals(STEM_LENGTH)) {
        if (DirectionRule.canHave(event, "Stem")) {
          event.stemLength = padding(direction);
        }
      } else if (one.getKey().equals(TUPLET_TEXT)) {
        addTupletText(event, direction);
      } else if (one.getKey().equals(BAR_REST_LINE)) {
        if (event instanceof BarRest) {
          event.restPlace = Optional.of(Integer.valueOf(restLine(direction)));
        }
      } else if (one.getKey().endsWith(FINGER_PADDING)) {
        if (DirectionRule.canHave(event, "Fingering")) {
          event.fingerPadding = Optional.of(padding(direction));
        }
      } else if (isScriptPadding(one.getKey())) {
        if (DirectionRule.canHave(event, "Script")) {
          event.scriptPadding = Optional.of(padding(direction));
        }
      } else if (one.getKey().endsWith(SCRIPT_PRIORITY)) {
        event.hasScriptsFirst = ScriptOrder.canChange(event.marks);
      } else if (one.getKey().equals(FINGER_SIZE)) {
        if (DirectionRule.canHave(event, "Fingering")) {
          event.fingerSize = Optional.of(hundredths(direction));
        }
      } else if (one.getKey().equals(DYNAMIC_ALIGNMENT)) {
        event.dynamicAlignment = share(direction);
      } else if (one.getKey().equals(DYNAMIC_START)) {
        event.dynamicStart = Optional.of(hundredths(direction));
      } else if (one.getKey().equals(SLUR_SIDE)) {
        event.hasScriptsOutsideSlurs = DirectionRule.canHave(event, "Script");
      } else if (one.getKey().equals(FONT)) {
        // That one has no letters, so the words are as usual
        continue;
      } else if (one.getKey().endsWith(HAIRPIN_LENGTH)) {
        if (DirectionRule.canHave(event, "Hairpin")) {
          event.hairpinLength = padding(direction);
        }
      } else if (one.getKey().endsWith(ROW_PADDING)) {
        boolean hasRow =
            event.marks.dynamic.isPresent()
                || event.marks.hairpin.isPresent()
                || event.marks.hairpinWord.isPresent();
        if (hasRow) {
          event.dynamicPadding = Optional.of(padding(direction));
        }
      } else if (one.getKey().equals(PADDING)) {
        event.wordsPadding = DirectionRule.canHave(event, "TextScript") ? padding(direction) : 0;
      } else {
        String sign = one.getKey().substring(0, one.getKey().indexOf('.'));
        Optional<String> offset = offset(direction);
        if (offset.isPresent() && DirectionRule.canHave(event, sign)) {
          event.offsets.put(sign, offset.get());
        }
      }
    }
  }

  /** Without any words a tuplet has no number, and its own number is the same as without them */
  private static void addTupletText(Event event, Token direction) {
    if (!event.length.tuplet.isPresent()) {
      return;
    }
    String words = words(direction);
    String number = Integer.toString(event.length.tuplet.get().notes);
    if (words.isEmpty() && !event.omissions.contains("TupletNumber")) {
      event.omissions.add("TupletNumber");
    }
    if (!words.isEmpty() && !words.equals(number)) {
      throw CompileError.at(
          direction,
          "the text of a tuplet can only be its own number, which is "
              + number
              + " here, or \"\" for none");
    }
  }

  private static String words(Token direction) {
    String value = DirectionRule.value(direction).replaceFirst("^#", "");
    return value.substring(1, value.length() - 1);
  }

  /** #'(2 . -0.5) -> 200, -50 */
  static String pair(Token direction) {
    Matcher pair = PAIR.matcher(DirectionRule.value(direction));
    pair.matches();
    return Math.round(100 * Double.parseDouble(pair.group(1)))
        + ", "
        + Math.round(100 * Double.parseDouble(pair.group(2)));
  }

  /** Not TextScript.padding, which ends with the same letters */
  private static boolean isScriptPadding(String name) {
    return name.equals(SCRIPT_PADDING) || name.equals(STAFF + SCRIPT_PADDING);
  }

  static long hundredths(Token direction) {
    return hundredths(DirectionRule.value(direction));
  }

  /** 250 for #2.5 */
  static long hundredths(String value) {
    return Math.round(100 * number(value));
  }

  private static double number(String value) {
    return Double.parseDouble(value.replaceFirst("^#", ""));
  }

  /** -100 for #LEFT or #-1, 0 for #CENTER and 100 for #RIGHT */
  static long share(Token direction) {
    switch (DirectionRule.value(direction).toUpperCase(Locale.ROOT)) {
      case "#LEFT":
        return -100;
      case "#CENTER":
        return 0;
      case "#RIGHT":
        return 100;
      default:
        return hundredths(direction);
    }
  }

  static boolean isNumber(String value) {
    return DISTANCE.matcher(value).matches();
  }

  /** Whether it is #LEFT, #CENTER, #RIGHT or a number from -10 to 10 */
  static boolean isShare(String value) {
    return SHARE.matcher(value).matches()
        && (!isNumber(value) || isBetween(value, -MOST_SHARE, MOST_SHARE));
  }

  private static boolean isBetween(String value, double least, double most) {
    return DISTANCE.matcher(value).matches() && number(value) >= least && number(value) <= most;
  }

  static boolean isNumberUpTo(String value, double most) {
    return isBetween(value, -most, most);
  }

  private static String restLine(Token direction) {
    return DirectionRule.value(direction).replaceFirst("^#\\+?", "");
  }

  private static boolean isStemLength(long length) {
    return length >= 10 && length <= 1000;
  }

  /** Whether it is for the whole staff or score, and the voice has one of its own */
  private static boolean isHidden(String name, Map<String, Token> all) {
    boolean isForMore = name.startsWith(STAFF) || TextLine.isForScore(name);
    return isForMore && all.containsKey(name.substring(name.indexOf('.') + 1));
  }

  /** Stops at one that only the first of these small notes has, or for a sign that they have */
  void checkBefore(Grace grace) {
    for (Token direction : once.values()) {
      throw DirectionRule.onceBeforeGrace(direction);
    }
    Map<String, Token> signs = new TreeMap<String, Token>();
    for (Map.Entry<String, Token> one : always.entrySet()) {
      if (one.getKey().endsWith("." + OFFSET) || one.getKey().equals(PADDING)) {
        signs.put(one.getKey().substring(0, one.getKey().indexOf('.')), one.getValue());
      }
      if (one.getKey().equals(REST_LINE) || LinePlace.isInVoice(one.getKey())) {
        signs.put(LinePlace.sign(one.getKey()), one.getValue());
      }
      if (one.getKey().endsWith(HAIRPIN_LENGTH) || one.getKey().endsWith(ROW_PADDING)) {
        signs.put("Hairpin", one.getValue());
      }
      if (ForcedPlace.isStems(one.getKey())) {
        signs.put("Beam", one.getValue());
      }
      if (one.getKey().equals(FINGER_SIZE)) {
        signs.put("Fingering", one.getValue());
      }
      boolean isForDynamic =
          one.getKey().equals(DYNAMIC_ALIGNMENT) || one.getKey().equals(DYNAMIC_START);
      if (isForDynamic || one.getKey().endsWith(ROW_PADDING)) {
        signs.put("DynamicText", one.getValue());
      }
      if (one.getKey().endsWith(SCRIPT_PRIORITY) || one.getKey().equals(SLUR_SIDE)) {
        signs.put("Script", one.getValue());
      }
    }
    DirectionRule.checkOmissions(signs, grace);
  }

  static void check(Token token) {
    if (MarkFormat.is(token)) {
      MarkFormat.check(token);
      return;
    }
    if (PedalStyle.is(token)) {
      PedalStyle.check(token);
      return;
    }
    if (OttavaPadding.is(token)) {
      OttavaPadding.check(token);
      return;
    }
    if (DirectionRule.name(token).equals("\\revert")) {
      return;
    }
    String name = name(token);
    String value = DirectionRule.value(token);
    if (name.endsWith("." + OFFSET) && !isPair(value)) {
      throw CompileError.at(
          token,
          "an extra-offset is how far to the right and how far up, in spaces between staff lines,"
              + " as in \\override TextScript.extra-offset = #'(1 . -0.5), and at most 1000 of"
              + " them");
    }
    if (name.equals(PADDING) && !isDistance(value)) {
      throw CompileError.at(
          token,
          "this padding is how far words are from the staff at least, in spaces between staff"
              + " lines, as in \\override TextScript.padding = #2, and at most 100 of them");
    }
    if (name.equals(TUPLET_TEXT) && !value.matches("#?\"[^\"]*\"")) {
      throw CompileError.at(
          token,
          "the text of a tuplet is between quotes, as in \\override TupletNumber.text = \"\" for"
              + " no number");
    }
    if (name.equals(BAR_REST_LINE) && !value.matches("#[-+]?[0-9]{1,2}")) {
      throw CompileError.at(
          token,
          "the staff-position of an R counts lines and the spaces between them from the middle of"
              + " the staff up, as in \\override MultiMeasureRest.staff-position = #4, and at most"
              + " 99 of them");
    }
    if (name.equals(MARK + "." + DIRECTION) && !value.matches("#UP|#DOWN|#1|#-1")) {
      throw CompileError.at(
          token,
          "a mark is over the staves with #UP, or under them with #DOWN, as in \\once \\override"
              + " Score.RehearsalMark.direction = #DOWN");
    }
    if (name.equals(REST_LINE) && !value.matches("#[-+]?[0-9]{1,2}")) {
      throw CompileError.at(
          token,
          "the staff-position of a rest counts lines and the spaces between them from the middle"
              + " of the staff up, as in \\override Rest.staff-position = #0, and at most 99 of"
              + " them");
    }
    if (TextLine.is(name)) {
      TextLine.check(name, token);
    }
    if (LinePlace.is(name)) {
      LinePlace.check(name, token);
    }
    if (ForcedPlace.is(name)) {
      ForcedPlace.check(name, token);
    }
    if (name.equals(STEM_LENGTH) && (!isDistance(value) || !isStemLength(padding(token)))) {
      throw CompileError.at(
          token,
          "this is how long stems are next to the usual ones, from 0.1 to 10 times, as in"
              + " \\override Stem.length-fraction = #0.4");
    }
    if (name.endsWith(FINGER_PADDING) && !isDistance(value)) {
      throw CompileError.at(
          token,
          "this padding is how far fingers are from the staff and its notes, in spaces between"
              + " staff lines, as in \\override Fingering.padding = #1, and at most 100 of them");
    }
    if (isScriptPadding(name) && !isDistance(value)) {
      throw CompileError.at(
          token,
          "this padding is how far signs such as a fermata or a staccato are from their note, in"
              + " spaces between staff lines, as in \\override Script.padding = #1, and at most 100"
              + " of them");
    }
    if (name.endsWith(SCRIPT_PRIORITY) && !value.matches("#-[1-9][0-9]{2,}")) {
      throw CompileError.at(
          token,
          "only a script-priority of -100 or less is supported, which puts a trill, a fermata and a"
              + " bow stroke next to the note, before its fingers: write \\override"
              + " Script.script-priority = #-100");
    }
    if (name.equals(SLUR_SIDE) && !value.equals("#'outside")) {
      throw CompileError.at(
          token,
          "signs such as a staccato or a fermata can only be put beyond the slurs, as in"
              + " \\override Script.avoid-slur = #'outside");
    }
    if (name.equals(FONT) && !value.matches("#?\"Emmentaler\"")) {
      throw CompileError.at(
          token,
          "there is only one font for words: leave this out, or write \\markup \\finger for the"
              + " numbers of fingers, as in c''4^\\markup \\finger \"3-4\"");
    }
    if (name.endsWith(ROW_PADDING) && !isDistance(value)) {
      throw CompileError.at(
          token,
          "this padding is how far dynamics are from the staff and its notes, in spaces between"
              + " staff lines, as in \\override DynamicLineSpanner.padding = #2, and at most 100 of"
              + " them");
    }
    if (name.endsWith(HAIRPIN_LENGTH) && !isDistance(value)) {
      throw CompileError.at(
          token,
          "this is how long hairpins are at least, in spaces between staff lines, as in \\override"
              + " Hairpin.minimum-length = #8, and at most 100 of them");
    }
    if (name.endsWith("." + STYLE) && !isStyle(value)) {
      throw CompileError.at(
          token,
          "this style of a line is not supported: write #'dashed-line, #'line or, for only the"
              + " words, #'none, as in \\override "
              + name
              + " = #'none");
    }
    if (name.equals(TO_BARLINE) && !value.equals("##t") && !value.equals("##f")) {
      throw CompileError.at(
          token, "write ##t or ##f after it, as in \\override " + name + " = ##f");
    }
    if (name.endsWith("." + SYMBOLS) && !value.matches("#'\\(\\s*time-signature\\s*\\)")) {
      throw CompileError.at(
          token,
          "a rehearsal mark is at its barline, or at a new time signature after an \\override "
              + name
              + " = #'(time-signature): other signs are not supported yet");
    }
    if (name.endsWith("." + VISIBILITY) && !isLine(value)) {
      throw CompileError.at(
          token,
          "a rehearsal mark between two lines is at the start of the second one with"
              + " #end-of-line-invisible, at the end of the first one with"
              + " #begin-of-line-invisible, or at both with #all-visible, as in \\override "
              + name
              + " = #begin-of-line-invisible");
    }
    if (name.equals(FINGER_SIZE) && !isBetween(value, SMALLEST_SIZE, LARGEST_SIZE)) {
      throw CompileError.at(
          token,
          "the font-size of fingers is -5 as usual, and six steps more make them twice as large, as"
              + " in \\override Fingering.font-size = #1: write a number from -20 to 20");
    }
    if (name.equals(DYNAMIC_START) && !isBetween(value, -MOST_PADDING, MOST_PADDING)) {
      throw CompileError.at(
          token,
          "a dynamic starts at most 100 spaces between staff lines away from its note, as in"
              + " \\override DynamicText.X-offset = #-2");
    }
    if (PedalPlace.is(name)) {
      PedalPlace.check(token);
      return;
    }
    if (name.equals(MARK + "." + WIDTH) && !NO_WIDTH.matcher(value).matches()) {
      throw CompileError.at(
          token,
          "a rehearsal mark takes no room among the notes, as with #'(+inf.0 . -inf.0): other"
              + " widths are not supported");
    }
    if (name.equals(DYNAMIC_ALIGNMENT)) {
      if (!isShare(value)) {
        throw CompileError.at(
            token,
            "a dynamic starts at the middle of its note with #LEFT, ends there with #RIGHT, or has"
                + " its own middle there with #CENTER, as in \\override"
                + " DynamicText.self-alignment-X = #LEFT; a number for it is from -10 to 10");
      }
      return;
    }
    if (name.endsWith("." + ALIGNMENT) && !isAlignment(value)) {
      throw CompileError.at(
          token,
          "a rehearsal mark starts at its barline with #LEFT, ends there with #RIGHT, or has it in"
              + " the middle with #CENTER, as in \\override "
              + name
              + " = #LEFT");
    }
  }

  static boolean isPair(String value) {
    Matcher pair = PAIR.matcher(value);
    return pair.matches()
        && Math.abs(Double.parseDouble(pair.group(1))) <= MOST
        && Math.abs(Double.parseDouble(pair.group(2))) <= MOST;
  }

  static boolean isDistance(String value) {
    Matcher distance = DISTANCE.matcher(value);
    return distance.matches() && Double.parseDouble(distance.group(1)) <= MOST_PADDING;
  }

  /** 250 for #2.5, and 0 for one below 0: words and dynamics are never on the staff */
  static long padding(Token direction) {
    Matcher distance = DISTANCE.matcher(DirectionRule.value(direction));
    distance.matches();
    return Math.max(0, Math.round(100 * Double.parseDouble(distance.group(1))));
  }

  private static boolean isStyle(String value) {
    return value.equals("#'dashed-line") || value.equals("#'line") || value.equals("#'none");
  }

  static boolean isAlignment(String value) {
    return isStart(value) || isEnd(value) || isMiddle(value);
  }

  private static boolean isLine(String value) {
    return LAST_LINE.matcher(value).matches()
        || BOTH_LINES.matcher(value).matches()
        || NEXT_LINE.matcher(value).matches();
  }

  private static boolean isStart(String value) {
    return value.equalsIgnoreCase("#LEFT") || value.equals("#-1");
  }

  private static boolean isEnd(String value) {
    return value.equalsIgnoreCase("#RIGHT") || value.equals("#1");
  }

  private static boolean isMiddle(String value) {
    return value.equalsIgnoreCase("#CENTER") || value.equals("#0");
  }

  /** The LineStyle of diana_music */
  static String style(Token direction) {
    switch (DirectionRule.value(direction)) {
      case "#'line":
        return "Solid";
      case "#'none":
        return "Hidden";
      default:
        return "Dashed";
    }
  }

  /** On which side of its barline a mark is; empty over the middle of it */
  static String side(Token direction) {
    String value = DirectionRule.value(direction);
    if (isMiddle(value)) {
      return "Middle";
    }
    return isStart(value) ? "Right" : "Left";
  }

  /** The MarkLine of diana_music for a mark with this visibility; empty for the usual one */
  static Optional<String> line(Token direction) {
    String value = DirectionRule.value(direction);
    if (LAST_LINE.matcher(value).matches()) {
      return Optional.of("Last");
    }
    return BOTH_LINES.matcher(value).matches() ? Optional.of("Both") : Optional.<String>empty();
  }

  /** The TimeMark of diana_music for this \override of its alignment, if any */
  static String atTime(Optional<Token> alignment) {
    if (!alignment.isPresent() || isEnd(DirectionRule.value(alignment.get()))) {
      return "Before";
    }
    return isMiddle(DirectionRule.value(alignment.get())) ? "Over" : "From";
  }

  /** SignOffset { right: 100, up: -50 } for #'(1 . -0.5), and empty for #'(0 . 0) */
  static Optional<String> offset(Token direction) {
    Matcher pair = PAIR.matcher(DirectionRule.value(direction));
    pair.matches();
    long right = Math.round(100 * Double.parseDouble(pair.group(1)));
    long up = Math.round(100 * Double.parseDouble(pair.group(2)));
    if (right == 0 && up == 0) {
      return Optional.empty();
    }
    return Optional.of("SignOffset { right: " + right + ", up: " + up + " }");
  }
}
