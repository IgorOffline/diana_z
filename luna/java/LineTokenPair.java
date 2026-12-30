package luna;

import java.util.Optional;
import org.antlr.v4.runtime.Token;

/** Where one of these starts and where one ends, at one note; empty when none does */
final class LineTokenPair {
  Optional<Token> start = Optional.empty();
  Optional<Token> end = Optional.empty();
}
