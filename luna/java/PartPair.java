package luna;

import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/** The two parts of a \partCombine as they are written, which are checked like any other voice */
final class PartPair {
  final Token start;
  final List<Item> first;
  final List<Item> second;

  private PartPair(Token start, List<Item> first, List<Item> second) {
    this.start = start;
    this.first = first;
    this.second = second;
  }

  /** The first one is over the other where they are apart */
  static PartPair of(Token start, List<List<Item>> parts) {
    return new PartPair(start, parts.get(0), parts.get(1));
  }

  List<List<Item>> both() {
    return Arrays.asList(first, second);
  }
}
