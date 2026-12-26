package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Music.BarRest;
import luna.Music.Block;
import luna.Music.ChangeGroup;
import luna.Music.Clef;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Header;
import luna.Music.InstrumentName;
import luna.Music.Interval;
import luna.Music.JumpSign;
import luna.Music.Key;
import luna.Music.Length;
import luna.Music.MarkGroup;
import luna.Music.Note;
import luna.Music.NoteFinger;
import luna.Music.PianoStaff;
import luna.Music.Pitch;
import luna.Music.RehearsalMark;
import luna.Music.Rest;
import luna.Music.Score;
import luna.Music.ShownAccidental;
import luna.Music.SignSide;
import luna.Music.Skip;
import luna.Music.Staff;
import luna.Music.Tempo;
import luna.Music.Time;
import luna.Music.Tuplet;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads music from the parse tree and checks it, without writing any Rust: notes, rests and
 * settings become Music values, and every error is reported here
 *
 * <p>Octaves are absolute: d is D3, d' is D4 and d, is D2
 *
 * <p>c4 8 8 has a c three times: a length alone repeats the note or chord before it
 *
 * <p><c e g>4 is a chord: its notes start and end together; a q after it is the same chord again
 *
 * <p>c4( d e) is a slur over three notes. A slur that never ends, or one that starts before the one
 * before it ends, is an error
 *
 * <p>\repeat unfold 12 { ... } writes its events out 12 times
 *
 * <p>\repeat volta 2 { ... } puts repeat signs around its events, which are played twice. All
 * staves of a score have the same ones. Another one may be inside, which is then played as often in
 * each pass
 *
 * <p>\repeat volta 2 { c1 } \alternative { { d1 } { e1 } } ends in d the first time and in e the
 * second one. The endings start with a bar, and a first one may stop before the end of its last bar
 *
 * <p>A bar check | must fall at the start of a bar of the \time that holds there, 4/4 when none is
 * given
 *
 * <p>\tuplet 3/2 { c8 d e } is a triplet: three notes in the time of two. It must fill three equal
 * parts and stay within one bar; \tuplet 5/4 has five notes in the time of four, and so on. \tuplet
 * 3/2 4 { c8 d e f g a } is two triplets, as a new one starts every quarter. A tuplet may have
 * others inside, but those have none
 *
 * <p><< { c'4 d' } \\\\ { e4 f } >> has two voices on one staff, which play at the same time: the
 * first one has its stems up, and the second one down. So far they have only notes, chords, rests,
 * ties and bar checks
 *
 * <p>\grace d8 c4 plays d just before c, which stays on its beat. The grace note takes no time of
 * its own in the bar. \afterGrace c2 { d16 e } plays d and e at the end of c, before what follows;
 * a slur may start or end at those
 *
 * <p>\partial 4 starts the music with a pickup, a quarter before the first bar; later in the music
 * the bar that it is in ends a quarter after it. A \time or \partial in one staff holds for every
 * staff of its score
 *
 * <p>\numericTimeSignature writes 4/4 and 2/2 as numbers from there on, and \defaultTimeSignature
 * with a C again
 *
 * <p>\time 3/4 between two notes starts another time there, which must be the start of a bar
 *
 * <p>\tempo 4 = 90 plays what follows it at 90 quarters a minute, in every staff of its score
 *
 * <p>\tempo "Allegro" 4 = 120 has words too, and \tempo "Allegro" only words, which are drawn and
 * change nothing else
 *
 * <p>\mark \default is a rehearsal mark at the start of what follows it, for all staves: the next
 * of A, B, C and so on, without an I. \mark 5 is an E, from which later ones count on, and \mark
 * "Solo" has words of its own, which do not count
 *
 * <p>\segnoMark \default and \codaMark \default are signs over a barline, counted for all staves
 * too, and \textEndMark "D.S. al Coda" is words that end at it; the music is played without the
 * jumps. \textMark "Trio" is words that start at a barline or a note
 *
 * <p>c4^"pizz." has words over it, and c4_"dolce" or c4-"dolce" under it; they are only drawn
 *
 * <p>c4^. has its dot over it and c4_\fermata the sign under it, wherever they would be otherwise
 *
 * <p>\key g \major between two notes changes the key of its own staff from there on, and \clef
 * treble its clef; \clef "treble_8" is one whose notes are an octave lower, and \key d \dorian is
 * in one of the church modes
 *
 * <p>\change Staff = "left" writes the notes after it on the staff \new Staff = "left" { ... } of
 * the same score, where the music for them is s4, for example
 *
 * <p>A missing length repeats the one before it, so the first note or rest of every staff and music
 * block needs one; then its rhythm never depends on the staff or block before it
 *
 * <p>d4. and d4.. are dotted, d2~ d4 is tied (the same pitch must follow), and \relative { ... }
 * puts each note in the octave nearest the note before it
 *
 * <p>c4\sustainOn d e\sustainOff has the pedal of a piano down until the e, so c and d ring on.
 * \sostenutoOn and \sostenutoOff are its middle pedal, and the left one goes up at a \treCorde
 *
 * <p>cis!4 has its sharp in any case, and cis?4 has it in parentheses; the notes that a q or a
 * length alone repeats do not
 *
 * <p>\fixed c' { c4 e } counts the ' and , marks from the octave of c', so it is C4 and E4
 *
 * <p>\transpose c d { ... } moves the notes and keys in it as far as d is from c. One inside
 * another adds to it
 *
 * <p>The notes in a \relative, \fixed or \transpose do not count for a \relative around it, which
 * goes on from its own last note
 */
public class MusicReader {

  private static final int OCTAVE_WITHOUT_MARKS = 3;
  private static final int MAX_PASSES = 9999;
  private static final int MAX_VOICES = 4;
  private static final String WORDS_LINE_EXAMPLE =
      "\\tweak bound-details.left.text \"rit.\" \\startTextSpan";
  private static final int MAX_FACTOR = 9999;
  private static final int MAX_BEATS = 64;
  private static final int MAX_DOTS = 2;
  private static final int MAX_FINGER = 5;

  /** The highest number that a \mark, \segnoMark or \codaMark may have */
  private static final int MAX_MARK = 999;

  /** The fewest beats a minute that any \tempo may have */
  private static final int MIN_PER_MINUTE = 20;

  /**
   * A short beat needs more of them, so that the music still fits in a MIDI file, which holds no
   * tempo slower than about 3.6 quarters a minute
   */
  private static final int MIN_QUARTERS_PER_MINUTE = 4;

  private static final int MAX_PER_MINUTE = 999;

  /** A note has at most this many sharps or flats */
  private static final int MAX_SHARPS = 2;

  /**
   * \relative without a start pitch starts from f (F3), so its first note means what it does in
   * absolute octaves
   */
  private static final Pitch RELATIVE_DEFAULT_START =
      new Pitch("F", "Natural", OCTAVE_WITHOUT_MARKS);

  /** The shortest note there is, without dots */
  private static final int TICKS_PER_128TH = 630;

  private static final int TICKS_PER_QUARTER = 20160;
  private static final int TICKS_PER_WHOLE = 80640;

  /** In whole notes, with everything that is repeated; the ticks of more would not fit in an int */
  private static final int MAX_WHOLES = 20000;

  /** How many notes a tuplet may have: those that a 64th can be divided by, but for some dots */
  private static final List<Integer> TUPLETS =
      Arrays.asList(2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 14, 15, 16);

  /** What a time signature may count */
  private static final List<String> BEATS = Arrays.asList("1", "2", "4", "8", "16", "32", "64");

  /** The numbers after a : */
  private static final List<String> TREMOLOS = Arrays.asList("8", "16", "32", "64");

  /** And in the time of how many */
  private static final int MAX_NORMAL = 16;

  /** What words may have besides letters, all of it in the fonts they are drawn with */
  private static final String PUNCTUATION =
      "\u2013\u2014\u2018\u2019\u201a\u201c\u201d\u201e\u2026";

  private static final String TRIPLET = "3/2";

  /** What \clef may have after it, and the constants of the diana_music Clef */
  private static final Map<String, String> CLEFS = new HashMap<String, String>();

  /** What may be after such a name, all of it between quotes, and how many octaves higher it is */
  private static final Map<String, Integer> CLEF_NUMBERS = new HashMap<String, Integer>();

  /** What \key may have after its tonic, and the diana_music Mode; two modes have two names */
  private static final Map<String, String> MODES = new HashMap<String, String>();

  static {
    CLEFS.put("treble", "TREBLE");
    CLEFS.put("violin", "TREBLE");
    CLEFS.put("G", "TREBLE");
    CLEFS.put("G2", "TREBLE");
    CLEFS.put("french", "FRENCH");
    CLEFS.put("soprano", "SOPRANO");
    CLEFS.put("mezzosoprano", "MEZZO_SOPRANO");
    CLEFS.put("alto", "ALTO");
    CLEFS.put("C", "ALTO");
    CLEFS.put("tenor", "TENOR");
    CLEFS.put("baritone", "BARITONE");
    CLEFS.put("varbaritone", "F_BARITONE");
    CLEFS.put("bass", "BASS");
    CLEFS.put("F", "BASS");
    CLEFS.put("subbass", "SUBBASS");

    CLEF_NUMBERS.put("_8", -1);
    CLEF_NUMBERS.put("^8", 1);
    CLEF_NUMBERS.put("_15", -2);
    CLEF_NUMBERS.put("^15", 2);

    MODES.put("\\major", "Major");
    MODES.put("\\ionian", "Major");
    MODES.put("\\minor", "Minor");
    MODES.put("\\aeolian", "Minor");
    MODES.put("\\dorian", "Dorian");
    MODES.put("\\phrygian", "Phrygian");
    MODES.put("\\lydian", "Lydian");
    MODES.put("\\mixolydian", "Mixolydian");
    MODES.put("\\locrian", "Locrian");
  }

  /** Defaults for a staff that does not say otherwise */
  private static final Clef DEFAULT_CLEF = new Clef("TREBLE", 0);

  private static final Key DEFAULT_KEY = new Key("C", "Natural", "Major");
  private static final Time DEFAULT_TIME = new Time(4, "4");

  /** What goes on from one note to another one, like a slur, but is no slur */
  private enum Line {
    PHRASE,
    TRILL,
    WORDS;

    String end() {
      switch (this) {
        case PHRASE:
          return "\\)";
        case TRILL:
          return "\\stopTrillSpan";
        default:
          return "\\stopTextSpan";
      }
    }

    String start() {
      switch (this) {
        case PHRASE:
          return "\\(";
        case TRILL:
          return "\\startTrillSpan";
        default:
          return "\\startTextSpan";
      }
    }
  }

  /** Where one of these starts and where one ends, at one note; null when none does */
  private static class LineTokenPair {
    Token start;
    Token end;
  }

  /** Where the marks after a note or rest are; null for those it does not have */
  private static class MarkTokenGroup {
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

  /**
   * One written-out event, or something between events: a bar check, \tempo, \key, \clef, \time,
   * grace notes, the small notes of an \afterGrace, or the start or end of several voices, of a
   * \repeat volta or of one of its endings
   */
  private static class Item {
    /** Null for anything that is between events */
    final Event event;

    /** A chord like <c e>4, or a q */
    private boolean isChord;

    /** The q, or the length alone, that repeats what was before it; null for anything else */
    private Token repeat;

    /** Verified once the music is known; null for anything else */
    private Token barCheck;

    /** Null for anything but an \ottava */
    private LunaParser.OttavaContext ottava;

    /** Null for anything but a \numericTimeSignature or \defaultTimeSignature */
    private LunaParser.TimeStyleContext timeStyle;

    /** Null for anything but a \cadenzaOn or \cadenzaOff */
    private Token cadenza;

    /** Null for anything but a \partial */
    private LunaParser.PickupContext pickup;

    /** Null for anything but a \break or \pageBreak */
    private Token lineBreak;

    /** Null for anything but a \breathe or \caesura */
    private Token breath;

    /** Null for anything but a \bar */
    private LunaParser.BarlineContext barline;

    /** Null for anything but a \tempo */
    private TempoMark tempo;

    /** Null for anything but a \mark */
    private LunaParser.RehearsalMarkContext rehearsalMark;

    /** Null for anything but a \segnoMark or \codaMark */
    private LunaParser.JumpSignContext jumpSign;

    /** Null for anything but a \textMark */
    private LunaParser.StartWordsContext startWords;

    /** Null for anything but a \textEndMark */
    private LunaParser.EndWordsContext endWords;

    /** Null for anything but a \key */
    private KeyMark key;

    /** Null for anything but a \clef */
    private LunaParser.ClefContext clef;

    /** A \stemUp, \slurDown, \tieNeutral or the like; null for anything else */
    private Token direction;

    /** Null for anything but a \change Staff */
    private LunaParser.StaffChangeContext staffChange;

    /** Null for anything but a \time */
    private LunaParser.TimeSignatureContext time;

    /** Null for anything but grace notes */
    private GraceMark grace;

    /** Null for anything but the small notes of an \afterGrace, which are at the event before */
    private Grace afterGrace;

    /** Those small notes as they were read, for their slurs; null for anything else */
    private List<Item> smallNotes;

    /** The voices after the first one, where that one starts; empty for anything else */
    private List<List<Item>> otherVoices = new ArrayList<List<Item>>();

    /** Where several voices start, or where they end */
    private boolean isVoicesEdge;

    /** Whether the same voices go on on the other side of that edge, which is at a repeat sign */
    private boolean isCut;

    /** Where voices start: the others from there to the end of the last part of them, to check */
    private List<List<Item>> wholeVoices = new ArrayList<List<Item>>();

    /** Whether a \stemUp, for example, is only there because it was before a repeat sign */
    private boolean goesOn;

    /** The \repeat volta that starts here, or null */
    private LunaParser.RepeatContext repeatStart;

    /** The \repeat volta that ends here, or null */
    private LunaParser.RepeatContext repeatEnd;

    /** The ending that starts here, and the \alternative it is in, or null */
    private Ending endingStart;

    private LunaParser.EndingsContext endings;

    /** An ending ends here */
    private boolean isEndingEnd;

    /** Null for anything that is between events */
    final MarkTokenGroup marks;

    /** The \tuplet that this note or rest is in, the outer one of two, or null */
    final Token tuplet;

    private Item(Event event, MarkTokenGroup marks, Token tuplet) {
      this.event = event;
      this.marks = marks;
      this.tuplet = tuplet;
    }

    static Item event(Event event, MarkTokenGroup marks) {
      return new Item(event, marks, null);
    }

    static Item barCheck(Token bar) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.barCheck = bar;
      return item;
    }

    static Item ottava(LunaParser.OttavaContext ottava) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.ottava = ottava;
      return item;
    }

    static Item pickup(LunaParser.PickupContext pickup) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.pickup = pickup;
      return item;
    }

    static Item timeStyle(LunaParser.TimeStyleContext timeStyle) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.timeStyle = timeStyle;
      return item;
    }

    static Item cadenza(Token cadenza) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.cadenza = cadenza;
      return item;
    }

    static Item lineBreak(Token lineBreak) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.lineBreak = lineBreak;
      return item;
    }

    static Item breath(Token breath) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.breath = breath;
      return item;
    }

    static Item barline(LunaParser.BarlineContext barline) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.barline = barline;
      return item;
    }

    static Item tempo(TempoMark tempo) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.tempo = tempo;
      return item;
    }

    static Item rehearsalMark(LunaParser.RehearsalMarkContext rehearsalMark) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.rehearsalMark = rehearsalMark;
      return item;
    }

    static Item jumpSign(LunaParser.JumpSignContext jumpSign) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.jumpSign = jumpSign;
      return item;
    }

    static Item startWords(LunaParser.StartWordsContext startWords) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.startWords = startWords;
      return item;
    }

    static Item endWords(LunaParser.EndWordsContext endWords) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.endWords = endWords;
      return item;
    }

    static Item key(KeyMark key) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.key = key;
      return item;
    }

    static Item clef(LunaParser.ClefContext clef) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.clef = clef;
      return item;
    }

    static Item direction(Token direction) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.direction = direction;
      return item;
    }

    /** The same \stemUp or \change again, as it also holds for this part of its voice */
    Item goingOn() {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.direction = direction;
      item.staffChange = staffChange;
      item.goesOn = true;
      return item;
    }

    /** Whether several voices start or end here, and not only a part of them */
    boolean isOuterEdge() {
      return isVoicesEdge && !isCut;
    }

    /** Whether a repeat or an ending of one starts or ends here */
    boolean isRepeat() {
      return repeatStart != null || repeatEnd != null || endingStart != null || isEndingEnd;
    }

    boolean startsCadenza() {
      return cadenza != null && cadenza.getText().endsWith("On");
    }

    boolean endsCadenza() {
      return cadenza != null && !startsCadenza();
    }

    /** Whether it belongs to the note or rest before it, or to the barline after that one */
    boolean isAfterNote() {
      boolean isAtBarline = barCheck != null || barline != null || lineBreak != null;
      boolean isAtNote = afterGrace != null || breath != null || endsCadenza();
      return isAtBarline || isAtNote || jumpSign != null || endWords != null;
    }

    static Item staffChange(LunaParser.StaffChangeContext staffChange) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.staffChange = staffChange;
      return item;
    }

    static Item time(LunaParser.TimeSignatureContext time) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.time = time;
      return item;
    }

    static Item grace(GraceMark grace) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.grace = grace;
      return item;
    }

    static Item afterGrace(Grace afterGrace, List<Item> smallNotes) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.afterGrace = afterGrace;
      item.smallNotes = smallNotes;
      return item;
    }

    static Item voicesStart(List<List<Item>> otherVoices) {
      Item item = voicesEnd();
      item.otherVoices = otherVoices;
      return item;
    }

    static Item voicesEnd() {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.isVoicesEdge = true;
      return item;
    }

    static Item repeatStart(LunaParser.RepeatContext repeat) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.repeatStart = repeat;
      return item;
    }

    static Item repeatEnd(LunaParser.RepeatContext repeat) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.repeatEnd = repeat;
      return item;
    }

    static Item endingStart(LunaParser.EndingsContext endings, Ending ending) {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.endings = endings;
      item.endingStart = ending;
      return item;
    }

    static Item endingEnd() {
      Item item = new Item(null, new MarkTokenGroup(), null);
      item.isEndingEnd = true;
      return item;
    }

    Item inTuplet(Token token, Tuplet tuplet) {
      return new Item(event.withLength(event.length.inTuplet(tuplet)), marks, token);
    }

    int ticks() {
      return event == null ? 0 : event.ticks();
    }

    /** One for a note, more for a chord, and none for anything else */
    List<Pitch> pitches() {
      return event instanceof Note ? ((Note) event).pitches : new ArrayList<Pitch>();
    }
  }

  /** A \tempo and where it is written */
  private static class TempoMark {
    final Tempo tempo;
    final Token start;

    TempoMark(Tempo tempo, Token start) {
      this.tempo = tempo;
      this.start = start;
    }
  }

  /** The rehearsal mark at one tick, for all staves */
  private static class SharedMark {
    final RehearsalMark mark;

    /** Where it is written first */
    final Token start;

    /** How many times it is written */
    int count = 1;

    /** Whether grace notes come after it, in any staff */
    boolean isBeforeGrace = false;

    SharedMark(RehearsalMark mark, Token start) {
      this.mark = mark;
      this.start = start;
    }
  }

  /** The segno or coda at one tick, for all staves */
  private static class SharedSign {
    final JumpSign sign;

    /** Where it is written first */
    final Token start;

    /** How many times it is written */
    int count = 1;

    /** Whether grace notes come after it, in any staff */
    boolean isBeforeGrace = false;

    SharedSign(JumpSign sign, Token start) {
      this.sign = sign;
      this.start = start;
    }
  }

  /** A \key and where it is written */
  private static class KeyMark {
    /** After any \transpose around it */
    final Key key;

    final LunaParser.KeySignatureContext ctx;

    KeyMark(Key key, LunaParser.KeySignatureContext ctx) {
      this.key = key;
      this.ctx = ctx;
    }
  }

  /** Grace notes and where they are written */
  private static class GraceMark {
    final Grace grace;
    final Token start;

    /** The ( after the first of them, or null */
    final Token slurStart;

    GraceMark(Grace grace, Token start, Token slurStart) {
      this.grace = grace;
      this.start = start;
      this.slurStart = slurStart;
    }
  }

  /** From a \cadenzaOn to its \cadenzaOff, in ticks after the start of the music */
  private static class Cadenza {
    final Token token;
    final int start;

    /** BarCounter.OPEN_END when it goes on until the music ends */
    int end = BarCounter.OPEN_END;

    Cadenza(Token token, int start) {
      this.token = token;
      this.start = start;
    }
  }

  /** Where a \repeat volta is, in ticks after the start of the music */
  private static class Volta {
    final LunaParser.RepeatContext ctx;
    final int start;
    int end;

    /** Where each of its endings starts */
    final List<Integer> endings = new ArrayList<Integer>();

    Volta(LunaParser.RepeatContext ctx, int start) {
      this.ctx = ctx;
      this.start = start;
    }

    /** Where the last ending starts, after which nothing is repeated; the end when it has none */
    int lastPart() {
      return endings.isEmpty() ? end : endings.get(endings.size() - 1);
    }

    boolean isSame(Volta other) {
      return start == other.start
          && end == other.end
          && passes(ctx) == passes(other.ctx)
          && endings.equals(other.endings);
    }
  }

  /**
   * Where the stems, slurs, ties and so on of a voice are, by the last \stemUp or the like in it;
   * null for those that go by the music, as before any of these or after a \stemNeutral
   */
  private static class HandDirection {
    private Token stem;
    private Token slur;
    private Token tie;
    private Token phrase;
    private Token words;

    /** The \stemUp and so on, and the \slurUp, since the last note or rest; null without one */
    private Token newStem;

    private Token newSlur;

    private final boolean isInVoices;

    HandDirection(boolean isInVoices) {
      this.isInVoices = isInVoices;
    }

    /**
     * @param goesOn whether it only repeats one from before a repeat sign, so it is no new one
     *     since the last note or rest
     */
    void change(Token direction, boolean goesOn) {
      String name = direction.getText();
      boolean isNeutral = name.endsWith("Neutral");
      if (isNeutral && isInVoices) {
        String kind = name.substring(0, name.length() - "Neutral".length());
        throw CompileError.at(
            direction,
            "a "
                + name
                + " in one of several voices is not supported yet: write "
                + kind
                + "Up or "
                + kind
                + "Down");
      }
      Token side = isNeutral ? null : direction;
      if (name.startsWith("\\stem")) {
        stem = side;
        newStem = goesOn ? null : direction;
      } else if (name.startsWith("\\slur")) {
        slur = side;
        newSlur = goesOn ? null : side;
      } else if (name.startsWith("\\phrasingSlur")) {
        phrase = side;
      } else if (name.startsWith("\\textSpanner")) {
        words = side;
      } else {
        tie = side;
      }
    }

    /**
     * Grace notes have directions of their own, except for what is right before them; their stems
     * go up anyway, and their slurs are below
     */
    void checkBefore(GraceMark grace) {
      if (newStem != null && !newStem.getText().endsWith("Up")) {
        throw notBeforeGrace(newStem, "stems");
      }
      boolean hasOwnSlur = grace.grace.isSlurred && grace.slurStart == null;
      if (hasOwnSlur && newSlur != null && isUp(newSlur)) {
        throw notBeforeGrace(newSlur, "slur");
      }
    }

    private static CompileError notBeforeGrace(Token direction, String what) {
      return CompileError.at(
          direction,
          "write this "
              + direction.getText()
              + " after the grace notes: before them it is for their "
              + what
              + " too, which is not supported yet");
    }

    /** Adds the sides of the stem, slur and so on that this event has */
    void addTo(Event event, List<SignSide> sides) {
      newStem = null;
      newSlur = null;
      // A rest has a place for a stem in a beam, which counts when the beam chooses its side
      boolean isRestInBeam = event instanceof Rest && isShort(event);
      if (stem != null && (event instanceof Note || isRestInBeam)) {
        sides.add(new SignSide("Stem", isUp(stem)));
      }
      // A ^( or _( has its side already
      if (slur != null && event.marks.startsSlur && !hasSide(event.marks.sides, "Slur")) {
        sides.add(new SignSide("Slur", isUp(slur)));
      }
      if (phrase != null && event.marks.startsPhrase && !hasSide(event.marks.sides, "Phrase")) {
        sides.add(new SignSide("Phrase", isUp(phrase)));
      }
      boolean hasWords = event.marks.wordsWithLine != null;
      if (words != null && hasWords && !hasSide(event.marks.sides, "WordsLine")) {
        sides.add(new SignSide("WordsLine", isUp(words)));
      }
      // One without a ~ may still be cut into tied pieces, at a barline
      if (tie != null && event instanceof Note) {
        sides.add(new SignSide("Tie", isUp(tie)));
      }
    }

    private static boolean isUp(Token direction) {
      return direction.getText().endsWith("Up");
    }

    private static boolean hasSide(List<SignSide> sides, String sign) {
      for (SignSide side : sides) {
        if (side.sign.equals(sign)) {
          return true;
        }
      }
      return false;
    }
  }

  /** One of several voices, which is cut where a repeat sign comes */
  private static class CutVoice {
    private final List<Item> items;

    /** The first of the items that is not taken yet, and when it starts, in ticks */
    private int next = 0;

    private int position = 0;

    /** The last \change and the last \stemUp, \slurDown and so on of each kind so far */
    private final Map<String, Item> goingOn = new TreeMap<String, Item>();

    CutVoice(List<Item> items) {
      this.items = items;
    }

    /** All that is left */
    List<Item> takeRest() {
      List<Item> part = goingOn();
      part.addAll(items.subList(next, items.size()));
      return part;
    }

    /** What is until this tick, where this \repeat or \alternative has a repeat sign */
    List<Item> take(int end, ParserRuleContext repeat) {
      List<Item> part = goingOn();
      while (position < end) {
        if (position + items.get(next).ticks() > end) {
          cutRest(end - position, repeat);
        }
        Item item = items.get(next);
        if (item.direction != null) {
          goingOn.put(item.direction.getText().replaceAll("(Up|Down|Neutral)$", ""), item);
        } else if (item.staffChange != null) {
          goingOn.put("\\change", item);
        }
        part.add(item);
        position += item.ticks();
        next++;
      }
      Item last = part.get(part.size() - 1);
      if (last.tuplet != null && !last.event.length.tuplet.isLast) {
        throw goesOn(repeat);
      }
      // What belongs to the last note goes with it, and the rest is for the next part
      int i = next;
      while (i < items.size() && items.get(i).event == null) {
        if (items.get(i).isAfterNote()) {
          part.add(items.remove(i));
        } else {
          i++;
        }
      }
      return part;
    }

    private List<Item> goingOn() {
      List<Item> again = new ArrayList<Item>();
      for (Item item : goingOn.values()) {
        again.add(item.goingOn());
      }
      return again;
    }

    /** Cuts the next R or s after so many ticks; nothing else can be cut */
    private void cutRest(int ticks, ParserRuleContext repeat) {
      Item item = items.remove(next);
      int left = item.ticks() - ticks;
      MarkTokenGroup tokens = new MarkTokenGroup();
      if (item.event instanceof BarRest) {
        tokens.barRest = item.marks.barRest;
        items.add(next, Item.event(new BarRest(left, null, new MarkGroup()), tokens));
        items.add(next, Item.event(new BarRest(ticks, null, item.event.marks), item.marks));
        return;
      }
      boolean canBeWritten = ticks % TICKS_PER_128TH == 0 && item.tuplet == null;
      if (!(item.event instanceof Skip) || !canBeWritten) {
        throw goesOn(repeat);
      }
      List<Length> lengths = lengths(ticks, null);
      lengths.addAll(lengths(left, null));
      for (int i = 0; i < lengths.size(); i++) {
        MarkGroup marks = i == 0 ? item.event.marks : new MarkGroup();
        items.add(
            next + i, Item.event(new Skip(lengths.get(i), marks), i == 0 ? item.marks : tokens));
      }
    }

    private static CompileError goesOn(ParserRuleContext repeat) {
      return CompileError.at(
          repeat,
          "a note, rest or tuplet of another voice goes on over a repeat sign of this "
              + repeat.start.getText()
              + ": it must end there");
    }
  }

  /** What the settings of one staff say; null for what they do not say */
  private static class StaffSetup {
    LunaParser.ClefContext clef;
    KeyMark key;
    LunaParser.TimeSignatureContext time;
    LunaParser.PickupContext pickup;

    /** Its place in the score, from 0 */
    int index = 0;

    /** The places of all staves that have a name; none in a music block */
    Map<String, Integer> places = new HashMap<String, Integer>();
  }

  /**
   * A note or rest without a length repeats the previous one, dots included; null at the start of a
   * staff or music block, until a length is written
   */
  private String duration = null;

  private int dots = 0;

  /** Whether the previous length had a * after it, which is not repeated */
  private boolean isMultiplied = false;

  /** What a q repeats: the pitches of the last chord, or null when the staff has had none yet */
  private List<Pitch> lastChord = null;

  /** What a length alone repeats: the pitches of the last note or chord, or null as above */
  private List<Pitch> lastNotes = null;

  /** The words of the last \tempo that has only words, or null */
  private Token lastTempoWords = null;

  /** Inside \relative: the {@link Pitch#steps} of the note before, as it is written, else null */
  private Integer previous = null;

  /** The octave of a note without ' or , marks; \relative does not use it */
  private int octaveWithoutMarks = OCTAVE_WITHOUT_MARKS;

  /** How far every \transpose around the music moves it, all together */
  private Interval transposed = Interval.NONE;

  /** How many \tuplet are around the music that is read */
  private int tupletsAround = 0;

  private boolean isInGrace = false;

  /** Whether these grace notes are those of an \afterGrace */
  private boolean isInAfterGrace = false;

  /** Every \tempo so far by the tick it starts at, as those of all staves must agree */
  private final Map<Integer, TempoMark> tempos = new HashMap<Integer, TempoMark>();

  /** Every \mark so far by the tick it is at, in order, as all staves count them together */
  private final TreeMap<Integer, SharedMark> rehearsalMarks = new TreeMap<Integer, SharedMark>();

  /** The same with every \segnoMark and \codaMark */
  private final TreeMap<Integer, SharedSign> jumpSigns = new TreeMap<Integer, SharedSign>();

  /** Every \textMark so far by the tick it is at */
  private final Map<Integer, Token> startWords = new HashMap<Integer, Token>();

  /** The same with every \textEndMark */
  private final Map<Integer, Token> endWords = new HashMap<Integer, Token>();

  /** Every music block of the file by its name, for the places that use it, such as \melody */
  private final Map<String, LunaParser.MusicContext> music;

  public MusicReader(Map<String, LunaParser.MusicContext> music) {
    this.music = music;
  }

  /** music name { d4 e fis } */
  public Block block(LunaParser.MusicContext ctx) {
    List<Item> items = items(ctx.event());
    checkTotal(items, ctx.name);
    StaffSetup settings = new StaffSetup();
    findPickup(items, settings);
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    addTimes(items, times);
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    addEndings(items, endings);
    List<List<Item>> music = new ArrayList<List<Item>>();
    music.add(items);
    checkBarlines(music);
    List<StaffSetup> all = new ArrayList<StaffSetup>();
    all.add(settings);
    Length pickup = sharedPickup(all, firstTime(times));
    BarCounter bars = bars(times, endings, sharedCadenzas(music), partials(music), pickup);
    List<Event> events = events(items, bars, settings);
    checkTemposBeforeRepeats(items);
    numberMarks();
    numberSigns();
    return new Block(ctx.name.getText(), events);
  }

  /**
   * Adds a \partial before all notes and rests to the settings; every other one needs a note or
   * rest after it, and there is only one at a time
   */
  private static void findPickup(List<Item> items, StaffSetup settings) {
    boolean isAtStart = true;
    LunaParser.PickupContext last = settings.pickup;
    for (Item item : items) {
      if (item.event != null) {
        isAtStart = false;
        last = null;
      }
      if (item.pickup == null) {
        continue;
      }
      if (last != null) {
        throw CompileError.at(
            item.pickup,
            "\\partial given twice in one staff, first on line " + last.start.getLine());
      }
      last = item.pickup;
      if (isAtStart) {
        settings.pickup = item.pickup;
      }
    }
    if (last != null && !isAtStart) {
      throw nothingFollows(last);
    }
  }

  /**
   * Every \partial after the start of the music, by how many ticks after it is; all staves share
   * them
   */
  private static TreeMap<Integer, LunaParser.PickupContext> partials(List<List<Item>> music) {
    TreeMap<Integer, LunaParser.PickupContext> partials =
        new TreeMap<Integer, LunaParser.PickupContext>();
    for (List<Item> staff : music) {
      int position = 0;
      for (Item item : staff) {
        position += item.ticks();
        if (item.pickup == null || position == 0) {
          continue;
        }
        LunaParser.PickupContext other = partials.get(position);
        if (other != null && ticks(other) != ticks(item.pickup)) {
          throw anotherPartial(item.pickup);
        }
        partials.put(position, item.pickup);
      }
    }
    return partials;
  }

  private static int ticks(LunaParser.PickupContext partial) {
    return written(partial.length()).ticks();
  }

  private static CompileError anotherPartial(LunaParser.PickupContext partial) {
    return CompileError.at(
        partial, "another staff has another \\partial: all staves of a score share one");
  }

  private static void checkShorterThanBar(LunaParser.PickupContext partial, Time time) {
    if (ticks(partial) >= time.barTicks()) {
      throw CompileError.at(
          partial, "a \\partial must be shorter than a bar, which is " + time + " here");
    }
  }

  /** Its ticks are counted in an int, here and when it is played */
  private static void checkTotal(List<Item> items, Token start) {
    long played = 0;
    // What is played before each repeat that is open here
    List<Long> before = new ArrayList<Long>();
    for (Item item : items) {
      played += item.ticks();
      if (item.repeatStart != null) {
        before.add(played);
        played = 0;
      } else if (item.repeatEnd != null) {
        played = before.remove(before.size() - 1) + played * passes(item.repeatEnd);
      }
      if (played > (long) MAX_WHOLES * TICKS_PER_WHOLE) {
        throw CompileError.at(
            start,
            "this music is too long: it may last " + MAX_WHOLES + " whole notes, with repeats");
      }
    }
  }

  /**
   * score name << \new Staff { ... } ... >>: every \time and the pickup are looked for in all of
   * the staves first, as they hold for the staves before them too
   */
  public Score score(LunaParser.ScoreContext ctx) {
    List<LunaParser.StaffContext> written = new ArrayList<LunaParser.StaffContext>();
    List<PianoStaff> pianos = new ArrayList<PianoStaff>();
    for (LunaParser.ScorePartContext part : ctx.scorePart()) {
      if (part.staff() != null) {
        written.add(part.staff());
      } else {
        int first = written.size();
        written.addAll(part.pianoStaff().staff());
        InstrumentName name = instrumentName(part.pianoStaff().with());
        pianos.add(new PianoStaff(first, written.size() - 1, name));
      }
    }
    List<StaffSetup> settings = new ArrayList<StaffSetup>();
    for (LunaParser.StaffContext staff : written) {
      settings.add(settings(staff));
    }
    nameStaves(written, settings);
    TreeMap<Integer, LunaParser.TimeSignatureContext> times =
        new TreeMap<Integer, LunaParser.TimeSignatureContext>();
    if (sharedTime(settings) != null) {
      times.put(0, sharedTime(settings));
    }
    TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
    List<List<Item>> music = new ArrayList<List<Item>>();
    for (int i = 0; i < written.size(); i++) {
      List<Item> items = items(written.get(i));
      checkTotal(items, written.get(i).start);
      findPickup(items, settings.get(i));
      addTimes(items, times);
      addEndings(items, endings);
      music.add(items);
    }
    checkSameRepeats(music);
    checkTimesOfEndings(music, times);
    checkBarlines(music);
    Length pickup = sharedPickup(settings, firstTime(times));
    BarCounter bars = bars(times, endings, sharedCadenzas(music), partials(music), pickup);
    List<Staff> staves = new ArrayList<Staff>();
    for (int i = 0; i < settings.size(); i++) {
      StaffSetup staff = settings.get(i);
      Clef clef = staff.clef == null ? DEFAULT_CLEF : clef(staff.clef);
      Key key = staff.key == null ? DEFAULT_KEY : staff.key.key;
      List<Event> events = events(music.get(i), bars, staff);
      InstrumentName name = instrumentName(written.get(i).with());
      staves.add(new Staff(name, clef, key, firstTime(times), pickup, events));
    }
    for (List<Item> items : music) {
      checkTemposBeforeRepeats(items);
    }
    numberMarks();
    numberSigns();
    return new Score(ctx.name.getText(), header(ctx.header()), staves, pianos);
  }

  /** \header { title = "Little Waltz" composer = "Anna Example" }, in any order */
  private static Header header(LunaParser.HeaderContext ctx) {
    Header header = new Header();
    if (ctx == null) {
      return header;
    }
    checkOnce(ctx.field(), "\\header");
    for (LunaParser.FieldContext field : ctx.field()) {
      switch (field.name.getText()) {
        case "title":
          header.title = words(field, "Little Waltz");
          break;
        case "composer":
          header.composer = words(field, "Anna Example");
          break;
        default:
          throw CompileError.at(
              field.name,
              "'"
                  + field.name.getText()
                  + "' is not supported in a \\header: only title and composer are");
      }
    }
    return header;
  }

  /** \with { instrumentName = "Violin" shortInstrumentName = "Vln." }, in any order */
  private static InstrumentName instrumentName(LunaParser.WithContext ctx) {
    InstrumentName name = new InstrumentName();
    if (ctx == null) {
      return name;
    }
    checkOnce(ctx.field(), "\\with");
    for (LunaParser.FieldContext field : ctx.field()) {
      switch (field.name.getText()) {
        case "instrumentName":
          name.full = words(field, "Violin");
          break;
        case "shortInstrumentName":
          name.shortened = words(field, "Vln.");
          break;
        default:
          throw CompileError.at(
              field.name,
              "'"
                  + field.name.getText()
                  + "' is not supported in a \\with: only instrumentName and"
                  + " shortInstrumentName are");
      }
    }
    return name;
  }

  /** Refuses a second title in the same \header, for example */
  private static void checkOnce(List<LunaParser.FieldContext> fields, String where) {
    Map<String, Integer> given = new HashMap<String, Integer>();
    for (LunaParser.FieldContext field : fields) {
      String name = field.name.getText();
      if (given.containsKey(name)) {
        throw CompileError.at(
            field, name + " given twice in one " + where + ", first on line " + given.get(name));
      }
      given.put(name, field.start.getLine());
    }
  }

  /** title = "Little Waltz" -> what is between the quotes; the example is for the error */
  private static String words(LunaParser.FieldContext field, String example) {
    if (field.value == null) {
      String name = field.name.getText();
      throw CompileError.at(
          field, name + " needs words between quotes, as in " + name + " = \"" + example + "\"");
    }
    return words(field.value);
  }

  /** Tells every staff where the staves with a name are, as in \new Staff = "left" { ... } */
  private static void nameStaves(List<LunaParser.StaffContext> written, List<StaffSetup> settings) {
    Map<String, Integer> places = new HashMap<String, Integer>();
    for (int i = 0; i < written.size(); i++) {
      settings.get(i).index = i;
      settings.get(i).places = places;
      Token name = written.get(i).name;
      if (name == null) {
        continue;
      }
      Integer before = places.put(name.getText(), i);
      if (before != null) {
        throw CompileError.at(
            name,
            "the staff on line "
                + written.get(before).start.getLine()
                + " is "
                + name.getText()
                + " already: each needs a name of its own");
      }
    }
  }

  /** \clef bass \key d \major \time 7/4 \partial 4, in any order and each at most once */
  private static StaffSetup settings(LunaParser.StaffContext ctx) {
    StaffSetup settings = new StaffSetup();
    Map<String, Integer> given = new HashMap<String, Integer>();
    for (LunaParser.SettingContext setting : ctx.setting()) {
      String what = setting.start.getText();
      if (given.containsKey(what)) {
        throw CompileError.at(
            setting, what + " given twice in one staff, first on line " + given.get(what));
      }
      given.put(what, setting.start.getLine());
      if (setting.clef() != null) {
        settings.clef = setting.clef();
      } else if (setting.keySignature() != null) {
        settings.key = new KeyMark(key(setting.keySignature()), setting.keySignature());
      } else if (setting.timeSignature() != null) {
        settings.time = setting.timeSignature();
      } else if (setting.pickup() != null) {
        settings.pickup = setting.pickup();
      }
    }
    return settings;
  }

  /** The \time that the staves start with, null when none of them gives one */
  private static LunaParser.TimeSignatureContext sharedTime(List<StaffSetup> settings) {
    LunaParser.TimeSignatureContext shared = null;
    for (StaffSetup staff : settings) {
      if (staff.time == null) {
        continue;
      }
      Time time = time(staff.time);
      if (shared != null && !time.isSame(time(shared))) {
        throw CompileError.at(
            staff.time,
            "\\time "
                + time
                + " after \\time "
                + time(shared)
                + " in another staff: all staves of a score share one");
      }
      shared = staff.time;
    }
    return shared;
  }

  /**
   * Adds every \time between these items to times, by how many ticks after the start of the music
   * it comes: there is only one at a time, and it needs a note or rest after it
   */
  private static void addTimes(
      List<Item> items, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    addTimesFrom(0, items, times);
    int position = 0;
    LunaParser.TimeSignatureContext last = null;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addTimesFrom(position, voice, times);
      }
      if (item.event != null) {
        last = null;
      } else if (item.time != null) {
        last = item.time;
      }
      position += item.ticks();
    }
    if (last != null) {
      throw nothingFollows(last);
    }
  }

  /** Adds those of the items of one voice, the first of which starts at this position */
  private static void addTimesFrom(
      int position, List<Item> items, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    for (Item item : items) {
      if (item.time != null) {
        LunaParser.TimeSignatureContext other = times.put(position, item.time);
        if (other != null && !time(other).isSame(time(item.time))) {
          throw CompileError.at(
              item.time,
              "another \\time starts at the same time, on line "
                  + other.start.getLine()
                  + ": all staves of a score share one");
        }
      }
      position += item.ticks();
    }
  }

  /** The cadenzas of all staves: each of them is for the whole score, whichever staff it is in */
  private static List<Cadenza> sharedCadenzas(List<List<Item>> music) {
    List<Cadenza> shared = new ArrayList<Cadenza>();
    for (List<Item> staff : music) {
      for (Cadenza cadenza : cadenzas(staff)) {
        boolean isNew = true;
        for (Cadenza other : shared) {
          if (cadenza.start == other.start && cadenza.end == other.end) {
            isNew = false;
          } else if (cadenza.start < other.end && other.start < cadenza.end) {
            throw CompileError.at(
                cadenza.token,
                "another cadenza is at the same time, from line "
                    + other.token.getLine()
                    + ": all staves of a score share one, so write it in only one of them, or as"
                    + " long in each");
          }
        }
        if (isNew) {
          shared.add(cadenza);
        }
      }
    }
    return shared;
  }

  private static List<Cadenza> cadenzas(List<Item> items) {
    List<Cadenza> cadenzas = new ArrayList<Cadenza>();
    Cadenza open = null;
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.startsCadenza()) {
        if (open != null) {
          throw CompileError.at(
              item.cadenza,
              "this \\cadenzaOn is inside the cadenza from line "
                  + open.token.getLine()
                  + ": that one must end with a \\cadenzaOff first");
        }
        open = new Cadenza(item.cadenza, position);
        cadenzas.add(open);
      } else if (item.endsCadenza()) {
        if (open == null) {
          throw CompileError.at(
              item.cadenza, "this \\cadenzaOff ends nothing: a \\cadenzaOn must be before it");
        }
        if (position == open.start) {
          throw emptyCadenza(open);
        }
        open.end = position;
        open = null;
      }
    }
    if (open != null && position == open.start) {
      throw emptyCadenza(open);
    }
    return cadenzas;
  }

  private static CompileError emptyCadenza(Cadenza cadenza) {
    return CompileError.at(
        cadenza.token, "nothing is played in this cadenza: a note or rest must follow");
  }

  /** The \time at the start of the music, 4/4 when there is none */
  private static Time firstTime(TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    return times.containsKey(0) ? time(times.get(0)) : DEFAULT_TIME;
  }

  /**
   * Every \time after the first one must come at the start of a bar, and so must a first ending;
   * the others start one, even when the ending before them stopped inside a bar
   *
   * @param endings every ending of the score, by how many ticks after the start of the music it is
   */
  private static BarCounter bars(
      TreeMap<Integer, LunaParser.TimeSignatureContext> times,
      TreeMap<Integer, Item> endings,
      List<Cadenza> cadenzas,
      TreeMap<Integer, LunaParser.PickupContext> partials,
      Length pickup) {
    BarCounter bars = new BarCounter(firstTime(times), pickup);
    for (Cadenza cadenza : cadenzas) {
      boolean isOpen = cadenza.end == BarCounter.OPEN_END;
      bars.addCadenza(
          bars.start + cadenza.start, isOpen ? BarCounter.OPEN_END : bars.start + cadenza.end);
    }
    TreeSet<Integer> places = new TreeSet<Integer>(times.keySet());
    places.addAll(endings.keySet());
    places.addAll(partials.keySet());
    for (Integer ticks : places) {
      int position = bars.start + ticks;
      if (endings.containsKey(ticks)) {
        addEnding(bars, position, endings.get(ticks));
      }
      if (ticks > 0 && times.containsKey(ticks)) {
        addTime(bars, position, times.get(ticks));
      }
      if (partials.containsKey(ticks)) {
        LunaParser.PickupContext partial = partials.get(ticks);
        checkShorterThanBar(partial, bars.time(position));
        bars.addPartial(position, ticks(partial));
      }
    }
    return bars;
  }

  private static void addTime(BarCounter bars, int position, LunaParser.TimeSignatureContext ctx) {
    int intoBar = bars.intoBar(position);
    if (intoBar != 0) {
      Time before = bars.time(position);
      throw CompileError.at(
          ctx,
          "a \\time must come at the start of a bar: this one comes "
              + fraction(intoBar, before)
              + " into a "
              + before
              + " bar");
    }
    bars.change(position, time(ctx));
  }

  private static void addEnding(BarCounter bars, int position, Item ending) {
    Time time = bars.time(position);
    if (ending.endingStart.first > 1) {
      bars.change(position, time);
    } else if (bars.intoBar(position) != 0) {
      throw CompileError.at(
          ending.endings,
          "\\alternative must come at the start of a bar: this one comes "
              + fraction(bars.intoBar(position), time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** Adds every ending in these items to endings, by how many ticks after the start it is */
  private static void addEndings(List<Item> items, TreeMap<Integer, Item> endings) {
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.endingStart != null) {
        endings.put(position, item);
      }
    }
  }

  /** The \partial of the staves, null when none of them gives one */
  private static Length sharedPickup(List<StaffSetup> settings, Time time) {
    Length shared = null;
    for (StaffSetup staff : settings) {
      if (staff.pickup == null) {
        continue;
      }
      Length pickup = written(staff.pickup.length());
      if (shared != null && pickup.ticks() != shared.ticks()) {
        throw anotherPartial(staff.pickup);
      }
      checkShorterThanBar(staff.pickup, time);
      shared = pickup;
    }
    return shared;
  }

  /** What is in a staff after its settings */
  private List<Item> items(LunaParser.StaffContext ctx) {
    // Each staff starts without a length, note or chord to repeat, even after another staff
    duration = null;
    lastChord = null;
    lastNotes = null;
    dots = 0;
    isMultiplied = false;

    // These may also be before, between or after the settings
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.TimeStyleContext timeStyle : ctx.timeStyle()) {
      items.add(Item.timeStyle(timeStyle));
    }
    for (LunaParser.TempoContext tempo : ctx.tempo()) {
      items.add(tempo(tempo));
    }
    for (LunaParser.RehearsalMarkContext mark : ctx.rehearsalMark()) {
      items.add(Item.rehearsalMark(mark));
    }
    for (LunaParser.StartWordsContext words : ctx.startWords()) {
      items.add(Item.startWords(words));
    }
    items.addAll(items(ctx.event(), ctx.named()));
    return items;
  }

  /**
   * The events of these items, once everything about them is checked
   *
   * @param settings the \key and \clef before all of them, if any
   */
  private List<Event> events(List<Item> items, BarCounter bars, StaffSetup settings) {
    checkBars(items, bars, bars.start);
    items = withOneRestPerBar(items, bars, bars.start);
    checkTempos(items);
    checkStaffChanges(items, settings.index, settings);
    checkKeysAndClefs(items, settings);
    checkOttavas(items);
    checkTimeStyles(items);
    checkGraces(items);
    checkTies(items);
    checkSlides(items);
    checkSlurs(items);
    checkLines(items);
    checkBeams(items, bars, bars.start);
    checkHairpins(items);
    checkPedals(items, "\\sustainOn", "\\sustainOff");
    checkPedals(items, "\\sostenutoOn", "\\sostenutoOff");
    checkPedals(items, "\\unaCorda", "\\treCorde");
    List<Event> checked = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    int position = 0;
    Token lastMark = null;
    Token lastWords = null;
    // Since the last note or rest, or null
    Token lastSign = null;
    int staff = settings.index;
    // Where the staff goes on after several voices
    int staffAround = staff;
    HandDirection around = new HandDirection(false);
    HandDirection directions = around;
    for (Item item : items) {
      if (item.rehearsalMark != null) {
        lastMark = item.rehearsalMark.start;
        changes.mark = sharedMark(item.rehearsalMark, position);
      } else if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.key != null) {
        changes.key = item.key.key;
      } else if (item.clef != null) {
        changes.clef = clef(item.clef);
      } else if (item.staffChange != null) {
        staff = place(item.staffChange, settings);
        changes.staff = staff;
      } else if (item.time != null) {
        changes.time = time(item.time);
      } else if (item.pickup != null && position > 0) {
        changes.partial = written(item.pickup.length());
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = item.grace.grace;
        noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
      } else if (!item.otherVoices.isEmpty()) {
        staffAround = staff;
        directions = new HandDirection(true);
        int start = bars.start + position;
        for (List<Item> voice : item.wholeVoices) {
          checkOtherVoice(voice, bars, start);
        }
        for (List<Item> voice : item.otherVoices) {
          List<Event> events = otherVoice(voice, bars, start, staff, settings);
          changes.otherVoices.add(events);
          if (events.get(0).changes.grace != null) {
            noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
          }
        }
      } else if (item.isVoicesEdge) {
        directions = around;
        if (staff != staffAround) {
          staff = staffAround;
          changes.staff = staff;
        }
      } else if (item.repeatStart != null) {
        changes.repeatStarts++;
      } else if (item.repeatEnd != null && endings(item.repeatEnd) == null) {
        checked.get(checked.size() - 1).changes.passes.add(passes(item.repeatEnd));
      } else if (item.endingStart != null) {
        changes.ending = item.endingStart;
      } else if (item.isEndingEnd) {
        checked.get(checked.size() - 1).changes.endingEnds++;
      } else if (item.ottava != null) {
        // Of two in a row only the last one counts
        changes.ottava = octaves(item.ottava);
      } else if (item.startsCadenza()) {
        changes.startsCadenza = true;
      } else if (item.endsCadenza()) {
        checked.get(checked.size() - 1).changes.endsCadenza = true;
      } else if (item.timeStyle != null) {
        // The same with these
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.lineBreak != null) {
        // checkBars has seen that there is music before it
        addLineBreak(item.lineBreak, checked);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        checkSignPlace(item.jumpSign, position, bars);
        checked.get(checked.size() - 1).changes.sign = sharedSign(item.jumpSign, position);
      } else if (item.startWords != null) {
        lastWords = item.startWords.start;
        checkOnlyWords(startWords, lastWords, position);
        changes.startWords = words(item.startWords.words);
      } else if (item.endWords != null) {
        addEndWords(item.endWords, position, checked);
      } else if (item.breath != null) {
        addBreath(item.breath, checked);
      } else if (item.afterGrace != null) {
        checked.get(checked.size() - 1).changes.afterGrace = item.afterGrace;
      } else if (item.barline != null) {
        checked.get(checked.size() - 1).changes.barline = barline(item.barline);
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.event != null) {
        directions.addTo(item.event, changes.sides);
        checked.add(item.event.withChanges(changes));
        changes = new ChangeGroup();
        lastSign = null;
        position += item.ticks();
      }
    }
    if (changes.mark != null) {
      throw CompileError.at(
          lastMark, "nothing is played at this \\mark: a note or rest must follow");
    }
    if (changes.startWords != null) {
      throw CompileError.at(
          lastWords,
          "nothing is played at this \\textMark: a note or rest must follow, or use \\textEndMark");
    }
    return checked;
  }

  /** Checks a voice next to the first one, from where it starts to where it ends */
  private static void checkOtherVoice(List<Item> items, BarCounter bars, int start) {
    checkBars(items, bars, start);
    items = withOneRestPerBar(items, bars, start);
    checkGraces(items);
    checkBeams(items, bars, start);
    checkTies(items);
    checkSlides(items);
    checkSlurs(items);
    checkLines(items);
    checkHairpins(items);
  }

  /**
   * The events of a voice next to the first one, or of a part of it, that starts at this position
   *
   * @param staff the staff where all voices start
   */
  private List<Event> otherVoice(
      List<Item> items, BarCounter bars, int start, int staff, StaffSetup settings) {
    items = withOneRestPerBar(items, bars, start);
    List<Event> events = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    if (staff != settings.index) {
      changes.staff = staff;
    }
    HandDirection directions = new HandDirection(true);
    // Since the last note or rest, or null
    Token lastMark = null;
    Token lastSign = null;
    int position = start - bars.start;
    for (Item item : items) {
      if (item.rehearsalMark != null) {
        lastMark = item.rehearsalMark.start;
        changes.mark = sharedMark(item.rehearsalMark, position);
      } else if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.startWords != null) {
        checkOnlyWords(startWords, item.startWords.start, position);
        changes.startWords = words(item.startWords.words);
      } else if (item.endWords != null) {
        addEndWords(item.endWords, position, events);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        checkSignPlace(item.jumpSign, position, bars);
        events.get(events.size() - 1).changes.sign = sharedSign(item.jumpSign, position);
      } else if (item.timeStyle != null) {
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = item.grace.grace;
        noteGrace(position, lastMark, lastSign);
      } else if (item.staffChange != null) {
        changes.staff = place(item.staffChange, settings);
      } else if (item.clef != null) {
        changes.clef = clef(item.clef);
      } else if (item.key != null) {
        changes.key = item.key.key;
      } else if (item.time != null) {
        changes.time = time(item.time);
      } else if (item.ottava != null) {
        changes.ottava = octaves(item.ottava);
      } else if (item.lineBreak != null) {
        addLineBreak(item.lineBreak, events);
      } else if (item.barline != null) {
        events.get(events.size() - 1).changes.barline = barline(item.barline);
      } else if (item.breath != null) {
        addBreath(item.breath, events);
      } else if (item.afterGrace != null) {
        events.get(events.size() - 1).changes.afterGrace = item.afterGrace;
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.event != null) {
        directions.addTo(item.event, changes.sides);
        events.add(item.event.withChanges(changes));
        changes = new ChangeGroup();
        lastMark = null;
        lastSign = null;
        position += item.ticks();
      }
    }
    return events;
  }

  /**
   * Checks the \mark and the \segnoMark or \codaMark right before grace notes at this tick; each is
   * null when there is none
   */
  private void noteGrace(int position, Token mark, Token sign) {
    if (mark != null) {
      SharedMark shared = rehearsalMarks.get(position);
      shared.isBeforeGrace = true;
      checkMarkAndGrace(shared, mark);
    }
    if (sign != null) {
      SharedSign shared = jumpSigns.get(position);
      shared.isBeforeGrace = true;
      checkSignAndGrace(shared, sign);
    }
  }

  /** The \mark at this tick; one that is there already, in any staff, must be the same */
  private RehearsalMark sharedMark(LunaParser.RehearsalMarkContext ctx, int position) {
    RehearsalMark mark = rehearsalMark(ctx);
    SharedMark shared = rehearsalMarks.get(position);
    if (shared == null) {
      rehearsalMarks.put(position, new SharedMark(mark, ctx.start));
      return mark;
    }
    if (!shared.mark.isSame(mark)) {
      throw CompileError.at(
          ctx.start,
          "another \\mark is at the same time, on line "
              + shared.start.getLine()
              + ": all staves of a score share one");
    }
    shared.count++;
    checkMarkAndGrace(shared, ctx.start);
    return shared.mark;
  }

  /** In front of grace notes a \mark is a little earlier than one that is not */
  private static void checkMarkAndGrace(SharedMark shared, Token start) {
    if (shared.count > 1 && shared.isBeforeGrace) {
      throw onlyOnce(start);
    }
  }

  private static RehearsalMark rehearsalMark(LunaParser.RehearsalMarkContext ctx) {
    if (ctx.words != null) {
      return new RehearsalMark(words(ctx.words), 0);
    }
    if (ctx.number == null) {
      return new RehearsalMark(null, 0);
    }
    return new RehearsalMark(null, markNumber(ctx.number, ctx.start, "an A"));
  }

  /** The number after a \mark, \segnoMark or \codaMark; {@code first} says what its 1 is */
  private static int markNumber(Token number, Token mark, String first) {
    String text = number.getText();
    boolean isTooLong = text.length() > String.valueOf(MAX_MARK).length();
    if (isTooLong || Integer.parseInt(text) < 1 || Integer.parseInt(text) > MAX_MARK) {
      throw CompileError.at(
          number,
          "a " + mark.getText() + " needs a number from 1, which is " + first + ", to " + MAX_MARK);
    }
    return Integer.parseInt(text);
  }

  /** A sign is over the barline after some bar */
  private static void checkSignPlace(
      LunaParser.JumpSignContext ctx, int position, BarCounter bars) {
    String name = ctx.kind.getText();
    if (position == 0) {
      throw CompileError.at(
          ctx.start, "a " + name + " comes after a bar of music, not at the start");
    }
    int intoBar = bars.intoBar(bars.start + position);
    if (intoBar != 0) {
      Time time = bars.time(bars.start + position);
      throw CompileError.at(
          ctx.start,
          "a "
              + name
              + " must be at the end of a bar: this one comes "
              + fraction(intoBar, time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** The sign at this tick; one that is there already, in any staff, must be the same */
  private JumpSign sharedSign(LunaParser.JumpSignContext ctx, int position) {
    String kind = ctx.kind.getType() == LunaLexer.SEGNO ? "Segno" : "Coda";
    int number = ctx.number == null ? 0 : markNumber(ctx.number, ctx.kind, "the first one");
    JumpSign sign = new JumpSign(kind, number);
    SharedSign shared = jumpSigns.get(position);
    if (shared == null) {
      jumpSigns.put(position, new SharedSign(sign, ctx.start));
      return sign;
    }
    if (!shared.sign.isSame(sign)) {
      throw CompileError.at(
          ctx.start,
          "another "
              + shared.start.getText()
              + " is at the same time, on line "
              + shared.start.getLine()
              + ": there is only one sign at a time");
    }
    shared.count++;
    checkSignAndGrace(shared, ctx.start);
    return shared.sign;
  }

  private static void checkSignAndGrace(SharedSign shared, Token start) {
    if (shared.count > 1 && shared.isBeforeGrace) {
      throw onlyOnce(start);
    }
  }

  /**
   * Something that all staves share is there twice, and only one of the two is before grace notes
   */
  private static CompileError onlyOnce(Token start) {
    return CompileError.at(
        start,
        "there is another "
            + start.getText()
            + " here, and grace notes come after one of them: write it only once, in one staff");
  }

  /** The words of a \textEndMark belong to the last one of these events */
  private void addEndWords(LunaParser.EndWordsContext ctx, int position, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(
          ctx.start, "a \\textEndMark comes after a note or rest, not at the start");
    }
    checkOnlyWords(endWords, ctx.start, position);
    events.get(events.size() - 1).changes.endWords = words(ctx.words);
  }

  /** Adds this \textMark or \textEndMark to those of its kind: there is only one at a time */
  private static void checkOnlyWords(Map<Integer, Token> all, Token start, int position) {
    Token other = all.get(position);
    if (other != null) {
      throw CompileError.at(
          start,
          "another "
              + start.getText()
              + " is at the same time, on line "
              + other.getLine()
              + ": write all words in one of them");
    }
    all.put(position, start);
  }

  /** Gives every \segnoMark \default the number after the segno before it, and codas the same */
  private void numberSigns() {
    int lastSegno = 0;
    int lastCoda = 0;
    for (SharedSign shared : jumpSigns.values()) {
      JumpSign sign = shared.sign;
      boolean isSegno = sign.kind.equals("Segno");
      if (sign.number == 0) {
        sign.number = (isSegno ? lastSegno : lastCoda) + 1;
      }
      if (isSegno) {
        lastSegno = sign.number;
      } else {
        lastCoda = sign.number;
      }
    }
  }

  /** Gives every \mark \default the number after the one before it, in whichever staff that is */
  private void numberMarks() {
    int last = 0;
    for (SharedMark shared : rehearsalMarks.values()) {
      RehearsalMark mark = shared.mark;
      if (mark.words != null) {
        continue;
      }
      if (mark.number == 0) {
        mark.number = last + 1;
      }
      last = mark.number;
    }
  }

  /** A \breathe or \caesura belongs to the last one of these events */
  private static void addBreath(Token breath, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(
          breath, "a " + breath.getText() + " comes after a note or rest, not at the start");
    }
    ChangeGroup last = events.get(events.size() - 1).changes;
    if (last.breath != null) {
      String before = last.breath.equals("Comma") ? "\\breathe" : "\\caesura";
      throw CompileError.at(breath, "there is a " + before + " here already: one is enough");
    }
    last.breath = breath.getType() == LunaLexer.BREATHE ? "Comma" : "Caesura";
  }

  private static Item breath(LunaParser.BreathContext ctx) {
    if (!ctx.mark().isEmpty()) {
      LunaParser.MarkContext mark = ctx.mark(0);
      throw CompileError.at(
          mark,
          "a "
              + ctx.kind.getText()
              + " cannot have a "
              + mark.getText()
              + ": write it at the note before, like c4"
              + mark.getText()
              + " "
              + ctx.kind.getText());
    }
    return Item.breath(ctx.kind);
  }

  /** Every event in the order it is written, with what \repeat unfold repeats written out */
  private List<Item> items(List<LunaParser.EventContext> events) {
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.EventContext event : events) {
      if (event.note() != null) {
        items.add(note(event.note()));
      } else if (event.sameNote() != null) {
        items.add(sameNote(event.sameNote()));
      } else if (event.chord() != null) {
        items.add(chord(event.chord()));
      } else if (event.sameChord() != null) {
        items.add(sameChord(event.sameChord()));
      } else if (event.rest() != null) {
        items.add(rest(event.rest()));
      } else if (event.skipRest() != null) {
        items.addAll(skips(event.skipRest()));
      } else if (event.skipLength() != null) {
        LunaParser.SkipLengthContext skip = event.skipLength();
        items.addAll(skips(written(skip.length()), skip.factor, new MarkTokenGroup()));
      } else if (event.barRest() != null) {
        items.add(barRest(event.barRest()));
      } else if (event.repeat() != null) {
        items.addAll(repeat(event.repeat()));
      } else if (event.endings() != null) {
        // The \repeat it belongs to reads it
        if (repeatOf(event.endings()) == null) {
          throw CompileError.at(
              event,
              "an \\alternative must be right after a \\repeat, or the last thing in its { }");
        }
      } else if (event.relative() != null) {
        items.addAll(relative(event.relative()));
      } else if (event.fixed() != null) {
        items.addAll(fixed(event.fixed()));
      } else if (event.transpose() != null) {
        items.addAll(transpose(event.transpose()));
      } else if (event.tuplet() != null) {
        items.addAll(tuplet(event.tuplet()));
      } else if (event.voices() != null) {
        items.addAll(voices(event.voices()));
      } else if (event.grace() != null) {
        items.add(grace(event.grace()));
      } else if (event.afterGrace() != null) {
        items.addAll(afterGrace(event.afterGrace()));
      } else if (event.barCheck() != null) {
        items.add(Item.barCheck(event.barCheck().BAR_CHECK().getSymbol()));
      } else if (event.ottava() != null) {
        items.add(Item.ottava(event.ottava()));
      } else if (event.timeStyle() != null) {
        items.add(Item.timeStyle(event.timeStyle()));
      } else if (event.cadenza() != null) {
        items.add(Item.cadenza(event.cadenza().start));
      } else if (event.lineBreak() != null) {
        items.add(Item.lineBreak(event.lineBreak().start));
      } else if (event.breath() != null) {
        items.add(breath(event.breath()));
      } else if (event.barline() != null) {
        items.add(Item.barline(event.barline()));
      } else if (event.tempo() != null) {
        items.add(tempo(event.tempo()));
      } else if (event.rehearsalMark() != null) {
        items.add(Item.rehearsalMark(event.rehearsalMark()));
      } else if (event.jumpSign() != null) {
        items.add(Item.jumpSign(event.jumpSign()));
      } else if (event.startWords() != null) {
        items.add(Item.startWords(event.startWords()));
      } else if (event.endWords() != null) {
        items.add(Item.endWords(event.endWords()));
      } else if (event.keySignature() != null) {
        items.add(Item.key(transposedKey(event.keySignature())));
      } else if (event.clef() != null) {
        items.add(Item.clef(event.clef()));
      } else if (event.staffChange() != null) {
        items.add(Item.staffChange(event.staffChange()));
      } else if (event.direction() != null) {
        items.add(Item.direction(event.direction().start));
      } else if (event.timeSignature() != null) {
        items.add(Item.time(event.timeSignature()));
      } else if (event.pickup() != null) {
        items.add(Item.pickup(event.pickup()));
      } else if (event.named() != null) {
        items.addAll(named(event.named()));
      }
    }
    return items;
  }

  /** What is in some braces, or in the music that is named in their place */
  private List<Item> items(List<LunaParser.EventContext> events, LunaParser.NamedContext named) {
    return named == null ? items(events) : named(named);
  }

  /**
   * \melody -> what is in music melody { ... }, read as if it were written here: inside \relative
   * its notes are near the ones before them. Only the lengths are apart: the first one in the music
   * is its own, and a note after the \melody repeats the last length before it
   */
  private List<Item> named(LunaParser.NamedContext ctx) {
    String name = ctx.MUSIC_NAME().getText();
    if (!ctx.mark().isEmpty()) {
      LunaParser.MarkContext mark = ctx.mark(0);
      throw CompileError.at(
          mark, "a " + mark.start.getText() + " belongs to a note: write it inside of " + name);
    }
    String durationAround = duration;
    int dotsAround = dots;
    boolean wasMultiplied = isMultiplied;
    duration = null;
    dots = 0;
    isMultiplied = false;
    List<Item> items = items(eventsOf(ctx));
    // Here already, as music in music in music could soon be too much for the memory
    checkTotal(items, ctx.start);
    duration = durationAround;
    dots = dotsAround;
    isMultiplied = wasMultiplied;
    return items;
  }

  /** LunaError has checked that there is music with this name */
  private List<LunaParser.EventContext> eventsOf(LunaParser.NamedContext ctx) {
    return music.get(ctx.MUSIC_NAME().getText().substring(1)).event();
  }

  /**
   * \repeat unfold 3 { d e } -> d e d e d e: the inner events are read once, so a duration carried
   * into them is the same in every pass; with an \alternative each pass ends in its own ending
   */
  private List<Item> repeat(LunaParser.RepeatContext ctx) {
    if (ctx.kind.getType() == LunaLexer.VOLTA) {
      return volta(ctx);
    }
    int times = passes(ctx);
    LunaParser.EndingsContext alternative = endings(ctx);
    List<Item> once = items(ctx.event(), ctx.named());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }
    List<Item> all = new ArrayList<Item>();
    for (int pass = 1; pass <= times; pass++) {
      all.addAll(once);
      for (int i = 0; i < endings.size(); i++) {
        Ending ending = ending(i, endings.size(), times);
        if (pass >= ending.first && pass <= ending.last) {
          all.addAll(endings.get(i));
        }
      }
    }
    return all;
  }

  /** How many times a \repeat is played; with volta, once would be no repeat at all */
  private static int passes(LunaParser.RepeatContext ctx) {
    boolean isVolta = ctx.kind.getType() == LunaLexer.VOLTA;
    int least = isVolta ? 2 : 1;
    String text = ctx.times.getText();
    int times = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (times < least || times > MAX_PASSES) {
      String what = isVolta ? "\\repeat volta" : "a repeat";
      throw CompileError.at(
          ctx.times, what + " needs " + least + " to " + MAX_PASSES + " passes, not " + text);
    }
    return times;
  }

  /** The \alternative of a \repeat, in its braces or after them; null without one */
  private static LunaParser.EndingsContext endings(LunaParser.RepeatContext ctx) {
    LunaParser.EndingsContext inside = null;
    if (!ctx.event().isEmpty()) {
      inside = endingsOf(ctx, ctx.event().get(ctx.event().size() - 1));
    }
    LunaParser.EndingsContext after = endingsOf(ctx, sibling(ctx.getParent(), 1));
    if (inside != null && after != null) {
      throw CompileError.at(after, "a \\repeat has at most one \\alternative");
    }
    LunaParser.EndingsContext endings = inside == null ? after : inside;
    if (endings == null) {
      return null;
    }
    int count = endings.ending().size();
    if (count < 2) {
      throw CompileError.at(
          endings, "\\alternative needs two endings or more, like { { d4 } { e4 } }");
    }
    if (count > passes(ctx)) {
      throw CompileError.at(
          endings,
          "this \\alternative has "
              + count
              + " endings, but the \\repeat has only "
              + passes(ctx)
              + " passes");
    }
    return endings;
  }

  /** This event as the \alternative of this \repeat; null when it is something else */
  private static LunaParser.EndingsContext endingsOf(
      LunaParser.RepeatContext repeat, ParseTree event) {
    if (!(event instanceof LunaParser.EventContext)) {
      return null;
    }
    LunaParser.EndingsContext endings = ((LunaParser.EventContext) event).endings();
    return endings != null && repeatOf(endings) == repeat ? endings : null;
  }

  /**
   * The \repeat right before this \alternative, or the one that it is the last event of, or null
   */
  private static LunaParser.RepeatContext repeatOf(LunaParser.EndingsContext endings) {
    ParserRuleContext event = endings.getParent();
    ParseTree before = sibling(event, -1);
    if (before instanceof LunaParser.EventContext) {
      LunaParser.RepeatContext repeat = ((LunaParser.EventContext) before).repeat();
      if (repeat != null) {
        return repeat;
      }
    }
    boolean isLast = !(sibling(event, 1) instanceof LunaParser.EventContext);
    if (isLast && event.getParent() instanceof LunaParser.RepeatContext) {
      return (LunaParser.RepeatContext) event.getParent();
    }
    return null;
  }

  /** What is this many places after it in the same braces, or null */
  private static ParseTree sibling(ParserRuleContext ctx, int places) {
    ParserRuleContext parent = ctx.getParent();
    int index = parent.children.indexOf(ctx) + places;
    return index >= 0 && index < parent.children.size() ? parent.children.get(index) : null;
  }

  /** The first ending is for all passes that the others leave */
  private static Ending ending(int index, int count, int passes) {
    int last = passes - count + 1 + index;
    return new Ending(index == 0 ? 1 : last, last, passes);
  }

  /** What is in each of these endings, in order */
  private List<List<Item>> endingItems(LunaParser.EndingsContext ctx) {
    List<List<Item>> endings = new ArrayList<List<Item>>();
    for (LunaParser.EndingContext ending : ctx.ending()) {
      List<Item> items = items(ending.event(), ending.named());
      if (!hasEvent(items)) {
        throw CompileError.at(ending, "this ending has nothing to play: it needs a note or rest");
      }
      endings.add(items);
    }
    return endings;
  }

  /**
   * \repeat volta 2 { d e } -> d e, between two repeat signs; with an \alternative the endings are
   * after it, and there is a repeat sign after each of them but the last
   */
  private List<Item> volta(LunaParser.RepeatContext ctx) {
    int passes = passes(ctx);
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat volta inside \\tuplet is not supported");
    }
    LunaParser.EndingsContext alternative = endings(ctx);
    List<Item> body = items(ctx.event(), ctx.named());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }

    if (!hasEvent(body)) {
      throw CompileError.at(
          ctx, "this \\repeat volta has nothing to repeat: it needs a note or rest");
    }
    checkNoTempoAtEnd(
        body,
        alternative == null
            ? "a \\tempo at the end of a \\repeat volta goes after its }"
            : "a \\tempo right before the endings goes into each of them");
    List<Item> items = new ArrayList<Item>();
    items.add(Item.repeatStart(ctx));
    items.addAll(body);
    for (int i = 0; i < endings.size(); i++) {
      boolean isLast = i == endings.size() - 1;
      if (!isLast) {
        checkNoTempoAtEnd(
            endings.get(i), "a \\tempo at the end of an ending is only for the last one");
        checkNoTime(endings.get(i));
      }
      items.add(Item.endingStart(alternative, ending(i, endings.size(), passes)));
      items.addAll(endings.get(i));
      items.add(Item.endingEnd());
    }
    items.add(Item.repeatEnd(ctx));
    return items;
  }

  private static boolean hasEvent(List<Item> items) {
    for (Item item : items) {
      if (item.event != null) {
        return true;
      }
    }
    return false;
  }

  /**
   * No \tempo at the very end: it would be unclear whether it holds for the next pass too, or only
   * for what is written after it
   */
  private static void checkNoTempoAtEnd(List<Item> items, String message) {
    TempoMark last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.tempo != null) {
        last = item.tempo;
      }
    }
    if (last != null) {
      throw CompileError.at(last.start, message);
    }
  }

  /**
   * No \time in an ending but the last: the next ending would go back to the \time from before the
   * endings without a sign for it
   */
  private static void checkNoTime(List<Item> ending) {
    for (Item item : ending) {
      if (item.time != null) {
        throw CompileError.at(item.time, "among the endings only the last one can have a \\time");
      }
    }
  }

  private static int ticks(List<Item> items) {
    int ticks = 0;
    for (Item item : items) {
      ticks += item.ticks();
    }
    return ticks;
  }

  /** Every \repeat volta in these items, in the order they start */
  private static List<Volta> voltas(List<Item> items) {
    List<Volta> voltas = new ArrayList<Volta>();
    // Those that are not over yet, the innermost one last
    List<Volta> open = new ArrayList<Volta>();
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.repeatStart != null) {
        Volta volta = new Volta(item.repeatStart, position);
        voltas.add(volta);
        open.add(volta);
      } else if (item.endingStart != null) {
        open.get(open.size() - 1).endings.add(position);
      } else if (item.repeatEnd != null) {
        open.remove(open.size() - 1).end = position;
      }
    }
    return voltas;
  }

  /**
   * The staves go back together, so each one that is still playing has the same repeats: a repeat
   * sign is drawn on every staff, so every staff that is still playing must have it
   */
  private static void checkSameRepeats(List<List<Item>> music) {
    for (List<Item> staff : music) {
      for (Volta volta : voltas(staff)) {
        for (int other = 0; other < music.size(); other++) {
          if (ticks(music.get(other)) > volta.start && !hasAsMany(music.get(other), staff, volta)) {
            throw CompileError.at(
                volta.ctx,
                "staff "
                    + (other + 1)
                    + " has no such \\repeat volta at the same time: all staves of a score need the"
                    + " same ones");
          }
        }
      }
    }
  }

  /**
   * Each \bar needs music before it in its staff, and is for all staves, so there is only one kind
   * of barline at a time; a repeat sign is drawn in place of a barline, so there is no \bar with it
   */
  private static void checkBarlines(List<List<Item>> music) {
    TreeSet<Integer> repeatSigns = new TreeSet<Integer>();
    for (List<Item> staff : music) {
      for (Volta volta : voltas(staff)) {
        repeatSigns.add(volta.start);
        if (volta.endings.isEmpty()) {
          repeatSigns.add(volta.end);
        } else {
          // An ending goes back where the next one starts
          repeatSigns.addAll(volta.endings.subList(1, volta.endings.size()));
        }
      }
    }
    TreeMap<Integer, LunaParser.BarlineContext> barlines =
        new TreeMap<Integer, LunaParser.BarlineContext>();
    for (List<Item> staff : music) {
      addBarlines(0, staff, repeatSigns, barlines);
      int position = 0;
      for (Item item : staff) {
        for (List<Item> voice : item.otherVoices) {
          addBarlines(position, voice, repeatSigns, barlines);
        }
        position += item.ticks();
      }
    }
  }

  /** Adds each \bar of these items, the first of which starts at this position */
  private static void addBarlines(
      int position,
      List<Item> items,
      TreeSet<Integer> repeatSigns,
      TreeMap<Integer, LunaParser.BarlineContext> barlines) {
    for (Item item : items) {
      position += item.ticks();
      if (item.barline == null) {
        continue;
      }
      String kind = barline(item.barline);
      if (position == 0) {
        throw CompileError.at(item.barline, "a \\bar comes after a note or rest, not at the start");
      }
      if (repeatSigns.contains(position)) {
        throw CompileError.at(
            item.barline, "there is a repeat sign here already, in place of this \\bar");
      }
      LunaParser.BarlineContext other = barlines.get(position);
      if (other != null && !barline(other).equals(kind)) {
        throw CompileError.at(
            item.barline,
            "another \\bar is at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      barlines.put(position, item.barline);
    }
  }

  /**
   * Each ending after the first one goes back to the \time from before the endings, in every staff;
   * so a new \time at its start must be in every staff, or it would hold for only some of them
   *
   * @param times every \time of the score, by how many ticks after the start of the music it is
   */
  private static void checkTimesOfEndings(
      List<List<Item>> music, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    for (int i = 0; i < music.size(); i++) {
      TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
      addEndings(music.get(i), endings);
      TreeMap<Integer, LunaParser.TimeSignatureContext> own =
          new TreeMap<Integer, LunaParser.TimeSignatureContext>();
      addTimes(music.get(i), own);
      for (Integer ticks : endings.keySet()) {
        boolean isFirst = endings.get(ticks).endingStart.first == 1;
        if (!isFirst && times.containsKey(ticks) && !own.containsKey(ticks)) {
          throw CompileError.at(
              times.get(ticks),
              "a \\time at the start of an ending must be in every staff: staff "
                  + (i + 1)
                  + " has none there");
        }
      }
    }
  }

  /**
   * Whether there are at least as many like this one as in the other items: one may be in another
   */
  private static boolean hasAsMany(List<Item> items, List<Item> others, Volta wanted) {
    return count(items, wanted) >= count(others, wanted);
  }

  private static int count(List<Item> items, Volta wanted) {
    int count = 0;
    for (Volta volta : voltas(items)) {
      if (volta.isSame(wanted)) {
        count++;
      }
    }
    return count;
  }

  /**
   * A \tempo right before a \repeat volta is over the repeat sign, so it could be meant for the
   * first pass or for all of them; when the tempo changes during the repeat it must say which
   */
  private void checkTemposBeforeRepeats(List<Item> items) {
    List<Volta> voltas = voltas(items);
    int next = 0;
    TempoMark before = null;
    for (Item item : items) {
      if (item.event != null) {
        before = null;
      } else if (item.tempo != null) {
        before = item.tempo;
      } else if (item.repeatStart != null) {
        Volta volta = voltas.get(next);
        next++;
        // Words alone change nothing that every pass would have to start with
        boolean hasSpeed = before != null && before.tempo.beat != null;
        if (hasSpeed && hasTempoBetween(volta.start, volta.lastPart())) {
          throw CompileError.at(
              before.start,
              "the tempo changes during the \\repeat volta after this \\tempo: write this one"
                  + " inside its { }, so that every pass starts with it");
        }
        before = null;
      }
    }
  }

  private boolean hasTempoBetween(int start, int end) {
    for (int tick : tempos.keySet()) {
      if (tick > start && tick < end && tempos.get(tick).tempo.beat != null) {
        return true;
      }
    }
    return false;
  }

  /**
   * \tuplet 3/2 { c8 d e } -> three eighths in the time of two; what follows them is plain again.
   * \tuplet 3/2 4 { c8 d e f g a } -> two such triplets, each as long as the 4
   */
  private List<Item> tuplet(LunaParser.TupletContext ctx) {
    Token tuplet = ctx.TUPLET().getSymbol();
    Token fraction = ctx.FRACTION().getSymbol();
    if (tupletsAround == 2) {
      throw CompileError.at(
          tuplet, "this \\tuplet is inside two others: only one around it is supported");
    }
    String[] parts = fraction.getText().split("/");
    int notes = factor(parts[0]);
    int normal = factor(parts[1]);
    if (!TUPLETS.contains(notes) || normal < 1 || normal > MAX_NORMAL) {
      throw CompileError.at(
          fraction,
          "\\tuplet "
              + fraction.getText()
              + " is not supported: use 2 to 10, 12, 14, 15 or 16 notes in the time of 1 to "
              + MAX_NORMAL
              + ", like \\tuplet 3/2 or \\tuplet 5/4");
    }
    tupletsAround++;
    List<Item> plain = items(ctx.event(), ctx.named());
    tupletsAround--;

    checkFitTuplet(plain, fraction, notes, normal);
    long written = ticks(plain);
    // Then it lasts a whole number of 128ths, so what follows it can be written without a tuplet
    if (written == 0 || written * normal % ((long) notes * TICKS_PER_128TH) != 0) {
      throw CompileError.at(
          tuplet,
          fraction.getText().equals(TRIPLET)
              ? "a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }"
              : "\\tuplet "
                  + fraction.getText()
                  + " must fill "
                  + notes
                  + " equal parts, such as "
                  + notes
                  + " eighths");
    }
    return new TupletReader(ctx, notes, normal, written * normal / notes).inTuplet(plain, 0);
  }

  /** Every note must still last a whole number of ticks in the tuplet, in all voices */
  private static void checkFitTuplet(List<Item> items, Token fraction, int notes, int normal) {
    for (Item item : items) {
      if (item.pickup != null) {
        throw CompileError.at(item.pickup, "a \\partial goes before the \\tuplet");
      }
      for (List<Item> voice : item.otherVoices) {
        checkFitTuplet(voice, fraction, notes, normal);
      }
      if (item.event == null) {
        continue;
      }
      Length length = item.event.length;
      if ((long) length.inTuplets(TICKS_PER_WHOLE) * normal % notes != 0) {
        throw CompileError.at(
            item.tuplet, "this \\tuplet is not supported inside \\tuplet " + fraction.getText());
      }
      String tremolo = item.event.marks.tremolo;
      int shortest = tremolo == null ? length.ticks() : length.inTuplets(Music.TICKS.get(tremolo));
      if ((long) shortest * normal % notes != 0) {
        throw CompileError.at(
            fraction,
            "a note in this tuplet is too short: use longer ones, or fewer dots, in \\tuplet "
                + fraction.getText());
      }
    }
  }

  /** Puts notes into a tuplet, or into several equal ones after each other */
  private static class TupletReader {
    private final LunaParser.TupletContext ctx;
    private final int notes;
    private final int normal;

    /** How long all of it lasts */
    private final long total;

    /** How long each one lasts, when a new one starts that often */
    private final long span;

    TupletReader(LunaParser.TupletContext ctx, int notes, int normal, long total) {
      this.ctx = ctx;
      this.notes = notes;
      this.normal = normal;
      this.total = total;
      // This length is not repeated by the notes, so it is not kept as theirs
      this.span = ctx.span == null ? total : written(ctx.span).ticks();
    }

    /**
     * The same items in it. A voice that is there for only a part of a tuplet does not show its
     * number: the first voice does, which has all of it
     *
     * @param start where they start in it
     */
    List<Item> inTuplet(List<Item> plain, long start) {
      long voiceEnd = start + (long) MusicReader.ticks(plain) * normal / notes;
      List<Item> items = new ArrayList<Item>();
      long position = start;
      for (Item item : plain) {
        for (List<Item> voice : item.otherVoices) {
          List<Item> inside = inTuplet(voice, position);
          voice.clear();
          voice.addAll(inside);
        }
        if (item.event == null) {
          items.add(item);
          continue;
        }
        long end = position + (long) item.ticks() * normal / notes;
        boolean isLast = end == voiceEnd || end % span == 0;
        Tuplet inner = item.event.length.tuplet;
        if (position / span != (end - 1) / span || isLast && inner != null && !inner.isLast) {
          throw CompileError.at(
              ctx.span,
              "a new tuplet starts every "
                  + ctx.span.getText()
                  + " here, but a note, rest or tuplet goes on past the start of one");
        }
        long tupletStart = position - position % span;
        boolean hasAll = tupletStart >= start && Math.min(tupletStart + span, total) <= voiceEnd;
        Tuplet tuplet = new Tuplet(notes, normal, isLast, !hasAll);
        items.add(item.inTuplet(ctx.TUPLET().getSymbol(), tuplet));
        position = end;
      }
      return items;
    }
  }

  /**
   * << { c'4 d' } \\\\ { e4 f } >> -> the notes of the first voice, with those of the others at
   * their start; they are read one voice after the other, so a length or octave carries over
   */
  private List<Item> voices(LunaParser.VoicesContext ctx) {
    if (ctx.body().size() < 2 || ctx.body().size() > MAX_VOICES) {
      throw CompileError.at(
          ctx,
          "a staff can have two, three or four voices here, like << { c'4 } \\\\ { e4 } >>,"
              + " no more and no fewer");
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    for (LunaParser.BodyContext body : ctx.body()) {
      voices.add(voice(body));
      int ticks = ticks(voices.get(0));
      int otherTicks = ticks(voices.get(voices.size() - 1));
      if (ticks != otherTicks) {
        throw CompileError.at(
            body,
            "all voices must be equally long, but this one is "
                + (otherTicks < ticks ? "shorter" : "longer")
                + " than the first: fill the shorter one with rests, or with s for silence");
      }
    }
    int repeated = voiceWithRepeats(voices);
    return repeated < 0 ? together(voices) : cutAtRepeats(voices, repeated);
  }

  /** Voices without repeat signs, as one list: the first voice, with the others where it starts */
  private static List<Item> together(List<List<Item>> voices) {
    List<Item> first = voices.get(0);
    List<Item> items = new ArrayList<Item>();
    List<List<Item>> others = new ArrayList<List<Item>>();
    List<Item> changes = new ArrayList<Item>();
    for (List<Item> other : voices.subList(1, voices.size())) {
      List<Item> atEnd = takeChangesAtEnd(other);
      checkNoStaffChange(other, atEnd);
      checkOttavasAtEnd(first, atEnd);
      checkOttavasAtEnd(changes, atEnd);
      changes.addAll(atEnd);
      items.addAll(takeSignsAtStart(other));
      others.add(other);
    }
    Item start = Item.voicesStart(others);
    start.wholeVoices = others;
    items.add(start);
    items.addAll(first);
    items.add(Item.voicesEnd());
    items.addAll(changes);
    return items;
  }

  /**
   * The place of the first voice that has a \repeat volta, which is for all of them, or -1; any
   * other voice has the same ones or none
   */
  private static int voiceWithRepeats(List<List<Item>> voices) {
    int found = -1;
    for (int i = 0; i < voices.size(); i++) {
      if (voltas(voices.get(i)).isEmpty()) {
        continue;
      }
      if (found < 0) {
        found = i;
        continue;
      }
      checkHasAll(voices.get(found), voices.get(i));
      checkHasAll(voices.get(i), voices.get(found));
    }
    return found;
  }

  /** Checks that the voice has every \repeat volta of the other one */
  private static void checkHasAll(List<Item> voice, List<Item> other) {
    for (Volta volta : voltas(other)) {
      if (!hasAsMany(voice, other, volta)) {
        throw CompileError.at(
            volta.ctx,
            "another voice has another \\repeat volta: write the same ones in every voice, or in"
                + " only one of them, which is enough");
      }
    }
  }

  /**
   * << { \repeat volta 2 { c'1 } d' } \\\\ { e1 f } >> -> \repeat volta 2 { << { c'1 } \\\\ { e1 }
   * >> } << { d'1 } \\\\ { f1 } >>, so that a repeat sign is never inside of several voices
   *
   * @param repeated the place of the voice whose repeats these are
   */
  private static List<Item> cutAtRepeats(List<List<Item>> voices, int repeated) {
    TreeMap<Integer, List<Item>> between = takeRepeats(voices.get(repeated));
    List<CutVoice> cutVoices = new ArrayList<CutVoice>();
    for (int i = 0; i < voices.size(); i++) {
      cutVoices.add(new CutVoice(i == repeated ? voices.get(i) : withoutRepeats(voices.get(i))));
    }
    TreeSet<Integer> places = new TreeSet<Integer>(between.keySet());
    int end = ticks(voices.get(0));
    places.add(end);
    List<Item> items = new ArrayList<Item>();
    // For each repeat that is open there, whether it is in an ending before its last one
    List<Boolean> isBeforeLast = new ArrayList<Boolean>();
    for (Integer place : places) {
      if (place > 0) {
        List<List<Item>> parts = new ArrayList<List<Item>>();
        for (CutVoice voice : cutVoices) {
          boolean isLast = place == end;
          parts.add(isLast ? voice.takeRest() : voice.take(place, repeatAt(between.get(place))));
          if (isBeforeLast.contains(true)) {
            checkNoTime(parts.get(parts.size() - 1));
          }
        }
        items.addAll(together(parts));
      }
      if (!between.containsKey(place)) {
        continue;
      }
      for (Item item : between.get(place)) {
        items.add(item);
        int innermost = isBeforeLast.size() - 1;
        if (item.repeatStart != null) {
          isBeforeLast.add(false);
        } else if (item.endingStart != null) {
          isBeforeLast.set(innermost, item.endingStart.last < item.endingStart.passes);
        } else if (item.repeatEnd != null) {
          isBeforeLast.remove(innermost);
        }
      }
    }
    joinParts(items);
    return items;
  }

  /**
   * Lets slurs, ties and so on go from one part of the same voices to the next one: only the start
   * of the first part and the end of the last one are where the voices really start and end
   */
  private static void joinParts(List<Item> items) {
    Item first = null;
    Item lastEdge = null;
    for (Item item : items) {
      if (!item.isVoicesEdge) {
        continue;
      }
      if (first == null) {
        first = item;
        first.wholeVoices = new ArrayList<List<Item>>();
        for (List<Item> voice : first.otherVoices) {
          first.wholeVoices.add(new ArrayList<Item>(voice));
        }
      } else {
        item.isCut = true;
        lastEdge = item;
        if (!item.otherVoices.isEmpty()) {
          item.wholeVoices = new ArrayList<List<Item>>();
          for (int i = 0; i < item.otherVoices.size(); i++) {
            first.wholeVoices.get(i).addAll(item.otherVoices.get(i));
          }
        }
      }
    }
    lastEdge.isCut = false;
  }

  /** The \repeat or \alternative that has a repeat sign or an ending among these items */
  private static ParserRuleContext repeatAt(List<Item> items) {
    ParserRuleContext repeat = null;
    for (Item item : items) {
      if (item.repeatStart != null) {
        repeat = item.repeatStart;
      } else if (item.repeatEnd != null) {
        repeat = item.repeatEnd;
      } else if (item.endingStart != null) {
        repeat = item.endings;
      }
    }
    return repeat;
  }

  /**
   * Takes the repeats out of a voice, by how many ticks after its start they start or end; a \key
   * or \tempo, for example, right before one stays before it
   */
  private static TreeMap<Integer, List<Item>> takeRepeats(List<Item> voice) {
    TreeMap<Integer, List<Item>> taken = new TreeMap<Integer, List<Item>>();
    List<Item> kept = new ArrayList<Item>();
    // Since the last note or rest
    List<Item> waiting = new ArrayList<Item>();
    int position = 0;
    for (Item item : voice) {
      if (item.event != null) {
        kept.addAll(waiting);
        waiting.clear();
        kept.add(item);
        position += item.ticks();
        continue;
      }
      if (!item.isRepeat()) {
        waiting.add(item);
        continue;
      }
      if (!taken.containsKey(position)) {
        taken.put(position, new ArrayList<Item>());
      }
      for (Item before : waiting) {
        if (before.grace != null) {
          throw noNoteAfter(before.grace);
        }
        boolean isOfVoice = before.direction != null || before.staffChange != null;
        if (isOfVoice || before.isAfterNote()) {
          kept.add(before);
        } else {
          taken.get(position).add(before);
        }
      }
      waiting.clear();
      taken.get(position).add(item);
    }
    kept.addAll(waiting);
    voice.clear();
    voice.addAll(kept);
    return taken;
  }

  private static List<Item> withoutRepeats(List<Item> voice) {
    List<Item> others = new ArrayList<Item>();
    for (Item item : voice) {
      if (!item.isRepeat()) {
        others.add(item);
      }
    }
    return others;
  }

  /**
   * Takes every \bar, \break, \pageBreak, \segnoMark, \codaMark and \textEndMark before the first
   * note or rest out of a voice: they belong to what is before all voices
   */
  private static List<Item> takeSignsAtStart(List<Item> voice) {
    List<Item> signs = new ArrayList<Item>();
    int i = 0;
    while (voice.get(i).event == null) {
      Item item = voice.get(i);
      boolean isBarline = item.barline != null || item.lineBreak != null;
      if (isBarline || item.jumpSign != null || item.endWords != null) {
        signs.add(voice.remove(i));
      } else {
        i++;
      }
    }
    return signs;
  }

  /**
   * Takes every \clef, \key, \time, \ottava, \tempo, \mark and so on after the last note or rest
   * out of a voice: they are for what follows all voices
   */
  private static List<Item> takeChangesAtEnd(List<Item> voice) {
    List<Item> changes = new ArrayList<Item>();
    for (int i = voice.size() - 1; voice.get(i).event == null; i--) {
      Item item = voice.get(i);
      boolean isSignature = item.key != null || item.time != null || item.timeStyle != null;
      boolean isForStaff = isSignature || item.clef != null || item.ottava != null;
      boolean isMark = item.tempo != null || item.rehearsalMark != null || item.startWords != null;
      if (isForStaff || isMark) {
        changes.add(0, voice.remove(i));
      }
    }
    return changes;
  }

  /** It would not be clear which staff these changes at the end of the voice are for */
  private static void checkNoStaffChange(List<Item> voice, List<Item> changes) {
    boolean changesStaff = false;
    for (Item item : voice) {
      changesStaff |= item.staffChange != null;
    }
    for (Item item : changes) {
      ParserRuleContext sign = staffSign(item);
      if (changesStaff && sign != null) {
        throw CompileError.at(
            sign, "write this " + sign.start.getText() + " after the >>: the voice changes staves");
      }
    }
  }

  /** The \key, \clef or \ottava that this is, which is for a single staff; null for all else */
  private static ParserRuleContext staffSign(Item item) {
    if (item.key != null) {
      return item.key.ctx;
    }
    return item.clef != null ? item.clef : item.ottava;
  }

  /** Two \ottava at the end of the voices must agree, as they are for what follows all of them */
  private static void checkOttavasAtEnd(List<Item> first, List<Item> changes) {
    LunaParser.OttavaContext before = null;
    for (int i = first.size() - 1; i >= 0 && before == null; i--) {
      if (first.get(i).event != null) {
        break;
      }
      before = first.get(i).ottava;
    }
    LunaParser.OttavaContext after = null;
    for (Item item : changes) {
      after = item.ottava == null ? after : item.ottava;
    }
    if (before != null && after != null && octaves(before) != octaves(after)) {
      throw anotherOne(before, after);
    }
  }

  private List<Item> voice(LunaParser.BodyContext ctx) {
    checkVoice(ctx);
    List<Item> items = items(ctx);
    if (!hasEvent(items)) {
      throw CompileError.at(ctx, "nothing is played in this voice: write s1, for example");
    }
    return items;
  }

  /** Refuses what one of several voices cannot have */
  private void checkVoice(ParseTree tree) {
    if (tree instanceof LunaParser.VoicesContext) {
      throw CompileError.at(
          (LunaParser.VoicesContext) tree, "voices inside one of several voices are not supported");
    }
    if (tree instanceof LunaParser.CadenzaContext) {
      LunaParser.CadenzaContext cadenza = (LunaParser.CadenzaContext) tree;
      throw CompileError.at(
          cadenza,
          "a " + cadenza.getText() + " goes before or after the << >> of the voices, not inside");
    }
    if (tree instanceof LunaParser.PickupContext) {
      throw CompileError.at(
          (LunaParser.PickupContext) tree, "a \\partial goes before the << of the voices");
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : eventsOf((LunaParser.NamedContext) tree)) {
        checkVoice(event);
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      checkVoice(tree.getChild(i));
    }
  }

  /** \grace { d16 e } c4 -> the two that belong to c */
  private Item grace(LunaParser.GraceContext ctx) {
    Token kind = ctx.GRACE().getSymbol();
    String name = kind.getText();
    List<Item> items = graceNotes(kind, ctx.graceNotes());
    checkGraceRepeats(items);
    Token slurStart = items.get(0).marks.slurStart;
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      if (item.marks.slurStart != null && item != items.get(0)) {
        throw CompileError.at(
            item.marks.slurStart, "only the first grace note can start a slur: it goes over all");
      }
      // The Grace has it
      item.event.marks.startsSlur = false;
      notes.add(item.event);
    }
    boolean isSlashed = name.equals("\\slashedGrace") || name.equals("\\acciaccatura");
    boolean hasSlur = name.equals("\\acciaccatura") || name.equals("\\appoggiatura");
    if (hasSlur && slurStart != null) {
      throw CompileError.at(slurStart, name + " has a slur already: leave out this (");
    }
    Grace grace = new Grace(notes, isSlashed, hasSlur || slurStart != null);
    return Item.grace(new GraceMark(grace, kind, slurStart));
  }

  /** The notes and chords after a \grace, for example, of which there is at least one */
  private List<Item> graceNotes(Token kind, LunaParser.GraceNotesContext ctx) {
    boolean wasInGrace = isInGrace;
    isInGrace = true;
    List<Item> items = new ArrayList<Item>();
    if (ctx.note() != null) {
      items.add(note(ctx.note()));
    } else if (ctx.sameNote() != null) {
      items.add(sameNote(ctx.sameNote()));
    } else if (ctx.chord() != null) {
      items.add(chord(ctx.chord()));
    } else if (ctx.sameChord() != null) {
      items.add(sameChord(ctx.sameChord()));
    } else {
      items.addAll(items(ctx.event(), ctx.named()));
    }
    isInGrace = wasInGrace;
    if (items.isEmpty()) {
      throw CompileError.at(kind, "this " + kind.getText() + " has no notes in its { }");
    }
    for (Item item : items) {
      if (!(item.event instanceof Note) || item.tuplet != null) {
        throw CompileError.at(
            kind, kind.getText() + " can only have plain notes and chords in its { }");
      }
    }
    checkBeams(items, null, 0);
    return items;
  }

  /**
   * \afterGrace c2 { d16 e } -> c, and then the two that belong to it; they are read in this order,
   * so a length or octave carries over from c to d, and from e to what follows
   */
  private List<Item> afterGrace(LunaParser.AfterGraceContext ctx) {
    Token kind = ctx.AFTER_GRACE().getSymbol();
    if (ctx.FRACTION() != null) {
      throw CompileError.at(
          ctx.FRACTION().getSymbol(),
          "leave out this "
              + ctx.FRACTION().getText()
              + ": the small notes of an \\afterGrace always come right before what follows them");
    }
    if (ctx.graceNotes().sameNote() != null) {
      throw CompileError.at(
          ctx.graceNotes(),
          "an \\afterGrace needs small notes after its note, like \\afterGrace c2 { d16 e }; a"
              + " length alone can only be inside the { }");
    }
    Item main;
    if (ctx.note() != null) {
      main = note(ctx.note());
    } else if (ctx.chord() != null) {
      main = chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      main = sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          kind,
          "an \\afterGrace starts with the note or chord that its small notes belong to, like"
              + " \\afterGrace c2 { d16 e }");
    }
    isInAfterGrace = true;
    List<Item> items = graceNotes(kind, ctx.graceNotes());
    isInAfterGrace = false;
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event);
    }
    return Arrays.asList(main, Item.afterGrace(new Grace(notes, false, false), items));
  }

  /**
   * Refuses \grace { q8 <d f> }, as it is not clear whether the q is the chord before the grace
   * notes or the one after it; \grace { 8 d } is the same with a note
   */
  private static void checkGraceRepeats(List<Item> items) {
    // Whether what a q, or a length alone, repeats is among the grace notes
    boolean hasChord = false;
    boolean hasNote = false;
    Token firstQ = null;
    Token firstLength = null;
    for (Item item : items) {
      boolean isLength = item.repeat != null && !item.isChord;
      boolean isWrittenChord = item.repeat == null && item.isChord;
      if (isWrittenChord && firstQ != null) {
        throw unclearRepeat(firstQ, "q", "chord");
      }
      if (!isLength && firstLength != null) {
        throw unclearRepeat(firstLength, "length", "note");
      }
      hasChord |= isWrittenChord;
      hasNote |= !isLength;
      if (isLength && !hasNote && firstLength == null) {
        firstLength = item.repeat;
      } else if (item.repeat != null && item.isChord && !hasChord && firstQ == null) {
        firstQ = item.repeat;
      }
    }
  }

  private static CompileError unclearRepeat(Token repeat, String what, String repeated) {
    return CompileError.at(
        repeat,
        "this "
            + what
            + " could mean the "
            + repeated
            + " before these grace notes or the one after it: write out its notes");
  }

  /** The same items, but with each R as one rest for every bar that it fills */
  private static List<Item> withOneRestPerBar(List<Item> items, BarCounter bars, int start) {
    List<Item> split = new ArrayList<Item>();
    int position = start;
    for (Item item : items) {
      if (item.event instanceof BarRest) {
        split.addAll(barRests(item, position, bars));
      } else {
        split.add(item);
      }
      position += item.ticks();
    }
    return split;
  }

  /** R1*2 -> R1 R1, where the first one has its marks */
  private static List<Item> barRests(Item item, int start, BarCounter bars) {
    int end = start + item.ticks();
    List<Item> rests = new ArrayList<Item>();
    int position = start;
    while (position < end) {
      Time time = bars.time(position);
      int next = position + time.barTicks();
      if (bars.hasCadenza(position, next)) {
        throw CompileError.at(
            item.marks.barRest,
            "an R rests for whole bars, and there are none in a cadenza or right after it: write"
                + " r or s here");
      }
      // An ending of a repeat starts a bar even inside the one before it, and with a \partial a bar
      // may be shorter or longer
      boolean isWholeBar =
          bars.intoBar(position) == 0
              && bars.intoBar(next - 1) == next - 1 - position
              && bars.intoBar(next) == 0;
      if (!isWholeBar || next > end) {
        throw CompileError.at(
            item.marks.barRest,
            "an R rests for whole bars, like "
                + (time.barTicks() == TICKS_PER_WHOLE ? "R1" : "R1*" + time)
                + " in "
                + time
                + ": write r for any other rest");
      }
      boolean isFirst = rests.isEmpty();
      MarkTokenGroup tokens = isFirst ? item.marks : new MarkTokenGroup();
      MarkGroup marks = isFirst ? item.event.marks : new MarkGroup();
      rests.add(Item.event(new BarRest(next - position, time, marks), tokens));
      position = next;
    }
    if (item.marks.words.start != null) {
      throw CompileError.at(
          item.marks.words.start,
          "an R cannot have a \\startTextSpan: write it after a note, or after an r or s");
    }
    if (rests.size() > 1 && item.marks.fermata != null) {
      throw CompileError.at(
          item.marks.fermata,
          "this R rests for "
              + rests.size()
              + " bars: write the one with the "
              + item.marks.fermata.getText()
              + " by itself");
    }
    return rests;
  }

  /**
   * Every |, \break and \pageBreak must come where a bar starts, and every tuplet must end in the
   * bar it starts in; the first bar starts after the pickup, if any
   *
   * @param start the position of the first item
   */
  private static void checkBars(List<Item> items, BarCounter bars, int start) {
    int position = start;
    int tupletStart = -1;
    for (Item item : items) {
      if (item.tuplet != null && tupletStart < 0) {
        tupletStart = position;
      }
      position += item.ticks();
      if (item.tuplet != null && item.event.length.tuplet.isLast) {
        int last = position - 1;
        if (!bars.isSameBar(tupletStart, last)) {
          throw CompileError.at(
              item.tuplet,
              "this tuplet crosses a barline: it must stay within one "
                  + bars.time(tupletStart)
                  + " bar");
        }
        tupletStart = -1;
      }
      int intoBar = bars.intoBar(position);
      Time time = bars.time(position);
      boolean isAfterCadenza = bars.isAfterCadenza(position);
      if (item.barCheck != null && isAfterCadenza) {
        throw CompileError.at(
            item.barCheck,
            "no bar starts in a cadenza or right after it: leave out this |, or write \\bar \"|\""
                + " for a barline");
      }
      if (item.barCheck != null && intoBar != 0) {
        throw CompileError.at(
            item.barCheck,
            "bar check failed: this | comes "
                + fraction(intoBar, time)
                + " into a "
                + time
                + " bar");
      }
      if (item.lineBreak != null && position == bars.start) {
        throw CompileError.at(
            item.lineBreak,
            "a " + item.lineBreak.getText() + " comes after a bar of music, not at the start");
      }
      if (item.lineBreak != null && isAfterCadenza && tupletStart >= 0) {
        throw CompileError.at(
            item.lineBreak, "a " + item.lineBreak.getText() + " cannot be inside a tuplet");
      }
      if (item.lineBreak != null && intoBar != 0 && !isAfterCadenza) {
        throw CompileError.at(
            item.lineBreak,
            "a "
                + item.lineBreak.getText()
                + " must be at the end of a bar: this one comes "
                + fraction(intoBar, time)
                + " into a "
                + time
                + " bar");
      }
    }
  }

  /**
   * There is only one tempo at a time, also in the staves before this one, and every \tempo needs a
   * note or rest after it
   */
  private void checkTempos(List<Item> items) {
    addTempos(items, 0);
    int position = 0;
    TempoMark last = null;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addTempos(voice, position);
      }
      position += item.ticks();
      if (item.event != null) {
        last = null;
      } else if (item.tempo != null) {
        last = item.tempo;
      }
    }
    if (last != null) {
      throw CompileError.at(
          last.start, "nothing is played at this \\tempo: a note or rest must follow");
    }
  }

  /** Adds each \tempo of these items, the first of which starts at this position */
  private void addTempos(List<Item> items, int position) {
    for (Item item : items) {
      position += item.ticks();
      if (item.tempo == null) {
        continue;
      }
      TempoMark other = tempos.get(position);
      if (other != null && !other.tempo.isSame(item.tempo.tempo)) {
        throw CompileError.at(
            item.tempo.start,
            "another \\tempo starts at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      tempos.put(position, item.tempo);
    }
  }

  /** \change Staff = "left" -> the place of that staff in the score, from 0 */
  private static int place(LunaParser.StaffChangeContext change, StaffSetup settings) {
    Integer place = settings.places.get(change.name.getText());
    if (place == null) {
      throw CompileError.at(
          change.name,
          "no staff is called "
              + change.name.getText()
              + ": name it in the same score, as in \\new Staff = "
              + change.name.getText()
              + " { }");
    }
    return place;
  }

  /**
   * A \change Staff needs a note or rest after it in the same voice; and what belongs to a staff,
   * and not to its notes, is in the music of that staff
   *
   * @param staff the staff that the items start on
   */
  private static void checkStaffChanges(List<Item> items, int staff, StaffSetup settings) {
    int around = staff;
    int last = staff;
    LunaParser.StaffChangeContext change = null;
    Token tie = null;
    for (Item item : items) {
      if (item.staffChange != null) {
        change = item.staffChange;
        staff = place(change, settings);
      } else if (!item.otherVoices.isEmpty()) {
        for (List<Item> voice : item.otherVoices) {
          checkStaffChanges(voice, staff, settings);
        }
        around = staff;
      } else if (item.isVoicesEdge) {
        if (change != null) {
          throw nothingFollows(change);
        }
        staff = around;
      } else if (item.event != null) {
        if (tie != null && staff != last) {
          throw CompileError.at(tie, "a ~ cannot go to a note on another staff: use a slur ( )");
        }
        tie = item.marks.tie;
        last = staff;
        change = null;
      }
      if (staff != settings.index) {
        checkOnOtherStaff(item);
      }
    }
    if (change != null) {
      throw nothingFollows(change);
    }
  }

  /** The \key, \clef, \ottava and pedals of a staff are not in the music of another one */
  private static void checkOnOtherStaff(Item item) {
    Token sign = null;
    if (staffSign(item) != null) {
      sign = staffSign(item).start;
    } else if (!item.marks.pedalsDown.isEmpty()) {
      sign = item.marks.pedalsDown.get(0);
    } else if (!item.marks.pedalsUp.isEmpty()) {
      sign = item.marks.pedalsUp.get(0);
    }
    if (sign != null) {
      throw CompileError.at(
          sign,
          "write this "
              + sign.getText()
              + " in the music of the staff that it is for, not after a \\change Staff");
    }
  }

  /**
   * There is only one key and one clef at a time, and every \key and \clef needs a note or rest
   * after it
   */
  private static void checkKeysAndClefs(List<Item> items, StaffSetup settings) {
    KeyMark key = settings.key;
    LunaParser.ClefContext clef = settings.clef;
    for (Item item : items) {
      if (item.event != null) {
        key = null;
        clef = null;
      } else if (item.key != null) {
        if (key != null && !key.key.isSame(item.key.key)) {
          throw anotherOne(key.ctx, item.key.ctx);
        }
        key = item.key;
      } else if (item.clef != null) {
        if (clef != null && !clef(clef).isSame(clef(item.clef))) {
          throw anotherOne(clef, item.clef);
        }
        clef = item.clef;
      }
    }
    // One before all of the music may also be before none at all
    if (key != null && key != settings.key) {
      throw nothingFollows(key.ctx);
    }
    if (clef != null && clef != settings.clef) {
      throw nothingFollows(clef);
    }
    checkKeysAndClefsOfVoices(items, settings);
  }

  /** A \key or \clef in one of several voices is for all, so another one at that time must agree */
  private static void checkKeysAndClefsOfVoices(List<Item> items, StaffSetup settings) {
    Map<Integer, KeyMark> keys = new HashMap<Integer, KeyMark>();
    Map<Integer, LunaParser.ClefContext> clefs = new HashMap<Integer, LunaParser.ClefContext>();
    if (settings.key != null) {
      keys.put(0, settings.key);
    }
    if (settings.clef != null) {
      clefs.put(0, settings.clef);
    }
    addKeysAndClefs(items, 0, keys, clefs);
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addKeysAndClefs(voice, position, keys, clefs);
      }
      position += item.ticks();
    }
  }

  /** Adds each \key and \clef of these items, the first of which starts at this position */
  private static void addKeysAndClefs(
      List<Item> items,
      int position,
      Map<Integer, KeyMark> keys,
      Map<Integer, LunaParser.ClefContext> clefs) {
    for (Item item : items) {
      if (item.key != null) {
        KeyMark before = keys.put(position, item.key);
        if (before != null && !before.key.isSame(item.key.key)) {
          throw anotherOne(before.ctx, item.key.ctx);
        }
      }
      if (item.clef != null) {
        LunaParser.ClefContext before = clefs.put(position, item.clef);
        if (before != null && !clef(before).isSame(clef(item.clef))) {
          throw anotherOne(before, item.clef);
        }
      }
      position += item.ticks();
    }
  }

  /** Notes must follow an \ottava, but not \ottava 0: it may be there only to end the one before */
  private static void checkOttavas(List<Item> items) {
    LunaParser.OttavaContext last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.ottava != null) {
        last = item.ottava;
      }
    }
    if (last != null && octaves(last) != 0) {
      throw nothingFollows(last);
    }
    Map<Integer, LunaParser.OttavaContext> ottavas = ottavas(items, 0);
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        Map<Integer, LunaParser.OttavaContext> others = ottavas(voice, position);
        checkSameOttavas(ottavas, others);
        ottavas.putAll(others);
      }
      position += item.ticks();
    }
  }

  /** The last \ottava at each place in these items, the first of which starts at this position */
  private static Map<Integer, LunaParser.OttavaContext> ottavas(List<Item> items, int position) {
    Map<Integer, LunaParser.OttavaContext> ottavas =
        new TreeMap<Integer, LunaParser.OttavaContext>();
    for (Item item : items) {
      if (item.ottava != null) {
        ottavas.put(position, item.ottava);
      }
      position += item.ticks();
    }
    return ottavas;
  }

  /** An \ottava in one of several voices is for all, so another one at that time must agree */
  private static void checkSameOttavas(
      Map<Integer, LunaParser.OttavaContext> first, Map<Integer, LunaParser.OttavaContext> second) {
    for (Map.Entry<Integer, LunaParser.OttavaContext> entry : second.entrySet()) {
      LunaParser.OttavaContext before = first.get(entry.getKey());
      if (before != null && octaves(before) != octaves(entry.getValue())) {
        throw anotherOne(before, entry.getValue());
      }
    }
  }

  /** A note or rest must follow a \numericTimeSignature or \defaultTimeSignature */
  private static void checkTimeStyles(List<Item> items) {
    LunaParser.TimeStyleContext last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.timeStyle != null) {
        last = item.timeStyle;
      }
    }
    if (last != null) {
      throw nothingFollows(last);
    }
  }

  /** Two \key or two \clef at the same time that do not agree */
  private static CompileError anotherOne(ParserRuleContext before, ParserRuleContext change) {
    return CompileError.at(
        change,
        "another "
            + change.start.getText()
            + " starts at the same time, on line "
            + before.start.getLine()
            + ": a staff has one at a time");
  }

  /** Such as a \key, \clef, \ottava or \time at the end of a staff */
  private static CompileError nothingFollows(ParserRuleContext last) {
    return CompileError.at(
        last,
        "nothing is played after this " + last.start.getText() + ": a note or rest must follow");
  }

  /**
   * In beats when it is a whole number of them, else in sixteenths, thirty-seconds or 64ths: 3/4,
   * 3/16, 3/32, 7/64; after a dotted 64th or in the middle of a tuplet none of them fits, so it is
   * as short as it can be: 3/128, 1/12
   */
  private static String fraction(int ticks, Time time) {
    if (ticks % time.beatTicks() == 0) {
      return ticks / time.beatTicks() + "/" + time.beat;
    }
    for (int part = 16; part <= 64; part *= 2) {
      int ticksPerPart = TICKS_PER_WHOLE / part;
      if (ticks % ticksPerPart == 0) {
        return ticks / ticksPerPart + "/" + part;
      }
    }
    int parts = TICKS_PER_WHOLE;
    for (int prime : new int[] {2, 3, 5, 7}) {
      while (ticks % prime == 0 && parts % prime == 0) {
        ticks /= prime;
        parts /= prime;
      }
    }
    return ticks + "/" + parts;
  }

  /**
   * A tied note must be followed by a note of the same pitch; only what is between events, such as
   * a bar check, may sit in between. In chords one pitch that both have is enough, and only what
   * both have is held on
   */
  private static void checkTies(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      Token tie = item.marks.tie;
      if (tie == null) {
        continue;
      }
      if (item.marks.openTieAfter != null) {
        throw CompileError.at(
            item.marks.openTieAfter,
            "a \\laissezVibrer is a tie to nothing, but this note is tied to the next one already");
      }
      int next = nextEvent(items, i);
      if (next == items.size()) {
        throw CompileError.at(tie, "this ~ ties to nothing: a note of the same pitch must follow");
      }
      checkNoVoicesEdge(items.subList(i, next), tie);
      Item after = items.get(next);
      if (after.pitches().isEmpty()) {
        throw CompileError.at(tie, "this ~ ties to a rest: a note of the same pitch must follow");
      }
      if (!haveOneTogether(item.pitches(), after.pitches())) {
        throw CompileError.at(
            tie,
            "this ~ ties "
                + show(item.pitches())
                + " to "
                + show(after.pitches())
                + ": a tie needs the same pitch on both sides");
      }
      if (after.marks.openTieBefore != null) {
        throw CompileError.at(
            after.marks.openTieBefore,
            "a \\repeatTie is a tie from nothing, but this note is tied to the one before already");
      }
    }
  }

  /** A ~ or \glissando goes to a note of its own voice, and what is between voices has none */
  private static void checkNoVoicesEdge(List<Item> items, Token mark) {
    for (Item item : items) {
      if (item.isOuterEdge()) {
        throw acrossVoicesEdge(mark);
      }
    }
  }

  private static CompileError acrossVoicesEdge(Token mark) {
    return CompileError.at(
        mark, "a " + mark.getText() + " cannot go into or out of the voices of a << >>");
  }

  /** Where the first event after this one is; the number of items when there is none */
  private static int nextEvent(List<Item> items, int index) {
    int next = index + 1;
    while (next < items.size() && items.get(next).event == null) {
      next++;
    }
    return next;
  }

  /** A \glissando goes to the note or chord right after it, with no grace notes in between */
  private static void checkSlides(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Token slide = items.get(i).marks.slide;
      if (slide == null) {
        continue;
      }
      int next = nextEvent(items, i);
      if (next == items.size()) {
        throw CompileError.at(slide, "this \\glissando slides to nothing: a note must follow");
      }
      checkNoVoicesEdge(items.subList(i, next), slide);
      if (!(items.get(next).event instanceof Note)) {
        throw CompileError.at(slide, "this \\glissando slides to a rest: a note must follow");
      }
      for (Item between : items.subList(i, next)) {
        if (between.grace != null || between.afterGrace != null) {
          throw CompileError.at(slide, "a \\glissando to grace notes is not supported");
        }
      }
    }
  }

  /** Grace notes belong to the note right after them */
  private static void checkGraces(List<Item> items) {
    GraceMark open = null;
    for (Item item : items) {
      if (open != null && item.barCheck == null && !(item.event instanceof Note)) {
        throw noNoteAfter(open);
      }
      if (item.barCheck == null) {
        open = item.grace;
      }
    }
    if (open != null) {
      throw noNoteAfter(open);
    }
  }

  private static CompileError noNoteAfter(GraceMark grace) {
    return CompileError.at(
        grace.start,
        "a note or chord must be right after this "
            + grace.start.getText()
            + ": write a \\clef, for example, before it, and all its notes in one { }");
  }

  /**
   * Every ( needs a ) on a later note of the same voice, before the next (; the small notes of an
   * \afterGrace can have them too
   */
  private static void checkSlurs(List<Item> items) {
    Token open = null;
    Token graceSlur = null;
    // Now, and where the open slur started
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : withSmallNotes(items)) {
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw acrossVoicesEdge(open);
        }
      }
      if (item.event != null && graceSlur != null && item.marks.slurEnd == null) {
        throw CompileError.at(
            graceSlur,
            "this slur must end at the note after the grace notes, like \\grace d8( c4)");
      }
      if (item.event != null) {
        graceSlur = null;
      }
      // Whichever is written first: a note ends the slur before it, and then starts its own
      if (item.marks.slurEnd != null) {
        if (open == null) {
          throw CompileError.at(
              item.marks.slurEnd, "this ) ends no slur: an earlier note needs a (, like d4( e)");
        }
        if (isInVoices != isOpenInVoices) {
          throw acrossVoicesEdge(item.marks.slurEnd);
        }
        open = null;
      }
      if (item.marks.slurStart != null) {
        if (open != null) {
          throw slurInside(item.marks.slurStart, open);
        }
        open = item.marks.slurStart;
        isOpenInVoices = isInVoices;
      }
      if (item.grace != null && item.grace.slurStart != null) {
        if (open != null) {
          throw slurInside(item.grace.slurStart, open);
        }
        open = item.grace.slurStart;
        isOpenInVoices = isInVoices;
        graceSlur = open;
      }
    }
    if (open != null) {
      throw CompileError.at(open, "this slur never ends: a later note needs a ), like d4( e)");
    }
  }

  /** The same items, with the small notes of each \afterGrace after it */
  private static List<Item> withSmallNotes(List<Item> items) {
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      all.add(item);
      if (item.smallNotes != null) {
        all.addAll(item.smallNotes);
      }
    }
    return all;
  }

  /** Every \( needs a \) on a later note of the same voice, before the next \(, and so on */
  private static void checkLines(List<Item> items) {
    for (Line line : Line.values()) {
      String example = ", like d4" + exampleStart(line) + " e" + line.end();
      Token open = null;
      // Now, and where the open one started
      boolean isInVoices = false;
      boolean isOpenInVoices = false;
      for (Item item : items) {
        if (item.isOuterEdge()) {
          isInVoices = !item.otherVoices.isEmpty();
          if (open != null && isOpenInVoices) {
            throw acrossVoicesEdge(open);
          }
        }
        LineTokenPair tokens = item.marks.of(line);
        // Whichever is written first: a note ends the one before it, and then starts its own
        if (tokens.end != null) {
          if (open == null) {
            throw CompileError.at(
                tokens.end,
                "this "
                    + line.end()
                    + " ends nothing: an earlier note needs a "
                    + line.start()
                    + example);
          }
          if (isInVoices != isOpenInVoices) {
            throw acrossVoicesEdge(tokens.end);
          }
          open = null;
        }
        if (tokens.start != null) {
          if (open != null) {
            throw CompileError.at(
                tokens.start,
                "this "
                    + line.start()
                    + " is inside the one from line "
                    + open.getLine()
                    + ": that one must end with a "
                    + line.end()
                    + " first");
          }
          open = tokens.start;
          isOpenInVoices = isInVoices;
        }
      }
      if (open != null) {
        throw CompileError.at(
            open,
            "this " + line.start() + " never ends: a later note needs a " + line.end() + example);
      }
    }
  }

  private static String exampleStart(Line line) {
    return line == Line.WORDS ? WORDS_LINE_EXAMPLE : line.start();
  }

  /** The first of these that is there, or null */
  private static Token firstOf(Token... tokens) {
    for (Token token : tokens) {
      if (token != null) {
        return token;
      }
    }
    return null;
  }

  private static CompileError slurInside(Token slurStart, Token open) {
    return CompileError.at(
        slurStart,
        "this ( starts a slur inside the one from line "
            + open.getLine()
            + ": that one must end with a ) first");
  }

  /**
   * Every [ needs a ] on a later note of the same bar, before the next [, and what is between them
   * must be short enough for a beam
   *
   * @param bars null for grace notes, which are in no bar
   * @param from where the first of the items starts
   */
  private static void checkBeams(List<Item> items, BarCounter bars, int from) {
    Token open = null;
    int start = from;
    int position = from;
    for (Item item : items) {
      if (open != null && item.isOuterEdge()) {
        throw CompileError.at(open, "a beam cannot go into or out of the voices of a << >>");
      }
      if (open != null && item.lineBreak != null) {
        throw CompileError.at(
            item.lineBreak, "a " + item.lineBreak.getText() + " cannot be under a beam");
      }
      Token end = item.marks.beamEnd;
      Token next = item.marks.beamStart;
      if (end != null && open == null) {
        throw CompileError.at(end, "this ] ends no beam: an earlier note needs a [, like d8[ e]");
      }
      if (next != null && open != null) {
        throw CompileError.at(
            next,
            "this [ starts a beam inside the one from line "
                + open.getLine()
                + ": that one must end with a ] on an earlier note");
      }
      if (next != null) {
        open = next;
        start = position;
      }
      if (open != null && item.event != null && !isShort(item.event)) {
        throw CompileError.at(
            open,
            "a beam joins only eighths and shorter notes: something under this one is longer");
      }
      if (open != null && item.marks.noBeam != null) {
        throw CompileError.at(item.marks.noBeam, "a note under a beam cannot have a \\noBeam");
      }
      position += item.ticks();
      if (end != null) {
        int last = position - 1;
        if (bars != null && !bars.isSameBar(start, last)) {
          throw CompileError.at(
              open,
              "this beam crosses a barline: it must stay within one " + bars.time(start) + " bar");
        }
        open = null;
      }
    }
    if (open != null) {
      throw CompileError.at(open, "this beam never ends: a later note needs a ], like d8[ e]");
    }
  }

  /** Whether it has a flag or a beam, or as a rest a hook */
  private static boolean isShort(Event event) {
    return Music.TICKS.get(event.length.duration) < TICKS_PER_QUARTER;
  }

  /**
   * Every \< or \>, or \cresc and so on, needs an end on a later note: a \!, a dynamic, or the next
   * one of them; one that goes on over several voices is the only one that the first of them can
   * have
   */
  private static void checkHairpins(List<Item> items) {
    Token open = null;
    // Now, and where the open one started
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : items) {
      MarkTokenGroup marks = item.marks;
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw acrossVoicesEdge(open);
        }
      }
      Token inside = firstOf(marks.hairpinEnd, marks.dynamic, marks.hairpin);
      if (open != null && isInVoices && !isOpenInVoices && inside != null) {
        throw CompileError.at(
            inside,
            "this "
                + inside.getText()
                + " is under the "
                + open.getText()
                + " that starts before the voices, on line "
                + open.getLine()
                + ": end that one before them");
      }
      if (marks.hairpinEnd != null && open == null) {
        throw CompileError.at(
            marks.hairpinEnd,
            "this \\! ends no hairpin: an earlier note or rest needs a \\< or \\>, like d4\\<"
                + " e\\!");
      }
      if (marks.hairpinEnd != null || marks.dynamic != null) {
        open = null;
      }
      if (marks.hairpin != null) {
        open = marks.hairpin;
        isOpenInVoices = isInVoices;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open,
          "this "
              + open.getText()
              + " never ends: a later note or rest needs a \\! or a dynamic, like d4\\< e\\f");
    }
  }

  /**
   * Every {@code up} needs a {@code down} before it, in any voice, as a staff has only one of each
   * pedal; without an {@code up} after it, the pedal stays down
   */
  private static void checkPedals(List<Item> items, String down, String up) {
    TreeMap<Integer, Token> lifted = new TreeMap<Integer, Token>();
    TreeSet<Integer> pressed = new TreeSet<Integer>();
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addPedals(voice, position, down, up, lifted, pressed);
      }
      position += item.ticks();
    }
    addPedals(items, 0, down, up, lifted, pressed);
    int last = 0;
    for (Map.Entry<Integer, Token> lift : lifted.entrySet()) {
      if (pressed.subSet(last, lift.getKey()).isEmpty()) {
        throw CompileError.at(
            lift.getValue(),
            "this pedal is not down here: an earlier note or rest needs a "
                + down
                + ", like d4"
                + down
                + " e"
                + up);
      }
      // One that goes up and down at once is down again
      last = lift.getKey();
    }
  }

  /** Adds when this pedal goes up and down in these items, the first of which is at position */
  private static void addPedals(
      List<Item> items,
      int position,
      String down,
      String up,
      Map<Integer, Token> lifted,
      TreeSet<Integer> pressed) {
    for (Item item : items) {
      Token lift = withText(item.marks.pedalsUp, up);
      if (lift != null) {
        lifted.put(position, lift);
      }
      if (withText(item.marks.pedalsDown, down) != null) {
        pressed.add(position);
      }
      position += item.ticks();
    }
  }

  /** The first of these tokens with this text, or null */
  private static Token withText(List<Token> tokens, String text) {
    for (Token token : tokens) {
      if (token.getText().equals(text)) {
        return token;
      }
    }
    return null;
  }

  private static boolean haveOneTogether(List<Pitch> some, List<Pitch> others) {
    for (Pitch pitch : some) {
      if (isIn(others, pitch)) {
        return true;
      }
    }
    return false;
  }

  private static boolean isIn(List<Pitch> pitches, Pitch wanted) {
    for (Pitch pitch : pitches) {
      if (pitch.isSame(wanted)) {
        return true;
      }
    }
    return false;
  }

  /** D3 for a note, and <C3 E3> for a chord */
  private static String show(List<Pitch> pitches) {
    if (pitches.size() == 1) {
      return pitches.get(0).toString();
    }
    List<String> all = new ArrayList<String>();
    for (Pitch pitch : pitches) {
      all.add(pitch.toString());
    }
    return "<" + String.join(" ", all) + ">";
  }

  /**
   * \relative c' { ... }: each note is put in the octave nearest the previous one (at most a fourth
   * away), then moved by its own ' and , marks; the start pitch is written in absolute octaves, f
   * (F3) when none is given
   */
  private List<Item> relative(LunaParser.RelativeContext ctx) {
    Pitch start = ctx.pitch() == null ? RELATIVE_DEFAULT_START : absolute(ctx.pitch());
    // A \transpose in it is not \relative, and does not go by a \fixed around it either
    return items(ctx.body(), start.steps(), OCTAVE_WITHOUT_MARKS);
  }

  /** \fixed c' { ... }: only the octave of this pitch counts, so fis' would do the same */
  private List<Item> fixed(LunaParser.FixedContext ctx) {
    return items(ctx.body(), null, absolute(ctx.pitch()).octave);
  }

  /** \transpose c d { c4 e } -> D3 and F#3 */
  private List<Item> transpose(LunaParser.TransposeContext ctx) {
    Interval around = transposed;
    transposed = around.plus(Interval.between(absolute(ctx.from), absolute(ctx.to)));
    List<Item> items = items(ctx.body(), null, octaveWithoutMarks);
    transposed = around;
    return items;
  }

  /**
   * What a \relative, \fixed or \transpose holds for, where octaves are read in another way than
   * around it
   *
   * @param start what the first note is near to, for \relative, else null
   * @param octave that of a note without marks
   */
  private List<Item> items(LunaParser.BodyContext body, Integer start, int octave) {
    Integer previousAround = previous;
    int octaveAround = octaveWithoutMarks;
    previous = start;
    octaveWithoutMarks = octave;
    List<Item> items = items(body);
    previous = previousAround;
    octaveWithoutMarks = octaveAround;
    return items;
  }

  /** { c4 d }, or another \relative, \fixed or \transpose without braces around it */
  private List<Item> items(LunaParser.BodyContext body) {
    if (body.relative() != null) {
      return relative(body.relative());
    }
    if (body.fixed() != null) {
      return fixed(body.fixed());
    }
    if (body.transpose() != null) {
      return transpose(body.transpose());
    }
    return items(body.event(), body.named());
  }

  /** d'' -> 2, d, -> -1; d,' is an error */
  private static int marks(List<LunaParser.OctaveContext> octave) {
    int marks = 0;
    for (LunaParser.OctaveContext mark : octave) {
      if (mark.start.getType() != octave.get(0).start.getType()) {
        throw CompileError.at(mark, "a note goes up with ' or down with , but not both");
      }
      marks += mark.OCTAVE_UP() != null ? 1 : -1;
    }
    return marks;
  }

  /** fis'4. -> F#4, a dotted quarter */
  private Item note(LunaParser.NoteContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    pitches.add(pitch(ctx.pitch()));
    Length length = length(ctx.length(), ctx.pitch(), ctx.pitch().getText());
    Item item = note(pitches, length, ctx.mark());
    addShown(item.event.marks.shownAccidentals, 0, ctx.shown());
    return item;
  }

  /** The ! or ? after a note, of which there is at most one */
  private static void addShown(
      List<ShownAccidental> shown, int note, List<LunaParser.ShownContext> ctx) {
    if (ctx.size() > 1) {
      throw CompileError.at(ctx.get(1), "a note has at most one ! or ?");
    }
    if (!ctx.isEmpty()) {
      shown.add(new ShownAccidental(note, ctx.get(0).SHOWN() == null));
    }
  }

  /**
   * <c e g>4 -> C3, E3 and G3, a quarter; inside \relative each one is near the one before it, and
   * what comes after the chord is near its first one
   */
  private Item chord(LunaParser.ChordContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    List<String> written = new ArrayList<String>();
    Integer first = null;
    List<NoteFinger> fingers = new ArrayList<NoteFinger>();
    List<SignSide> sides = new ArrayList<SignSide>();
    List<ShownAccidental> shown = new ArrayList<ShownAccidental>();
    for (LunaParser.ChordNoteContext note : ctx.chordNote()) {
      LunaParser.PitchContext one = note.pitch();
      Pitch pitch = pitch(one);
      if (isIn(pitches, pitch)) {
        throw CompileError.at(one, pitch + " is already in this chord");
      }
      if (note.FINGER().size() > 1) {
        throw CompileError.at(
            note.FINGER(1).getSymbol(),
            "a note in a chord has at most one finger: write more after the chord, like <c"
                + " e>4-1-3");
      }
      if (!note.FINGER().isEmpty()) {
        if (isInGrace) {
          throw noGraceMark(note.FINGER(0).getSymbol(), note.FINGER(0).getText());
        }
        Token finger = note.FINGER(0).getSymbol();
        addSide(sides, "NoteFinger(" + pitches.size() + ")", isAbove(finger));
        fingers.add(new NoteFinger(pitches.size(), finger(finger)));
      }
      addShown(shown, pitches.size(), note.shown());
      pitches.add(pitch);
      written.add(note.getText());
      if (first == null) {
        first = previous;
      }
    }
    previous = first;
    lastChord = pitches;
    Length length = length(ctx.length(), ctx, "<" + String.join(" ", written) + ">");
    Item item = note(pitches, length, ctx.mark());
    item.isChord = true;
    item.event.marks.noteFingers.addAll(fingers);
    item.event.marks.shownAccidentals.addAll(shown);
    item.event.marks.sides.addAll(sides);
    return item;
  }

  /** c4-. 8 -> the same note as an eighth, without the dot; after a chord it is the same chord */
  private Item sameNote(LunaParser.SameNoteContext ctx) {
    if (lastTempoWords != null && ctx.start.getTokenIndex() == lastTempoWords.getTokenIndex() + 1) {
      throw CompileError.at(
          ctx,
          "a length right after the words of a \\tempo is for its speed, as in \\tempo"
              + " \"Allegro\" 4 = 90: write out the note, like c4");
    }
    if (lastNotes == null) {
      throw CompileError.at(
          ctx,
          "a length alone repeats the last note or chord, as in c4 8, but there is none before it");
    }
    Length length = length(ctx.length(), ctx, ctx.getText());
    Item item = note(new ArrayList<Pitch>(lastNotes), length, ctx.mark());
    item.repeat = ctx.start;
    return item;
  }

  /**
   * <c e g>4-. q8 -> the same three notes as an eighth, without the dot
   *
   * <p>They are as high as they were, whatever \transpose or \relative is around the q, and what
   * comes after it in \relative is near what came before it
   */
  private Item sameChord(LunaParser.SameChordContext ctx) {
    if (lastChord == null) {
      throw CompileError.at(
          ctx, "a q repeats the last chord, as in <c e g>4 q, but there is none before it");
    }
    Length length = length(ctx.length(), ctx, ctx.SAME_CHORD().getText());
    Item item = note(new ArrayList<Pitch>(lastChord), length, ctx.mark());
    item.isChord = true;
    item.repeat = ctx.start;
    return item;
  }

  private Item note(List<Pitch> pitches, Length length, List<LunaParser.MarkContext> ctx) {
    for (LunaParser.MarkContext mark : ctx) {
      if (isInGrace && (mark.sided() != null || !isForGraceNotes(mark.start))) {
        throw noGraceMark(mark.start, mark.getText());
      }
    }
    lastNotes = pitches;
    MarkTokenGroup tokens = marksAfter(ctx, "note");
    MarkGroup marks = marks(tokens);
    for (LunaParser.MarkContext mark : ctx) {
      if (mark.tremolo() != null) {
        marks.tremolo = tremolo(mark.tremolo(), length);
      }
    }
    return Item.event(new Note(pitches, length, marks), tokens);
  }

  /** :16 -> Sixteenth; it must be shorter than its note and fill it */
  private static String tremolo(LunaParser.TremoloContext ctx, Length length) {
    if (ctx.each == null) {
      throw CompileError.at(ctx, "a : needs a number, like c4:16 for repeated sixteenths");
    }
    String number = ctx.each.getText();
    String each = Music.DURATIONS.get(number);
    if (each == null || !TREMOLOS.contains(number)) {
      throw CompileError.at(ctx, "a tremolo is :8, :16, :32 or :64, not :" + number);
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

  /** Whether a grace note can have this mark */
  private boolean isForGraceNotes(Token mark) {
    switch (mark.getType()) {
      case LunaLexer.SLUR_END:
        return isInAfterGrace;
      case LunaLexer.SLUR_START:
      case LunaLexer.BEAM_START:
      case LunaLexer.BEAM_END:
      case LunaLexer.NO_BEAM:
        return true;
      default:
        return false;
    }
  }

  private CompileError noGraceMark(Token mark, String text) {
    if (isInAfterGrace) {
      return CompileError.at(
          mark,
          "a small note of an \\afterGrace cannot have a "
              + text
              + ", only slurs like d16( e) or beams like d16[ e]");
    }
    return CompileError.at(
        mark, "a grace note cannot have a " + text + ", only a ( or beams like d16[ e]");
  }

  private static MarkGroup marks(MarkTokenGroup tokens) {
    MarkGroup marks = new MarkGroup();
    marks.isTied = tokens.tie != null;
    marks.slides = tokens.slide != null;
    marks.hasOpenTieAfter = tokens.openTieAfter != null;
    marks.hasOpenTieBefore = tokens.openTieBefore != null;
    marks.hasArpeggio = tokens.arpeggio != null;
    marks.startsSlur = tokens.slurStart != null;
    marks.endsSlur = tokens.slurEnd != null;
    marks.startsBeam = tokens.beamStart != null;
    marks.endsBeam = tokens.beamEnd != null;
    marks.hasNoBeam = tokens.noBeam != null;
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
    addSide(marks.sides, "Slur", tokens.sides.get(tokens.slurStart));
    marks.startsPhrase = tokens.phrase.start != null;
    marks.endsPhrase = tokens.phrase.end != null;
    addSide(marks.sides, "Phrase", tokens.sides.get(tokens.phrase.start));
    marks.startsTrillLine = tokens.trill.start != null;
    marks.endsTrillLine = tokens.trill.end != null;
    addSide(marks.sides, "TrillLine", tokens.sides.get(tokens.trill.start));
    if (tokens.words.start != null) {
      marks.wordsWithLine = words(tokens.wordsWithLine);
    }
    marks.endsWordsLine = tokens.words.end != null;
    addSide(marks.sides, "WordsLine", tokens.sides.get(tokens.words.start));
    addSide(marks.sides, "Fermata", tokens.sides.get(tokens.fermata));
    addSide(marks.sides, "Bow", tokens.sides.get(tokens.bow));
    if (tokens.bow != null) {
      marks.bow = tokens.bow.getType() == LunaLexer.DOWN_BOW ? "Down" : "Up";
    }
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
    for (Token string : tokens.textsOver) {
      marks.textsOver.add(words(string));
    }
    for (Token string : tokens.textsUnder) {
      marks.textsUnder.add(words(string));
    }
    for (Token technique : tokens.techniques) {
      String name = technique(technique);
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

  /** Nothing when the side is null, which leaves the sign where it always is */
  private static void addSide(List<SignSide> sides, String sign, Boolean isAbove) {
    if (isAbove != null) {
      sides.add(new SignSide(sign, isAbove));
    }
  }

  /** ^ or ^1 -> true, _ or _1 -> false, and null for anything else, such as -1 */
  private static Boolean isAbove(Token token) {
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
    boolean isFirst = mark.sided() == null && mark.wordsWithLine() == null;
    LunaParser.WordsWithLineContext words = wordsWithLine(mark);
    if (words != null && words.LINE_START() == null) {
      throw CompileError.at(
          words, "these words need a \\startTextSpan after them, like c4" + WORDS_LINE_EXAMPLE);
    }
    return isFirst ? mark.start : mark.stop;
  }

  /** Null when this mark is another one */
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

  /** -1 -> 1, the first finger; -0 is for none, as on an open string */
  private static int finger(Token token) {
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

  /** At the end of the last of these events */
  private static void addLineBreak(Token lineBreak, List<Event> events) {
    ChangeGroup changes = events.get(events.size() - 1).changes;
    changes.hasLineBreak = true;
    if (lineBreak.getType() == LunaParser.PAGE_BREAK) {
      changes.hasPageBreak = true;
    }
  }

  /** \longfermata -> Long */
  private static String fermata(Token token) {
    switch (token.getText()) {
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
      default:
        return "SnapPizzicato";
    }
  }

  /** The earlier one that is written the same way, or null */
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

  /** The earlier one of the same kind, or null */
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
  private static MarkTokenGroup marksAfter(List<LunaParser.MarkContext> ctx, String owner) {
    MarkTokenGroup marks = new MarkTokenGroup();
    for (LunaParser.MarkContext mark : ctx) {
      Token token = sign(mark);
      if (mark.text() == null && isAbove(mark.start) != null) {
        marks.sides.put(token, isAbove(mark.start));
      }
      String kind = token.getText();
      Token before;
      switch (token.getType()) {
        case LunaLexer.TIE:
          before = marks.tie;
          marks.tie = token;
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
        case LunaLexer.GLISSANDO:
          before = marks.slide;
          marks.slide = token;
          break;
        case LunaLexer.SLUR_START:
          before = marks.slurStart;
          marks.slurStart = token;
          break;
        case LunaLexer.SLUR_END:
          before = marks.slurEnd;
          marks.slurEnd = token;
          break;
        case LunaLexer.PHRASE_START:
          before = marks.phrase.start;
          marks.phrase.start = token;
          break;
        case LunaLexer.PHRASE_END:
          before = marks.phrase.end;
          marks.phrase.end = token;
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
          before = null;
          marks.fingers.add(token);
          break;
        case LunaLexer.OVER:
          before = null;
          marks.textsOver.add(mark.text().STRING().getSymbol());
          break;
        case LunaLexer.UNDER:
          before = null;
          marks.textsUnder.add(mark.text().STRING().getSymbol());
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

  /** r4 -> a quarter rest; r4\p -> the same, and what follows it is soft */
  private Item rest(LunaParser.RestContext ctx) {
    Length length = length(ctx.length(), ctx, ctx.REST().getText());
    MarkTokenGroup tokens = marksAfterRest(ctx.mark());
    return Item.event(new Rest(length, marks(tokens)), tokens);
  }

  /** s1*4\p -> four silent whole notes without a rest, the first of which has the \p */
  private List<Item> skips(LunaParser.SkipRestContext ctx) {
    Length length = length(ctx.length(), ctx, ctx.SKIP_REST().getText());
    if (ctx.factor != null) {
      isMultiplied = true;
    }
    return skips(length, ctx.factor, marksAfterRest(ctx.mark()));
  }

  /**
   * As many as the factor says; 1*3/4 is a half and a quarter
   *
   * @param factor null for only one
   */
  private static List<Item> skips(Length length, Token factor, MarkTokenGroup tokens) {
    List<Length> lengths = new ArrayList<Length>();
    if (factor == null) {
      lengths.add(length);
    } else if (factor.getType() == LunaLexer.NUMBER) {
      int times = multiplied(1, factor);
      for (int i = 0; i < times; i++) {
        lengths.add(length);
      }
    } else {
      lengths = lengths(multiplied(length.ticks(), factor), factor);
    }
    List<Item> skips = new ArrayList<Item>();
    for (Length each : lengths) {
      // Only the first one has the marks
      MarkTokenGroup marks = skips.isEmpty() ? tokens : new MarkTokenGroup();
      skips.add(Item.event(new Skip(each, marks(marks)), marks));
    }
    return skips;
  }

  /** Lengths without dots that are as long together, from the longest to the shortest */
  private static List<Length> lengths(int ticks, Token factor) {
    if (ticks % TICKS_PER_128TH != 0) {
      throw CompileError.at(
          factor, "this is not as long as some number of 128ths, so it cannot be skipped");
    }
    List<Length> lengths = new ArrayList<Length>();
    int left = ticks;
    for (int number = 1; number <= 128; number *= 2) {
      Length length = new Length(Music.DURATIONS.get(String.valueOf(number)), 0);
      while (left >= length.ticks()) {
        lengths.add(length);
        left -= length.ticks();
      }
    }
    return lengths;
  }

  /** R1*4 -> a rest as long as four whole ones; {@link #withOneRestPerBar} finds its bars */
  private Item barRest(LunaParser.BarRestContext ctx) {
    Token rest = ctx.BAR_REST().getSymbol();
    if (tupletsAround > 0) {
      throw CompileError.at(rest, "a tuplet cannot have an R, which rests for whole bars: use r");
    }
    int ticks = length(ctx.length(), ctx, rest.getText()).ticks();
    if (ctx.factor != null) {
      ticks = multiplied(ticks, ctx.factor);
      if (ticks < 0) {
        throw CompileError.at(ctx.factor, "an R rests for whole bars, and no bar is this long");
      }
      isMultiplied = true;
    }
    MarkTokenGroup tokens = marksAfterRest(ctx.mark());
    tokens.barRest = rest;
    return Item.event(new BarRest(ticks, null, marks(tokens)), tokens);
  }

  /** 80640 * 5/4 -> 100800; what does not divide evenly gives -1, which is no length at all */
  private static int multiplied(int ticks, Token factor) {
    String[] parts = factor.getText().split("/");
    long times = factor(parts[0]);
    long part = parts.length == 1 ? 1 : factor(parts[1]);
    if (times < 1 || times > MAX_FACTOR || part < 1 || part > MAX_FACTOR) {
      throw CompileError.at(
          factor, "a length can be multiplied by 1 to " + MAX_FACTOR + ", not " + factor.getText());
    }
    return ticks * times % part == 0 ? (int) (ticks * times / part) : -1;
  }

  private static int factor(String digits) {
    return digits.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(digits);
  }

  private static MarkTokenGroup marksAfterRest(List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      if (!isForRests(sign(mark))) {
        throw CompileError.at(mark, "a rest cannot have a " + mark.getText() + ", only a note can");
      }
    }
    return marksAfter(marks, "rest");
  }

  /** Whether a rest can have this mark too */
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
        return true;
      default:
        return false;
    }
  }

  /** fis' -> F#4, whatever is around it */
  private static Pitch absolute(LunaParser.PitchContext ctx) {
    return pitch(ctx, OCTAVE_WITHOUT_MARKS + marks(ctx.octave()));
  }

  private static Pitch pitch(LunaParser.PitchContext ctx, int octave) {
    Token name = ctx.NOTE_NAME().getSymbol();
    return new Pitch(letter(name), accidental(name), octave);
  }

  /**
   * fis' -> F#4, or inside \relative the F# nearest the note before it, and an octave up; then
   * moved by the \transpose around it
   */
  private Pitch pitch(LunaParser.PitchContext ctx) {
    int octave;
    if (previous == null) {
      octave = octaveWithoutMarks + marks(ctx.octave());
    } else {
      int up = Math.floorMod(pitch(ctx, 0).steps() - previous, 7);
      if (up > 3) {
        // More than a fourth up, so going down is nearer
        up -= 7;
      }
      int nearest = previous + up;
      previous = nearest + 7 * marks(ctx.octave());
      octave = Math.floorDiv(previous, 7);
    }
    return transposed(pitch(ctx, octave), ctx.NOTE_NAME().getSymbol());
  }

  /** The pitch written there, moved by every \transpose around it */
  private Pitch transposed(Pitch written, Token name) {
    int sharps = written.sharpsAfter(transposed);
    if (Math.abs(sharps) > MAX_SHARPS) {
      throw CompileError.at(
          name,
          "\\transpose gives this "
              + name.getText()
              + " "
              + Math.abs(sharps)
              + (sharps > 0 ? " sharps" : " flats")
              + ", but a note has at most "
              + MAX_SHARPS
              + ": transpose to the same pitch by another name, such as des for cis");
    }
    return written.movedBy(transposed);
  }

  /**
   * 4. -> a dotted quarter; a missing length repeats the one before, or is an error without one
   *
   * @param text the note, chord or rest as it is written, without a length
   */
  private Length length(LunaParser.LengthContext given, ParserRuleContext noteOrRest, String text) {
    if (given == null && duration == null) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: it is the first in its staff or music block, so there is no length to repeat");
    }
    if (given == null && isMultiplied) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: the one before it has a *, which is not repeated");
    }
    isMultiplied = false;
    if (given != null) {
      Length length = written(given);
      duration = length.duration;
      dots = length.dots;
    }
    return new Length(duration, dots);
  }

  /** 4. -> a dotted quarter */
  private static Length written(LunaParser.LengthContext ctx) {
    String number = ctx.duration.getText();
    String duration = Music.DURATIONS.get(number);
    if (duration == null) {
      throw CompileError.at(
          ctx.duration,
          "duration " + number + " is not supported: use \\breve, 1, 2, 4, 8, 16, 32, 64 or 128");
    }
    if (ctx.DOT().size() > MAX_DOTS) {
      throw CompileError.at(
          ctx.DOT(MAX_DOTS).getSymbol(), "at most " + MAX_DOTS + " dots, like d4..");
    }
    if (duration.equals("HundredTwentyEighth") && ctx.DOT().size() > 1) {
      throw CompileError.at(ctx.DOT(1).getSymbol(), "a 128th has at most one dot, like d128.");
    }
    return new Length(duration, ctx.DOT().size());
  }

  /** \tempo "Allegro" 4. = 60 -> the words, and 60 dotted quarters a minute */
  private Item tempo(LunaParser.TempoContext ctx) {
    lastTempoWords = ctx.speed() == null ? ctx.words : null;
    String words = ctx.words == null ? null : words(ctx.words);
    Tempo tempo = ctx.speed() == null ? new Tempo(words, null, 0) : tempo(words, ctx.speed());
    return Item.tempo(new TempoMark(tempo, ctx.start));
  }

  /** "Allegro" -> what is between the quotes */
  private static String words(Token string) {
    String words = string.getText().substring(1, string.getText().length() - 1);
    if (words.trim().isEmpty()) {
      throw CompileError.at(string, "there are no words between these quotes, as in \"Allegro\"");
    }
    for (int character : words.codePoints().toArray()) {
      if (!isDrawable(character)) {
        throw CompileError.at(
            string,
            "words cannot have a "
                + CompileError.show(new String(Character.toChars(character)))
                + ": only letters, digits and punctuation can be drawn");
      }
    }
    return words;
  }

  /** Whether it is in the font; a backslash and a tab are refused as well */
  private static boolean isDrawable(int character) {
    boolean isPlain = character >= ' ' && character <= '~' && character != '\\';
    // From an inverted exclamation mark to a long s, but not the hyphen that is not seen
    boolean isAccented = character >= 0xA1 && character <= 0x17F && character != 0xAD;
    boolean isCyrillic = character >= 0x400 && character <= 0x45F;
    return isPlain || isAccented || isCyrillic || PUNCTUATION.indexOf(character) >= 0;
  }

  /** 4. = 60; its beat is not a length for the notes after it */
  private static Tempo tempo(String words, LunaParser.SpeedContext ctx) {
    Length beat = written(ctx.beat);
    if (beat.duration.equals("SixtyFourth") || beat.duration.equals("HundredTwentyEighth")) {
      throw CompileError.at(
          ctx.beat,
          "a tempo cannot count "
              + ctx.beat.duration.getText()
              + "ths: use a beat of \\breve, 1, 2, 4, 8, 16 or 32");
    }
    // How many of these beats a minute are as fast as those quarters, rounded up
    int slowest = (MIN_QUARTERS_PER_MINUTE * TICKS_PER_QUARTER + beat.ticks() - 1) / beat.ticks();
    int least = Math.max(MIN_PER_MINUTE, slowest);
    String text = ctx.perMinute.getText();
    int perMinute = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (perMinute < least || perMinute > MAX_PER_MINUTE) {
      throw CompileError.at(
          ctx.perMinute,
          "a tempo needs " + least + " to " + MAX_PER_MINUTE + " beats a minute, not " + text);
    }
    return new Tempo(words, beat, perMinute);
  }

  /** \ottava -1 -> -1 */
  private static int octaves(LunaParser.OttavaContext ctx) {
    switch (ctx.octaves.getText()) {
      case "0":
        return 0;
      case "1":
        return 1;
      case "2":
        return 2;
      case "3":
        return 3;
      case "-1":
        return -1;
      case "-2":
        return -2;
      case "-3":
        return -3;
      default:
        throw CompileError.at(
            ctx.octaves,
            "an \\ottava is 1, 2 or 3 for octaves up, -1, -2 or -3 for octaves down, or 0 to end"
                + " it, not "
                + ctx.octaves.getText());
    }
  }

  /** \bar "||" -> Double */
  private static String barline(LunaParser.BarlineContext ctx) {
    String text = ctx.kind.getText();
    switch (text.substring(1, text.length() - 1)) {
      case "|":
        return "Single";
      case "||":
        return "Double";
      case "|.":
        return "Final";
      case "!":
        return "Dashed";
      case ";":
        return "Dotted";
      case "'":
        return "Tick";
      default:
        throw CompileError.at(
            ctx.kind,
            "\\bar "
                + text
                + " is not supported: use \"|\", \"||\", \"|.\", \"!\" for dashes, \";\" for dots"
                + " or \"'\" for a tick; repeat signs come from \\repeat volta 2 { }");
    }
  }

  /** \clef bass -> BASS, and \clef "treble_8" -> TREBLE an octave lower */
  private static Clef clef(LunaParser.ClefContext ctx) {
    if (ctx.CLEF_NAME() != null) {
      if (ctx.FINGER() != null) {
        String name = ctx.CLEF_NAME().getText() + ctx.FINGER().getText();
        throw CompileError.at(
            ctx.CLEF_NAME().getSymbol(),
            "a clef with a number needs quotes, like \\clef \"" + name + "\"");
      }
      return new Clef(CLEFS.get(ctx.CLEF_NAME().getText()), 0);
    }
    String written = ctx.name.getText();
    String name = written.substring(1, written.length() - 1);
    int octaves = 0;
    for (Map.Entry<String, Integer> number : CLEF_NUMBERS.entrySet()) {
      if (name.endsWith(number.getKey())) {
        name = name.substring(0, name.length() - number.getKey().length());
        octaves = number.getValue();
        break;
      }
    }
    if (!CLEFS.containsKey(name)) {
      throw CompileError.at(ctx.name, "clef " + written + LunaError.UNKNOWN_CLEF);
    }
    return new Clef(CLEFS.get(name), octaves);
  }

  /** \key d \major inside \transpose c d -> E major */
  private KeyMark transposedKey(LunaParser.KeySignatureContext ctx) {
    Key key = key(ctx);
    // The octave does not matter
    Pitch tonic = new Pitch(key.letter, key.accidental, 0);
    Pitch moved = transposed(tonic, ctx.NOTE_NAME().getSymbol());
    return new KeyMark(new Key(moved.letter, moved.accidental, key.mode), ctx);
  }

  /** \key d \major -> D major */
  private static Key key(LunaParser.KeySignatureContext ctx) {
    Token tonic = ctx.NOTE_NAME().getSymbol();
    return new Key(letter(tonic), accidental(tonic), MODES.get(ctx.SCALE().getText()));
  }

  /** \time 7/4 */
  private static Time time(LunaParser.TimeSignatureContext ctx) {
    Token fraction = ctx.FRACTION().getSymbol();
    String[] parts = fraction.getText().split("/");
    int beats = parts[0].length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(parts[0]);
    if (beats < 1 || beats > MAX_BEATS) {
      throw CompileError.at(
          fraction, "a time signature needs 1 to " + MAX_BEATS + " beats, not " + parts[0]);
    }
    if (!BEATS.contains(parts[1])) {
      throw CompileError.at(
          fraction, "\\time " + fraction.getText() + ": the beat must be 1, 2, 4, 8, 16, 32 or 64");
    }
    return new Time(beats, parts[1]);
  }

  /** fis -> F */
  private static String letter(Token name) {
    return name.getText().substring(0, 1).toUpperCase();
  }

  /** fis -> Sharp, bes -> Flat, d -> Natural */
  private static String accidental(Token name) {
    return Music.ACCIDENTALS.get(name.getText().substring(1));
  }
}
