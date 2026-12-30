package luna;

import java.util.Optional;
import luna.Music.Grace;
import org.antlr.v4.runtime.Token;

/** Grace notes and where they are written */
final class GraceMark {
  final Grace grace;
  final Token start;

  /** The ( at the first of them when it has just one, and empty otherwise */
  final Optional<Token> slurStart;

  GraceMark(Grace grace, Token start, Optional<Token> slurStart) {
    this.grace = grace;
    this.start = start;
    this.slurStart = slurStart;
  }
}
