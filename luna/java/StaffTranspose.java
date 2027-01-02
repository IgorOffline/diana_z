package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * A \transpose around staves, as in \transpose c d << \new Staff { c'4 } \new Staff { e4 } >>,
 * which goes to the music of each of them before the parser: << \new Staff \transpose c d { c'4 }
 * \new Staff \transpose c d { e4 } >>
 */
final class StaffTranspose {
  private static final Set<Integer> PITCH =
      new HashSet<Integer>(
          Arrays.asList(LunaLexer.NOTE_NAME, LunaLexer.OCTAVE_UP, LunaLexer.OCTAVE_DOWN));

  /** What may be in front of the braces of music */
  private static final Set<Integer> BEFORE_MUSIC =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.RELATIVE,
              LunaLexer.FIXED,
              LunaLexer.TRANSPOSE,
              LunaLexer.UNFOLD_REPEATS,
              LunaLexer.COMPRESS,
              LunaLexer.KEEP_TAG,
              LunaLexer.REMOVE_TAG));

  /** What has nothing that a \transpose changes */
  private static final Set<Integer> WITHOUT_PITCHES =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.WITH,
              LunaLexer.ADD_LYRICS,
              LunaLexer.LYRICS_TO,
              LunaLexer.LYRIC_MODE,
              LunaLexer.LYRICS_LBRACE,
              LunaLexer.DRUM_MODE,
              LunaLexer.DRUMS));

  /** Music without braces of its own, and the names of chords */
  private static final Set<Integer> UNSUPPORTED =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.NOTE_NAME,
              LunaLexer.CHORD_START,
              LunaLexer.CHORDS,
              LunaLexer.FIGURES,
              LunaLexer.FIGURE_MODE));

  private static final Set<Integer> GROUPS =
      new HashSet<Integer>(
          Arrays.asList(
              LunaLexer.PIANO_STAFF,
              LunaLexer.GRAND_STAFF,
              LunaLexer.STAFF_GROUP,
              LunaLexer.CHOIR_STAFF,
              LunaLexer.CHORD_NAMES));

  private final List<Token> all;

  /** The \transpose c d that goes to each staff */
  private final List<Token> transpose;

  private final List<Token> placed = new ArrayList<Token>();

  private StaffTranspose(List<Token> all, List<Token> transpose) {
    this.all = all;
    this.transpose = transpose;
  }

  static List<Token> place(List<Token> tokens) {
    List<Token> all = new ArrayList<Token>(tokens);
    // From the back, so that one inside another is with its staves already
    for (int i = all.size() - 1; i >= 0; i--) {
      if (all.get(i).getType() != LunaLexer.TRANSPOSE) {
        continue;
      }
      int start = i + 1;
      while (PITCH.contains(type(all, start))) {
        start++;
      }
      if (!isStaves(all, start)) {
        continue;
      }
      int end = endOfMusic(all, start);
      if (end > all.size()) {
        // The parser refuses braces that do not end
        all.subList(i, start).clear();
      } else {
        StaffTranspose staves = new StaffTranspose(all, all.subList(i, start));
        staves.placeIn(start, end);
        List<Token> changed = new ArrayList<Token>(all.subList(0, i));
        changed.addAll(staves.placed);
        changed.addAll(all.subList(end, all.size()));
        all = changed;
      }
    }
    return all;
  }

  /** Whether a staff, a group of them or a line of chords starts here, also after some braces */
  private static boolean isStaves(List<Token> tokens, int start) {
    int place = start;
    while (type(tokens, place) == LunaLexer.SIM_START
        || type(tokens, place) == LunaLexer.MUSIC_LBRACE
        || type(tokens, place) == LunaLexer.LANGUAGE) {
      place++;
    }
    int type = type(tokens, place);
    if (type != LunaLexer.NEW && type != LunaLexer.CONTEXT || place + 1 >= tokens.size()) {
      return false;
    }
    Token kind = tokens.get(place + 1);
    return TokenCheck.isStaff(kind) || GROUPS.contains(kind.getType());
  }

  private void placeIn(int start, int end) {
    int i = start;
    while (i < end) {
      Token token = all.get(i);
      int next = i + 1;
      if (token.getType() == LunaLexer.LYRICS) {
        next = endOfMusic(all, i);
        placed.addAll(all.subList(i, next));
      } else if (WITHOUT_PITCHES.contains(token.getType())) {
        next = TokenCheck.end(all, i) + 1;
        placed.addAll(all.subList(i, next));
      } else if (token.getType() == LunaLexer.KEY) {
        // \key d \major beside the music of a staff
        next = i + 3;
        placed.addAll(transpose);
        placed.add(as(token, LunaLexer.MUSIC_LBRACE, "{"));
        placed.addAll(all.subList(i, next));
        placed.add(as(token, LunaLexer.RBRACE, "}"));
      } else if (isMusic(i)) {
        next = endOfMusic(all, i);
        placed.addAll(transpose);
        placed.addAll(all.subList(i, next));
      } else if (UNSUPPORTED.contains(token.getType())) {
        throw CompileError.at(
            token,
            "a \\transpose around staves is only for music in braces: write it inside of the staff"
                + " here, as in \\new Staff \\transpose c d { c'4 e' }");
      } else {
        placed.add(token);
      }
      i = next;
    }
  }

  /** Whether this starts music in which there are no staves or voices of their own */
  private boolean isMusic(int place) {
    int type = type(all, place);
    if (type == LunaLexer.MUSIC_NAME
        || type == LunaLexer.CHORD_MODE
        || BEFORE_MUSIC.contains(type)) {
      return true;
    }
    if (type != LunaLexer.MUSIC_LBRACE) {
      return false;
    }
    for (Token token : all.subList(place, TokenCheck.end(all, place))) {
      if (token.getType() == LunaLexer.NEW || token.getType() == LunaLexer.CONTEXT) {
        return false;
      }
    }
    return true;
  }

  /** The place after the first braces from here on, or after a name of music before them */
  private static int endOfMusic(List<Token> tokens, int start) {
    for (int i = start; i < tokens.size(); i++) {
      if (tokens.get(i).getType() == LunaLexer.MUSIC_NAME) {
        return i + 1;
      }
      if (tokens.get(i).getType() == LunaLexer.WITH) {
        i = TokenCheck.end(tokens, i);
      } else if (TokenCheck.depthChange(tokens.get(i)) > 0) {
        return TokenCheck.end(tokens, i) + 1;
      }
    }
    return tokens.size();
  }

  private static int type(List<Token> tokens, int place) {
    return place < tokens.size() ? tokens.get(place).getType() : Token.EOF;
  }

  private static Token as(Token place, int type, String text) {
    CommonToken token = new CommonToken(place);
    token.setType(type);
    token.setText(text);
    return token;
  }
}
