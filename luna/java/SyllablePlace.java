package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Optional;
import luna.Marking.Syllable;
import org.antlr.v4.runtime.Token;

/**
 * Which part of a syllable is at its note, by each \override LyricText.self-alignment-X = #LEFT in
 * the lyrics before it: the start, the middle as usual, or the end; and how it looks
 */
final class SyllablePlace {
  private Optional<Token> always = Optional.empty();

  /** The same after a \once, only for the next syllable */
  private Optional<Token> once = Optional.empty();

  /** The change after the last syllable, if any */
  private Optional<Token> last = Optional.empty();

  private boolean isAfterUnderscore = false;

  final SyllableStyle style = new SyllableStyle();

  void change(Token change) {
    if (SyllableStyle.isFor(change)) {
      style.change(change);
      return;
    }
    String text = change.getText();
    boolean isRevert = text.contains("\\revert");
    boolean isOnce = text.startsWith("\\once");
    boolean hasPlace = text.contains("=") && SignLook.isAlignment(DirectionRule.value(change));
    if (isRevert ? isOnce || text.contains("=") : !hasPlace) {
      throw CompileError.at(
          change,
          "a syllable starts at its note with #LEFT, ends there with #RIGHT, or has it in the"
              + " middle with #CENTER, as in \\once \\override LyricText.self-alignment-X = #LEFT,"
              + " and \\revert LyricText.self-alignment-X ends that");
    }
    if (isAfterUnderscore) {
      throw besideUnderscore(change);
    }
    last = Optional.of(change);
    if (isOnce) {
      once = Optional.of(change);
    } else {
      always = isRevert ? Optional.<Token>empty() : Optional.of(change);
    }
  }

  /** For the next syllable */
  void addTo(Syllable syllable) {
    Optional<Token> now = once.isPresent() ? once : always;
    if (now.isPresent()) {
      // What is on the right of the place of a mark starts there
      String side = SignLook.side(now.get());
      syllable.place = side.equals("Middle") ? 0 : side.equals("Right") ? -100 : 100;
    }
  }

  /** After this syllable, _ or \skip */
  void endOnce(LunaParser.SyllableContext syllable) {
    isAfterUnderscore = Tree.has(syllable.LYRICS_SKIP());
    if (isAfterUnderscore && last.isPresent()) {
      throw besideUnderscore(last.get());
    }
    once = Optional.empty();
    last = Optional.empty();
    style.endOnce();
  }

  /** Next to a _ it is not clear which syllable it is for */
  private static CompileError besideUnderscore(Token change) {
    return CompileError.at(
        change,
        "a syllable must be right before and after this change of its place, not a _: write \\skip"
            + " 1 for the _");
  }
}
