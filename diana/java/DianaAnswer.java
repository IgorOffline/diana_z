package diana;

import java.util.List;

/** What a val or var gets, or more than one of them */
final class DianaAnswer {
  final List<String> types;
  final String rust;

  DianaAnswer(List<String> types, String rust) {
    this.types = types;
    this.rust = rust;
  }
}
