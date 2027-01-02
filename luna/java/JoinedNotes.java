package luna;

import java.util.List;
import org.antlr.v4.runtime.Token;

/** The music of a \context Voice = "alto" that is played with that of the "alto" beside it */
final class JoinedNotes {
  /** The name as it is written, with its quotes if it has any */
  final Token name;

  final List<Item> items;

  JoinedNotes(Token name, List<Item> items) {
    this.name = name;
    this.items = items;
  }

  static String plain(Token name) {
    return name.getText().replaceAll("[\"\\s]", "");
  }
}
