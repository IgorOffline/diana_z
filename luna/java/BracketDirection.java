package luna;

import compiler.CompileError;
import java.util.Optional;
import luna.Music.Event;
import org.antlr.v4.runtime.Token;

/**
 * When the tuplets of a voice have brackets, by the last \override TupletBracket.bracket-visibility
 * in it: ##t for always, ##f for never, and #'if-no-beam where no beam is over all of their notes
 */
final class BracketDirection {
  static final String PROPERTY = "bracket-visibility";

  /** A diana_music TupletBracket such as Never; empty for the usual rule */
  private Optional<String> rule = Optional.empty();

  /** The same after a \once, only for a tuplet that starts at the next note or rest */
  private Optional<String> onceRule = Optional.empty();

  private Optional<Token> lastOnce = Optional.empty();

  void take(BracketDirection other) {
    rule = other.rule;
  }

  void takeOnce(BracketDirection other) {
    onceRule = other.onceRule;
    lastOnce = other.lastOnce;
  }

  void endOnce() {
    onceRule = Optional.empty();
    lastOnce = Optional.empty();
  }

  void checkBeforeGrace() {
    if (lastOnce.isPresent()) {
      throw DirectionRule.onceBeforeGrace(lastOnce.get());
    }
  }

  void change(Token direction) {
    if (DirectionRule.name(direction).equals("\\revert")) {
      rule = Optional.empty();
    } else if (DirectionRule.isOnce(direction)) {
      onceRule = Optional.of(rule(direction));
      lastOnce = Optional.of(direction);
    } else {
      rule = Optional.of(rule(direction));
    }
  }

  private static String rule(Token direction) {
    switch (DirectionRule.value(direction)) {
      case "##t":
        return "Always";
      case "##f":
        return "Never";
      case "#'if-no-beam":
        return "WithoutBeam";
      default:
        throw CompileError.at(
            direction,
            PROPERTY + " is ##t for always, ##f for never, or #'if-no-beam for where no beam is");
    }
  }

  void addTo(Event event) {
    event.tupletBracket = onceRule.isPresent() ? onceRule : rule;
  }
}
