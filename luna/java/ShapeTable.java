package luna;

import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The common shapes of one instrument, by the names of their chords, such as ees:m7. Each is
 * written as in a \fret-diagram-terse
 */
final class ShapeTable {
  final String tuning;

  private final Map<String, String> shapes = new HashMap<String, String>();

  private final Map<String, String> proposals = new HashMap<String, String>();

  ShapeTable(String tuning) {
    this.tuning = tuning;
  }

  void add(String chord, String shape) {
    shapes.put(chord, shape);
  }

  /** A shape that is not drawn: an error proposes it for a \storePredefinedDiagram */
  void propose(String chord, String shape) {
    proposals.put(chord, shape);
  }

  Optional<String> shape(String chord) {
    return Optional.ofNullable(shapes.get(chord));
  }

  Optional<String> proposal(String chord) {
    return Optional.ofNullable(proposals.get(chord));
  }
}
