package luna;

import java.util.Optional;
import org.antlr.v4.runtime.Token;

/** Where a voice goes to another staff, by a \change Staff or an \autoChange */
final class StaffMove {
  /** The \change or \autoChange */
  final Token start;

  /** The name of the staff in its quotes, or empty for an \autoChange */
  private final Optional<Token> written;

  private final String name;

  private StaffMove(Token start, Optional<Token> written, String name) {
    this.start = start;
    this.written = written;
    this.name = name;
  }

  static StaffMove read(LunaParser.StaffChangeContext ctx) {
    return new StaffMove(ctx.start, Optional.ofNullable(ctx.name), ctx.name.getText());
  }

  /** To the staff called up or the one called down */
  static StaffMove auto(Token start, boolean isUp) {
    return new StaffMove(start, Optional.<Token>empty(), isUp ? "\"up\"" : "\"down\"");
  }

  boolean isAuto() {
    return !written.isPresent();
  }

  /** The name of the staff in quotes, as in StaffSetup.places */
  String name() {
    return name;
  }

  /** Where an error about the name of the staff is */
  Token place() {
    return written.orElse(start);
  }
}
