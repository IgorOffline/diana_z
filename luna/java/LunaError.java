package luna;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.misc.Interval;

/** How Luna explains the characters and words it cannot use: inside music, and between blocks */
public final class LunaError implements CompileError.LexerErrorWording {

  /** What comes after the name of a clef that there is not */
  static final String UNKNOWN_CLEF =
      " is not supported: use treble, french, soprano, mezzosoprano, alto, tenor, baritone,"
          + " varbaritone, bass or subbass, or one of them with _8, ^8, _15 or ^15 between quotes,"
          + " like \\clef \"treble_8\"";

  /** What comes after something that music cannot have */
  static final String NOT_IN_MUSIC =
      " is not allowed in music: write notes like d4 fis8. bes'2~, accidentals to show in any case"
          + " like cis!4 or cis?4, slurs like d4( e) or d4\\( e\\), open ties like"
          + " d4\\laissezVibrer or d4\\repeatTie, beams like d8[ e], slides like d4\\glissando e,"
          + " dynamics like d4\\p, d4\\sfz, d4\\< e\\! or d4\\cresc e\\!, articulations like d4-."
          + " or d4->, fermatas like d4\\fermata or d4\\longfermata, bow strokes like d4\\downbow"
          + " or d4\\upbow, ornaments like d4\\trill or d4\\startTrillSpan e\\stopTrillSpan,"
          + " tremolos like d4:16, pedals like d4\\sustainOn e\\sustainOff or d4\\unaCorda"
          + " e\\treCorde, fingers like d4-1 or <c-1 e-3>4, words like d4^\"pizz.\" or"
          + " d4_\"dolce\", or with a line like d4\\tweak bound-details.left.text \"rit.\""
          + " \\startTextSpan e\\stopTextSpan, chords like <c e g>4 or <c e g>4\\arpeggio, q for"
          + " the last chord again, 8 for the last note or chord again, rests like r4 or R1, s4 or"
          + " \\skip 4 for silence without a rest, bar checks |, barlines like \\bar \"||\","
          + " \\breathe, \\caesura, \\break, \\pageBreak, \\tempo \"Allegro\" 4 = 90,"
          + " \\mark \\default,"
          + " \\segnoMark \\default, \\codaMark \\default, \\textMark \"Trio\", \\textEndMark"
          + " \"Fine\", \\key d \\major, \\clef bass, \\ottava 1, directions like \\stemUp,"
          + " \\slurDown or \\tieNeutral, \\time 3/4, \\partial 4, \\numericTimeSignature,"
          + " \\cadenzaOn, \\repeat unfold 2 { }, \\repeat volta 2 { } \\alternative { { } { } },"
          + " \\repeat segno 2 { c d \\volta 2 \\fine \\volta 1 { e } }, \\fine, \\section,"
          + " \\sectionLabel \"Trio\","
          + " \\tuplet 3/2 { }, \\grace d8 c4, \\afterGrace c2 { d16 e }, << { c'4 } \\\\ { e4 }"
          + " >>, \\relative { }, \\fixed c' { }, \\transpose c d { }, \\change Staff = \"left\","
          + " or \\melody for what is in music melody { }, and close with }";

  /**
   * Stops at the first word that Luna does not know, or at a comment that never ends, before the
   * parser stumbles over what follows
   */
  static void refuseUnusable(CommonTokenStream tokens) {
    tokens.fill();
    // A ^, _ or - that has nothing after it yet
    Token side = null;
    Token before = null;
    boolean isAfterStaffEquals = false;
    NameIndex names = new NameIndex(tokens.getTokens());
    boolean isAfterTonic = false;
    // How many braces and << are open, and how many were where the last \new Staff is
    int depth = 0;
    int staffDepth = -1;
    for (Token token : tokens.getTokens()) {
      if (token.getText().equals("\\addlyrics")) {
        throw CompileError.at(
            token, "\\addlyrics has its syllables in braces, as in \\addlyrics { Hel -- lo }");
      }
      if (token.getText().equals("\\chordmode") || token.getText().equals("\\chords")) {
        throw CompileError.at(
            token,
            token.getText()
                + " has its chords in braces, as in "
                + token.getText()
                + " { c1 g:7 }");
      }
      if (token.getType() == LunaLexer.ADD_LYRICS && depth != staffDepth) {
        throw CompileError.at(
            token,
            "\\addlyrics comes right after the } of a staff, as in \\new Staff { c'4 d' }"
                + " \\addlyrics { Hel -- lo }");
      }
      if (token.getType() == LunaLexer.STAFF
          && before != null
          && before.getType() == LunaLexer.NEW) {
        staffDepth = depth;
      }
      depth += depthChange(token);
      boolean isAfterClef = before != null && before.getType() == LunaLexer.CLEF;
      if (isAfterClef && !canBeClef(token)) {
        throw CompileError.at(token, "clef '" + token.getText() + "'" + UNKNOWN_CLEF);
      }
      if (isAfterTonic && token.getType() != LunaLexer.SCALE) {
        throw CompileError.at(
            token,
            "a \\key needs its mode after the "
                + before.getText()
                + ": \\major, \\minor, \\ionian, \\dorian, \\phrygian, \\lydian, \\mixolydian,"
                + " \\aeolian or \\locrian, not '"
                + token.getText()
                + "'");
      }
      boolean isAfterKey = before != null && before.getType() == LunaLexer.KEY;
      isAfterTonic = isAfterKey && token.getType() == LunaLexer.NOTE_NAME;
      names.check(token);
      if (side != null && !canHaveSide(token)) {
        String sign = side.getText();
        throw CompileError.at(
            side,
            "a "
                + sign
                + " must be right in front of words or a sign, like c4"
                + sign
                + "\"dolce\", c4"
                + sign
                + "., c4"
                + sign
                + "1, c4"
                + sign
                + "\\fermata or c4"
                + sign
                + "(");
      }
      checkShown(before, token);
      boolean isEquals = token.getType() == LunaLexer.EQUALS;
      boolean isStaffName = isAfterStaffEquals;
      isAfterStaffEquals = isEquals && before != null && before.getType() == LunaLexer.STAFF;
      boolean isAfterNew = before != null && before.getType() == LunaLexer.NEW;
      boolean isAfterEquals = before != null && before.getType() == LunaLexer.EQUALS;
      boolean isAfterChordNames = before != null && before.getType() == LunaLexer.CHORD_NAMES;
      before = token;
      boolean isSide = token.getType() == LunaLexer.OVER || token.getType() == LunaLexer.UNDER;
      side = isSide ? token : null;
      if (token.getType() == LunaLexer.WORD && isAfterNew) {
        throw CompileError.at(
            token,
            "\\new "
                + token.getText()
                + " is not supported: use \\new Staff { }, \\new PianoStaff << >> with the"
                + " staves of a piano, or \\new ChordNames \\chordmode { } over a staff");
      }
      if (isStaffName && token.getType() != LunaLexer.STRING) {
        throw CompileError.at(
            token, "the name of a staff is between quotes, as in \\change Staff = \"left\"");
      }
      if (token.getType() == LunaLexer.FIELD && isAfterEquals) {
        throw CompileError.at(
            token, "words are between quotes, like \"Little Waltz\" or \"Violin\"");
      }
      if (token.getText().equals("\\header")) {
        throw CompileError.at(
            token,
            "a \\header comes before the << of its score, as in score waltz"
                + " \\header { title = \"Little Waltz\" } << >>");
      }
      if (token.getType() == LunaLexer.WORD) {
        throw CompileError.at(token, "'" + token.getText() + "'" + NOT_IN_MUSIC);
      }
      if (token.getType() == LunaLexer.CHORD_OTHER) {
        throw CompileError.at(
            token,
            "'"
                + token.getText()
                + "' is not allowed in chord names: write chords like c1, g4:7, a:m/c or"
                + " fis2:m7.5-, r for no chord, s for nothing, and bar checks |");
      }
      if (isAfterChordNames && token.getType() != LunaLexer.CHORD_MODE) {
        throw CompileError.at(
            token, "chord names are in \\chordmode, as in \\new ChordNames \\chordmode { c1 g:7 }");
      }
      if (token.getType() == LunaLexer.LYRICS_OTHER) {
        throw CompileError.at(
            token,
            "lyrics have only syllables, --, __ and _: commands and braces are not supported"
                + " there, and a number needs quotes, as in \"3\"");
      }
      if (token.getType() == LunaLexer.UNCLOSED_STRING) {
        throw CompileError.at(token, "these words never end: close them with \" on the same line");
      }
      if (token.getType() == LunaLexer.UNCLOSED_COMMENT) {
        throw CompileError.at(token, "this %{ comment never ends: close it with %}");
      }
    }
  }

  private static boolean canBeClef(Token token) {
    int type = token.getType();
    return type == LunaLexer.CLEF_NAME
        || type == LunaLexer.STRING
        || type == LunaLexer.UNCLOSED_STRING;
  }

  /** 1 for what opens braces or <<, -1 for what closes them, and 0 for anything else */
  private static int depthChange(Token token) {
    switch (token.getType()) {
      case LunaLexer.LBRACE:
      case LunaLexer.MUSIC_LBRACE:
      case LunaLexer.SIM_START:
      case LunaLexer.HEADER:
      case LunaLexer.WITH:
      case LunaLexer.ADD_LYRICS:
      case LunaLexer.CHORD_MODE:
      case LunaLexer.CHORDS:
        return 1;
      case LunaLexer.RBRACE:
      case LunaLexer.SIM_END:
        return -1;
      default:
        return token.getText().equals("{") ? 1 : 0;
    }
  }

  /** The names of the blocks in a file, to check each use of one, such as \melody */
  private static class NameIndex {

    /** The line that each music block starts on, by its name */
    private final Map<String, Integer> musicLines = new HashMap<String, Integer>();

    private final Set<String> scores = new HashSet<String>();

    /** The music blocks before the one that the last token was in */
    private final Set<String> finished = new HashSet<String>();

    /** The name of the block that the last token was in, or null before the first one */
    private String current = null;

    NameIndex(List<Token> tokens) {
      for (int i = 1; i < tokens.size(); i++) {
        Token name = tokens.get(i);
        if (name.getType() != LunaLexer.ID) {
          continue;
        }
        int before = tokens.get(i - 1).getType();
        if (before == LunaLexer.MUSIC) {
          musicLines.put(name.getText(), name.getLine());
        } else if (before == LunaLexer.SCORE) {
          scores.add(name.getText());
        }
      }
    }

    void check(Token token) {
      if (token.getType() == LunaLexer.ID) {
        finished.add(current);
        current = token.getText();
      } else if (token.getType() == LunaLexer.MUSIC_NAME) {
        checkUse(token);
      }
    }

    private void checkUse(Token token) {
      String written = writtenName(token);
      String name = token.getText().substring(1);
      if (!written.equals(name) && musicLines.containsKey(written)) {
        throw CompileError.at(
            token,
            "music '"
                + written
                + "' cannot be used by its name, which must be of letters, with single '_'"
                + " between them, like \\slow_part");
      }
      if (name.equals("header")) {
        return;
      }
      if (scores.contains(name)) {
        throw CompileError.at(
            token, "'" + name + "' is a score: only music can be used by its name");
      }
      if (!musicLines.containsKey(name)) {
        throw CompileError.at(token, "'" + token.getText() + "'" + NOT_IN_MUSIC);
      }
      if (name.equals(current)) {
        throw CompileError.at(token, "music '" + name + "' cannot be used inside itself");
      }
      if (!finished.contains(name)) {
        throw CompileError.at(
            token,
            "music '"
                + name
                + "' is defined only later, on line "
                + musicLines.get(name)
                + ": it must come before what uses it");
      }
    }

    /** \slow_part2 -> slow_part2, where the token is only the \slow_part */
    private static String writtenName(Token token) {
      CharStream in = token.getInputStream();
      int end = token.getStopIndex() + 1;
      while (end < in.size() && charAt(in, end).matches("[a-z0-9_]")) {
        end++;
      }
      return in.getText(Interval.of(token.getStartIndex() + 1, end - 1));
    }
  }

  /** A ! or ? is between a note's name with its octave and its length, as in cis'!4 */
  private static void checkShown(Token before, Token token) {
    boolean isMisplaced;
    if (isShown(token)) {
      isMisplaced = before == null || !(isName(before) || isShown(before));
    } else {
      isMisplaced = isOctave(token) && isShown(before);
    }
    if (isMisplaced) {
      throw CompileError.at(
          token,
          "a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
              + " like cis'!4");
    }
  }

  private static boolean isShown(Token token) {
    return token != null
        && (token.getType() == LunaLexer.SHOWN
            || token.getType() == LunaLexer.SHOWN_IN_PARENTHESES);
  }

  private static boolean isName(Token token) {
    return token.getType() == LunaLexer.NOTE_NAME || isOctave(token);
  }

  private static boolean isOctave(Token token) {
    return token.getType() == LunaLexer.OCTAVE_UP || token.getType() == LunaLexer.OCTAVE_DOWN;
  }

  /**
   * Whether it can follow a ^, _ or -; short signs such as ^. are one token, so those here are
   * words, a slur, a line, or have a long name; a word that Luna does not know has an error of its
   * own
   */
  private static boolean canHaveSide(Token token) {
    switch (token.getType()) {
      case LunaLexer.STRING:
      case LunaLexer.UNCLOSED_STRING:
      case LunaLexer.SLUR_START:
      case LunaLexer.PHRASE_START:
      case LunaLexer.TRILL_START:
      case LunaLexer.LINE_WORDS:
      case LunaLexer.LINE_START:
      case LunaLexer.WORD:
      case LunaLexer.FERMATA:
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
      case LunaLexer.TECHNIQUE:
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

  /** Explains which character the lexer could not use, pointing at that exact character */
  @Override
  public CompileError explain(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (lexer._mode != Lexer.DEFAULT_MODE) {
      String c = start < in.size() ? show(charAt(in, start)) : "the end of the file";
      return new CompileError(line, col, c + NOT_IN_MUSIC);
    }
    return new CompileError(
        line,
        col,
        "character "
            + show(charAt(in, start))
            + " is not allowed: a .luna file holds music name { ... } and score name << ... >>,"
            + " with names in lowercase a-z, digits 0-9 and '_'");
  }
}
