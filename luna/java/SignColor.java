package luna;

import compiler.CompileError;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Music.Event;
import luna.Music.Grace;
import org.antlr.v4.runtime.Token;

/** Which signs of a voice have a color, by each \override NoteHead.color = "red" before them */
final class SignColor {
  /** \tweak Slur.positions */
  private static final Pattern CURVE_PLACE =
      Pattern.compile("\\\\tweak\\s+((?:Phrasing)?Slur\\.positions)");

  private static final String EXAMPLE =
      "write one for the signs from there on, as in \\override NoteHead.color = \"red\", up to a"
          + " \\revert NoteHead.color";

  static final String NOT_BEFORE_NOTE =
      "a \\tweak color goes in front of one note, chord or rest, as in \\tweak color \"red\" c4, or"
          + " of one note in a chord, as in <c \\tweak color \"red\" e>4: "
          + EXAMPLE;

  private static final String BREATH = "BreathingSign";

  /** The \override for each sign that has a color, by the name of that sign */
  private final Map<String, Token> always = new TreeMap<String, Token>();

  private final Map<String, Token> once = new TreeMap<String, Token>();

  void takeAll(SignColor other) {
    always.putAll(other.always);
  }

  void takeOnce(SignColor other) {
    once.putAll(other.once);
  }

  void endOnce() {
    once.clear();
  }

  void change(Token direction) {
    String sign = sign(direction);
    if (DirectionRule.isOnce(direction)) {
      once.put(sign, direction);
    } else if (DirectionRule.name(direction).equals("\\revert")) {
      // What a \once before it says still counts for the next note
      always.remove(sign);
    } else {
      always.put(sign, direction);
      once.remove(sign);
    }
  }

  /** NoteHead for an \override NoteHead.color = "red" */
  static String sign(Token direction) {
    String text = direction.getText();
    String[] words = text.substring(0, text.indexOf(".color")).split("\\s+");
    return words[words.length - 1];
  }

  /** Gives this note or rest the colors of those signs that it can have */
  void addTo(Event event) {
    for (Map.Entry<String, Token> one : always.entrySet()) {
      event.laterColors.put(one.getKey(), ColorName.rust(one.getValue()));
    }
    Map<String, String> all = new TreeMap<String, String>(event.laterColors);
    for (Map.Entry<String, Token> one : once.entrySet()) {
      all.put(one.getKey(), ColorName.rust(one.getValue()));
    }
    addTo(event, all);
  }

  static void addTo(Event event, Map<String, String> colors) {
    for (Map.Entry<String, String> one : colors.entrySet()) {
      if (DirectionRule.canHave(event, one.getKey())) {
        event.colors.put(one.getKey(), one.getValue());
      }
    }
  }

  /**
   * The breath mark between the last note and this one goes by what is in force here; that after
   * this one does, until the next one says otherwise, by what holds from there on
   */
  void addBreath(Optional<Event> last, Event event) {
    if (last.isPresent()) {
      last.get().colors.remove(BREATH);
      addBreath(last.get(), once.containsKey(BREATH) ? once : always);
    }
    addBreath(event, always);
  }

  private static void addBreath(Event event, Map<String, Token> tokens) {
    if (tokens.containsKey(BREATH)) {
      event.colors.put(BREATH, ColorName.rust(tokens.get(BREATH)));
    }
  }

  /** Stops at a color that only the first of these small notes has, or that they cannot have yet */
  void checkBefore(Grace grace) {
    for (Token direction : once.values()) {
      throw DirectionRule.onceBeforeGrace(direction);
    }
    Map<String, Token> others = new TreeMap<String, Token>(always);
    others.remove("NoteHead");
    others.remove("Accidental");
    others.remove("Dots");
    others.remove("Stem");
    others.remove("Flag");
    others.remove("Beam");
    DirectionRule.checkOmissions(others, grace);
  }

  /** Whether it is a \tweak Slur.positions, without its value */
  static boolean isCurvePlace(Token token) {
    return token.getType() == LunaLexer.TWEAK && CURVE_PLACE.matcher(token.getText()).matches();
  }

  /** Stops at an \override, \revert or \tweak that is not for the color of a sign of a voice */
  static void check(Token token) {
    if (token.getType() == LunaLexer.OVERRIDE) {
      throw notColor(token);
    }
    if (token.getType() == LunaLexer.TWEAK) {
      Matcher place = CURVE_PLACE.matcher(token.getText());
      if (place.matches()) {
        throw CompileError.at(
            token,
            "the positions of a slur are only supported in front of its first note, as in \\once"
                + " \\override "
                + place.group(1)
                + " = #'(3 . 2.5)");
      }
      throw CompileError.at(
          token,
          "a \\tweak is only for the color of a note, chord or rest, as in \\tweak color \"red\""
              + " c4, or for words with a line, as in d4\\tweak bound-details.left.text \"rit.\""
              + " \\startTextSpan, or for where a sign is, as in c4-\\tweak padding #2 ^\"a\"");
    }
    if (token.getType() == LunaLexer.TWEAK_COLOR) {
      ColorName.rust(token);
    }
    if (token.getType() == LunaLexer.COLOR) {
      checkSign(token);
    }
  }

  private static void checkSign(Token token) {
    String sign = sign(token);
    List<String> all = LunaError.OMITTED_SIGNS;
    String ofVoice = sign.replaceFirst("^(Voice|Staff|Score)\\.", "");
    if (!all.contains(sign) && all.contains(ofVoice)) {
      throw CompileError.at(
          token, sign + ".color is only supported for one voice: write " + ofVoice + ".color");
    }
    if (!all.contains(sign)) {
      throw CompileError.at(
          token,
          "a color for "
              + sign
              + " is not supported: write it for "
              + String.join(", ", all.subList(0, all.size() - 1))
              + " or "
              + all.get(all.size() - 1));
    }
    if (!DirectionRule.name(token).equals("\\revert")) {
      ColorName.rust(token);
    }
  }

  private static CompileError notColor(Token token) {
    String text = String.join(" ", token.getText().split("\\s+"));
    if (text.startsWith("\\once \\revert")) {
      return CompileError.at(
          token, "a \\revert is for all signs from there on: write it without the \\once");
    }
    if (text.startsWith("\\revert")) {
      return CompileError.at(
          token,
          "this \\revert is not supported: write one for a color, for a sign that is not there or"
              + " not seen, or for a side, as in \\revert NoteHead.color, \\revert"
              + " TupletBracket.stencil or \\revert Stem.direction");
    }
    if (text.contains(".color")) {
      return CompileError.at(token, "this color needs a = and its name in quotes: " + EXAMPLE);
    }
    return CompileError.at(
        token,
        "this \\override is not supported: there are only those for a color, as in \\override"
            + " NoteHead.color = \"red\", for a sign that is not there, as in \\override"
            + " TupletBracket.stencil = ##f, one that is not seen, as in \\override"
            + " Stem.transparent = ##t, a side, as in \\override Stem.direction = #UP, the style of"
            + " heads, as in \\override NoteHead.style = #'cross, the brackets of tuplets, as in"
            + " \\override TupletBracket.bracket-visibility = ##f, a sign at another place, as in"
            + " \\override TextScript.extra-offset = #'(1 . -0.5), the line after words, as in"
            + " \\override TextSpanner.style = #'none, its dashes, as in"
            + " TextSpanner.dash-fraction = #0.5, its words, as in"
            + " TextSpanner.bound-details.left.text = \"rit.\", its dash-period, font-size,"
            + " font-shape, staff-padding, bound-details.left.padding and"
            + " bound-details.right.padding, Hairpin.to-barline, TextScript.padding,"
            + " DynamicLineSpanner.padding, Hairpin.minimum-length, Stem.length-fraction,"
            + " Stem.details.beamed-lengths, NoteColumn.force-hshift,"
            + " Fingering.padding, Fingering.font-size, DynamicText.self-alignment-X,"
            + " DynamicText.X-offset, Script.script-priority,"
            + " SustainPedal.self-alignment-X, UnaCordaPedal.self-alignment-X,"
            + " Script.avoid-slur,"
            + " Rest.staff-position, Beam.positions, Beam.gap, Beam.gap-count,"
            + " TupletNumber.Y-offset, Slur.positions, Slur.height-limit,"
            + " TrillSpanner.bound-details.right.padding,"
            + " Score.RehearsalMark.self-alignment-X, Score.RehearsalMark.break-visibility,"
            + " Score.RehearsalMark.break-align-symbols, Score.SpacingSpanner.spacing-increment, or"
            + " Score.SpacingSpanner.shortest-duration-space");
  }
}
