package luna;

import compiler.CompileError;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.TerminalNode;
import org.antlr.v4.runtime.tree.Trees;

/**
 * What single tokens can be, and what may come after them: the checks that LunaError makes before
 * the parser, with LunaError.refuseUnusable
 */
final class TokenCheck {

  private TokenCheck() {}

  static boolean isLengthEnd(Optional<Token> token) {
    if (!token.isPresent()) {
      return false;
    }
    int type = token.get().getType();
    return type == LunaLexer.NUMBER
        || type == LunaLexer.BREVE
        || type == LunaLexer.LONGA
        || type == LunaLexer.DOT;
  }

  static void checkBarNumber(Optional<Token> before, Token token) {
    boolean isAfterCheck =
        before.isPresent() && before.get().getType() == LunaLexer.BAR_NUMBER_CHECK;
    if (isAfterCheck && token.getType() != LunaLexer.NUMBER) {
      throw CompileError.at(
          token,
          "a \\barNumberCheck needs the number of the bar that it is in, as in \\barNumberCheck"
              + " 20");
    }
  }

  /** Stops at a \repeat unfold 2 at the end of its music */
  static void checkRepeat(Optional<Token> beforeThat, Optional<Token> last, Token token) {
    boolean isEnd = token.getType() == LunaLexer.RBRACE || token.getType() == LunaLexer.SIM_END;
    if (!isEnd || !beforeThat.isPresent() || last.get().getType() != LunaLexer.NUMBER) {
      return;
    }
    int kind = beforeThat.get().getType();
    boolean isRepeat =
        kind == LunaLexer.UNFOLD
            || kind == LunaLexer.VOLTA
            || kind == LunaLexer.SEGNO_REPEAT
            || kind == LunaLexer.PERCENT
            || kind == LunaLexer.TREMOLO_REPEAT;
    if (isRepeat) {
      String repeat = "\\repeat " + beforeThat.get().getText() + " " + last.get().getText();
      throw CompileError.at(
          last.get(),
          "nothing comes after this "
              + repeat
              + ": write what it repeats, as in "
              + repeat
              + " { c4 d }");
    }
  }

  /** Stops where the = or the value after a \set for beams is not what it can be */
  static void checkBeamChange(Optional<Token> beforeThat, Optional<Token> last, Token token) {
    if (!last.isPresent()) {
      return;
    }
    Token before = last.get();
    boolean isAfterEquals =
        beforeThat.isPresent()
            && isBeamChange(beforeThat.get().getType())
            && before.getType() == LunaLexer.EQUALS;
    if (!isAfterEquals && !isBeamChange(before.getType())) {
      return;
    }
    int set = isAfterEquals ? beforeThat.get().getType() : before.getType();
    int value = LunaLexer.NUMBER;
    String example = BeamReader.EXAMPLE;
    if (set == LunaLexer.SET_BEAT_BASE) {
      value = LunaLexer.BEAT_BASE;
      example = BeamReader.BASE_EXAMPLE;
    } else if (set == LunaLexer.SET_DIVIDED) {
      value = LunaLexer.ON_OR_OFF;
      example = "write ##t or ##f after it, as in \\set subdivideBeams = ##t";
    } else if (set == LunaLexer.SET_ONLY_BY_BEAT) {
      value = LunaLexer.NO_EXCEPTIONS;
      example =
          "only \\set Timing.beamExceptions = #'() is supported, which has all beams go by the"
              + " beat";
    }
    if (token.getType() != (isAfterEquals ? value : LunaLexer.EQUALS)) {
      throw CompileError.at(token, example);
    }
  }

  private static boolean isBeamChange(int type) {
    return type == LunaLexer.SET_BEATS
        || type == LunaLexer.SET_BEAT_BASE
        || type == LunaLexer.SET_DIVIDED
        || type == LunaLexer.SET_ONLY_BY_BEAT;
  }

  /** The name of a tag is between quotes, as in \tag "part" */
  static void checkTag(Optional<Token> before, Token token) {
    if (!before.isPresent()) {
      return;
    }
    int type = before.get().getType();
    boolean isTag =
        type == LunaLexer.TAG || type == LunaLexer.KEEP_TAG || type == LunaLexer.REMOVE_TAG;
    boolean isName =
        token.getType() == LunaLexer.STRING
            || token.getType() == LunaLexer.UNCLOSED_STRING
            || token.getType() == LunaLexer.TAG_LIST;
    if (isTag && !isName) {
      throw CompileError.at(
          token,
          "a "
              + before.get().getText()
              + " needs the name of its tag in quotes, as in "
              + before.get().getText()
              + " \"part\""
              + (type == LunaLexer.TAG ? " c4" : " { c4 }"));
    }
  }

  /** Stops at an \omit of a sign that is always drawn, and at a \once without an \omit or a size */
  static void checkOmission(Token token) {
    String text = token.getText();
    if (text.equals("\\omit")) {
      throw CompileError.at(token, "an \\omit needs the name of a sign: " + LunaError.OMISSIONS);
    }
    if (text.equals("\\undo")) {
      throw CompileError.at(
          token, "an \\undo is only for an \\omit or a \\hide, as in \\undo \\omit Stem");
    }
    if (text.equals("\\once")) {
      throw CompileError.at(
          token,
          "a \\once is only for a size, a color, a side, an \\omit or a \\hide, as in \\once"
              + " \\tiny c4, \\once \\stemUp c4 or \\once \\omit Stem c4");
    }
    if (token.getType() != LunaLexer.OMIT) {
      return;
    }
    String[] words = text.split("\\s+");
    String sign = words[words.length - 1];
    if (!LunaError.OMITTED_SIGNS.contains(sign)) {
      String name = words[words.length - 2];
      Optional<String> ofStaff = StaffLook.ofStaff(sign);
      if (ofStaff.isPresent()) {
        throw CompileError.at(
            token, sign + " is not for one voice: write " + name + " " + ofStaff.get());
      }
      String ofVoice = sign.replaceFirst("^(Voice|Staff|Score)\\.", "");
      if (LunaError.OMITTED_SIGNS.contains(ofVoice)) {
        throw CompileError.at(
            token, sign + " is only supported for one voice: write " + name + " " + ofVoice);
      }
      throw CompileError.at(
          token,
          (name.equals("\\hide") ? "a " : "an ")
              + name
              + " "
              + sign
              + " is not supported: "
              + LunaError.OMISSIONS);
    }
  }

  static boolean canBeHidden(Token token) {
    int type = token.getType();
    boolean isBefore = type == LunaLexer.PARENTHESIZE || type == LunaLexer.PITCHED_TRILL;
    return isBefore || !isHeadLook(token) && canBeInParentheses(token);
  }

  /** Whether it is a \hide or a \tweak color, for only the heads of what is after it */
  static boolean isHeadLook(Token token) {
    return token.getType() == LunaLexer.HIDE_HEAD || token.getType() == LunaLexer.TWEAK_COLOR;
  }

  static boolean canBeInParentheses(Token token) {
    int type = token.getType();
    return type == LunaLexer.NOTE_NAME
        || type == LunaLexer.DRUM_NAME
        || type == LunaLexer.NUMBER
        || type == LunaLexer.BREVE
        || type == LunaLexer.LONGA
        || type == LunaLexer.CROSS
        || isHeadLook(token)
        || type == LunaLexer.CHORD_START
        || type == LunaLexer.SAME_CHORD
        || type == LunaLexer.REST;
  }

  static boolean isStaff(Token token) {
    return token.getType() == LunaLexer.STAFF
        || token.getType() == LunaLexer.DRUM_STAFF
        || token.getType() == LunaLexer.RHYTHMIC_STAFF
        || token.getType() == LunaLexer.TAB_STAFF
        || token.getType() == LunaLexer.DYNAMICS;
  }

  static boolean canBeClef(Token token) {
    int type = token.getType();
    return type == LunaLexer.CLEF_NAME
        || type == LunaLexer.STRING
        || type == LunaLexer.UNCLOSED_STRING;
  }

  /** The place of the } for the brace at this one; that of the end of the file without one */
  static int end(List<Token> tokens, int open) {
    int depth = 0;
    for (int i = open; i < tokens.size(); i++) {
      depth += depthChange(tokens.get(i));
      if (depth == 0) {
        return i;
      }
    }
    return tokens.size();
  }

  /** Whether the music of a \new ChordNames can start with it */
  static boolean startsBody(Token token) {
    switch (token.getType()) {
      case LunaLexer.MUSIC_LBRACE:
      case LunaLexer.CHORD_MODE:
      case LunaLexer.MUSIC_NAME:
      case LunaLexer.RELATIVE:
      case LunaLexer.FIXED:
      case LunaLexer.TRANSPOSE:
      case LunaLexer.KEEP_TAG:
      case LunaLexer.REMOVE_TAG:
      case LunaLexer.RETROGRADE:
      case LunaLexer.INVERSION:
      case LunaLexer.MODAL_TRANSPOSE:
      case LunaLexer.MODAL_INVERSION:
        return true;
      default:
        return false;
    }
  }

  /** 1 for what opens braces or <<, -1 for what closes them, and 0 for anything else */
  static int depthChange(Token token) {
    switch (token.getType()) {
      case LunaLexer.LBRACE:
      case LunaLexer.MUSIC_LBRACE:
      case LunaLexer.SIM_START:
      case LunaLexer.SIMULTANEOUS:
      case LunaLexer.HEADER:
      case LunaLexer.WITH:
      case LunaLexer.MARKUP_LBRACE:
      case LunaLexer.ADD_LYRICS:
      case LunaLexer.LYRICS_TO:
      case LunaLexer.LYRIC_MODE:
      case LunaLexer.LYRICS_START:
      case LunaLexer.LYRICS_LBRACE:
      case LunaLexer.CHORD_MODE:
      case LunaLexer.DRUM_MODE:
      case LunaLexer.DRUMS:
      case LunaLexer.CHORDS:
      case LunaLexer.FIGURE_MODE:
      case LunaLexer.FIGURES:
        return 1;
      case LunaLexer.RBRACE:
      case LunaLexer.SIM_END:
        return -1;
      default:
        return token.getText().equals("{") ? 1 : 0;
    }
  }

  /** What the user wrote there, with its spaces, as in \hide e */
  static String written(ParserRuleContext ctx) {
    StringBuilder text = new StringBuilder();
    // Word by word, as some of them can be from a variable, which is at another place
    Optional<Token> last = Optional.empty();
    for (ParseTree tree : Trees.getDescendants(ctx)) {
      if (!(tree instanceof TerminalNode)) {
        continue;
      }
      Token word = ((TerminalNode) tree).getSymbol();
      if (last.isPresent() && last.get().getStopIndex() + 1 != word.getStartIndex()) {
        text.append(' ');
      }
      text.append(word.getText().replaceAll("\\s+", " "));
      last = Optional.of(word);
    }
    return text.toString();
  }

  /** A ! or ? is between a note's name with its octave and its length, as in cis'!4 */
  static void checkShown(Optional<Token> before, Token token) {
    boolean isMisplaced;
    if (isShown(token)) {
      isMisplaced = !before.isPresent() || !(isName(before.get()) || isShown(before.get()));
    } else {
      isMisplaced = isOctave(token) && before.isPresent() && isShown(before.get());
    }
    if (isMisplaced) {
      throw CompileError.at(
          token,
          "a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
              + " like cis'!4");
    }
  }

  private static boolean isShown(Token token) {
    return token.getType() == LunaLexer.SHOWN || token.getType() == LunaLexer.SHOWN_IN_PARENTHESES;
  }

  private static boolean isName(Token token) {
    int type = token.getType();
    return type == LunaLexer.NOTE_NAME || type == LunaLexer.DRUM_NAME || isOctave(token);
  }

  private static boolean isOctave(Token token) {
    return token.getType() == LunaLexer.OCTAVE_UP || token.getType() == LunaLexer.OCTAVE_DOWN;
  }

  /**
   * Whether it can follow a ^, _ or -; short signs such as ^. are one token, so those here are
   * words, a slur, a line, or have a long name; a word that Luna does not know has an error of its
   * own
   */
  static boolean canHaveSide(Token token) {
    switch (token.getType()) {
      case LunaLexer.STRING:
      case LunaLexer.MARKUP:
      case LunaLexer.UNCLOSED_STRING:
      case LunaLexer.SLUR_LABEL:
      case LunaLexer.SLUR_START:
      case LunaLexer.PHRASE_START:
      case LunaLexer.TRILL_START:
      case LunaLexer.LINE_WORDS:
      case LunaLexer.DYNAMIC_START:
      case LunaLexer.LINE_START:
      case LunaLexer.WORD:
      case LunaLexer.FERMATA:
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
      case LunaLexer.TECHNIQUE:
      case LunaLexer.DYNAMIC:
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
        return true;
      case LunaLexer.STACCATO:
      case LunaLexer.STACCATISSIMO:
      case LunaLexer.TENUTO:
      case LunaLexer.PORTATO:
      case LunaLexer.ACCENT:
      case LunaLexer.MARCATO:
        return token.getText().startsWith("\\");
      default:
        return false;
    }
  }
}
