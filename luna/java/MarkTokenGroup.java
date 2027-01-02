package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Marking.SlurPoint;
import org.antlr.v4.runtime.Token;

/** Where the marks after a note or rest are; empty for those it does not have */
final class MarkTokenGroup {
  /** The start of the note, chord, rest or skip that they are at */
  Optional<Token> start = Optional.empty();

  Optional<Token> tie = Optional.empty();

  /** Each \tweak of its signs, as an \override */
  final List<Token> tweaks = new ArrayList<Token>();

  /** The ~ of each note in a chord that has one of its own, as in <c~ e>4 */
  final List<Token> noteTies = new ArrayList<Token>();

  /** A \glissando */
  Optional<Token> slide = Optional.empty();

  /** A \bendAfter -4 */
  Optional<Token> bend = Optional.empty();

  /** A \laissezVibrer */
  Optional<Token> openTieAfter = Optional.empty();

  /** A \repeatTie */
  Optional<Token> openTieBefore = Optional.empty();

  /**
   * Whether an unfoldRepeats writes it out: its \repeatTie is for the music with its repeat signs,
   * so that it may have a tie as well
   */
  boolean isUnfolded = false;

  /** Those inside a chord, in the order of the notes they are for */
  final List<Token> noteOpenTiesAfter = new ArrayList<Token>();

  final List<Token> noteOpenTiesBefore = new ArrayList<Token>();

  Optional<Token> arpeggio = Optional.empty();
  Optional<Token> harmonic = Optional.empty();

  /** The ~ after it, or else the first one in its chord; empty without any */
  Optional<Token> anyTie() {
    if (tie.isPresent() || noteTies.isEmpty()) {
      return tie;
    }
    return Optional.of(noteTies.get(0));
  }

  /** Every (, ), \( and \) at it, in the order they are written, those inside a chord last */
  final List<SlurToken> slurs = new ArrayList<SlurToken>();

  final LineTokenPair trill = new LineTokenPair();
  final LineTokenPair words = new LineTokenPair();

  /** The string of the words that start a line */
  Optional<Token> wordsWithLine = Optional.empty();

  Optional<Token> dynamic = Optional.empty();

  /** The \tweak X-offset #-1 in front of the dynamic */
  Optional<Token> dynamicStart = Optional.empty();

  /** A \<, \>, \cresc, \decresc or \dim */
  Optional<Token> hairpin = Optional.empty();

  Optional<Token> hairpinEnd = Optional.empty();

  /** Those of each \after at it, in the order they come */
  final List<MarkTokenGroup> laters = new ArrayList<MarkTokenGroup>();

  Optional<Token> fermata = Optional.empty();

  /** The : of a :16 */
  Optional<Token> tremolo = Optional.empty();

  /** Those of a beam set by hand: a [ and a ] */
  Optional<Token> beamStart = Optional.empty();

  Optional<Token> beamEnd = Optional.empty();

  Optional<Token> noBeam = Optional.empty();

  Optional<Token> melismaStart = Optional.empty();

  Optional<Token> melismaEnd = Optional.empty();

  /** A \downbow, or the one for the other way */
  Optional<Token> bow = Optional.empty();

  /** The R itself, for a rest that has no other place to report a mistake at */
  Optional<Token> barRest = Optional.empty();

  /** The \repeat of a \repeat percent, for a sign that plays its music again */
  Optional<Token> again = Optional.empty();

  /** The \repeat of a \repeat tremolo, for the first of the two notes that it goes between */
  Optional<Token> tremoloRepeat = Optional.empty();

  /** Those such as -1, in the order they are written; there may be several */
  final List<Token> fingers = new ArrayList<Token>();

  /** The \5 for the string that a note is played on; empty without one */
  Optional<Token> stringNumber = Optional.empty();

  /** The \rightHandFinger 1 for the finger that plucks a note; empty without one */
  Optional<Token> pluck = Optional.empty();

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

  /** The side of this sign by the ^ or _ in front of it; empty without one, or without the sign */
  Optional<Boolean> side(Optional<Token> sign) {
    if (!sign.isPresent()) return Optional.empty();
    return Optional.ofNullable(sides.get(sign.get()));
  }

  Optional<Boolean> side(Token sign) {
    return side(Optional.of(sign));
  }

  /** Those such as -. and ->, in the order they are written; empty without any */
  final List<Token> articulations = new ArrayList<Token>();

  /** The one that starts or ends the slur with this label here, if any; below 0 is no label */
  Optional<SlurToken> slur(boolean isStart, boolean isPhrase, int label) {
    for (SlurToken slur : slurs) {
      SlurPoint point = slur.point;
      if (point.isStart == isStart && point.isPhrase == isPhrase && point.label == label) {
        return Optional.of(slur);
      }
    }
    return Optional.empty();
  }

  /** The ( at it when it has just one, and empty otherwise */
  Optional<Token> onlySlurStart() {
    Optional<Token> start = Optional.empty();
    for (SlurToken slur : slurs) {
      if (slur.point.isStart && !slur.point.isPhrase) {
        if (start.isPresent()) {
          return Optional.empty();
        }
        start = Optional.of(slur.token);
      }
    }
    return start;
  }

  /** Whether nothing is written at the event; a skip without signs only takes time */
  boolean isEmpty() {
    List<Optional<Token>> signs =
        Arrays.asList(
            tie,
            slide,
            bend,
            openTieAfter,
            openTieBefore,
            arpeggio,
            harmonic,
            trill.start,
            trill.end,
            words.start,
            words.end,
            dynamic,
            hairpin,
            hairpinEnd,
            fermata,
            tremolo,
            beamStart,
            beamEnd,
            noBeam,
            melismaStart,
            melismaEnd,
            bow,
            again,
            tremoloRepeat,
            stringNumber,
            pluck);
    for (Optional<Token> sign : signs) {
      if (sign.isPresent()) {
        return false;
      }
    }
    return slurs.isEmpty()
        && laters.isEmpty()
        && fingers.isEmpty()
        && textsOver.isEmpty()
        && textsUnder.isEmpty()
        && pedalsDown.isEmpty()
        && pedalsUp.isEmpty()
        && techniques.isEmpty()
        && articulations.isEmpty();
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
