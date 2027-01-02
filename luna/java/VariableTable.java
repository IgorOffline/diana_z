package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.antlr.v4.runtime.CharStreams;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.ListTokenSource;
import org.antlr.v4.runtime.Token;

/**
 * Variables such as upper = \new Staff { c'4 } and words = \lyricmode { la }: before the parser,
 * each \\upper or \\words becomes what the variable has, as if that were written there. Those with
 * only music stay as they are, and MusicTable.java finds them, since the length of the last note in
 * one is not that of the notes after it
 */
final class VariableTable {
  private static final String EXAMPLES =
      "a variable has music here, as in melody = { c'4 d' } or melody = \\relative c' { c4 d },"
          + " a part of a score, as in upper = \\new Staff { c'4 }, lyrics, as in words ="
          + " \\lyricmode { la lo }, words, as in title = \"Waltz\" or loud = \\markup \\bold"
          + " \"loud\", or one command, as in low = \\clef bass";

  /** With staves in staves, a short file could soon use too much memory */
  private static final int MOST_TOKENS = 1000000;

  private static final List<Integer> TOP_LEVEL =
      Arrays.asList(
          LunaLexer.VARIABLE,
          LunaLexer.VARIABLE_PIECE,
          LunaLexer.MUSIC,
          LunaLexer.SCORE,
          LunaLexer.STORE_SHAPE,
          LunaLexer.LANGUAGE,
          Token.EOF);

  /** What a part of a score, a voice or a figured bass starts with */
  private static final List<Integer> PART_STARTS =
      Arrays.asList(
          LunaLexer.NEW,
          LunaLexer.CONTEXT,
          LunaLexer.DRUMS,
          LunaLexer.CHORDS,
          LunaLexer.FIGURES,
          LunaLexer.FIGURE_MODE);

  private static final List<Integer> VOICES =
      Arrays.asList(LunaLexer.VOICE, LunaLexer.DRUM_VOICE, LunaLexer.TAB_VOICE);

  /** What each variable so far has, without its name; a later one takes the place of an earlier */
  private final Map<String, List<Token>> values = new HashMap<String, List<Token>>();

  /** The names of those with a VariablePiece.java */
  private final Set<String> pieces = new HashSet<String>();

  /** Those of them that are used somewhere, and found to be right */
  private final Set<String> checkedPieces = new HashSet<String>();

  /** Where the last variable with each name starts */
  private final Map<String, Token> starts = new HashMap<String, Token>();

  /** The starts of those whose words are in the places that use them, and not needed any more */
  private final Set<Token> placed = new HashSet<Token>();

  /** The { or << around the place that is read now, from the outside in */
  private final List<Token> around = new ArrayList<Token>();

  private VariableTable() {}

  /** melody = -> melody */
  static String name(Token variable) {
    return variable.getText().split("[ \t\r\n=]")[0];
  }

  /** The words of the whole file, with those of such variables where they are used */
  static CommonTokenStream place(CommonTokenStream tokens) {
    tokens.fill();
    List<Token> written = LyricsBrace.writeOut(tokens.getTokens());
    List<Token> placed = LyricsBrace.join(new VariableTable().placeAll(written));
    placed = VoiceContext.place(StaffTranspose.place(placed));
    CommonTokenStream stream = new CommonTokenStream(new ListTokenSource(placed));
    stream.fill();
    return stream;
  }

  private List<Token> placeAll(List<Token> tokens) {
    // Each part is a block or a variable, or what is between them
    List<List<Token>> parts = new ArrayList<List<Token>>();
    int total = 0;
    int i = 0;
    while (i < tokens.size()) {
      int end = endOfPart(tokens, i);
      boolean isPiece = tokens.get(i).getType() == LunaLexer.VARIABLE_PIECE;
      List<Token> part =
          placeIn(isPiece ? VariablePiece.split(tokens.get(i)) : tokens.subList(i, end));
      if (part.get(0).getType() == LunaLexer.VARIABLE) {
        add(part, isPiece);
      }
      total += part.size();
      if (total > MOST_TOKENS) {
        throw CompileError.at(
            tokens.get(i), "with its variables written out, this file is too long up to here");
      }
      parts.add(part);
      i = end;
    }
    List<Token> all = new ArrayList<Token>();
    for (List<Token> part : parts) {
      if (!placed.contains(part.get(0))) {
        all.addAll(part);
      }
    }
    return all;
  }

  /** The index of the first token after the block or variable that starts at this one */
  private static int endOfPart(List<Token> tokens, int start) {
    int depth = 0;
    int i = start;
    do {
      depth += TokenCheck.depthChange(tokens.get(i));
      i++;
    } while (i < tokens.size() && (depth > 0 || !TOP_LEVEL.contains(tokens.get(i).getType())));
    return i;
  }

  private void add(List<Token> part, boolean isLine) {
    Token start = part.get(0);
    String name = name(start);
    checkName(start, name);
    List<Token> value = part.subList(1, part.size());
    pieces.remove(name);
    checkedPieces.remove(name);
    if (isLine || VariablePiece.isOne(value)) {
      pieces.add(name);
      // The parser never sees it, only the places that use it
      placed.add(start);
      value = VariablePiece.inMusic(value);
    } else {
      checkValue(start, value);
    }
    values.put(name, value);
    starts.put(name, start);
  }

  private static void checkName(Token start, String name) {
    if (!name.matches("[a-zA-Z]+([_-][a-zA-Z]+)*")) {
      throw CompileError.at(
          start,
          "the name of a variable is of letters, with single '_' or '-' between them, like melody,"
              + " partOne or slow_part, not '"
              + name
              + "'");
    }
    if (ContextName.isInMusic(name)) {
      throw CompileError.at(
          start, "'" + name + "' is a note or rest here: give this variable another name");
    }
    if (typeInMusic("\\" + name) != LunaLexer.MUSIC_NAME) {
      throw CompileError.at(
          start, "\\" + name + " is something else in music: give this variable another name");
    }
  }

  /** The type of token that this one word is between notes */
  static int typeInMusic(String word) {
    LunaLexer lexer = new LunaLexer(CharStreams.fromString(word));
    lexer.pushMode(LunaLexer.MUSIC_MODE);
    return lexer.nextToken().getType();
  }

  private static void checkValue(Token start, List<Token> value) {
    if (value.isEmpty()) {
      throw CompileError.at(start, EXAMPLES);
    }
    int first = value.get(0).getType();
    if (first == LunaLexer.NOTE_NAME) {
      throw CompileError.at(
          value.get(0), "the notes of a variable are in braces, as in melody = { c'4 d' }");
    }
    if (first == LunaLexer.NUMBER || first == LunaLexer.FRACTION) {
      throw CompileError.at(value.get(0), EXAMPLES);
    }
    for (Token token : value) {
      if (token.getType() == LunaLexer.VALUE_REFUSED) {
        throw CompileError.at(token, EXAMPLES);
      }
    }
  }

  /** The same words, but with those of other variables in the places of their names */
  private List<Token> placeIn(List<Token> tokens) {
    around.clear();
    List<Token> all = new ArrayList<Token>();
    int i = 0;
    while (i < tokens.size()) {
      Token token = tokens.get(i);
      Optional<Token> next =
          i + 1 < tokens.size() ? Optional.of(tokens.get(i + 1)) : Optional.<Token>empty();
      if (needsWords(token, next)) {
        addWords(all, token, next);
        i += 2;
      } else if (hasOnlyWords(tokens, i)) {
        // \new Lyrics { \words } is the same as \new Lyrics \words
        addAll(all, tokens.get(i + 1));
        i += 3;
      } else {
        if (isPiece(token)) {
          addPiece(all, token);
        } else if (isWords(token) && isInLyrics(all)) {
          addInBraces(all, token);
        } else if (isPlaced(token)) {
          checkPlace(all, token);
          addAll(all, token);
        } else if (token.getType() == LunaLexer.LYRICS_OTHER && isWords(token)) {
          addInBraces(all, token);
        } else {
          all.add(token);
        }
        followBraces(token);
        i++;
      }
    }
    return all;
  }

  private void followBraces(Token token) {
    int change = TokenCheck.depthChange(token);
    if (change > 0) {
      around.add(token);
    } else if (change < 0 && !around.isEmpty()) {
      around.remove(around.size() - 1);
    }
  }

  private List<Token> valueOf(Token use) {
    String name = use.getText().substring(1);
    return values.containsKey(name) ? values.get(name) : new ArrayList<Token>();
  }

  private boolean startsWith(Token use, List<Integer> types) {
    List<Token> value = valueOf(use);
    return !value.isEmpty() && types.contains(value.get(0).getType());
  }

  private boolean isWords(Token use) {
    return startsWith(use, Arrays.asList(LunaLexer.LYRIC_MODE));
  }

  /** Whether it is the name of a variable with words or a command, in music, words or lyrics */
  private boolean isPiece(Token token) {
    int type = token.getType();
    boolean canBeName =
        type == LunaLexer.MUSIC_NAME
            || type == LunaLexer.LYRICS_OTHER
            || type == LunaLexer.FIELD
            || type == LunaLexer.MARKUP_COMMAND;
    return canBeName
        && token.getText().startsWith("\\")
        && pieces.contains(token.getText().substring(1));
  }

  private void addPiece(List<Token> all, Token use) {
    String name = use.getText().substring(1);
    if (!checkedPieces.contains(name)) {
      VariablePiece.check(valueOf(use));
      checkedPieces.add(name);
    }
    int start = all.size();
    addAll(all, use);
    if (use.getType() == LunaLexer.MARKUP_COMMAND) {
      boolean isInBraces =
          !around.isEmpty() && around.get(around.size() - 1).getType() == LunaLexer.MARKUP_LBRACE;
      VariablePiece.checkInMarkup(use, all.get(start), isInBraces);
      if (all.get(start).getType() == LunaLexer.MARKUP) {
        all.remove(start);
      }
    } else if (use.getType() == LunaLexer.MUSIC_NAME) {
      VariablePiece.checkInMusic(use, all.subList(0, start), all.get(start));
      VariablePiece.joinSide(all.subList(0, start), all.get(start));
    }
  }

  /** Whether it is the name of a variable with more than music */
  private boolean isPlaced(Token token) {
    return token.getType() == LunaLexer.MUSIC_NAME
        && (isWords(token) || startsWith(token, PART_STARTS));
  }

  /** \addlyrics \words or \lyricsto "alto" \words */
  private static boolean needsWords(Token token, Optional<Token> next) {
    boolean isNamed = next.isPresent() && next.get().getType() == LunaLexer.MUSIC_NAME;
    return isNamed && token.getType() == LunaLexer.ADD_LYRICS_NAMED
        || isNamed && token.getType() == LunaLexer.LYRICS_TO_NAMED;
  }

  /** Copies the words of a variable, so that each place that uses them has its own */
  private void addAll(List<Token> all, Token use) {
    for (Token token : valueOf(use)) {
      all.add(new CommonToken(token));
    }
    if (all.size() > MOST_TOKENS) {
      throw CompileError.at(use, "with its variables written out, this is too long");
    }
    placed.add(starts.get(use.getText().substring(1)));
  }

  private void addWords(List<Token> all, Token lyrics, Optional<Token> use) {
    if (!isWords(use.get())) {
      String name = use.get().getText();
      throw CompileError.at(
          use.get(),
          name
              + " has no lyrics: write "
              + name.substring(1)
              + " = \\lyricmode { la lo } before what uses it");
    }
    int start = all.size();
    addAll(all, use.get());
    CommonToken open = new CommonToken(lyrics);
    boolean isAdded = lyrics.getType() == LunaLexer.ADD_LYRICS_NAMED;
    open.setType(isAdded ? LunaLexer.ADD_LYRICS : LunaLexer.LYRICS_TO);
    open.setText(lyrics.getText() + " {");
    all.set(start, open);
  }

  /** Whether a { with only the name of lyrics in it is here, right after a \new Lyrics */
  private boolean hasOnlyWords(List<Token> tokens, int index) {
    return index + 2 < tokens.size()
        && tokens.get(index).getType() == LunaLexer.MUSIC_LBRACE
        && tokens.get(index + 1).getType() == LunaLexer.MUSIC_NAME
        && isWords(tokens.get(index + 1))
        && tokens.get(index + 2).getType() == LunaLexer.RBRACE
        && LyricsBrace.isAfterLyrics(tokens.subList(0, index));
  }

  /** Whether the place that is read now is right in the braces of a \new Lyrics */
  private boolean isInLyrics(List<Token> before) {
    if (around.isEmpty()) {
      return false;
    }
    Token open = around.get(around.size() - 1);
    return open.getType() == LunaLexer.MUSIC_LBRACE
        && LyricsBrace.isAfterLyrics(before.subList(0, before.lastIndexOf(open)));
  }

  /** Copies the lyrics of a variable, which are then braces among other syllables */
  private void addInBraces(List<Token> all, Token use) {
    addAll(all, use);
    CommonToken open = (CommonToken) all.get(all.size() - valueOf(use).size());
    open.setType(LunaLexer.LYRICS_LBRACE);
    // SyllableList.java knows by this that the lengths in it are apart
    open.setText(use.getText());
  }

  /** Refuses lyrics or a staff where there can only be notes */
  private void checkPlace(List<Token> before, Token use) {
    String name = use.getText();
    boolean isInOther =
        !before.isEmpty() && before.get(before.size() - 1).getType() == LunaLexer.VARIABLE;
    if (isWords(use) && !isInOther && !LyricsBrace.isAfterLyrics(before)) {
      throw CompileError.at(
          use,
          name
              + " has lyrics: write \\new Lyrics \\lyricsto \"alto\" "
              + name
              + " after the staff of that voice, or \\addlyrics "
              + name);
    }
    boolean isInBraces =
        !around.isEmpty() && around.get(around.size() - 1).getType() != LunaLexer.SIM_START;
    List<Token> value = valueOf(use);
    boolean isVoice = value.size() > 1 && VOICES.contains(value.get(1).getType());
    boolean isFigures = value.get(0).getType() == LunaLexer.FIGURE_MODE;
    if (isInBraces && !isWords(use) && !isVoice && !isFigures) {
      throw CompileError.at(
          use,
          name + " has a part of a score: write it between the << and >> of one, and not in { }");
    }
  }
}
