package luna;

/** What goes on from one note to another one, like a slur, but is no slur */
enum Line {
  PHRASE,
  TRILL,
  WORDS;

  String end() {
    switch (this) {
      case PHRASE:
        return "\\)";
      case TRILL:
        return "\\stopTrillSpan";
      default:
        return "\\stopTextSpan";
    }
  }

  String start() {
    switch (this) {
      case PHRASE:
        return "\\(";
      case TRILL:
        return "\\startTrillSpan";
      default:
        return "\\startTextSpan";
    }
  }
}
