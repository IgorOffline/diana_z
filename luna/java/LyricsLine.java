package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * A \new Lyrics of a score, with its syllables, which may come later in a \context Lyrics with the
 * same name
 */
final class LyricsLine {
  private static final String EXAMPLE =
      ", as in \\new Lyrics = \"top\" \\new Staff \\new Voice = \"alto\" { e'4 } \\context Lyrics ="
          + " \"top\" \\lyricsto \"alto\" { la }";

  private static final String IN_STAFF =
      " \\new Voice = \"alto\" { e'4 f' } \\new Lyrics \\lyricsto \"alto\" { Hel -- lo } >>";

  /** Where it is written, as in \new Lyrics = "top" */
  final LunaParser.LyricsLineContext place;

  final int stavesBefore;

  /** Whether it is right after the chord names over the next staff */
  final boolean isAfterChords;

  /** Whether it comes after the figured bass under the staff before it */
  boolean isAfterFigures;

  /** What has its syllables: the same as `place`, a \context, or empty until it is found */
  Optional<LunaParser.LyricsLineContext> written = Optional.empty();

  /** The staff that it is next to, by its place in the score */
  int staff;

  /** Whether it is over that staff, not under it */
  boolean isOver;

  /**
   * Which voice of the staff sings it, from 0; below 0 when its syllables have their own lengths
   */
  int voice = -1;

  /** The name of the voice that sings it when that is inside the music of a staff */
  Optional<String> nameInside = Optional.empty();

  /** The staff with the voice that sings it, by its place; only for a \lyricsto */
  int staffOfSinger;

  LyricsLine(LunaParser.LyricsLineContext place, int stavesBefore, boolean isAfterChords) {
    this.place = place;
    this.stavesBefore = stavesBefore;
    this.isAfterChords = isAfterChords;
    for (LunaParser.EventContext event : place.event()) {
      if (!Tree.has(event.skipRest()) && !Tree.has(event.skipLength())) {
        throw CompileError.at(
            event,
            "this place for lyrics can only have skips, as in \\new Lyrics = \"top\" { s1 }");
      }
    }
    if (hasSyllables(place)) {
      written = Optional.of(place);
    } else if (!Tree.has(place.name)) {
      throw noSyllables();
    }
  }

  /** Whether it is for the notes of a voice, and not a \lyricmode with lengths of its own */
  boolean hasSinger() {
    return voice >= 0 || nameInside.isPresent();
  }

  /** Between the << and >> of a staff there is no place for syllables that come later */
  static void checkInStaff(LunaParser.LyricsLineContext line, LunaParser.StaffContext staff) {
    if (!hasSyllables(line)) {
      throw CompileError.at(
          line,
          "the lyrics in the << >> of a staff need their syllables there, as in \\new Staff <<"
              + IN_STAFF);
    }
    if (!staff.lyrics().isEmpty()) {
      throw CompileError.at(
          staff.lyrics(0),
          "this staff has lyrics in its << >>: write these there too, as in \\new Staff <<"
              + IN_STAFF);
    }
  }

  /** Refuses a \lyricsto in front of its voice, which is not known there yet */
  static void checkIsAfter(LunaParser.LyricsLineContext line, ParserRuleContext voice) {
    ParserRuleContext part = voice;
    while (Tree.has(part.getParent()) && part.getParent() != line.getParent()) {
      part = part.getParent();
    }
    List<ParseTree> parts = line.getParent().children;
    if (parts.contains(part) && parts.indexOf(line) < parts.indexOf(part)) {
      throw CompileError.at(
          line, "a \\lyricsto comes after its voice, as in \\new Staff <<" + IN_STAFF);
    }
  }

  static CompileError withoutOptions(Token with) {
    return CompileError.at(
        with,
        "a \\with is not supported for \\new Lyrics: for one over a staff, write it before that"
            + " staff"
            + EXAMPLE);
  }

  static boolean hasSyllables(LunaParser.LyricsLineContext ctx) {
    return Tree.has(ctx.LYRICS_TO()) || Tree.has(ctx.LYRIC_MODE());
  }

  CompileError noSyllables() {
    String start = "this \\new Lyrics has no syllables";
    if (!Tree.has(place.name)) {
      return CompileError.at(place, start + ": give it a name for those that come later" + EXAMPLE);
    }
    return CompileError.at(
        place,
        start + ": a \\context Lyrics = " + place.name.getText() + " must come later" + EXAMPLE);
  }

  /** \context Lyrics = "top" \lyricsto "alto" { la }: the syllables of this line */
  void write(LunaParser.LyricsLineContext context) {
    if (written.isPresent()) {
      throw CompileError.at(
          context,
          "the \\new Lyrics = "
              + place.name.getText()
              + " has its syllables already, on line "
              + written.get().start.getLine());
    }
    written = Optional.of(context);
  }

  static CompileError emptyContext(LunaParser.LyricsLineContext context) {
    return CompileError.at(context, "a \\context Lyrics needs its syllables" + EXAMPLE);
  }
}
