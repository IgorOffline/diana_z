package luna;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import luna.Marking.SlurPoint;
import org.antlr.v4.runtime.Token;

/** Where the marks after a note or rest are; null for those it does not have */
final class MarkTokenGroup {
  /** The start of the note, chord, rest or skip that they are at, or null */
  Token start;

  Token tie;

  /** The ~ of each note in a chord that has one of its own, as in <c~ e>4 */
  final List<Token> noteTies = new ArrayList<Token>();

  /** A \glissando */
  Token slide;

  /** A \bendAfter -4 */
  Token bend;

  /** A \laissezVibrer */
  Token openTieAfter;

  /** A \repeatTie */
  Token openTieBefore;

  /** Those inside a chord, in the order of the notes they are for */
  final List<Token> noteOpenTiesAfter = new ArrayList<Token>();

  final List<Token> noteOpenTiesBefore = new ArrayList<Token>();

  Token arpeggio;
  Token harmonic;

  /** The ~ after it, or else the first one in its chord; null without any */
  Token anyTie() {
    if (tie != null || noteTies.isEmpty()) {
      return tie;
    }
    return noteTies.get(0);
  }

  /** Every (, ), \( and \) at it, in the order they are written, those inside a chord last */
  final List<SlurToken> slurs = new ArrayList<SlurToken>();

  final LineTokenPair trill = new LineTokenPair();
  final LineTokenPair words = new LineTokenPair();

  /** The string of the words that start a line */
  Token wordsWithLine;

  Token dynamic;

  /** A \<, \>, \cresc, \decresc or \dim */
  Token hairpin;

  Token hairpinEnd;

  /** Those of each \after at it, in the order they come */
  final List<MarkTokenGroup> laters = new ArrayList<MarkTokenGroup>();

  Token fermata;

  /** The : of a :16 */
  Token tremolo;

  /** Those of a beam set by hand: a [ and a ] */
  Token beamStart;

  Token beamEnd;

  Token noBeam;

  Token melismaStart;

  Token melismaEnd;

  /** A \downbow, or the one for the other way */
  Token bow;

  /** The R itself, for a rest that has no other place to report a mistake at */
  Token barRest;

  /** The \repeat of a \repeat percent, for a sign that plays its music again */
  Token again;

  /** The \repeat of a \repeat tremolo, for the first of the two notes that it goes between */
  Token tremoloRepeat;

  /** Those such as -1, in the order they are written; there may be several */
  final List<Token> fingers = new ArrayList<Token>();

  /** The \5 for the string that a note is played on; null without one */
  Token stringNumber;

  /** The \rightHandFinger 1 for the finger that plucks a note; null without one */
  Token pluck;

  /** The words of ^"pizz." and _"dolce", in the order they are written */
  final List<LunaParser.TextContext> textsOver = new ArrayList<LunaParser.TextContext>();

  final List<LunaParser.TextContext> textsUnder = new ArrayList<LunaParser.TextContext>();

  /** Whether these words are italic without a command for it, as in a \new Dynamics */
  boolean areTextsItalic = false;

  /** Those such as \sustainOn and \sostenutoOn, in the order they are written */
  final List<Token> pedalsDown = new ArrayList<Token>();

  /** Those such as \sustainOff and \treCorde */
  final List<Token> pedalsUp = new ArrayList<Token>();

  /** Those such as \trill and \open, in the order they are written */
  final List<Token> techniques = new ArrayList<Token>();

  /** Those of these signs with a ^ or _ in front of them, and whether it is a ^ */
  final Map<Token, Boolean> sides = new HashMap<Token, Boolean>();

  /** Those such as -. and ->, in the order they are written; empty without any */
  final List<Token> articulations = new ArrayList<Token>();

  /** The one that starts or ends the slur with this label here, or null; below 0 is no label */
  SlurToken slur(boolean isStart, boolean isPhrase, int label) {
    for (SlurToken slur : slurs) {
      SlurPoint point = slur.point;
      if (point.isStart == isStart && point.isPhrase == isPhrase && point.label == label) {
        return slur;
      }
    }
    return null;
  }

  /** The ( at it when it has just one, and null otherwise */
  Token onlySlurStart() {
    Token start = null;
    for (SlurToken slur : slurs) {
      if (slur.point.isStart && !slur.point.isPhrase) {
        if (start != null) {
          return null;
        }
        start = slur.token;
      }
    }
    return start;
  }

  LineTokenPair of(Line line) {
    switch (line) {
      case PHRASE:
        throw new IllegalArgumentException("a phrasing slur may have a label: use slur()");
      case TRILL:
        return trill;
      default:
        return words;
    }
  }
}
