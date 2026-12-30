package luna;

import compiler.CompileError;

/**
 * A \new Lyrics of a score, with its syllables, which may come later in a \context Lyrics with the
 * same name
 */
final class LyricsLine {
  private static final String EXAMPLE =
      ", as in \\new Lyrics = \"top\" \\new Staff \\new Voice = \"alto\" { e'4 } \\context Lyrics ="
          + " \"top\" \\lyricsto \"alto\" { la }";

  /** Where it is written, as in \new Lyrics = "top" */
  final LunaParser.LyricsLineContext place;

  /** How many staves are before it */
  final int stavesBefore;

  /** Whether it is right after the chord names over the next staff */
  final boolean isAfterChords;

  /** What has its syllables: the same as `place`, a \context, or null until it is found */
  LunaParser.LyricsLineContext written;

  /** The staff that it is next to, by its place in the score */
  int staff;

  /** Whether it is over that staff, not under it */
  boolean isOver;

  /**
   * Which voice of the staff sings it, from 0; below 0 when its syllables have their own lengths
   */
  int voice = -1;

  LyricsLine(LunaParser.LyricsLineContext place, int stavesBefore, boolean isAfterChords) {
    this.place = place;
    this.stavesBefore = stavesBefore;
    this.isAfterChords = isAfterChords;
    if (place.with() != null) {
      throw CompileError.at(
          place.with(),
          "a \\with is not supported for \\new Lyrics: for one over a staff, write it before that"
              + " staff"
              + EXAMPLE);
    }
    for (LunaParser.EventContext event : place.event()) {
      if (event.skipRest() == null && event.skipLength() == null) {
        throw CompileError.at(
            event,
            "this place for lyrics can only have skips, as in \\new Lyrics = \"top\" { s1 }");
      }
    }
    if (hasSyllables(place)) {
      written = place;
    } else if (place.name == null) {
      throw noSyllables();
    }
  }

  static boolean hasSyllables(LunaParser.LyricsLineContext ctx) {
    return ctx.LYRICS_TO() != null || ctx.LYRIC_MODE() != null;
  }

  CompileError noSyllables() {
    String start = "this \\new Lyrics has no syllables";
    if (place.name == null) {
      return CompileError.at(place, start + ": give it a name for those that come later" + EXAMPLE);
    }
    return CompileError.at(
        place,
        start + ": a \\context Lyrics = " + place.name.getText() + " must come later" + EXAMPLE);
  }

  /** \context Lyrics = "top" \lyricsto "alto" { la }: the syllables of this line */
  void write(LunaParser.LyricsLineContext context) {
    if (written != null) {
      throw CompileError.at(
          context,
          "the \\new Lyrics = "
              + place.name.getText()
              + " has its syllables already, on line "
              + written.start.getLine());
    }
    written = context;
  }

  /** What is wrong with a \context Lyrics that finds no line of its name */
  static CompileError noLine(LunaParser.LyricsLineContext context) {
    String name = context.name == null ? "" : " = " + context.name.getText();
    return CompileError.at(
        context,
        "a \\context Lyrics has the syllables of a \\new Lyrics before it with the same name, but"
            + " there is no \\new Lyrics"
            + name
            + EXAMPLE);
  }

  static CompileError emptyContext(LunaParser.LyricsLineContext context) {
    return CompileError.at(context, "a \\context Lyrics needs its syllables" + EXAMPLE);
  }
}
