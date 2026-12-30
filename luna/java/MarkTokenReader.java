package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import java.util.Optional;
import luna.Marking.SlurPoint;
import org.antlr.v4.runtime.Token;

/**
 * Reads the marks after a note or rest, as the parser finds them, into a MarkTokenGroup that
 * MarkReader then makes into a MarkGroup
 */
final class MarkTokenReader {

  private MarkTokenReader() {}

  /**
   * The marks in any order, each at most once but for the fingers and the words
   *
   * @param owner what they are after: a note or a rest
   */
  static MarkTokenGroup marksAfter(List<LunaParser.MarkContext> ctx, String owner) {
    MarkTokenGroup marks = new MarkTokenGroup();
    for (LunaParser.MarkContext mark : ctx) {
      if (Tree.has(mark.slurSign())) {
        SlurToken slur = MarkReader.slur(mark.slurSign(), -1);
        SlurPoint point = slur.point;
        if (marks.slur(point.isStart, point.isPhrase, point.label).isPresent()) {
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
      String kind = token.getText();
      Optional<Token> before;
      switch (token.getType()) {
        case LunaLexer.TIE:
          before = marks.tie;
          marks.tie = Optional.of(token);
          break;
        case LunaLexer.BEND:
          before = marks.bend;
          marks.bend = Optional.of(token);
          kind = "\\bendAfter";
          break;
        case LunaLexer.OPEN_TIE_AFTER:
          before = marks.openTieAfter;
          marks.openTieAfter = Optional.of(token);
          break;
        case LunaLexer.OPEN_TIE_BEFORE:
          before = marks.openTieBefore;
          marks.openTieBefore = Optional.of(token);
          break;
        case LunaLexer.ARPEGGIO:
          before = marks.arpeggio;
          marks.arpeggio = Optional.of(token);
          break;
        case LunaLexer.HARMONIC:
          before = marks.harmonic;
          marks.harmonic = Optional.of(token);
          break;
        case LunaLexer.GLISSANDO:
          before = marks.slide;
          marks.slide = Optional.of(token);
          break;
        case LunaLexer.TRILL_START:
          before = marks.trill.start;
          marks.trill.start = Optional.of(token);
          break;
        case LunaLexer.TRILL_END:
          before = marks.trill.end;
          marks.trill.end = Optional.of(token);
          break;
        case LunaLexer.LINE_START:
          before = marks.words.start;
          marks.words.start = Optional.of(token);
          marks.wordsWithLine = Optional.of(MarkReader.wordsBefore(mark, token));
          break;
        case LunaLexer.LINE_END:
          before = marks.words.end;
          marks.words.end = Optional.of(token);
          break;
        case LunaLexer.BEAM_START:
          before = marks.beamStart;
          marks.beamStart = Optional.of(token);
          break;
        case LunaLexer.BEAM_END:
          before = marks.beamEnd;
          marks.beamEnd = Optional.of(token);
          break;
        case LunaLexer.NO_BEAM:
          before = marks.noBeam;
          marks.noBeam = Optional.of(token);
          break;
        case LunaLexer.MELISMA_START:
          before = marks.melismaStart;
          marks.melismaStart = Optional.of(token);
          break;
        case LunaLexer.MELISMA_END:
          before = marks.melismaEnd;
          marks.melismaEnd = Optional.of(token);
          break;
        case LunaLexer.HAIRPIN_END:
          before = marks.hairpinEnd;
          marks.hairpinEnd = Optional.of(token);
          break;
        case LunaLexer.PEDAL_DOWN:
          before = MarkReader.sameText(marks.pedalsDown, token);
          marks.pedalsDown.add(token);
          break;
        case LunaLexer.PEDAL_UP:
          before = MarkReader.sameText(marks.pedalsUp, token);
          marks.pedalsUp.add(token);
          break;
        case LunaLexer.DYNAMIC:
          kind = "dynamic";
          before = marks.dynamic;
          marks.dynamic = Optional.of(token);
          break;
        case LunaLexer.CRESCENDO:
        case LunaLexer.DECRESCENDO:
        case LunaLexer.HAIRPIN_WORD:
          kind = "\\<, \\>, \\cresc, \\decresc or \\dim";
          before = marks.hairpin;
          marks.hairpin = Optional.of(token);
          break;
        case LunaLexer.FERMATA:
          kind = "fermata";
          before = marks.fermata;
          marks.fermata = Optional.of(token);
          break;
        case LunaLexer.TREMOLO:
          before = marks.tremolo;
          marks.tremolo = Optional.of(token);
          break;
        case LunaLexer.DOWN_BOW:
        case LunaLexer.UP_BOW:
          kind = "bow stroke";
          before = marks.bow;
          marks.bow = Optional.of(token);
          break;
        case LunaLexer.FINGER:
        case LunaLexer.THUMB:
          before = Optional.empty();
          marks.fingers.add(token);
          break;
        case LunaLexer.PLUCK:
          kind = "\\rightHandFinger";
          before = marks.pluck;
          marks.pluck = Optional.of(token);
          break;
        case LunaLexer.STRING_NUMBER:
          kind = "string";
          before = marks.stringNumber;
          marks.stringNumber = Optional.of(token);
          break;
        case LunaLexer.OVER:
          before = Optional.empty();
          marks.textsOver.add(mark.text());
          break;
        case LunaLexer.UNDER:
          before = Optional.empty();
          marks.textsUnder.add(mark.text());
          break;
        case LunaLexer.TECHNIQUE:
          before = MarkReader.sameText(marks.techniques, token);
          marks.techniques.add(token);
          break;
        default:
          before = MarkReader.sameKind(marks.articulations, token);
          marks.articulations.add(token);
          break;
      }
      if (before.isPresent()) {
        throw CompileError.at(
            token,
            "a "
                + owner
                + " has at most one "
                + kind
                + (before.get().getText().equals(kind)
                    ? ""
                    : ", and this one has " + before.get().getText() + " already"));
      }
    }
    return marks;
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
      if (!isForRests(MarkReader.sign(mark)) && !Tree.has(mark.PLACED_REST())) {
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
