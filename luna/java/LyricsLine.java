package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Event;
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

  private static final String AFFINITY = "VerticalAxisGroup.staff-affinity";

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

  boolean isOver;

  /**
   * Which voice of the staff sings it, from 0; below 0 when its syllables have their own lengths
   */
  int voice = -1;

  /** The name of the voice that sings it when that is inside the music of a staff */
  Optional<String> nameInside = Optional.empty();

  /** Its place among those of its staff, from 0 */
  int verse;

  /** The \new NullVoice that sings it, if that is no voice of a staff */
  Optional<LunaParser.NullVoiceContext> nullVoice = Optional.empty();

  /** Its notes, once they are read */
  List<Event> nullEvents = new ArrayList<Event>();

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
    return voice >= 0 || nameInside.isPresent() || nullVoice.isPresent();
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

  /**
   * \new Lyrics \with { \override VerticalAxisGroup.staff-affinity = #CENTER }: a diana_music
   * LyricsSide, or empty for lyrics that are at the staff over them as usual
   */
  Optional<String> side() {
    if (!Tree.has(place.with())) {
      return Optional.empty();
    }
    if (!place.with().looks.isEmpty()) {
      throw withoutOption(place.with().looks.get(0));
    }
    Optional<String> side = Optional.empty();
    for (LunaParser.FieldContext field : place.with().field()) {
      if (!Tree.has(field.FIELD_OVERRIDE()) || !field.name.getText().equals(AFFINITY)) {
        throw withoutOption(field.start);
      }
      side = side(field);
    }
    // Those over the top staff have no other one to go to
    if (!isOver || staff == 0) {
      return isOver ? Optional.<String>empty() : side;
    }
    if (side.isPresent() && side.get().equals("Middle")) {
      throw CompileError.at(
          place.with(),
          "lyrics between two staves are only in the middle when they are for the upper one: write"
              + " them after that staff");
    }
    return Optional.empty();
  }

  private static Optional<String> side(LunaParser.FieldContext field) {
    switch (Tree.has(field.code) ? field.code.getText() : "") {
      case "#UP":
      case "#1":
        return Optional.empty();
      case "#CENTER":
      case "#0":
        return Optional.of("Middle");
      case "#DOWN":
      case "#-1":
        return Optional.of("Lower");
      default:
        throw CompileError.at(
            field,
            "lyrics are at the staff over them with #UP, at the one under them with #DOWN, or in"
                + " the middle with #CENTER, as in \\override "
                + AFFINITY
                + " = #CENTER");
    }
  }

  private static CompileError withoutOption(Token option) {
    return CompileError.at(
        option,
        "the \\with of a \\new Lyrics can only have an \\override "
            + AFFINITY
            + " = #CENTER: for lyrics over a staff, write them before that staff"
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
    if (Tree.has(context.with())) {
      throw CompileError.at(
          context.with(),
          "these lyrics go on with the \\new Lyrics on line "
              + place.start.getLine()
              + ": write the \\with there");
    }
    written = Optional.of(context);
  }

  static CompileError emptyContext(LunaParser.LyricsLineContext context) {
    return CompileError.at(context, "a \\context Lyrics needs its syllables" + EXAMPLE);
  }
}
