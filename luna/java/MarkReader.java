package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import luna.Music.Length;
import luna.Music.MarkGroup;
import luna.Music.NoteArticulation;
import luna.Music.NotePluck;
import luna.Music.NoteString;
import luna.Music.NoteTechnique;
import luna.Music.SignSide;
import luna.Music.SlurPoint;
import org.antlr.v4.runtime.Token;

/** Reads the marks after a note or rest, such as its ties, fingers and dynamics */
final class MarkReader {
  /** How many steps of the staff a \bendAfter may go up or down */
  private static final int MAX_BEND = 12;

  static final String NO_SLUR_AFTER_LABEL =
      "a \\=1 is only for slurs, right in front of them: ( ) \\( or \\), like d4\\=1( e\\=1)";

  static final String WORDS_LINE_EXAMPLE =
      "\\tweak bound-details.left.text \"rit.\" \\startTextSpan";

  private static final int MAX_FINGER = 5;

  /** Stands for \thumb among the fingers */
  static final int THUMB = 10;

  /** Some lutes have as many */
  private static final int MAX_STRING = 14;

  /** The numbers after a : */
  private static final List<String> TREMOLOS = Arrays.asList("8", "16", "32", "64");

  /** Whether a tremolo can have strokes this long */
  static boolean isTremolo(String duration) {
    for (String number : TREMOLOS) {
      if (Music.DURATIONS.get(number).equals(duration)) {
        return true;
      }
    }
    return false;
  }

  /** :16 -> Sixteenth; it must be shorter than its note and fill it */
  static String tremolo(LunaParser.TremoloContext ctx, Length length) {
    if (ctx.each == null) {
      throw CompileError.at(ctx, "a : needs a number, like c4:16 for repeated sixteenths");
    }
    String number = ctx.each.getText();
    String each = Music.DURATIONS.get(number);
    if (each == null || !TREMOLOS.contains(number)) {
      throw CompileError.at(ctx, "a tremolo is :8, :16, :32 or :64, not :" + number);
    }
    if (length.isMultiplied()) {
      throw CompileError.at(ctx, "a note with a * cannot have a tremolo");
    }
    int ticks = Music.TICKS.get(each);
    if (ticks >= Music.TICKS.get(length.duration)) {
      throw CompileError.at(
          ctx, "this :" + number + " must be shorter than its note, like c4:16 or c8:32");
    }
    if (length.ticks() % ticks != 0) {
      throw CompileError.at(
          ctx, "this :" + number + " does not fill its note: use a shorter one, or fewer dots");
    }
    return each;
  }

  static CompileError twoLinesAfter(Token bend, Token other) {
    return CompileError.at(
        bend, "a note has only one line after it: a \\bendAfter or a " + other.getText());
  }

  /** \bendAfter -4 -> -4 */
  private static int bend(MarkTokenGroup tokens) {
    Token other = tokens.slide != null ? tokens.slide : tokens.openTieAfter;
    if (other != null) {
      throw twoLinesAfter(tokens.bend, other);
    }
    String steps = tokens.bend.getText().replaceAll("[^-0-9]", "");
    int bend = steps.length() > 3 ? Integer.MAX_VALUE : Integer.parseInt(steps);
    if (bend == 0 || Math.abs(bend) > MAX_BEND) {
      throw CompileError.at(
          tokens.bend,
          "a \\bendAfter falls by -1 to -"
              + MAX_BEND
              + " steps of the staff or rises by 1 to "
              + MAX_BEND
              + ", not "
              + steps);
    }
    return bend;
  }

  static MarkGroup marks(MarkTokenGroup tokens) {
    MarkGroup marks = new MarkGroup();
    marks.isTied = tokens.tie != null;
    marks.slides = tokens.slide != null;
    marks.bend = tokens.bend == null ? 0 : bend(tokens);
    marks.hasOpenTieAfter = tokens.openTieAfter != null;
    marks.hasOpenTieBefore = tokens.openTieBefore != null;
    marks.hasArpeggio = tokens.arpeggio != null;
    if (tokens.harmonic != null) {
      marks.harmonics.add(0);
    }
    for (SlurToken slur : tokens.slurs) {
      marks.slurs.add(slur.point);
    }
    marks.startsBeam = tokens.beamStart != null;
    marks.endsBeam = tokens.beamEnd != null;
    marks.hasNoBeam = tokens.noBeam != null;
    marks.startsMelisma = tokens.melismaStart != null;
    marks.endsMelisma = tokens.melismaEnd != null;
    marks.endsHairpin = tokens.hairpinEnd != null;
    for (Token pedal : tokens.pedalsDown) {
      marks.pressedPedals.add(pedal(pedal));
    }
    for (Token pedal : tokens.pedalsUp) {
      marks.liftedPedals.add(pedal(pedal));
    }
    if (tokens.fermata != null) {
      marks.fermata = fermata(tokens.fermata);
    }
    marks.startsTrillLine = tokens.trill.start != null;
    marks.endsTrillLine = tokens.trill.end != null;
    addSide(marks.sides, "TrillLine", tokens.sides.get(tokens.trill.start));
    if (tokens.words.start != null) {
      marks.wordsWithLine = SymbolReader.words(tokens.wordsWithLine);
    }
    marks.endsWordsLine = tokens.words.end != null;
    addSide(marks.sides, "WordsLine", tokens.sides.get(tokens.words.start));
    addSide(marks.sides, "Fermata", tokens.sides.get(tokens.fermata));
    addSide(marks.sides, "Bow", tokens.sides.get(tokens.bow));
    if (tokens.bow != null) {
      marks.bow = bow(tokens.bow);
    }
    addSide(marks.sides, "Dynamic", tokens.sides.get(tokens.dynamic));
    addSide(marks.sides, "Hairpin", tokens.sides.get(tokens.hairpin));
    if (tokens.dynamic != null) {
      marks.dynamic = dynamic(tokens.dynamic);
    }
    if (tokens.hairpin != null && tokens.hairpin.getType() == LunaLexer.HAIRPIN_WORD) {
      marks.hairpinWord = hairpinWord(tokens.hairpin);
    } else if (tokens.hairpin != null) {
      boolean isLouder = tokens.hairpin.getType() == LunaLexer.CRESCENDO;
      marks.hairpin = isLouder ? "Crescendo" : "Decrescendo";
    }
    for (Token finger : tokens.fingers) {
      addSide(marks.sides, "Finger(" + marks.fingers.size() + ")", tokens.sides.get(finger));
      marks.fingers.add(finger(finger));
    }
    if (tokens.stringNumber != null) {
      addString(marks.noteStrings, marks.sides, 0, tokens.stringNumber);
    }
    if (tokens.pluck != null) {
      addPluck(marks.notePlucks, marks.sides, 0, tokens.pluck);
    }
    for (LunaParser.TextContext text : tokens.textsOver) {
      marks.textsOver.add(MarkupReader.parts(text, tokens.areTextsItalic));
    }
    for (LunaParser.TextContext text : tokens.textsUnder) {
      marks.textsUnder.add(MarkupReader.parts(text, tokens.areTextsItalic));
    }
    for (Token technique : tokens.techniques) {
      String name = technique(technique);
      checkSide(technique, name, tokens.sides.get(technique));
      addSide(marks.sides, "Technique(Technique::" + name + ")", tokens.sides.get(technique));
      marks.techniques.add(name);
    }
    for (Token articulation : tokens.articulations) {
      String name = articulation(articulation);
      addSide(
          marks.sides, "Articulation(Articulation::" + name + ")", tokens.sides.get(articulation));
      marks.articulations.add(name);
    }
    return marks;
  }

  /**
   * Adds the signs of the note at this place in a chord to those of the chord, which has each only
   * once but for the articulations: each of its notes may have those of its own
   */
  static void addNoteSigns(
      MarkTokenGroup tokens, MarkGroup marks, int note, List<LunaParser.NoteSignContext> signs) {
    List<Token> articulations = new ArrayList<Token>();
    for (LunaParser.NoteSignContext one : signs) {
      Token sign = one.stop;
      Boolean isAbove = isAbove(one.start);
      switch (sign.getType()) {
        case LunaLexer.FERMATA:
          checkOnce(sign, tokens.fermata, "fermata");
          tokens.fermata = sign;
          marks.fermata = fermata(sign);
          addSide(marks.sides, "Fermata", isAbove);
          break;
        case LunaLexer.DOWN_BOW:
        case LunaLexer.UP_BOW:
          checkOnce(sign, tokens.bow, "bow stroke");
          tokens.bow = sign;
          marks.bow = bow(sign);
          addSide(marks.sides, "Bow", isAbove);
          break;
        case LunaLexer.TECHNIQUE:
          checkOnce(sign, sameText(tokens.techniques, sign), sign.getText());
          tokens.techniques.add(sign);
          String technique = technique(sign);
          checkSide(sign, technique, isAbove);
          addSide(marks.sides, "Technique(Technique::" + technique + ")", isAbove);
          marks.noteTechniques.add(new NoteTechnique(note, technique));
          break;
        default:
          String name = articulation(sign);
          if (sameKind(articulations, sign) != null) {
            throw CompileError.at(
                sign, "a note in a chord has at most one " + name.toLowerCase(Locale.ROOT));
          }
          articulations.add(sign);
          addSide(marks.sides, "NoteArticulation(" + marks.noteArticulations.size() + ")", isAbove);
          marks.noteArticulations.add(new NoteArticulation(note, name));
          break;
      }
    }
  }

  /** Adds the slurs that start or end at the note at this place in a chord to those of the chord */
  static void addNoteSlurs(
      MarkTokenGroup tokens, MarkGroup marks, int note, List<LunaParser.SlurSignContext> signs) {
    for (LunaParser.SlurSignContext sign : signs) {
      SlurToken slur = slur(sign, note);
      SlurPoint point = slur.point;
      if (tokens.slur(point.isStart, point.isPhrase, point.label) != null) {
        throw CompileError.at(
            slur.token,
            "a chord has at most one "
                + slur.text()
                + ", whether it is inside its < > or after them"
                + labelHint(slur));
      }
      tokens.slurs.add(slur);
      marks.slurs.add(point);
    }
  }

  /** \=1^( -> the start of slur 1, over the notes; the note is that in its chord, or below 0 */
  private static SlurToken slur(LunaParser.SlurSignContext ctx, int note) {
    Token sign = ctx.stop;
    Boolean isAbove = null;
    if (ctx.OVER() != null) {
      isAbove = true;
    } else if (ctx.UNDER() != null) {
      // Null for a -(
      isAbove = isAbove(ctx.UNDER().getSymbol());
    }
    int label = ctx.SLUR_LABEL() == null ? -1 : label(ctx.SLUR_LABEL().getSymbol());
    boolean isPhrase =
        sign.getType() == LunaLexer.PHRASE_START || sign.getType() == LunaLexer.PHRASE_END;
    boolean isStart =
        sign.getType() == LunaLexer.SLUR_START || sign.getType() == LunaLexer.PHRASE_START;
    return new SlurToken(sign, new SlurPoint(isStart, isPhrase, label, note, isAbove));
  }

  /** \=12 -> 12 */
  private static int label(Token token) {
    String number = token.getText().substring("\\=".length()).trim();
    if (!number.matches("[0-9]{1,3}")) {
      throw CompileError.at(
          token, "the label of a slur is a number from 0 to 999, like d4\\=1( e\\=1)");
    }
    return Integer.parseInt(number);
  }

  /** What to do about a second one: only for one without a label, which may not know of them */
  static String labelHint(SlurToken slur) {
    if (slur.point.label >= 0) {
      return "";
    }
    String sign = slur.token.getText();
    return "; overlapping ones need labels, like \\=1" + sign + " and \\=2" + sign;
  }

  private static void checkOnce(Token sign, Token other, String kind) {
    if (other != null) {
      throw CompileError.at(
          sign, "a chord has at most one " + kind + ", whether it is inside its < > or after them");
    }
  }

  private static String bow(Token token) {
    return token.getType() == LunaLexer.DOWN_BOW ? "Down" : "Up";
  }

  /** Nothing when the side is null, which leaves the sign where it always is */
  static void addSide(List<SignSide> sides, String sign, Boolean isAbove) {
    if (isAbove != null) {
      sides.add(new SignSide(sign, isAbove));
    }
  }

  /** ^ or ^1 -> true, _ or _1 -> false, and null for anything else, such as -1 */
  static Boolean isAbove(Token token) {
    switch (token.getText().charAt(0)) {
      case '^':
        return true;
      case '_':
        return false;
      default:
        return null;
    }
  }

  /** The sign itself, without the ^ or _ in front of it; words are the ^ or _ before them */
  private static Token sign(LunaParser.MarkContext mark) {
    boolean isFirst =
        mark.sided() == null && mark.wordsWithLine() == null && mark.slurSign() == null;
    LunaParser.WordsWithLineContext words = wordsWithLine(mark);
    if (words != null && words.LINE_START() == null) {
      throw CompileError.at(
          words, "these words need a \\startTextSpan after them, like c4" + WORDS_LINE_EXAMPLE);
    }
    return isFirst ? mark.start : mark.stop;
  }

  private static LunaParser.WordsWithLineContext wordsWithLine(LunaParser.MarkContext mark) {
    return mark.sided() == null ? mark.wordsWithLine() : mark.sided().wordsWithLine();
  }

  /** The string in front of this \startTextSpan */
  private static Token wordsBefore(LunaParser.MarkContext mark, Token lineStart) {
    LunaParser.WordsWithLineContext ctx = wordsWithLine(mark);
    if (ctx.STRING() == null) {
      throw CompileError.at(
          lineStart, "a \\startTextSpan needs words in front of it, like c4" + WORDS_LINE_EXAMPLE);
    }
    return ctx.STRING().getSymbol();
  }

  /** \5 -> 5, for the note at this place in its chord */
  static void addString(List<NoteString> strings, List<SignSide> sides, int note, Token token) {
    String text = token.getText().replaceAll("[^0-9]", "");
    int string = text.length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (string < 1 || string > MAX_STRING) {
      throw CompileError.at(token, "a string is 1 to " + MAX_STRING + ", like c4\\5, not " + text);
    }
    addSide(sides, "NoteString(" + note + ")", isAbove(token));
    strings.add(new NoteString(note, string));
  }

  /** \rightHandFinger 1 -> 1, the thumb, for the note at this place in its chord */
  static void addPluck(List<NotePluck> plucks, List<SignSide> sides, int note, Token token) {
    String text = token.getText().replaceAll("[^0-9]", "");
    int finger = text.length() > 1 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (finger < 1 || finger > MAX_FINGER) {
      throw CompileError.at(
          token,
          "a \\rightHandFinger is 1 to "
              + MAX_FINGER
              + ", for p, i, m, a and x, like c4\\rightHandFinger 1, not "
              + text);
    }
    addSide(sides, "NotePluck(" + note + ")", isAbove(token));
    plucks.add(new NotePluck(note, finger));
  }

  /** -1 -> 1, the first finger; -0 is for none, as on an open string */
  static int finger(Token token) {
    if (token.getType() == LunaLexer.THUMB) {
      return THUMB;
    }
    String text = token.getText().substring(1);
    int finger = text.length() > 1 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (finger > MAX_FINGER) {
      throw CompileError.at(token, "a finger is 0 to " + MAX_FINGER + ", like c4-1, not " + text);
    }
    return finger;
  }

  /** \mf -> Mf */
  private static String dynamic(Token token) {
    String name = token.getText().substring(1);
    return name.substring(0, 1).toUpperCase() + name.substring(1);
  }

  /** \dim -> Diminuendo */
  private static String hairpinWord(Token token) {
    switch (token.getText()) {
      case "\\cresc":
        return "Crescendo";
      case "\\decresc":
        return "Decrescendo";
      default:
        return "Diminuendo";
    }
  }

  /** \longfermata -> Long */
  private static String fermata(Token token) {
    switch (token.getText()) {
      case "\\veryshortfermata":
        return "VeryShort";
      case "\\henzeshortfermata":
        return "HenzeShort";
      case "\\henzelongfermata":
        return "HenzeLong";
      case "\\shortfermata":
        return "Short";
      case "\\longfermata":
        return "Long";
      case "\\verylongfermata":
        return "VeryLong";
      default:
        return "Normal";
    }
  }

  /** The side of some signs says which foot they are for, and one is not on any side */
  private static void checkSide(Token token, String name, Boolean isAbove) {
    if (isAbove != null && name.equals("Schleifer")) {
      throw CompileError.at(
          token, "a " + token.getText() + " is always in front of its note: leave out the ^ or _");
    }
    boolean isLeft = name.startsWith("Left") && !name.equals("LeftHandPizzicato");
    if (isAbove != null && (isLeft || name.startsWith("Right"))) {
      throw CompileError.at(
          token,
          "a "
              + token.getText()
              + " is always "
              + (isLeft ? "under its note, for the left foot" : "over its note, for the right foot")
              + ": only signs like \\heel can have a ^ or _");
    }
  }

  /** \prall -> ShortTrill */
  private static String technique(Token token) {
    switch (token.getText()) {
      case "\\trill":
        return "Trill";
      case "\\prall":
        return "ShortTrill";
      case "\\mordent":
        return "Mordent";
      case "\\turn":
        return "Turn";
      case "\\reverseturn":
        return "InvertedTurn";
      case "\\prallprall":
        return "LongerTrill";
      case "\\prallmordent":
        return "TrillAndMordent";
      case "\\upprall":
        return "TrillFromBelow";
      case "\\downprall":
        return "TrillFromAbove";
      case "\\prallup":
        return "TrillThenUp";
      case "\\pralldown":
        return "TrillThenDown";
      case "\\lineprall":
        return "TrillAfterLongNote";
      case "\\upmordent":
        return "MordentFromBelow";
      case "\\downmordent":
        return "MordentFromAbove";
      case "\\slashturn":
        return "SlashedTurn";
      case "\\haydnturn":
        return "HaydnTurn";
      case "\\flageolet":
        return "Harmonic";
      case "\\open":
        return "Open";
      case "\\stopped":
        return "LeftHandPizzicato";
      case "\\halfopen":
        return "HalfOpen";
      case "\\espressivo":
        return "Espressivo";
      case "\\heel":
        return "Heel";
      case "\\toe":
        return "Toe";
      case "\\lheel":
        return "LeftHeel";
      case "\\ltoe":
        return "LeftToe";
      case "\\rheel":
        return "RightHeel";
      case "\\rtoe":
        return "RightToe";
      case "\\segno":
        return "Segno";
      case "\\coda":
        return "Coda";
      case "\\varcoda":
        return "SquareCoda";
      case "\\varheel":
        return "UpsideDownHeel";
      case "\\vartoe":
        return "UpsideDownToe";
      case "\\heelcircle":
        return "RoundHeel";
      case "\\bachschleifer":
        return "Schleifer";
      case "\\signumcongruentiae":
        return "SignumCongruentiae";
      default:
        return "SnapPizzicato";
    }
  }

  private static Token sameText(List<Token> tokens, Token wanted) {
    for (Token token : tokens) {
      if (token.getText().equals(wanted.getText())) {
        return token;
      }
    }
    return null;
  }

  /** \sustainOn or \sustainOff -> Sustain */
  private static String pedal(Token token) {
    String text = token.getText();
    if (text.startsWith("\\sustain")) {
      return "Sustain";
    }
    return text.startsWith("\\sostenuto") ? "Sostenuto" : "Soft";
  }

  /** -. or \staccato -> Staccato */
  private static String articulation(Token token) {
    switch (token.getType()) {
      case LunaLexer.STACCATO:
        return "Staccato";
      case LunaLexer.STACCATISSIMO:
        return "Staccatissimo";
      case LunaLexer.TENUTO:
        return "Tenuto";
      case LunaLexer.PORTATO:
        return "Portato";
      case LunaLexer.ACCENT:
        return "Accent";
      default:
        return "Marcato";
    }
  }

  private static Token sameKind(List<Token> tokens, Token wanted) {
    for (Token token : tokens) {
      if (token.getType() == wanted.getType()) {
        return token;
      }
    }
    return null;
  }

  /**
   * The marks in any order, each at most once but for the fingers and the words
   *
   * @param owner what they are after: a note or a rest
   */
  static MarkTokenGroup marksAfter(List<LunaParser.MarkContext> ctx, String owner) {
    MarkTokenGroup marks = new MarkTokenGroup();
    for (LunaParser.MarkContext mark : ctx) {
      if (mark.slurSign() != null) {
        SlurToken slur = slur(mark.slurSign(), -1);
        SlurPoint point = slur.point;
        if (marks.slur(point.isStart, point.isPhrase, point.label) != null) {
          throw CompileError.at(
              slur.token, "a " + owner + " has at most one " + slur.text() + labelHint(slur));
        }
        marks.slurs.add(slur);
        continue;
      }
      Token token = sign(mark);
      if (token.getType() == LunaLexer.SLUR_LABEL) {
        throw CompileError.at(token, NO_SLUR_AFTER_LABEL);
      }
      if (mark.text() == null && isAbove(mark.start) != null) {
        marks.sides.put(token, isAbove(mark.start));
      }
      if (token.getType() == LunaLexer.PLACED_REST) {
        throw CompileError.at(
            token,
            "a \\rest makes one note a rest at its height, so it comes right after that note and"
                + " its length, like c4\\rest or c4\\rest\\p");
      }
      String kind = token.getText();
      Token before;
      switch (token.getType()) {
        case LunaLexer.TIE:
          before = marks.tie;
          marks.tie = token;
          break;
        case LunaLexer.BEND:
          before = marks.bend;
          marks.bend = token;
          kind = "\\bendAfter";
          break;
        case LunaLexer.OPEN_TIE_AFTER:
          before = marks.openTieAfter;
          marks.openTieAfter = token;
          break;
        case LunaLexer.OPEN_TIE_BEFORE:
          before = marks.openTieBefore;
          marks.openTieBefore = token;
          break;
        case LunaLexer.ARPEGGIO:
          before = marks.arpeggio;
          marks.arpeggio = token;
          break;
        case LunaLexer.HARMONIC:
          before = marks.harmonic;
          marks.harmonic = token;
          break;
        case LunaLexer.GLISSANDO:
          before = marks.slide;
          marks.slide = token;
          break;
        case LunaLexer.TRILL_START:
          before = marks.trill.start;
          marks.trill.start = token;
          break;
        case LunaLexer.TRILL_END:
          before = marks.trill.end;
          marks.trill.end = token;
          break;
        case LunaLexer.LINE_START:
          before = marks.words.start;
          marks.words.start = token;
          marks.wordsWithLine = wordsBefore(mark, token);
          break;
        case LunaLexer.LINE_END:
          before = marks.words.end;
          marks.words.end = token;
          break;
        case LunaLexer.BEAM_START:
          before = marks.beamStart;
          marks.beamStart = token;
          break;
        case LunaLexer.BEAM_END:
          before = marks.beamEnd;
          marks.beamEnd = token;
          break;
        case LunaLexer.NO_BEAM:
          before = marks.noBeam;
          marks.noBeam = token;
          break;
        case LunaLexer.MELISMA_START:
          before = marks.melismaStart;
          marks.melismaStart = token;
          break;
        case LunaLexer.MELISMA_END:
          before = marks.melismaEnd;
          marks.melismaEnd = token;
          break;
        case LunaLexer.HAIRPIN_END:
          before = marks.hairpinEnd;
          marks.hairpinEnd = token;
          break;
        case LunaLexer.PEDAL_DOWN:
          before = sameText(marks.pedalsDown, token);
          marks.pedalsDown.add(token);
          break;
        case LunaLexer.PEDAL_UP:
          before = sameText(marks.pedalsUp, token);
          marks.pedalsUp.add(token);
          break;
        case LunaLexer.DYNAMIC:
          kind = "dynamic";
          before = marks.dynamic;
          marks.dynamic = token;
          break;
        case LunaLexer.CRESCENDO:
        case LunaLexer.DECRESCENDO:
        case LunaLexer.HAIRPIN_WORD:
          kind = "\\<, \\>, \\cresc, \\decresc or \\dim";
          before = marks.hairpin;
          marks.hairpin = token;
          break;
        case LunaLexer.FERMATA:
          kind = "fermata";
          before = marks.fermata;
          marks.fermata = token;
          break;
        case LunaLexer.TREMOLO:
          before = marks.tremolo;
          marks.tremolo = token;
          break;
        case LunaLexer.DOWN_BOW:
        case LunaLexer.UP_BOW:
          kind = "bow stroke";
          before = marks.bow;
          marks.bow = token;
          break;
        case LunaLexer.FINGER:
        case LunaLexer.THUMB:
          before = null;
          marks.fingers.add(token);
          break;
        case LunaLexer.PLUCK:
          kind = "\\rightHandFinger";
          before = marks.pluck;
          marks.pluck = token;
          break;
        case LunaLexer.STRING_NUMBER:
          kind = "string";
          before = marks.stringNumber;
          marks.stringNumber = token;
          break;
        case LunaLexer.OVER:
          before = null;
          marks.textsOver.add(mark.text());
          break;
        case LunaLexer.UNDER:
          before = null;
          marks.textsUnder.add(mark.text());
          break;
        case LunaLexer.TECHNIQUE:
          before = sameText(marks.techniques, token);
          marks.techniques.add(token);
          break;
        default:
          before = sameKind(marks.articulations, token);
          marks.articulations.add(token);
          break;
      }
      if (before != null) {
        throw CompileError.at(
            token,
            "a "
                + owner
                + " has at most one "
                + kind
                + (before.getText().equals(kind)
                    ? ""
                    : ", and this one has " + before.getText() + " already"));
      }
    }
    return marks;
  }

  /** An \after has a length and then one sign: a dynamic, or the start or end of a hairpin */
  static void checkAfter(LunaParser.AfterContext ctx) {
    String example = ", as in \\after 8 \\f c4";
    // Without a note right after it, \after 8 \f is read as if its 8 were one
    if (ctx.noteLength() == null && ctx.sameNote() != null) {
      throw noNoteAfter(ctx);
    }
    if (ctx.noteLength() == null) {
      throw CompileError.at(
          ctx,
          "an \\after says first how long after the start of the note its sign comes" + example);
    }
    if (ctx.mark().isEmpty()) {
      throw CompileError.at(
          ctx, "an \\after needs a sign between its length and the note" + example);
    }
    if (ctx.mark().size() > 1) {
      throw CompileError.at(
          ctx.mark(1),
          "an \\after is for one sign: write another one for this "
              + ctx.mark(1).getText()
              + ", as in \\after 8 \\f \\after 8 \\> c4");
    }
    LunaParser.MarkContext mark = ctx.mark(0);
    switch (mark.start.getType()) {
      case LunaLexer.DYNAMIC:
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
      case LunaLexer.HAIRPIN_END:
        return;
      default:
        throw CompileError.at(
            mark,
            "an \\after is only for a dynamic, \\<, \\>, \\cresc, \\decresc, \\dim or \\!, without"
                + " a ^ or _ in front of it, not for "
                + mark.getText());
    }
  }

  static CompileError noNoteAfter(LunaParser.AfterContext ctx) {
    return CompileError.at(
        ctx,
        "an \\after goes in front of one note, chord, r or s, as in \\after 8 \\f c4: write it"
            + " right before that one");
  }

  static MarkTokenGroup marksAfterRest(List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      if (!isForRests(sign(mark)) && mark.PLACED_REST() == null) {
        throw CompileError.at(mark, "a rest cannot have a " + mark.getText() + ", only a note can");
      }
    }
    return marksAfter(marks, "rest");
  }

  private static boolean isForRests(Token mark) {
    switch (mark.getType()) {
      case LunaLexer.DYNAMIC:
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
      case LunaLexer.HAIRPIN_END:
      case LunaLexer.PEDAL_DOWN:
      case LunaLexer.PEDAL_UP:
      case LunaLexer.FERMATA:
      case LunaLexer.OVER:
      case LunaLexer.UNDER:
      case LunaLexer.TRILL_END:
      case LunaLexer.LINE_START:
      case LunaLexer.LINE_END:
      case LunaLexer.MELISMA_START:
      case LunaLexer.MELISMA_END:
        return true;
      default:
        return false;
    }
  }
}
