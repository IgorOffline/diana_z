package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Marking.NoteArticulation;
import luna.Marking.NotePluck;
import luna.Marking.NoteString;
import luna.Marking.NoteTechnique;
import luna.Marking.SignSide;
import luna.Marking.SlurPoint;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Makes the marks after a note or rest, such as its ties, fingers and dynamics, into a MarkGroup;
 * MarkTokenReader reads them first
 */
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
    if (!Tree.has(ctx.each)) {
      throw CompileError.at(ctx, "a : needs a number, like c4:16 for repeated sixteenths");
    }
    String number = ctx.each.getText();
    if (!Music.DURATIONS.containsKey(number) || !TREMOLOS.contains(number)) {
      throw CompileError.at(ctx, "a tremolo is :8, :16, :32 or :64, not :" + number);
    }
    String each = Music.DURATIONS.get(number);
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
    Optional<Token> other = tokens.slide.isPresent() ? tokens.slide : tokens.openTieAfter;
    if (other.isPresent()) {
      throw twoLinesAfter(tokens.bend.get(), other.get());
    }
    String steps = tokens.bend.get().getText().replaceAll("[^-0-9]", "");
    int bend = steps.length() > 3 ? Integer.MAX_VALUE : Integer.parseInt(steps);
    if (bend == 0 || Math.abs(bend) > MAX_BEND) {
      throw CompileError.at(
          tokens.bend.get(),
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
    marks.isTied = tokens.tie.isPresent();
    marks.slides = tokens.slide.isPresent();
    marks.bend = !tokens.bend.isPresent() ? 0 : bend(tokens);
    marks.hasOpenTieAfter = tokens.openTieAfter.isPresent();
    marks.hasOpenTieBefore = tokens.openTieBefore.isPresent();
    marks.hasArpeggio = tokens.arpeggio.isPresent();
    if (tokens.harmonic.isPresent()) {
      marks.harmonics.add(0);
    }
    for (SlurToken slur : tokens.slurs) {
      marks.slurs.add(slur.point);
    }
    marks.startsBeam = tokens.beamStart.isPresent();
    if (tokens.beamStart.isPresent()) {
      marks.isBeamAbove = isAbove(tokens.beamStart.get());
    }
    if (tokens.tie.isPresent()) {
      addSide(marks.sides, "Tie", isAbove(tokens.tie.get()));
    }
    marks.endsBeam = tokens.beamEnd.isPresent();
    marks.hasNoBeam = tokens.noBeam.isPresent();
    marks.startsMelisma = tokens.melismaStart.isPresent();
    marks.endsMelisma = tokens.melismaEnd.isPresent();
    marks.endsHairpin = tokens.hairpinEnd.isPresent();
    for (Token pedal : tokens.pedalsDown) {
      marks.pressedPedals.add(pedal(pedal));
    }
    for (Token pedal : tokens.pedalsUp) {
      marks.liftedPedals.add(pedal(pedal));
    }
    if (tokens.fermata.isPresent()) {
      marks.fermata = Optional.of(fermata(tokens.fermata.get()));
    }
    marks.startsTrillLine = tokens.trill.start.isPresent();
    marks.endsTrillLine = tokens.trill.end.isPresent();
    addSide(marks.sides, "TrillLine", tokens.side(tokens.trill.start));
    if (tokens.words.start.isPresent()) {
      marks.wordsWithLine = Optional.of(SymbolReader.words(tokens.wordsWithLine.get()));
    }
    marks.endsWordsLine = tokens.words.end.isPresent();
    addSide(marks.sides, "WordsLine", tokens.side(tokens.words.start));
    addSide(marks.sides, "Fermata", tokens.side(tokens.fermata));
    addSide(marks.sides, "Bow", tokens.side(tokens.bow));
    if (tokens.bow.isPresent()) {
      marks.bow = Optional.of(bow(tokens.bow.get()));
    }
    addSide(marks.sides, "Dynamic", tokens.side(tokens.dynamic));
    addSide(marks.sides, "Hairpin", tokens.side(tokens.hairpin));
    if (tokens.dynamic.isPresent()) {
      marks.dynamic = Optional.of(dynamic(tokens.dynamic.get()));
      if (tokens.dynamicStart.isPresent()) {
        marks.dynamicStart = Optional.of(DynamicStart.hundredths(tokens.dynamicStart.get()));
      }
    }
    if (tokens.hairpin.isPresent() && tokens.hairpin.get().getType() == LunaLexer.HAIRPIN_WORD) {
      marks.hairpinWord = Optional.of(hairpinWord(tokens.hairpin.get()));
    } else if (tokens.hairpin.isPresent()) {
      boolean isLouder = tokens.hairpin.get().getType() == LunaLexer.CRESCENDO;
      marks.hairpin = Optional.of(isLouder ? "Crescendo" : "Decrescendo");
    }
    for (Token finger : tokens.fingers) {
      addSide(marks.sides, "Finger(" + marks.fingers.size() + ")", tokens.side(finger));
      marks.fingers.add(finger(finger));
    }
    if (tokens.stringNumber.isPresent()) {
      addString(marks.noteStrings, marks.sides, 0, tokens.stringNumber.get());
    }
    if (tokens.pluck.isPresent()) {
      addPluck(marks.notePlucks, marks.sides, 0, tokens.pluck.get());
    }
    for (LunaParser.TextContext text : tokens.textsOver) {
      marks.textsOver.add(MarkupReader.parts(text, tokens.areTextsItalic));
    }
    for (LunaParser.TextContext text : tokens.textsUnder) {
      marks.textsUnder.add(MarkupReader.parts(text, tokens.areTextsItalic));
    }
    for (Token technique : tokens.techniques) {
      String name = technique(technique);
      checkSide(technique, name, tokens.side(technique));
      addSide(marks.sides, "Technique(Technique::" + name + ")", tokens.side(technique));
      marks.techniques.add(name);
    }
    for (Token articulation : tokens.articulations) {
      String name = articulation(articulation);
      addSide(marks.sides, "Articulation(Articulation::" + name + ")", tokens.side(articulation));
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
      addNoteSign(tokens, marks, note, articulations, one.stop, isAbove(one.start));
    }
  }

  /** One sign of the note; articulations has those of the note so far */
  private static void addNoteSign(
      MarkTokenGroup tokens,
      MarkGroup marks,
      int note,
      List<Token> articulations,
      Token sign,
      Optional<Boolean> isAbove) {
    switch (sign.getType()) {
      case LunaLexer.FERMATA:
        checkOnce(sign, tokens.fermata, "fermata");
        tokens.fermata = Optional.of(sign);
        marks.fermata = Optional.of(fermata(sign));
        addSide(marks.sides, "Fermata", isAbove);
        return;
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
        checkOnce(sign, tokens.bow, "bow stroke");
        tokens.bow = Optional.of(sign);
        marks.bow = Optional.of(bow(sign));
        addSide(marks.sides, "Bow", isAbove);
        return;
      case LunaLexer.TECHNIQUE:
        checkOnce(sign, sameText(tokens.techniques, sign), sign.getText());
        tokens.techniques.add(sign);
        String technique = technique(sign);
        checkSide(sign, technique, isAbove);
        addSide(marks.sides, "Technique(Technique::" + technique + ")", isAbove);
        marks.noteTechniques.add(new NoteTechnique(note, technique));
        return;
      default:
        String name = articulation(sign);
        if (sameKind(articulations, sign).isPresent()) {
          throw CompileError.at(
              sign, "a note in a chord has at most one " + name.toLowerCase(Locale.ROOT));
        }
        articulations.add(sign);
        addSide(marks.sides, "NoteArticulation(" + marks.noteArticulations.size() + ")", isAbove);
        marks.noteArticulations.add(new NoteArticulation(note, name));
        return;
    }
  }

  /** Adds the slurs that start or end at the note at this place in a chord to those of the chord */
  static void addNoteSlurs(
      MarkTokenGroup tokens, MarkGroup marks, int note, List<LunaParser.SlurSignContext> signs) {
    for (LunaParser.SlurSignContext sign : signs) {
      SlurToken slur = slur(sign, note);
      SlurPoint point = slur.point;
      if (tokens.slur(point.isStart, point.isPhrase, point.label).isPresent()) {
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
  static SlurToken slur(LunaParser.SlurSignContext ctx, int note) {
    Token sign = ctx.stop;
    Optional<Boolean> isAbove = Optional.empty();
    if (Tree.has(ctx.OVER())) {
      isAbove = Optional.of(true);
    } else if (Tree.has(ctx.UNDER())) {
      // Empty for a -(
      isAbove = isAbove(ctx.UNDER().getSymbol());
    }
    int label = !Tree.has(ctx.SLUR_LABEL()) ? -1 : label(ctx.SLUR_LABEL().getSymbol());
    boolean isPhrase =
        sign.getType() == LunaLexer.PHRASE_START || sign.getType() == LunaLexer.PHRASE_END;
    boolean isStart =
        sign.getType() == LunaLexer.SLUR_START || sign.getType() == LunaLexer.PHRASE_START;
    return new SlurToken(
        sign,
        new SlurPoint.Builder()
            .isStart(isStart)
            .isPhrase(isPhrase)
            .label(label)
            .note(note)
            .isAbove(isAbove)
            .build());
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

  private static void checkOnce(Token sign, Optional<Token> other, String kind) {
    if (other.isPresent()) {
      throw CompileError.at(
          sign, "a chord has at most one " + kind + ", whether it is inside its < > or after them");
    }
  }

  private static String bow(Token token) {
    return token.getType() == LunaLexer.DOWN_BOW ? "Down" : "Up";
  }

  /** Nothing when the side is empty, which leaves the sign where it always is */
  static void addSide(List<SignSide> sides, String sign, Optional<Boolean> isAbove) {
    if (isAbove.isPresent()) {
      sides.add(new SignSide(sign, isAbove.get()));
    }
  }

  /** ^ or ^1 -> true, _ or _1 -> false, and empty for anything else, such as -1 */
  static Optional<Boolean> isAbove(Token token) {
    switch (token.getText().charAt(0)) {
      case '^':
        return Optional.of(true);
      case '_':
        return Optional.of(false);
      default:
        return Optional.empty();
    }
  }

  /** The sign itself, without the ^ or _ in front of it; words are the ^ or _ before them */
  static Token sign(LunaParser.MarkContext mark) {
    boolean isFirst =
        !Tree.has(mark.sided())
            && !Tree.has(mark.wordsWithLine())
            && !Tree.has(mark.slurSign())
            && !Tree.has(mark.DYNAMIC_START());
    LunaParser.WordsWithLineContext words = wordsWithLine(mark);
    if (Tree.has(words) && !Tree.has(words.LINE_START())) {
      throw CompileError.at(
          words, "these words need a \\startTextSpan after them, like c4" + WORDS_LINE_EXAMPLE);
    }
    return isFirst ? mark.start : mark.stop;
  }

  private static LunaParser.WordsWithLineContext wordsWithLine(LunaParser.MarkContext mark) {
    return !Tree.has(mark.sided()) ? mark.wordsWithLine() : mark.sided().wordsWithLine();
  }

  /** The string in front of this \startTextSpan */
  static Token wordsBefore(LunaParser.MarkContext mark, Token lineStart) {
    LunaParser.WordsWithLineContext ctx = wordsWithLine(mark);
    if (!Tree.has(ctx.STRING())) {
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
    strings.add(new NoteString.Builder().note(note).string(string).build());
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
    plucks.add(new NotePluck.Builder().note(note).finger(finger).build());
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
  private static void checkSide(Token token, String name, Optional<Boolean> isAbove) {
    if (isAbove.isPresent() && name.equals("Schleifer")) {
      throw CompileError.at(
          token, "a " + token.getText() + " is always in front of its note: leave out the ^ or _");
    }
    boolean isLeft = name.startsWith("Left") && !name.equals("LeftHandPizzicato");
    if (isAbove.isPresent() && (isLeft || name.startsWith("Right"))) {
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

  static Optional<Token> sameText(List<Token> tokens, Token wanted) {
    for (Token token : tokens) {
      if (token.getText().equals(wanted.getText())) {
        return Optional.of(token);
      }
    }
    return Optional.empty();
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

  static Optional<Token> sameKind(List<Token> tokens, Token wanted) {
    for (Token token : tokens) {
      if (token.getType() == wanted.getType()) {
        return Optional.of(token);
      }
    }
    return Optional.empty();
  }
}
