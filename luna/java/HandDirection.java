package luna;

import compiler.CompileError;
import java.util.List;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Rest;
import luna.Music.SignSide;
import org.antlr.v4.runtime.Token;

/**
 * Where the stems, slurs, ties and so on of a voice are, by the last \stemUp or the like in it;
 * null for those that go by the music, as before any of these or after a \stemNeutral
 */
final class HandDirection {
  private Token stem;
  private Token slur;
  private Token tie;
  private Token phrase;
  private Token words;

  /** The \stemUp and so on, and the \slurUp, since the last note or rest; null without one */
  private Token newStem;

  private Token newSlur;

  private final boolean isInVoices;

  HandDirection(boolean isInVoices) {
    this.isInVoices = isInVoices;
  }

  /**
   * @param goesOn whether it only repeats one from before a repeat sign, so it is no new one since
   *     the last note or rest
   */
  void change(Token direction, boolean goesOn) {
    String name = direction.getText();
    boolean isNeutral = name.endsWith("Neutral");
    if (isNeutral && isInVoices) {
      String kind = name.substring(0, name.length() - "Neutral".length());
      throw CompileError.at(
          direction,
          "a "
              + name
              + " in one of several voices is not supported yet: write "
              + kind
              + "Up or "
              + kind
              + "Down");
    }
    Token side = isNeutral ? null : direction;
    if (name.startsWith("\\stem")) {
      stem = side;
      newStem = goesOn ? null : direction;
    } else if (name.startsWith("\\slur")) {
      slur = side;
      newSlur = goesOn ? null : side;
    } else if (name.startsWith("\\phrasingSlur")) {
      phrase = side;
    } else if (name.startsWith("\\textSpanner")) {
      words = side;
    } else {
      tie = side;
    }
  }

  /**
   * Grace notes have directions of their own, except for what is right before them; their stems go
   * up anyway, and their slurs are below
   */
  void checkBefore(GraceMark grace) {
    if (newStem != null && !newStem.getText().endsWith("Up")) {
      throw notBeforeGrace(newStem, "stems");
    }
    boolean hasOwnSlur = grace.grace.isSlurred && grace.slurStart == null;
    if (hasOwnSlur && newSlur != null && isUp(newSlur)) {
      throw notBeforeGrace(newSlur, "slur");
    }
  }

  private static CompileError notBeforeGrace(Token direction, String what) {
    return CompileError.at(
        direction,
        "write this "
            + direction.getText()
            + " after the grace notes: before them it is for their "
            + what
            + " too, which is not supported yet");
  }

  /** Adds the sides of the stem, slur and so on that this event has */
  void addTo(Event event, List<SignSide> sides) {
    newStem = null;
    newSlur = null;
    // A rest has a place for a stem in a beam, which counts when the beam chooses its side
    boolean isRestInBeam = event instanceof Rest && LineCheck.isShort(event);
    if (stem != null && (event instanceof Note || isRestInBeam)) {
      sides.add(new SignSide("Stem", isUp(stem)));
    }
    // A ^( or _( has its side already
    if (slur != null && event.marks.startsSlur && !hasSide(event.marks.sides, "Slur")) {
      sides.add(new SignSide("Slur", isUp(slur)));
    }
    if (phrase != null && event.marks.startsPhrase && !hasSide(event.marks.sides, "Phrase")) {
      sides.add(new SignSide("Phrase", isUp(phrase)));
    }
    boolean hasWords = event.marks.wordsWithLine != null;
    if (words != null && hasWords && !hasSide(event.marks.sides, "WordsLine")) {
      sides.add(new SignSide("WordsLine", isUp(words)));
    }
    // One without a ~ may still be cut into tied pieces, at a barline
    if (tie != null && event instanceof Note) {
      sides.add(new SignSide("Tie", isUp(tie)));
    }
  }

  private static boolean isUp(Token direction) {
    return direction.getText().endsWith("Up");
  }

  private static boolean hasSide(List<SignSide> sides, String sign) {
    for (SignSide side : sides) {
      if (side.sign.equals(sign)) {
        return true;
      }
    }
    return false;
  }
}
