package luna;

import compiler.CompileError;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Event;
import luna.Music.Note;
import org.antlr.v4.runtime.Token;

/** The heads that notes have by the last \xNotesOn, \aikenHeads or the like in their voice */
final class HeadDirection {
  /** Cross, Diamond or Slash, or empty for the usual heads and for those that go by the key */
  private Optional<String> shape = Optional.empty();

  private Optional<Token> last = Optional.empty();

  /** The \override NoteHead.style that holds, and one after a \once, only for the next note */
  private Optional<Token> style = Optional.empty();

  private Optional<Token> onceStyle = Optional.empty();

  /** Whether the notes are numbers on strings, which have no style */
  boolean isInTab = false;

  void take(HeadDirection other) {
    shape = other.shape;
    last = other.last;
    style = other.style;
    isInTab = other.isInTab;
  }

  void takeOnce(HeadDirection other) {
    onceStyle = other.onceStyle;
  }

  void endOnce() {
    onceStyle = Optional.empty();
  }

  void checkBeforeGrace() {
    if (onceStyle.isPresent()) {
      throw DirectionRule.onceBeforeGrace(onceStyle.get());
    }
  }

  /** \override NoteHead.style = #'cross, also after a \once, or \revert NoteHead.style */
  void changeStyle(Token direction) {
    if (last.isPresent()) {
      throw stillHolds(direction);
    }
    if (DirectionRule.name(direction).equals("\\revert")) {
      style = Optional.empty();
      return;
    }
    shapeOf(direction);
    if (DirectionRule.isOnce(direction)) {
      onceStyle = Optional.of(direction);
    } else {
      style = Optional.of(direction);
    }
  }

  /** The diana_music HeadShape of this style; empty for the usual heads */
  private static Optional<String> shapeOf(Token direction) {
    switch (DirectionRule.value(direction)) {
      case "#'default":
        return Optional.empty();
      case "#'cross":
        return Optional.of("Cross");
      case "#'harmonic":
        return Optional.of("Diamond");
      case "#'harmonic-mixed":
        return Optional.of("FilledDiamond");
      case "#'triangle":
        return Optional.of("Triangle");
      case "#'xcircle":
        return Optional.of("CircledCross");
      case "#'baroque":
      case "#'neomensural":
        return Optional.of("Square");
      default:
        throw CompileError.at(
            direction,
            "this style of heads is not supported: there are #'default, #'cross, #'harmonic,"
                + " #'harmonic-mixed, #'triangle, #'xcircle, #'baroque and #'neomensural, and"
                + " \\improvisationOn for slashes without accidentals");
    }
  }

  private CompileError stillHolds(Token direction) {
    Token holds = last.isPresent() ? last.get() : style.get();
    String end = "\\revert NoteHead.style";
    if (last.isPresent()) {
      boolean isShaped = isShapeNotes(holds);
      end = isShaped ? "\\unset shapeNoteStyles" : holds.getText().replaceAll("On$", "Off");
    }
    return CompileError.at(
        direction,
        "the "
            + String.join(" ", holds.getText().split("\\s+"))
            + " before this still holds here: write "
            + end
            + " first");
  }

  /**
   * @param goesOn whether it only repeats one from before a repeat sign
   */
  void change(Token direction, boolean goesOn) {
    String name = direction.getText();
    boolean isShaped = last.isPresent() && isShapeNotes(last.get());
    if (name.endsWith("shapeNoteStyles")) {
      last = isShaped ? Optional.<Token>empty() : last;
      return;
    }
    // One \aikenHeads or the like can come right after another
    boolean isChange = isShaped && isShapeNotes(direction);
    boolean isOff = name.endsWith("Off");
    if (last.isPresent() && !goesOn && !isChange && (isShaped || !isOff)) {
      throw stillHolds(direction);
    }
    if (style.isPresent() && !isOff) {
      throw stillHolds(direction);
    }
    if (isOff) {
      shape = Optional.empty();
      last = Optional.empty();
      return;
    }
    last = Optional.of(direction);
    if (isShapeNotes(direction)) {
      shape = Optional.empty();
    } else if (name.equals("\\harmonicsOn")) {
      shape = Optional.of("Diamond");
    } else if (name.equals("\\improvisationOn")) {
      shape = Optional.of("Slash");
    } else {
      shape = Optional.of("Cross");
    }
  }

  private static boolean isShapeNotes(Token direction) {
    return direction.getText().contains("Heads");
  }

  /** AikenMinor for an \aikenHeadsMinor */
  private static String shapeNotes(Token direction) {
    String name = direction.getText();
    String minor = name.endsWith("Minor") ? "Minor" : "";
    return (name.startsWith("\\aiken") ? "Aiken" : "SacredHarp") + minor;
  }

  /** Gives a note its heads; an \xNote before it says more than what holds here */
  void addTo(Event event) {
    if (!(event instanceof Note)) {
      return;
    }
    MarkGroup marks = event.marks;
    boolean hasCross = marks.hasCross || !marks.crosses.isEmpty();
    if (hasCross && shape.isPresent() && shape.get().equals("Slash")) {
      throw CompileError.at(
          last.get(),
          "notes after this cannot have an \\xNote: write \\improvisationOff before them");
    }
    Optional<Token> styled = onceStyle.isPresent() ? onceStyle : style;
    if (marks.hasCross) {
      event.headShape = Optional.of("Cross");
    } else if (styled.isPresent() && !isInTab) {
      checkLength(styled.get(), event);
      event.headShape = shapeOf(styled.get());
    } else {
      event.headShape = shape;
    }
    if (last.isPresent() && isShapeNotes(last.get()) && !marks.hasCross) {
      event.shapeNotes = Optional.of(shapeNotes(last.get()));
    }
  }

  /** Shorter notes would have small diamonds in this style, which Diana does not draw */
  private static void checkLength(Token style, Event event) {
    String length = event.length.duration;
    boolean isLong = length.equals("Longa") || length.equals("DoubleWhole");
    if (DirectionRule.value(style).equals("#'neomensural") && !isLong) {
      throw CompileError.at(
          style,
          "#'neomensural is only supported for a \\breve or a \\longa: for shorter notes write"
              + " #'baroque, which has their usual heads");
    }
  }
}
