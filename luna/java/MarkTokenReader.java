package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import luna.Marking.SlurPoint;
import org.antlr.v4.runtime.Token;

/**
 * Reads the marks after a note or rest, as the parser finds them, into a MarkTokenGroup that
 * MarkReader then makes into a MarkGroup
 */
final class MarkTokenReader {

  private static final List<String> JUMP_SIGNS = Arrays.asList("\\segno", "\\coda", "\\varcoda");

  private static final List<String> FOOT_SIGNS =
      Arrays.asList(
          "\\heel",
          "\\toe",
          "\\lheel",
          "\\ltoe",
          "\\rheel",
          "\\rtoe",
          "\\varheel",
          "\\vartoe",
          "\\heelcircle");

  private MarkTokenReader() {}

  /**
   * The marks in any order, each at most once, except for the fingers and the words
   *
   * @param owner what they are after: a note or a rest
   */
  static MarkTokenGroup marksAfter(List<LunaParser.MarkContext> ctx, String owner) {
    MarkTokenGroup marks = new MarkTokenGroup();
    for (LunaParser.MarkContext mark : ctx) {
      marks.tweaks.addAll(SignTweak.in(mark));
      if (Tree.has(mark.slurSign())) {
        SlurToken slur = MarkReader.slur(mark.slurSign(), -1);
        SlurPoint point = slur.point;
        Optional<SlurToken> same = marks.slur(point.isStart, point.isPhrase, point.label);
        if (same.isPresent() && point.isStart && isOneSlur(same.get().point, point)) {
          // The second ( of a (( does nothing, but it may say on which side the slur is
          if (point.isAbove.isPresent()) {
            marks.slurs.set(marks.slurs.indexOf(same.get()), slur);
          }
          continue;
        }
        if (same.isPresent()) {
          throw CompileError.at(
              slur.token,
              "a " + owner + " has at most one " + slur.text() + MarkReader.labelHint(slur));
        }
        marks.slurs.add(slur);
        continue;
      }
      Token token = MarkReader.sign(mark);
      if (token.getType() == LunaLexer.SLUR_LABEL) {
        throw CompileError.at(token, MarkReader.NO_SLUR_AFTER_LABEL);
      }
      if (!Tree.has(mark.text()) && MarkReader.isAbove(mark.start).isPresent()) {
        marks.sides.put(token, MarkReader.isAbove(mark.start).get());
      }
      if (token.getType() == LunaLexer.PLACED_REST) {
        throw CompileError.at(
            token,
            "a \\rest makes one note a rest at its height, so it comes right after that note and"
                + " its length, like c4\\rest or c4\\rest\\p");
      }
      Optional<Token> before = sameAs(marks, token);
      add(marks, mark, token);
      if (before.isPresent()) {
        throw CompileError.at(
            token,
            "a "
                + owner
                + " has at most one "
                + kind(token)
                + (before.get().getText().equals(kind(token))
                    ? ""
                    : ", and this one has " + before.get().getText() + " already"));
      }
    }
    return marks;
  }

  /** Two slurs from one note are only different ones when they are on both sides of it */
  private static boolean isOneSlur(SlurPoint one, SlurPoint other) {
    return !one.isAbove.isPresent()
        || !other.isAbove.isPresent()
        || one.isAbove.equals(other.isAbove);
  }

  /** The sign of this kind that the group has already, which there may be only one of */
  private static Optional<Token> sameAs(MarkTokenGroup marks, Token token) {
    switch (token.getType()) {
      case LunaLexer.TIE:
        return marks.tie;
      case LunaLexer.BEND:
        return marks.bend;
      case LunaLexer.OPEN_TIE_AFTER:
        return marks.openTieAfter;
      case LunaLexer.OPEN_TIE_BEFORE:
        return marks.openTieBefore;
      case LunaLexer.ARPEGGIO:
        return marks.arpeggio;
      case LunaLexer.HARMONIC:
        return marks.harmonic;
      case LunaLexer.GLISSANDO:
        return marks.slide;
      case LunaLexer.TRILL_START:
        return marks.trill.start;
      case LunaLexer.TRILL_END:
        return marks.trill.end;
      case LunaLexer.LINE_START:
        return marks.words.start;
      case LunaLexer.LINE_END:
        return marks.words.end;
      case LunaLexer.BEAM_START:
        return marks.beamStart;
      case LunaLexer.BEAM_END:
        return marks.beamEnd;
      case LunaLexer.NO_BEAM:
        return marks.noBeam;
      case LunaLexer.MELISMA_START:
        return marks.melismaStart;
      case LunaLexer.MELISMA_END:
        return marks.melismaEnd;
      case LunaLexer.HAIRPIN_END:
        return marks.hairpinEnd;
      case LunaLexer.PEDAL_DOWN:
        return MarkReader.sameText(marks.pedalsDown, token);
      case LunaLexer.PEDAL_UP:
        return MarkReader.sameText(marks.pedalsUp, token);
      case LunaLexer.DYNAMIC:
        return marks.dynamic;
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
        return marks.hairpin;
      case LunaLexer.FERMATA:
        return marks.fermata;
      case LunaLexer.TREMOLO:
        return marks.tremolo;
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
        return marks.bow;
      case LunaLexer.PLUCK:
        return marks.pluck;
      case LunaLexer.STRING_NUMBER:
        return marks.stringNumber;
      case LunaLexer.FINGER:
      case LunaLexer.THUMB:
      case LunaLexer.OVER:
      case LunaLexer.UNDER:
        // A note may have many of these
        return Optional.empty();
      case LunaLexer.TECHNIQUE:
        return MarkReader.sameText(marks.techniques, token);
      default:
        return MarkReader.sameKind(marks.articulations, token);
    }
  }

  /** The name of this kind of sign, for the error when there are two */
  private static String kind(Token token) {
    switch (token.getType()) {
      case LunaLexer.BEND:
        return "\\bendAfter";
      case LunaLexer.DYNAMIC:
        return "dynamic";
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
        return "\\<, \\>, \\cresc, \\decresc or \\dim";
      case LunaLexer.FERMATA:
        return "fermata";
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
        return "bow stroke";
      case LunaLexer.PLUCK:
        return "\\rightHandFinger";
      case LunaLexer.STRING_NUMBER:
        return "string";
      default:
        return token.getText();
    }
  }

  private static void add(MarkTokenGroup marks, LunaParser.MarkContext mark, Token token) {
    switch (token.getType()) {
      case LunaLexer.TIE:
        marks.tie = Optional.of(token);
        return;
      case LunaLexer.BEND:
        marks.bend = Optional.of(token);
        return;
      case LunaLexer.OPEN_TIE_AFTER:
        marks.openTieAfter = Optional.of(token);
        return;
      case LunaLexer.OPEN_TIE_BEFORE:
        marks.openTieBefore = Optional.of(token);
        return;
      case LunaLexer.ARPEGGIO:
        marks.arpeggio = Optional.of(token);
        return;
      case LunaLexer.HARMONIC:
        marks.harmonic = Optional.of(token);
        return;
      case LunaLexer.GLISSANDO:
        marks.slide = Optional.of(token);
        return;
      case LunaLexer.TRILL_START:
        marks.trill.start = Optional.of(token);
        return;
      case LunaLexer.TRILL_END:
        marks.trill.end = Optional.of(token);
        return;
      case LunaLexer.LINE_START:
        marks.words.start = Optional.of(token);
        marks.wordsWithLine = MarkReader.wordsBefore(mark);
        return;
      case LunaLexer.LINE_END:
        marks.words.end = Optional.of(token);
        return;
      case LunaLexer.BEAM_START:
        marks.beamStart = Optional.of(token);
        return;
      case LunaLexer.BEAM_END:
        marks.beamEnd = Optional.of(token);
        return;
      case LunaLexer.NO_BEAM:
        marks.noBeam = Optional.of(token);
        return;
      case LunaLexer.MELISMA_START:
        marks.melismaStart = Optional.of(token);
        return;
      case LunaLexer.MELISMA_END:
        marks.melismaEnd = Optional.of(token);
        return;
      case LunaLexer.HAIRPIN_END:
        marks.hairpinEnd = Optional.of(token);
        return;
      case LunaLexer.PEDAL_DOWN:
        marks.pedalsDown.add(token);
        return;
      case LunaLexer.PEDAL_UP:
        marks.pedalsUp.add(token);
        return;
      case LunaLexer.DYNAMIC:
        marks.dynamic = Optional.of(token);
        marks.dynamicStart = DynamicStart.before(mark);
        return;
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
        marks.hairpin = Optional.of(token);
        return;
      case LunaLexer.FERMATA:
        marks.fermata = Optional.of(token);
        return;
      case LunaLexer.TREMOLO:
        marks.tremolo = Optional.of(token);
        return;
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
        marks.bow = Optional.of(token);
        return;
      case LunaLexer.FINGER:
      case LunaLexer.THUMB:
        marks.fingers.add(token);
        return;
      case LunaLexer.PLUCK:
        marks.pluck = Optional.of(token);
        return;
      case LunaLexer.STRING_NUMBER:
        marks.stringNumber = Optional.of(token);
        return;
      case LunaLexer.OVER:
        marks.textsOver.add(mark.text());
        return;
      case LunaLexer.UNDER:
        marks.textsUnder.add(mark.text());
        return;
      case LunaLexer.TECHNIQUE:
        marks.techniques.add(token);
        return;
      default:
        marks.articulations.add(token);
        return;
    }
  }

  /** An \after has a length and then one sign: a dynamic, or the start or end of a hairpin */
  static void checkAfter(LunaParser.AfterContext ctx) {
    String example = ", as in \\after 8 \\f c4";
    // Without a note right after it, \after 8 \f is read as if its 8 were one
    if (!Tree.has(ctx.noteLength()) && Tree.has(ctx.sameNote())) {
      throw noNoteAfter(ctx);
    }
    if (!Tree.has(ctx.noteLength())) {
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
    checkAfterSign(ctx.mark(0));
  }

  private static void checkAfterSign(LunaParser.MarkContext mark) {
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

  /**
   * The marks of what has no notes
   *
   * @param isDrawn whether it is an r, which can have the signs for a finger or a foot
   */
  static MarkTokenGroup marksAfterRest(List<LunaParser.MarkContext> marks, boolean isDrawn) {
    for (LunaParser.MarkContext mark : marks) {
      Token sign = MarkReader.sign(mark);
      boolean isOther = isJumpSign(sign) || Tree.has(mark.PLACED_REST());
      isOther |= Tree.has(mark.slurSign());
      if (!isForRests(sign) && !isOther && !(isDrawn && isForPlayer(sign))) {
        throw CompileError.at(mark, "a rest cannot have a " + mark.getText() + ", only a note can");
      }
    }
    return marksAfter(marks, "rest");
  }

  /** What tells the finger or foot for the next notes, such as -5 or \ltoe */
  private static boolean isForPlayer(Token sign) {
    return sign.getType() == LunaLexer.FINGER
        || sign.getType() == LunaLexer.THUMB
        || FOOT_SIGNS.contains(sign.getText());
  }

  /** Players go to one of these or on from there, so it can also be where nothing is played */
  private static boolean isJumpSign(Token mark) {
    return JUMP_SIGNS.contains(mark.getText());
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
      case LunaLexer.BEAM_START:
      case LunaLexer.BEAM_END:
        return true;
      default:
        return false;
    }
  }
}
