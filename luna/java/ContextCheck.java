package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * Checks that each \context Staff, for example, is the first of its kind or has a name of its own:
 * then it is the same as \new Staff, and otherwise its music would go on in the one that is there
 */
final class ContextCheck {
  private static final List<List<Integer>> KINDS = new ArrayList<List<Integer>>();

  /** Its place in KINDS */
  private static final int VOICES = 1;

  private static final int GROUPS = 2;

  static {
    KINDS.add(
        Arrays.asList(
            LunaLexer.STAFF,
            LunaLexer.DRUM_STAFF,
            LunaLexer.RHYTHMIC_STAFF,
            LunaLexer.TAB_STAFF,
            LunaLexer.FRET_BOARDS,
            LunaLexer.DRUMS));
    KINDS.add(Arrays.asList(LunaLexer.VOICE, LunaLexer.DRUM_VOICE, LunaLexer.TAB_VOICE));
    KINDS.add(
        Arrays.asList(
            LunaLexer.PIANO_STAFF,
            LunaLexer.GRAND_STAFF,
            LunaLexer.STAFF_GROUP,
            LunaLexer.CHOIR_STAFF));
    KINDS.add(Arrays.asList(LunaLexer.DYNAMICS));
    KINDS.add(Arrays.asList(LunaLexer.CHORD_NAMES, LunaLexer.CHORDS));
    KINDS.add(Arrays.asList(LunaLexer.FIGURED_BASS, LunaLexer.FIGURES));
    KINDS.add(Arrays.asList(LunaLexer.LYRICS, LunaLexer.ADD_LYRICS));
  }

  /** The start of each one so far, by the place of its kind in KINDS; of voices, in one staff */
  private final List<List<Token>> starts = new ArrayList<List<Token>>();

  /** The names of the same ones; empty for those without one */
  private final List<List<String>> names = new ArrayList<List<String>>();

  private ContextCheck() {
    for (int i = 0; i < KINDS.size(); i++) {
      starts.add(new ArrayList<Token>());
      names.add(new ArrayList<String>());
    }
  }

  static void check(List<Token> tokens) {
    ContextCheck score = new ContextCheck();
    for (int i = 1; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      Token before = tokens.get(i - 1);
      if (token.getType() == LunaLexer.SCORE
          || token.getType() == LunaLexer.MUSIC
          || token.getType() == LunaLexer.VARIABLE) {
        score = new ContextCheck();
      }
      int kind = kind(token.getType());
      boolean isAlone =
          token.getType() == LunaLexer.DRUMS
              || token.getType() == LunaLexer.CHORDS
              || token.getType() == LunaLexer.FIGURES
              || token.getType() == LunaLexer.ADD_LYRICS;
      boolean isContext = before.getType() == LunaLexer.CONTEXT;
      if (kind >= 0 && (isAlone || isContext || before.getType() == LunaLexer.NEW)) {
        score.add(token, kind, name(tokens, i), isContext);
      }
    }
  }

  /** The "left" of \new Staff = "left"; an empty text without a name */
  private static String name(List<Token> tokens, int kind) {
    Token next = tokens.get(Math.min(kind + 1, tokens.size() - 1));
    if (next.getType() == LunaLexer.BARE_NAME) {
      return next.getText();
    }
    boolean isNamed = next.getType() == LunaLexer.EQUALS && kind + 2 < tokens.size();
    return isNamed ? tokens.get(kind + 2).getText() : "";
  }

  private void add(Token token, int kind, String name, boolean isContext) {
    if (kind == kind(LunaLexer.STAFF)) {
      starts.get(VOICES).clear();
      names.get(VOICES).clear();
    }
    // StaffReader.java finds the lyrics with a name that a \context goes on with
    boolean canGoOn = token.getType() == LunaLexer.LYRICS && !name.isEmpty();
    if (isContext && !canGoOn) {
      checkIsNew(token, kind, name);
    }
    starts.get(kind).add(token);
    names.get(kind).add(name);
  }

  /** The place in KINDS of this type of token; -1 for anything that starts nothing */
  private static int kind(int type) {
    for (int i = 0; i < KINDS.size(); i++) {
      if (KINDS.get(i).contains(type)) {
        return i;
      }
    }
    return -1;
  }

  /**
   * Whether a \context of the first type goes on with one of the other: a \context Staff does so
   * with any staff, but a \context RhythmicStaff only with a RhythmicStaff, and a \context
   * ChoirStaff only with a ChoirStaff
   */
  private static boolean canBe(int type, int other) {
    if (KINDS.get(GROUPS).contains(type)) {
      // A PianoStaff is a GrandStaff too
      boolean isPiano = type == LunaLexer.GRAND_STAFF && other == LunaLexer.PIANO_STAFF;
      return type == other || isPiano;
    }
    boolean isSpecial =
        type == LunaLexer.RHYTHMIC_STAFF
            || type == LunaLexer.DRUM_STAFF
            || type == LunaLexer.TAB_STAFF
            || type == LunaLexer.DRUM_VOICE
            || type == LunaLexer.TAB_VOICE;
    return !isSpecial || type == other || type == LunaLexer.DRUM_STAFF && other == LunaLexer.DRUMS;
  }

  private void checkIsNew(Token token, int kind, String name) {
    Optional<Token> found = Optional.empty();
    for (int i = 0; i < starts.get(kind).size(); i++) {
      Token start = starts.get(kind).get(i);
      boolean isSameName = name.isEmpty() || names.get(kind).get(i).equals(name);
      if (isSameName && canBe(token.getType(), start.getType())) {
        found = Optional.of(start);
      }
    }
    if (!found.isPresent()) {
      return;
    }
    String what = token.getText() + (name.isEmpty() ? "" : " = " + name);
    throw CompileError.at(
        token,
        "a \\context "
            + what
            + " goes on with what started on line "
            + found.get().getLine()
            + ": write all of its music there, or "
            + (name.isEmpty()
                ? "\\new " + token.getText() + " for another one"
                : "give this one a name of its own"));
  }
}
