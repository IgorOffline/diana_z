package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Marking.MarkGroup;
import luna.Marking.SlurPoint;
import luna.Music.Event;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.TerminalNode;

/**
 * c4-\tweak padding #2 ^"dolce": how one sign looks or where it is, as an \override
 * TextScript.padding = #2 says for all of them. Before the parser the sign takes what is in front
 * of it with it, so that the grammar does not have to know of it
 */
final class SignTweak {
  private static final Pattern PARTS =
      Pattern.compile("\\\\tweak\\s+(?:([a-zA-Z]+)\\.)?([a-zA-Z\\-]+)\\s*([#\\-+.0-9][\\s\\S]*)");

  private static final String EXAMPLE =
      "a \\tweak in front of a sign is for its extra-offset, for the padding of words, fingers or"
          + " signs such as a fermata, for the font-size of a finger, or for the self-alignment-X"
          + " of a dynamic, as in c4-\\tweak padding #2 ^\"a\"";

  private static final String BEFORE_EXAMPLE =
      "in front of a note or a tuplet there are only \\tweak Beam.positions, for the beam that"
          + " starts there, and \\tweak TupletNumber.Y-offset, as in \\tweak TupletNumber.Y-offset"
          + " #3.75 \\tuplet 3/2 { c''8 d'' e'' }; a \\tweak of a sign is right in front of it: "
          + EXAMPLE;

  private static final String NO_SIGN = "no sign that can have it is after this: " + EXAMPLE;

  private static final String CHORD_EXAMPLE =
      "this is not supported inside of a chord: write it in front of the <, as in \\tweak"
          + " Beam.positions #'(1 . 0.5) <c' e'>8 d'";

  /** A sign that has some in front of it, each of them written as a \once \override */
  private static final class TweakedToken extends CommonToken {
    final List<Token> tweaks;

    TweakedToken(Token sign, List<Token> tweaks) {
      super(sign);
      this.tweaks = tweaks;
    }
  }

  /** One in front of a note or a tuplet, as a \once \override there */
  private static final class BeforeToken extends CommonToken {
    BeforeToken(Token override) {
      super(override);
    }
  }

  private SignTweak() {}

  /** Whether this \override was a \tweak in front of a note or a tuplet, which is only for that */
  static boolean isBefore(Token override) {
    return override instanceof BeforeToken;
  }

  /** Gives each of them to the sign after it */
  static void joinAll(List<Token> tokens) {
    List<Token> joined = new ArrayList<Token>();
    List<Token> waiting = new ArrayList<Token>();
    for (int i = 0; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      if (token.getType() == LunaLexer.SIGN_TWEAK) {
        int last = joined.size() - 1;
        boolean isAfterStart =
            last > 0 && joined.get(last - 1).getType() == LunaLexer.DYNAMIC_START;
        dropDash(joined, isAfterStart);
        waiting.add(token);
        continue;
      }
      if (waiting.isEmpty()) {
        joined.add(token);
        continue;
      }
      int next = i + 1 < tokens.size() ? tokens.get(i + 1).getType() : Token.EOF;
      boolean isSide = token.getType() == LunaLexer.OVER || token.getType() == LunaLexer.UNDER;
      if (isDash(token) && isTweak(next)) {
        // c4-\tweak padding #2 -\tweak font-size #3 -1
        continue;
      }
      if (isSide || token.getType() == LunaLexer.DYNAMIC_START) {
        dropDash(joined, isSide);
        joined.add(token);
        continue;
      }
      if (isStart(token)) {
        checkPlace(waiting, joined, tokens, i);
        joined.addAll(before(waiting, token));
        joined.add(token);
        waiting.clear();
        continue;
      }
      dropDash(joined, hasOwnSide(token));
      joined.add(new TweakedToken(token, overrides(waiting, joined, token)));
      waiting.clear();
    }
    tokens.clear();
    for (Token token : joined) {
      ((CommonToken) token).setTokenIndex(tokens.size());
      tokens.add(token);
    }
  }

  private static boolean isTweak(int type) {
    return type == LunaLexer.SIGN_TWEAK || type == LunaLexer.DYNAMIC_START;
  }

  private static boolean isDash(Token token) {
    return token.getType() == LunaLexer.UNDER && token.getText().equals("-");
  }

  /** The - of c4-\tweak padding #2 -1 says nothing that the one of the -1 does not say */
  private static void dropDash(List<Token> joined, boolean hasSide) {
    int last = joined.size() - 1;
    if (hasSide && last >= 0 && isDash(joined.get(last))) {
      joined.remove(last);
    }
  }

  /** Whether it is a -1, ^. or the like, whose side is a part of it */
  private static boolean hasOwnSide(Token token) {
    return token.getText().matches("[-_^][\\s\\S]+");
  }

  private static List<Token> overrides(List<Token> tweaks, List<Token> before, Token sign) {
    Optional<String> name = name(before, sign);
    List<Token> overrides = new ArrayList<Token>();
    for (Token tweak : tweaks) {
      Matcher parts = PARTS.matcher(tweak.getText());
      if (!parts.matches() || !name.isPresent()) {
        throw CompileError.at(tweak, NO_SIGN);
      }
      Optional<String> owner = Optional.ofNullable(parts.group(1));
      if (owner.isPresent() && !owner.get().equals(name.get())) {
        throw CompileError.at(
            tweak,
            "this is for a "
                + owner.get()
                + ", but the sign after it is a "
                + name.get()
                + ": write it right in front of the sign that it is for");
      }
      if (!SignLook.canBeTweaked(name.get(), parts.group(2))) {
        throw CompileError.at(
            tweak, "a " + parts.group(2) + " is not supported for this sign: " + EXAMPLE);
      }
      overrides.add(override(tweak, name.get() + "." + parts.group(2), parts.group(3)));
    }
    return overrides;
  }

  private static CommonToken override(Token tweak, String name, String value) {
    CommonToken override = new CommonToken(tweak);
    override.setType(LunaLexer.SIGN_LOOK);
    override.setText(
        "\\once \\override " + name + " = " + (value.startsWith("#") ? value : "#" + value));
    SignLook.check(override);
    return override;
  }

  /** Stops inside of a chord, and at a \tuplet 3/2 4, which makes several tuplets with a number */
  private static void checkPlace(
      List<Token> tweaks, List<Token> joined, List<Token> tokens, int place) {
    int before = joined.size() - 1;
    while (before >= 0 && !isEdge(joined.get(before).getType())) {
      before--;
    }
    if (before >= 0 && joined.get(before).getType() == LunaLexer.CHORD_START) {
      throw CompileError.at(tweaks.get(0), CHORD_EXAMPLE);
    }
    boolean isSplit =
        isTuplet(tokens.get(place).getType())
            && place + 2 < tokens.size()
            && tokens.get(place + 2).getType() == LunaLexer.NUMBER;
    for (Token tweak : tweaks) {
      if (isSplit && tweak.getText().contains("Y-offset")) {
        throw CompileError.at(
            tweak,
            "this is not supported for a tuplet with a length after its fraction, which is several"
                + " of them: write an \\override TupletNumber.Y-offset before it, and a \\revert"
                + " TupletNumber.Y-offset after it");
      }
    }
  }

  /** What is at the start or the end of a chord, or around several notes */
  private static boolean isEdge(int type) {
    return type == LunaLexer.CHORD_START
        || type == LunaLexer.CHORD_END
        || type == LunaLexer.MUSIC_LBRACE
        || type == LunaLexer.RBRACE;
  }

  /** Whether a note, a chord, a tuplet or a \repeat starts with it */
  private static boolean isStart(Token token) {
    int type = token.getType();
    return type == LunaLexer.NOTE_NAME
        || type == LunaLexer.CHORD_START
        || type == LunaLexer.TWEAK_COLOR
        || isGroup(type);
  }

  private static boolean isGroup(int type) {
    return isTuplet(type) || type == LunaLexer.REPEAT;
  }

  private static boolean isTuplet(int type) {
    return type == LunaLexer.TUPLET || type == LunaLexer.TIMES;
  }

  /**
   * The \once \override for each of these in front of a note or a tuplet. The beam of a tuplet
   * belongs to its first note, so a \tweak of it in front of the tuplet does nothing
   */
  private static List<Token> before(List<Token> tweaks, Token start) {
    List<Token> overrides = new ArrayList<Token>();
    for (Token tweak : tweaks) {
      Matcher parts = PARTS.matcher(tweak.getText());
      boolean isRight = parts.matches() && Optional.ofNullable(parts.group(1)).isPresent();
      String name = isRight ? parts.group(1) + "." + parts.group(2) : "";
      boolean isBeam = name.equals(LinePlace.BEAM);
      boolean isNumber = name.equals(LinePlace.TUPLET_NUMBER) && isTuplet(start.getType());
      if (!isBeam && !isNumber) {
        boolean isForSign = !tweak.getText().matches("(?s).*(positions|Y-offset).*");
        throw CompileError.at(tweak, isForSign ? NO_SIGN : BEFORE_EXAMPLE);
      }
      CommonToken override = override(tweak, name, parts.group(3));
      if (!isBeam || !isGroup(start.getType())) {
        overrides.add(new BeforeToken(override));
      }
    }
    return overrides;
  }

  /** What an \override calls a sign, such as Fingering; empty for one that cannot have any */
  private static Optional<String> name(List<Token> before, Token sign) {
    boolean isAfterSide =
        !before.isEmpty()
            && (before.get(before.size() - 1).getType() == LunaLexer.OVER
                || before.get(before.size() - 1).getType() == LunaLexer.UNDER);
    return name(sign.getType(), isAfterSide);
  }

  private static Optional<String> name(int type, boolean isAfterSide) {
    switch (type) {
      case LunaLexer.DYNAMIC:
        return Optional.of("DynamicText");
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
        return Optional.of("Hairpin");
      case LunaLexer.FINGER:
      case LunaLexer.THUMB:
        return Optional.of("Fingering");
      case LunaLexer.NUMBER:
        return isAfterSide ? Optional.of("Fingering") : Optional.<String>empty();
      case LunaLexer.STRING:
      case LunaLexer.HASH_STRING:
      case LunaLexer.MARKUP:
        return isAfterSide ? Optional.of("TextScript") : Optional.<String>empty();
      case LunaLexer.STACCATO:
      case LunaLexer.STACCATISSIMO:
      case LunaLexer.TENUTO:
      case LunaLexer.PORTATO:
      case LunaLexer.ACCENT:
      case LunaLexer.MARCATO:
      case LunaLexer.FERMATA:
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
      case LunaLexer.TECHNIQUE:
        return Optional.of("Script");
      case LunaLexer.SLUR_START:
        return Optional.of("Slur");
      case LunaLexer.PHRASE_START:
        return Optional.of("PhrasingSlur");
      case LunaLexer.TIE:
        return Optional.of("Tie");
      case LunaLexer.BEAM_START:
        return Optional.of("Beam");
      default:
        return Optional.empty();
    }
  }

  /** The token that stands for a side and its sign takes what the sign had in front of it */
  static CommonToken like(Token side, Token sign) {
    return sign instanceof TweakedToken
        ? new TweakedToken(side, ((TweakedToken) sign).tweaks)
        : new CommonToken(side);
  }

  /** Those of the signs in this part of the music */
  static List<Token> in(ParseTree tree) {
    List<Token> found = new ArrayList<Token>();
    if (tree instanceof TerminalNode) {
      Token token = ((TerminalNode) tree).getSymbol();
      if (token instanceof TweakedToken) {
        found.addAll(((TweakedToken) token).tweaks);
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      found.addAll(in(tree.getChild(i)));
    }
    return found;
  }

  static void refuseInChord(ParserRuleContext note) {
    for (Token tweak : in(note)) {
      throw CompileError.at(
          tweak,
          "this is not supported for a sign of one note in a chord: write both after the chord, as"
              + " in <c e>4-\\tweak font-size #3 -1");
    }
  }

  static void refuseAtGrace(MarkGroup marks) {
    for (Token tweak : marks.tweaks) {
      throw CompileError.at(
          tweak, "this is not supported for the signs of grace notes yet: leave it out there");
    }
  }

  /**
   * Stops where the sign cannot have it, or where an event has another sign of the same kind, as
   * both would look the same
   */
  static void checkSign(Event event, Token tweak) {
    String sign = SignLook.name(tweak).replaceFirst("\\..*", "");
    boolean isWord = sign.equals("Hairpin") && RustMark.hairpinWord(event).isPresent();
    if (isWord || !DirectionRule.canHave(event, sign)) {
      throw CompileError.at(
          tweak,
          "this is not supported for this sign here, as for those of an R1 or for a \\< that is"
              + " written as a word: leave it out");
    }
    if (count(event.marks, sign) > 1) {
      throw CompileError.at(
          tweak,
          "this note has another sign of the same kind, and a \\tweak for only one of them is not"
              + " supported yet: write an \\override "
              + sign
              + " for all of them, or leave it out");
    }
  }

  private static int count(MarkGroup marks, String sign) {
    switch (sign) {
      case "Fingering":
        return marks.fingers.size() + marks.noteFingers.size();
      case "TextScript":
        return marks.textsOver.size() + marks.textsUnder.size();
      case "Script":
        return marks.articulations.size()
            + marks.noteArticulations.size()
            + marks.techniques.size()
            + marks.noteTechniques.size()
            + (marks.fermata.isPresent() ? 1 : 0)
            + (marks.bow.isPresent() ? 1 : 0);
      case "Slur":
      case "PhrasingSlur":
        int slurs = 0;
        for (SlurPoint point : marks.slurs) {
          slurs += point.isStart && point.isPhrase == sign.equals("PhrasingSlur") ? 1 : 0;
        }
        return slurs;
      default:
        return 1;
    }
  }
}
