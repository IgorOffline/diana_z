package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Marking.MarkGroup;
import luna.Marking.SignSide;
import luna.Marking.SlurPoint;
import luna.Music.BarRest;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Rest;
import org.antlr.v4.runtime.Token;

/**
 * The rules behind HandDirection: what kind of direction a word is, which signs a note or rest can
 * have, and on which side the voices put them
 */
final class DirectionRule {

  private DirectionRule() {}

  /** Adds only those of signs that this note or rest could have */
  static void addOmissions(Event event, List<String> all, List<String> signs) {
    for (String sign : all) {
      if (canHave(event, sign)) {
        signs.add(sign);
      }
    }
  }

  /** Those of the slurs, or of the phrasing slurs, that start here without a side of their own */
  static void addSlurSides(
      Event event, List<SignSide> sides, boolean isPhrase, Optional<Token> direction) {
    for (SlurPoint point : event.marks.slurs) {
      boolean isFree = point.isStart && point.isPhrase == isPhrase && !point.isAbove.isPresent();
      if (direction.isPresent() && isFree) {
        sides.add(new SignSide(point.sign(), isUp(direction.get())));
      }
    }
  }

  static boolean canHave(Event event, String sign) {
    switch (sign) {
      case "TupletNumber":
      case "TupletBracket":
        return event.length.tuplet.isPresent();
      case "Dots":
        return event instanceof Note || event instanceof Rest;
      case "Rest":
        return event instanceof Rest;
      case "Beam":
        return SpanCheck.isShort(event) || event.marks.tremoloPlace.isPresent();
      case "Slur":
        return startsSlur(event.marks, false);
      case "PhrasingSlur":
        return startsSlur(event.marks, true);
      case "Script":
        // Some drums have signs of their own; those of an R1 are of another kind
        return isDrum(event) || hasScript(event);
      case "Fingering":
        return !event.marks.fingers.isEmpty() || !event.marks.noteFingers.isEmpty();
      case "TextScript":
        boolean hasText = !event.marks.textsOver.isEmpty() || !event.marks.textsUnder.isEmpty();
        return hasText && !(event instanceof BarRest);
      case "DynamicText":
        return event.marks.dynamic.isPresent();
      case "Hairpin":
        return event.marks.hairpin.isPresent();
      case "BreathingSign":
        // It comes after the note, and what is right before the note is not for it
        return false;
      default:
        return event instanceof Note;
    }
  }

  /** Stops at an \omit of a sign that one of these small notes has */
  static void checkOmissions(Map<String, Token> signs, Grace grace) {
    for (Map.Entry<String, Token> one : signs.entrySet()) {
      String sign = one.getKey();
      boolean hasSign = sign.equals("Slur") && grace.isSlurred;
      for (Event note : grace.notes) {
        // One small note alone has a flag
        boolean isBeam = sign.equals("Beam") && grace.notes.size() < 2;
        hasSign |= !isBeam && canHave(note, sign);
      }
      if (hasSign) {
        String name = kind(one.getValue());
        int type = one.getValue().getType();
        boolean isProperty = type == LunaLexer.COLOR || type == LunaLexer.SIGN_LOOK;
        throw CompileError.at(
            one.getValue(),
            "grace notes after this "
                + name
                + " are not supported yet: write "
                + (isProperty ? "\\revert " : "\\undo ")
                + name
                + " before them");
      }
    }
  }

  /** \slur for a \slurHalfDashed */
  static String curve(Token style) {
    return lastWord(style).replaceAll("(Half)?(Solid|Dashed|Dotted)$", "");
  }

  /** Not the same as that of a \slurUp, which holds together with a \slurDashed */
  static String styleKind(String curve) {
    return curve + " style";
  }

  private static boolean hasScript(Event event) {
    MarkGroup marks = event.marks;
    boolean hasSome = !marks.articulations.isEmpty() || !marks.noteArticulations.isEmpty();
    hasSome |= !marks.techniques.isEmpty() || !marks.noteTechniques.isEmpty();
    hasSome |= marks.fermata.isPresent() || marks.bow.isPresent();
    return hasSome && !(event instanceof BarRest);
  }

  static boolean hasSide(List<SignSide> sides, String sign) {
    for (SignSide side : sides) {
      if (side.sign.equals(sign)) {
        return true;
      }
    }
    return false;
  }

  private static boolean isDrum(Event event) {
    return event instanceof Note && ((Note) event).pitches.get(0).drum.isPresent();
  }

  /** Whether it is a \hide Stem, not an \omit Stem */
  static boolean isHide(Token direction) {
    return direction.getText().contains("\\hide");
  }

  static boolean isOnce(Token direction) {
    return direction.getText().startsWith("\\once");
  }

  static boolean isUp(Token direction) {
    return direction.getText().endsWith("Up");
  }

  /** Whether it is a \voiceOne or a \voiceThree */
  static boolean isUpperVoice(Token voice) {
    String name = voice.getText();
    return name.equals("\\voiceOne") || name.equals("\\voiceThree");
  }

  /** Whether it is a \voiceThree or a \voiceFour, which stand aside from the other two */
  static boolean isHighVoice(Token voice) {
    String name = voice.getText();
    return name.equals("\\voiceThree") || name.equals("\\voiceFour");
  }

  /** Whether it says how the \< or \> after it are written */
  static boolean isForHairpins(Token direction) {
    return direction.getType() == LunaLexer.HAIRPIN_STYLE
        || direction.getType() == LunaLexer.HAIRPIN_TEXT;
  }

  /** \stem for a \stemUp: a later one of the same kind ends it */
  static String kind(Token direction) {
    if (direction.getType() == LunaLexer.ARPEGGIO_SHAPE) {
      return "\\arpeggio";
    }
    if (direction.getType() == LunaLexer.HEAD_SHAPE) {
      return "heads";
    }
    if (direction.getType() == LunaLexer.HEAD_STYLE) {
      return "NoteHead.style";
    }
    if (direction.getType() == LunaLexer.TUPLET_LOOK) {
      return "TupletBracket." + BracketDirection.PROPERTY;
    }
    boolean isSet = direction.getType() == LunaLexer.FINGER_PLACE;
    if (isSet || direction.getType() == LunaLexer.VOICE_SWITCH) {
      return direction.getText().replaceFirst("^\\\\(un)?set\\s+", "").split("\\s*=")[0];
    }
    if (direction.getType() == LunaLexer.HIDE) {
      return "\\hideNotes";
    }
    if (direction.getType() == LunaLexer.SIZE) {
      return "size";
    }
    if (direction.getType() == LunaLexer.OMIT) {
      return (isHide(direction) ? "\\hide " : "\\omit ") + lastWord(direction);
    }
    if (direction.getType() == LunaLexer.COLOR) {
      return SignColor.sign(direction) + ".color";
    }
    if (direction.getType() == LunaLexer.SIGN_LOOK) {
      return SignLook.name(direction);
    }
    if (direction.getType() == LunaLexer.CURVE_STYLE) {
      return styleKind(curve(direction));
    }
    if (isForHairpins(direction)) {
      return HairpinText.kind(direction);
    }
    int type = direction.getType();
    boolean isSide = type == LunaLexer.DIRECTION || type == LunaLexer.SHIFT;
    String text = isSide ? lastWord(direction) : direction.getText();
    return text.replaceAll("(Up|Down|Neutral|On+|Off)$", "");
  }

  /** \tiny for a \once \tiny, and Stem for an \omit Stem */
  static String lastWord(Token direction) {
    String[] words = direction.getText().split("\\s+");
    return words[words.length - 1];
  }

  /** What is after the = of an \override, and nothing for a \revert */
  static String value(Token direction) {
    String text = direction.getText();
    return text.contains("=") ? text.substring(text.indexOf('=') + 1).trim() : "";
  }

  /** The first word of it, such as \once */
  static String name(Token direction) {
    return direction.getText().split("\\s+")[0];
  }

  static CompileError notBeforeGrace(Token direction, String what) {
    return CompileError.at(
        direction,
        "write this "
            + direction.getText()
            + " after the grace notes: before them it is for their "
            + what
            + " too, which is not supported yet");
  }

  static CompileError onceBeforeGrace(Token direction) {
    String text = direction.getText();
    boolean isShape =
        direction.getType() == LunaLexer.SIGN_LOOK && CurveShape.is(SignLook.name(direction));
    return CompileError.at(
        direction,
        "write this "
            + (isShape ? "\\shape" : String.join(" ", text.split("\\s+")))
            + " after the grace notes: before them it is only for the first of these, which is not"
            + " supported yet");
  }

  private static boolean startsSlur(MarkGroup marks, boolean isPhrase) {
    for (SlurPoint point : marks.slurs) {
      if (point.isStart && point.isPhrase == isPhrase) {
        return true;
      }
    }
    return false;
  }

  /** -2 for a \tiny: six steps more are twice as large */
  static int steps(Optional<Token> size) {
    if (!size.isPresent()) {
      return 0;
    }
    return steps(lastWord(size.get()));
  }

  private static int steps(String size) {
    switch (size) {
      case "\\teeny":
        return -3;
      case "\\tiny":
        return -2;
      case "\\small":
        return -1;
      case "\\large":
        return 1;
      case "\\huge":
        return 2;
      default:
        return 0;
    }
  }

  static List<String> withOnce(Map<String, Token> always, Map<String, Token> once) {
    Map<String, Token> all = new TreeMap<String, Token>(always);
    all.putAll(once);
    return new ArrayList<String>(all.keySet());
  }
}
