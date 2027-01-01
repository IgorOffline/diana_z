package luna;

import compiler.CompileError;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/** The style of time signatures, as in \override Staff.TimeSignature.style = #'single-number */
final class TimeStyle {

  private TimeStyle() {}

  /** The TimeStyle of diana_music for this value; empty when it is not supported */
  static Optional<String> of(String value) {
    switch (value) {
      case "#'C":
        return Optional.of("Letters");
      case "#'numbered":
      case "#'()":
        return Optional.of("Numbers");
      case "#'single-number":
        return Optional.of("BeatsOnly");
      default:
        return Optional.empty();
    }
  }

  /** The same for a whole \override or \revert that is only for one staff */
  static String ofStaff(Token direction) {
    if (DirectionRule.name(direction).equals("\\revert")) {
      return "None";
    }
    return "Some(TimeStyle::" + of(DirectionRule.value(direction)).get() + ")";
  }

  static void check(Token token, String value) {
    if (!of(value).isPresent()) {
      throw CompileError.at(
          token,
          "this style of a time is not supported: write #'C for a C, #'numbered for only numbers"
              + " or #'single-number for only the number of beats, as in \\override"
              + " Staff.TimeSignature.style = #'numbered");
    }
  }
}
