package luna;

import compiler.CompileError;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * Music in the << >> of a score or a group of staves that has no \new Staff, which has a staff of
 * its own: << { c4 } \new Staff { e4 } >> is << \new Staff { c4 } \new Staff { e4 } >>
 */
final class BarePart {
  private static final List<Integer> STARTS =
      Arrays.asList(
          LunaLexer.MUSIC_LBRACE, LunaLexer.RELATIVE, LunaLexer.FIXED, LunaLexer.TRANSPOSE);

  /** What may be right before such a part: another one, or the end of a setting */
  private static final List<Integer> BEFORE =
      Arrays.asList(
          LunaLexer.SIM_START,
          LunaLexer.SIM_END,
          LunaLexer.RBRACE,
          LunaLexer.STRING,
          LunaLexer.HASH_STRING,
          LunaLexer.LANGUAGE);

  /** What the staff is there for from the start; after anything else it comes after the others */
  private static final List<Integer> FOR_STAFF =
      Arrays.asList(
          LunaLexer.NOTE_NAME,
          LunaLexer.CHORD_START,
          LunaLexer.REST,
          LunaLexer.BAR_REST,
          LunaLexer.SKIP_REST,
          LunaLexer.KEY,
          LunaLexer.CLEF,
          LunaLexer.TEMPO,
          LunaLexer.SET_NAME,
          LunaLexer.SET_INSTRUMENT,
          LunaLexer.DIRECTION,
          LunaLexer.VOICE_NUMBER);

  private final VoiceContext words;
  private final List<Token> all;

  BarePart(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  private int type(int place) {
    return place >= 0 && place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /**
   * Whether music without a staff starts at this place
   *
   * @param place directly in the << >> of a score or a group
   */
  boolean isAt(int place) {
    if (!STARTS.contains(type(place))
        || !BEFORE.contains(type(place - 1))
        || words.kindBefore(place) != 0
        || isInPair(place)) {
      return false;
    }
    int end = words.afterMusic(place);
    for (int i = place; i < end; i++) {
      if (type(i) == LunaLexer.NEW || type(i) == LunaLexer.CONTEXT || type(i) == LunaLexer.DRUMS) {
        return false;
      }
    }
    if (!hasNotes(place, end)) {
      return false;
    }
    int first = first(place);
    boolean isLast = type(end) == LunaLexer.SIM_END;
    boolean isSung = type(end) == LunaLexer.ADD_LYRICS;
    boolean isInOrder = isLast || isSung || FOR_STAFF.contains(type(first));
    if (type(first) == LunaLexer.SIM_START || !isInOrder) {
      throw CompileError.at(
          all.get(place),
          "write the \\new Staff that this is in, as in << \\new Staff { \\time 3/4 c''2. } \\new"
              + " Staff { e'2. } >>: without it, its staff would not always be where it is"
              + " written");
    }
    return true;
  }

  /** Whether it is the second part of a \partCombine { c4 } { e4 }, whose first one is before it */
  private boolean isInPair(int place) {
    int combine = place - 1;
    while (combine >= 0 && type(combine) != LunaLexer.PART_COMBINE) {
      combine--;
    }
    return combine >= 0 && words.afterMusic(combine + 1) == place;
  }

  private boolean hasNotes(int start, int end) {
    for (int i = first(start); i < end; i++) {
      boolean isKey = type(i - 1) == LunaLexer.KEY;
      if (type(i) == LunaLexer.NOTE_NAME && !isKey || type(i) == LunaLexer.REST) {
        return true;
      }
    }
    return false;
  }

  /** The place of the first thing in the braces of a part */
  private int first(int start) {
    int place = words.afterTurns(start);
    while (type(place) == LunaLexer.MUSIC_LBRACE || type(place) == LunaLexer.LANGUAGE) {
      place = words.afterTurns(place + 1);
    }
    return place;
  }
}
