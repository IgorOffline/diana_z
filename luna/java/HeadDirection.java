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

  /** The direction that holds; empty without one */
  private Optional<Token> last = Optional.empty();

  void take(HeadDirection other) {
    shape = other.shape;
    last = other.last;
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
      String before = last.get().getText();
      throw CompileError.at(
          direction,
          "the "
              + before
              + " before this still holds here: write "
              + (isShaped ? "\\unset shapeNoteStyles" : before.replaceAll("On$", "Off"))
              + " first");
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
    event.headShape = marks.hasCross ? Optional.of("Cross") : shape;
    if (last.isPresent() && isShapeNotes(last.get()) && !marks.hasCross) {
      event.shapeNotes = Optional.of(shapeNotes(last.get()));
    }
  }
}
