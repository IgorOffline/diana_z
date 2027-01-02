package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * The longer ways to write a \new Lyrics, which become the usual ones before the parser: \lyrics {
 * la4 }, braces around what has the syllables, as in \new Lyrics { \lyricmode { la4 } }, and the <<
 * >> in \lyricsto "alto" << \lyrics { la } >>
 */
final class LyricsBrace {
  private static final String IN_BRACES =
      "the braces of a \\new Lyrics have one \\lyricsto, or one \\lyricmode after another, and"
          + " nothing next to them, as in \\new Lyrics { \\lyricmode { la4 lo } \\lyricmode {"
          + " \\skip 4 la } }";

  /** What has syllables; a \words of VariableTable.java is a LYRICS_LBRACE */
  private static final List<Integer> SYLLABLES =
      Arrays.asList(LunaLexer.LYRICS_TO, LunaLexer.LYRIC_MODE, LunaLexer.LYRICS_LBRACE);

  /** What may be in the << >> of a \lyricsto */
  private static final List<Integer> IN_LYRICS_TO =
      Arrays.asList(LunaLexer.LYRICS_START, LunaLexer.LYRIC_MODE, LunaLexer.MUSIC_NAME);

  /** What may come between a { around staves and the first of them */
  private static final List<Integer> AROUND_STAVES =
      Arrays.asList(LunaLexer.MUSIC_LBRACE, LunaLexer.SIM_START, LunaLexer.LANGUAGE);

  private static final List<Integer> STAVES =
      Arrays.asList(
          LunaLexer.STAFF,
          LunaLexer.DRUM_STAFF,
          LunaLexer.RHYTHMIC_STAFF,
          LunaLexer.TAB_STAFF,
          LunaLexer.PIANO_STAFF,
          LunaLexer.GRAND_STAFF,
          LunaLexer.STAFF_GROUP,
          LunaLexer.CHOIR_STAFF,
          LunaLexer.CHORD_NAMES);

  private LyricsBrace() {}

  /** \lyrics { la4 } -> \new Lyrics \lyricmode { la4 } */
  static List<Token> writeOut(List<Token> tokens) {
    List<Token> all = new ArrayList<Token>();
    for (int i = 0; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      if (i > 0) {
        checkIsAlone(tokens.get(i - 1), token);
      }
      int end = token.getType() == LunaLexer.LYRICS_TO_NAMED ? endOfAll(tokens, i + 1) : -1;
      if (end >= 0) {
        addEach(tokens, i, end, all);
        i = end;
      } else if (token.getType() == LunaLexer.LYRICS_START) {
        all.add(as(token, LunaLexer.NEW, "\\new"));
        all.add(as(token, LunaLexer.LYRICS, "Lyrics"));
        all.add(as(token, LunaLexer.LYRIC_MODE, "\\lyricmode {"));
      } else {
        all.add(token);
      }
    }
    return all;
  }

  /**
   * The place of the >> in \lyricsto "alto" << \lyrics { la } \lyrics { lo } >>, where the << is at
   * this one, when nothing else is in them; -1 otherwise
   */
  private static int endOfAll(List<Token> tokens, int start) {
    if (typeAt(tokens, start) != LunaLexer.SIM_START) {
      return -1;
    }
    int end = start + 1;
    while (IN_LYRICS_TO.contains(typeAt(tokens, end))) {
      end = next(tokens, end);
    }
    if (end == start + 1) {
      return -1;
    }
    if (typeAt(tokens, end) == LunaLexer.SIM_END) {
      return end;
    }
    if (end >= tokens.size() || typeAt(tokens, end) == Token.EOF) {
      // LunaError.java refuses braces that do not end
      return -1;
    }
    throw CompileError.at(
        tokens.get(end),
        "the << >> of a \\lyricsto have only a \\lyrics { } for each verse: write a \\new Lyrics"
            + " \\lyricsto for anything else");
  }

  /**
   * Writes each of them as \lyricsto "alto" { la }, or as \lyricsto "alto" \words for a variable,
   * with a \new Lyrics of its own after the first one
   */
  private static void addEach(List<Token> tokens, int start, int end, List<Token> all) {
    Token lyricsTo = tokens.get(start);
    for (int i = start + 2; i < end; i = next(tokens, i)) {
      Token first = tokens.get(i);
      if (i > start + 2) {
        all.add(as(first, LunaLexer.NEW, "\\new"));
        all.add(as(first, LunaLexer.LYRICS, "Lyrics"));
      }
      if (first.getType() == LunaLexer.MUSIC_NAME) {
        all.add(lyricsTo);
        all.add(first);
      } else {
        all.add(as(lyricsTo, LunaLexer.LYRICS_TO, lyricsTo.getText() + " {"));
        all.addAll(tokens.subList(i + 1, next(tokens, i)));
      }
    }
  }

  /** Refuses \lyricsto "alto" \lyricmode { la } and the like, with one command too many */
  private static void checkIsAlone(Token before, Token token) {
    boolean isLyrics = token.getType() == LunaLexer.LYRICS_START;
    if (!isLyrics && token.getType() != LunaLexer.LYRIC_MODE) {
      return;
    }
    String name = isLyrics ? "\\lyrics" : "\\lyricmode";
    if (before.getType() == LunaLexer.LYRICS_TO_NAMED) {
      throw CompileError.at(
          token,
          "a \\lyricsto has its braces right after the name, without a "
              + name
              + ", as in \\new Lyrics \\lyricsto \"alto\" { Hel -- lo }");
    }
    if (before.getType() == LunaLexer.ADD_LYRICS_NAMED) {
      throw CompileError.at(
          token,
          "\\addlyrics has its syllables in braces, without a "
              + name
              + " before them, as in \\addlyrics { Hel -- lo }");
    }
    if (isLyrics && before.getType() == LunaLexer.LYRICS) {
      throw CompileError.at(
          token,
          "a \\lyrics is a \\new Lyrics already: write \\lyrics { la4 } or \\new Lyrics \\lyricmode"
              + " { la4 }");
    }
  }

  /** Takes away the braces around what has the syllables, and joins one \lyricmode to the next */
  static List<Token> join(List<Token> tokens) {
    List<Token> all = new ArrayList<Token>(tokens);
    for (int i = 0; i < all.size(); i++) {
      int type = all.get(i).getType();
      if (type == LunaLexer.LYRIC_MODE) {
        checkPlace(all.subList(0, i), all.get(i));
      }
      if (type != LunaLexer.MUSIC_LBRACE || !isAfterLyrics(all.subList(0, i))) {
        continue;
      }
      int close = TokenCheck.end(all, i);
      // LunaError.java refuses braces that do not end
      if (close < all.size()) {
        joinIn(all, i, close);
      }
    }
    checkIsOutOfMusic(all);
    return all;
  }

  /** Whether the brace at this place is as in { << \new Staff { } \new Lyrics { } >> } */
  private static boolean isAroundStaves(List<Token> tokens, int brace) {
    int place = brace;
    while (AROUND_STAVES.contains(tokens.get(place).getType())) {
      place++;
    }
    boolean isNew = Arrays.asList(LunaLexer.NEW, LunaLexer.CONTEXT).contains(typeAt(tokens, place));
    return isNew && STAVES.contains(typeAt(tokens, place + 1));
  }

  private static int typeAt(List<Token> tokens, int place) {
    return place < tokens.size() ? tokens.get(place).getType() : Token.EOF;
  }

  private static void checkIsOutOfMusic(List<Token> tokens) {
    // The place after the last { } of music, except those inside others
    int end = 0;
    for (int i = 0; i < tokens.size(); i++) {
      int type = tokens.get(i).getType();
      if (type == LunaLexer.MUSIC_LBRACE && i >= end && !isAroundStaves(tokens, i)) {
        end = next(tokens, i);
      }
      if (type == LunaLexer.LYRICS && i < end) {
        throw CompileError.at(
            tokens.get(i),
            "a \\new Lyrics cannot be in { }: write it in << >> without braces around them, right"
                + " after the staff, or in those of the staff, after the voice that it is for");
      }
    }
  }

  /** Refuses a \lyricmode in the notes of a staff, or in braces that do not need to be there */
  private static void checkPlace(List<Token> before, Token lyricMode) {
    boolean isInVariable =
        !before.isEmpty() && before.get(before.size() - 1).getType() == LunaLexer.VARIABLE;
    if (!isInVariable && !isAfterLyrics(before)) {
      throw CompileError.at(
          lyricMode,
          "\\lyricmode comes right after a \\new Lyrics or in its braces, as in \\new Lyrics"
              + " \\lyricmode { la4 lo2 }");
    }
  }

  /** The place of what comes after this one, with all of its braces where it opens some */
  private static int next(List<Token> tokens, int place) {
    boolean isOpen = TokenCheck.depthChange(tokens.get(place)) > 0;
    return isOpen ? TokenCheck.end(tokens, place) + 1 : place + 1;
  }

  /** The place after the name of a \new Lyrics, or this one without a name */
  private static int afterName(List<Token> tokens, int place) {
    if (tokens.get(place).getType() == LunaLexer.BARE_NAME) {
      return place + 1;
    }
    return tokens.get(place).getType() == LunaLexer.EQUALS ? place + 2 : place;
  }

  private static void joinIn(List<Token> all, int open, int close) {
    int first = open + 1;
    if (all.get(first).getType() == LunaLexer.LYRICS_TO && next(all, first) == close) {
      all.remove(close);
      all.remove(open);
    } else if (hasOnlyContext(all, open, close)) {
      all.remove(close);
      // The { and the \new Lyrics before it, which has nothing else
      all.subList(open - 2, open + 1).clear();
    } else if (first < close && hasOnlyLyricModes(all, first, close)) {
      all.set(open, as(all.get(open), LunaLexer.LYRIC_MODE, "\\lyricmode {"));
      for (int i = first; i < close; i = next(all, i)) {
        if (all.get(i).getType() == LunaLexer.LYRIC_MODE) {
          all.set(i, as(all.get(i), LunaLexer.LYRICS_LBRACE, "{"));
        }
      }
    }
  }

  /** Whether it is a \new Lyrics { \context Lyrics = "one" \lyricmode { la4 } } */
  private static boolean hasOnlyContext(List<Token> all, int open, int close) {
    boolean isNamed = all.get(open - 1).getType() != LunaLexer.LYRICS;
    boolean isContext =
        all.get(open + 1).getType() == LunaLexer.CONTEXT
            && all.get(open + 2).getType() == LunaLexer.LYRICS;
    if (isNamed || !isContext) {
      return false;
    }
    int inner = afterName(all, open + 3);
    boolean hasBraces =
        SYLLABLES.contains(all.get(inner).getType())
            || all.get(inner).getType() == LunaLexer.MUSIC_LBRACE;
    return inner > open + 3 && hasBraces && next(all, inner) == close;
  }

  /** Refuses something else next to syllables; without any, as in { s1 }, it may be a place */
  private static boolean hasOnlyLyricModes(List<Token> all, int first, int close) {
    Optional<Token> other = Optional.empty();
    boolean hasSyllables = false;
    for (int i = first; i < close; i = next(all, i)) {
      Token token = all.get(i);
      hasSyllables = hasSyllables || SYLLABLES.contains(token.getType());
      boolean isLyricMode =
          token.getType() == LunaLexer.LYRIC_MODE || token.getType() == LunaLexer.LYRICS_LBRACE;
      if (!isLyricMode && !other.isPresent()) {
        other = Optional.of(token);
      }
    }
    if (hasSyllables && other.isPresent()) {
      throw CompileError.at(other.get(), IN_BRACES);
    }
    return !other.isPresent();
  }

  /** Whether these end with a \new Lyrics or \new Lyrics = "one", also with a \with after it */
  static boolean isAfterLyrics(List<Token> tokens) {
    int last = beforeWith(tokens, tokens.size() - 1);
    if (last >= 1 && tokens.get(last).getType() == LunaLexer.BARE_NAME) {
      last--;
    } else if (last >= 2 && tokens.get(last - 1).getType() == LunaLexer.EQUALS) {
      last -= 2;
    }
    return last >= 0 && tokens.get(last).getType() == LunaLexer.LYRICS;
  }

  /** The place before the \with { } that ends at this one, or this one without a \with */
  private static int beforeWith(List<Token> tokens, int end) {
    if (end < 0 || tokens.get(end).getType() != LunaLexer.RBRACE) {
      return end;
    }
    int depth = 0;
    for (int i = end; i >= 0; i--) {
      depth += TokenCheck.depthChange(tokens.get(i));
      if (depth == 0) {
        return tokens.get(i).getType() == LunaLexer.WITH ? i - 1 : end;
      }
    }
    return end;
  }

  private static Token as(Token place, int type, String text) {
    CommonToken token = new CommonToken(place);
    token.setType(type);
    token.setText(text);
    return token;
  }
}
