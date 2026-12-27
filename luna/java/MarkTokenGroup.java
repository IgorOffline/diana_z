package luna;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import org.antlr.v4.runtime.Token;

/** Where the marks after a note or rest are; null for those it does not have */
final class MarkTokenGroup {
  Token tie;

  /** A \glissando */
  Token slide;

  /** A \laissezVibrer */
  Token openTieAfter;

  /** A \repeatTie */
  Token openTieBefore;

  Token arpeggio;

  Token slurStart;
  Token slurEnd;

  final LineTokenPair phrase = new LineTokenPair();
  final LineTokenPair trill = new LineTokenPair();
  final LineTokenPair words = new LineTokenPair();

  /** The string of the words that start a line */
  Token wordsWithLine;

  Token dynamic;

  /** A \<, \>, \cresc, \decresc or \dim */
  Token hairpin;

  Token hairpinEnd;
  Token fermata;

  /** The : of a :16 */
  Token tremolo;

  /** Those of a beam set by hand: a [ and a ] */
  Token beamStart;

  Token beamEnd;

  /** A \noBeam */
  Token noBeam;

  /** A \downbow, or the one for the other way */
  Token bow;

  /** The R itself, for a rest that has no other place to report a mistake at */
  Token barRest;

  /** Those such as -1, in the order they are written; there may be several */
  final List<Token> fingers = new ArrayList<Token>();

  /** The strings of ^"pizz." and _"dolce", in the order they are written */
  final List<Token> textsOver = new ArrayList<Token>();

  final List<Token> textsUnder = new ArrayList<Token>();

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

  LineTokenPair of(Line line) {
    switch (line) {
      case PHRASE:
        return phrase;
      case TRILL:
        return trill;
      default:
        return words;
    }
  }
}
