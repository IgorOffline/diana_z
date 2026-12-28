package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/** Music as Luna understands it, already checked: what MusicReader reads and RustMusic writes */
public final class Music {

  private Music() {}

  static final Map<String, String> DURATIONS = new HashMap<String, String>();

  /**
   * Lengths in 1260ths of a 64th note, so that a double-dotted 64th (1260 + 630 + 315), a dotted
   * 128th and the notes of tuplets are whole numbers
   */
  static final Map<String, Integer> TICKS = new HashMap<String, Integer>();

  static final Map<String, String> ACCIDENTALS = new HashMap<String, String>();

  /** The letters in the order of their steps, from the start of an octave */
  private static final String LETTERS = "CDEFGAB";

  /** How far each letter is above C, without an accidental */
  private static final int[] SEMITONES = {0, 2, 4, 5, 7, 9, 11};

  /** Each diana_music Accidental from the lowest to the highest, a semitone apart */
  private static final String[] BY_SEMITONES = {
    "DoubleFlat", "Flat", "Natural", "Sharp", "DoubleSharp"
  };

  private static final int NATURAL = 2;

  /** How error messages show each Accidental */
  private static final Map<String, String> SIGNS = new HashMap<String, String>();

  static {
    ACCIDENTALS.put("", "Natural");
    ACCIDENTALS.put("is", "Sharp");
    ACCIDENTALS.put("isis", "DoubleSharp");
    ACCIDENTALS.put("es", "Flat");
    ACCIDENTALS.put("eses", "DoubleFlat");
    // After a and e, which can drop their second vowel: as is aes, and es is ees
    ACCIDENTALS.put("s", "Flat");
    ACCIDENTALS.put("ses", "DoubleFlat");

    SIGNS.put("Natural", "");
    SIGNS.put("Sharp", "#");
    SIGNS.put("DoubleSharp", "##");
    SIGNS.put("Flat", "b");
    SIGNS.put("DoubleFlat", "bb");

    DURATIONS.put("\\breve", "DoubleWhole");
    DURATIONS.put("1", "Whole");
    DURATIONS.put("2", "Half");
    DURATIONS.put("4", "Quarter");
    DURATIONS.put("8", "Eighth");
    DURATIONS.put("16", "Sixteenth");
    DURATIONS.put("32", "ThirtySecond");
    DURATIONS.put("64", "SixtyFourth");
    DURATIONS.put("128", "HundredTwentyEighth");

    TICKS.put("DoubleWhole", 161280);
    TICKS.put("Whole", 80640);
    TICKS.put("Half", 40320);
    TICKS.put("Quarter", 20160);
    TICKS.put("Eighth", 10080);
    TICKS.put("Sixteenth", 5040);
    TICKS.put("ThirtySecond", 2520);
    TICKS.put("SixtyFourth", 1260);
    TICKS.put("HundredTwentyEighth", 630);
  }

  /** A pitch in absolute octaves: F#3 is letter F, Sharp, octave 3 */
  public static class Pitch {
    public final String letter;

    /** A diana_music Accidental such as Sharp */
    public final String accidental;

    public final int octave;

    public Pitch(String letter, String accidental, int octave) {
      this.letter = letter;
      this.accidental = accidental;
      this.octave = octave;
    }

    /** How many letters it is above C0: C4 is 28, and so are C#4 and Cb4 */
    int steps() {
      return octave * 7 + LETTERS.indexOf(letter);
    }

    /** How high it sounds above C0: C#4 is 49 */
    int semitones() {
      return naturalSemitones(steps()) + Arrays.asList(BY_SEMITONES).indexOf(accidental) - NATURAL;
    }

    /** As high as this without an accidental: 28 steps are 48 semitones */
    private static int naturalSemitones(int steps) {
      return Math.floorDiv(steps, 7) * 12 + SEMITONES[Math.floorMod(steps, 7)];
    }

    /** How many sharps it would have when moved by this, or flats when it is less than 0 */
    int sharpsAfter(Interval interval) {
      return semitones() + interval.semitones - naturalSemitones(steps() + interval.steps);
    }

    /** Moved by this; it must have no more than two sharps or flats there */
    Pitch movedBy(Interval interval) {
      int moved = steps() + interval.steps;
      String letter = LETTERS.substring(Math.floorMod(moved, 7), Math.floorMod(moved, 7) + 1);
      String accidental = BY_SEMITONES[sharpsAfter(interval) + NATURAL];
      return new Pitch(letter, accidental, Math.floorDiv(moved, 7));
    }

    boolean isSame(Pitch other) {
      return letter.equals(other.letter)
          && accidental.equals(other.accidental)
          && octave == other.octave;
    }

    /** D3, F#3, Bb3: as error messages show it */
    @Override
    public String toString() {
      return letter + SIGNS.get(accidental) + octave;
    }
  }

  /**
   * How far \transpose moves music, down when it is less than 0. Steps count letters: from c to dis
   * is 1 step and 3 semitones, and from c to ees 2 steps and 3 semitones
   */
  public static class Interval {
    static final Interval NONE = new Interval(0, 0);

    final int steps;
    final int semitones;

    private Interval(int steps, int semitones) {
      this.steps = steps;
      this.semitones = semitones;
    }

    static Interval of(int steps, int semitones) {
      return new Interval(steps, semitones);
    }

    static Interval between(Pitch from, Pitch to) {
      return new Interval(to.steps() - from.steps(), to.semitones() - from.semitones());
    }

    Interval plus(Interval other) {
      return new Interval(steps + other.steps, semitones + other.semitones);
    }
  }

  public static class Tuplet {
    /** How many notes last as long as so many normal ones: 3 and 2 in a triplet */
    public final int notes;

    public final int normal;

    /** It ends with this note or rest, or this voice does */
    public final boolean isLast;

    /** This voice has only a part of it, so its number is shown by another one */
    public final boolean isPart;

    public Tuplet(int notes, int normal, boolean isLast, boolean isPart) {
      this.notes = notes;
      this.normal = normal;
      this.isLast = isLast;
      this.isPart = isPart;
    }
  }

  /** A note value with its dots */
  public static class Length {
    /** A diana_music Duration such as Quarter */
    public final String duration;

    public final int dots;

    public final Tuplet tuplet;

    public final Tuplet innerTuplet;

    public Length(String duration, int dots) {
      this(duration, dots, null, null);
    }

    private Length(String duration, int dots, Tuplet tuplet, Tuplet innerTuplet) {
      this.duration = duration;
      this.dots = dots;
      this.tuplet = tuplet;
      this.innerTuplet = innerTuplet;
    }

    /** The same length in a tuplet, which goes around the one that it is in already, if any */
    Length inTuplet(Tuplet around) {
      return new Length(duration, dots, around, tuplet);
    }

    int ticks() {
      return inTuplets(writtenTicks());
    }

    /** How long something that is written this long sounds in the same tuplets */
    int inTuplets(int ticks) {
      for (Tuplet each : new Tuplet[] {innerTuplet, tuplet}) {
        if (each != null) {
          ticks = ticks * each.normal / each.notes;
        }
      }
      return ticks;
    }

    /** Each dot adds half of what was added before it */
    private int writtenTicks() {
      int added = TICKS.get(duration);
      int ticks = added;
      for (int dot = 1; dot <= dots; dot++) {
        added = added / 2;
        ticks += added;
      }
      return ticks;
    }
  }

  /** \tempo "Allegro" 4. = 60: words, how many of its beats there are in a minute, or both */
  public static class Tempo {
    public final String words;

    /** Null when it has only words, which leave the music as fast as it was */
    public final Length beat;

    /** 0 when it has only words */
    public final int perMinute;

    public Tempo(String words, Length beat, int perMinute) {
      this.words = words;
      this.beat = beat;
      this.perMinute = perMinute;
    }

    boolean isSame(Tempo other) {
      boolean hasSameWords = words == null ? other.words == null : words.equals(other.words);
      return hasSameWords
          && perMinute == other.perMinute
          && (beat == null || beat.ticks() == other.beat.ticks());
    }
  }

  /** \mark: a rehearsal mark, such as an A over a barline */
  public static class RehearsalMark {
    /** Null when it is a number */
    public final String words;

    /** 1 is A; 0 with words, and for a \mark \default until all staves are read */
    public int number;

    public RehearsalMark(String words, int number) {
      this.words = words;
      this.number = number;
    }

    boolean isSame(RehearsalMark other) {
      boolean hasSameWords = words == null ? other.words == null : words.equals(other.words);
      return hasSameWords && number == other.number;
    }
  }

  /** \segnoMark or \codaMark: a sign over a barline that players jump to, or from */
  public static class JumpSign {
    /** A diana_music JumpSign: Segno or Coda */
    public final String kind;

    /** Which one of its kind it is, from 1; 0 for a \default until all staves are read */
    public int number;

    public JumpSign(String kind, int number) {
      this.kind = kind;
      this.number = number;
    }

    boolean isSame(JumpSign other) {
      return kind.equals(other.kind) && number == other.number;
    }
  }

  /** A note or a rest, with its length and marks */
  public abstract static class Event {
    public final Length length;

    /** Those of a rest are only a fermata, a dynamic and hairpins, for what follows it */
    public final MarkGroup marks;

    public final ChangeGroup changes;

    /** Whether it is in the first voice of << >>, which gets no syllables of lyrics */
    boolean isInVoices;

    Event(Length length, MarkGroup marks, ChangeGroup changes) {
      this.length = length;
      this.marks = marks;
      this.changes = changes;
    }

    int ticks() {
      return length.ticks();
    }

    abstract Event withLength(Length other);

    abstract Event withChanges(ChangeGroup other);
  }

  /**
   * What starts at a note or rest and holds from there on, null for what stays as before; and the
   * repeat signs around it
   */
  public static class ChangeGroup {
    public Tempo tempo;

    /** Null without one; staves with one at the same time share it */
    public RehearsalMark mark;

    public Key key;

    public Clef clef;

    /** The place in the score of the staff that the notes are on, from 0 */
    public Integer staff;

    /** How many octaves lower than they sound the notes are written; below 0 it is higher */
    public Integer ottava;

    /** The sides that its stem, slur and tie are on, by a \stemUp, \slurDown and so on before it */
    public final List<SignSide> sides = new ArrayList<SignSide>();

    /** For every staff of the score */
    public Time time;

    /**
     * Whether every time signature from here on is only numbers, or null when it stays as it was
     */
    public Boolean numericTimes;

    /** How long after its start the bar that it is in ends, by a \partial before it; or null */
    public Length partial;

    /** Whether free music without bars starts with it */
    public boolean startsCadenza;

    public boolean endsCadenza;

    /** What is played just before it, or null */
    public Grace grace;

    /** The events of each other voice on the same staff that starts here; empty without any */
    public final List<List<Event>> otherVoices = new ArrayList<List<Event>>();

    /** How many repeats start with it: each has a later repeat sign that goes back to here */
    public int repeatStarts;

    /** How many times each repeat that ends after it is played in all, the innermost one first */
    public final List<Integer> passes = new ArrayList<Integer>();

    public Ending ending;

    /** How many endings of repeats end after it */
    public int endingEnds;

    /** Whether its repeat starts, ends and endings belong to a \repeat segno */
    public boolean bySegno;

    /** Whether the music ends after it, the last time it is played */
    public boolean isFine;

    public boolean hasLineBreak;

    public boolean hasPageBreak;

    /** The sign at the barline after it, or null; staves with one at the same time share it */
    public JumpSign sign;

    /** The words over the staff that start where it does, or null */
    public String startWords;

    public String endWords;

    /** The D.S. or D.C. under the staff that ends where it does, or null */
    public String jumpWords;

    /** What is played at its end, or null */
    public Grace afterGrace;

    /** The diana_music BreathMark after it, such as Comma, or null */
    public String breath;

    /** A diana_music Barline such as Double, which is right after it; or null */
    public String barline;
  }

  /**
   * Small notes that take no time of their own in the bar, right before the note they belong to or
   * at its end
   */
  public static class Grace {
    public final List<Event> notes;

    public final boolean isSlashed;

    /** With a slur from the first of them to the note after them */
    public final boolean isSlurred;

    Grace(List<Event> notes, boolean isSlashed, boolean isSlurred) {
      this.notes = notes;
      this.isSlashed = isSlashed;
      this.isSlurred = isSlurred;
    }
  }

  /** An ending of a repeat, for the passes from first to last, counted from 1 */
  public static class Ending {
    public final int first;
    public final int last;

    public final int passes;

    Ending(int first, int last, int passes) {
      this.first = first;
      this.last = last;
      this.passes = passes;
    }
  }

  /** One syllable of lyrics, sung to a note */
  public static class Syllable {
    /** Which \addlyrics it is in, from 0 */
    public final int verse;

    public final String text;

    /** Plain, Hyphen to the next syllable, or Extender: a line under the notes it is held for */
    public String end = "Plain";

    Syllable(int verse, String text) {
      this.verse = verse;
      this.text = text;
    }
  }

  public static class NoteFinger {
    /** Which one of the chord's notes, counted from 0 */
    public final int note;

    public final int finger;

    NoteFinger(int note, int finger) {
      this.note = note;
      this.finger = finger;
    }
  }

  /** A note whose accidental is drawn even where it would not be needed */
  public static class ShownAccidental {
    /** Which one of the chord's notes, counted from 0; 0 for a single note */
    public final int note;

    public final boolean hasParentheses;

    ShownAccidental(int note, boolean hasParentheses) {
      this.note = note;
      this.hasParentheses = hasParentheses;
    }
  }

  public static class SignSide {
    /** A diana_music Sign such as Fermata or Articulation(Articulation::Staccato) */
    public final String sign;

    public final boolean isAbove;

    SignSide(String sign, boolean isAbove) {
      this.sign = sign;
      this.isAbove = isAbove;
    }
  }

  /** What is written after a note or rest */
  public static class MarkGroup {
    /** Held on into the next note, as far as that one has the same pitches */
    public boolean isTied;

    public boolean slides;

    /** Has a short tie to nothing after it, to ring on */
    public boolean hasOpenTieAfter;

    /** Has a short tie from nothing before it */
    public boolean hasOpenTieBefore;

    /** Has a wavy line in front of it, for notes played one after another */
    public boolean hasArpeggio;

    public boolean startsSlur;

    public boolean endsSlur;

    public boolean startsPhrase;

    public boolean endsPhrase;

    /** A trill with a wavy line goes from here to the next note with endsTrillLine */
    public boolean startsTrillLine;

    public boolean endsTrillLine;

    /** Words such as rit. with a dashed line to the next event with endsWordsLine, or null */
    public String wordsWithLine;

    public boolean endsWordsLine;

    /** One beam goes from here to the next note with endsBeam */
    public boolean startsBeam;

    public boolean endsBeam;

    /** Keeps its flag */
    public boolean hasNoBeam;

    /** How loud it is from here on, a diana_music Dynamic such as Mf, or null */
    public String dynamic;

    /** What starts here as a wedge, a diana_music Hairpin such as Crescendo, or null */
    public String hairpin;

    /** What is written in place of it, a diana_music HairpinWord such as Diminuendo, or null */
    public String hairpinWord;

    public boolean endsHairpin;

    /** The pedals that go down here, each a diana_music Pedal; one that is in both goes up first */
    public final List<String> pressedPedals = new ArrayList<String>();

    public final List<String> liftedPedals = new ArrayList<String>();

    /** How long it is held, a diana_music Fermata such as Normal, or null */
    public String fermata;

    /** Struck again and again, each time for a diana_music Duration such as Sixteenth, or null */
    public String tremolo;

    /** A diana_music Bow, Down or Up, or null */
    public String bow;

    /** From 0 to 5, for all of the note or chord, in the order they are written */
    public final List<Integer> fingers = new ArrayList<Integer>();

    /** The words of ^"pizz.", in the order they are written */
    public final List<String> textsOver = new ArrayList<String>();

    public final List<String> textsUnder = new ArrayList<String>();

    /** The name of the chord or N.C., in a line of chord names; null for anything else */
    public ChordName chordName;

    /** One for each verse that has a syllable here */
    public final List<Syllable> syllables = new ArrayList<Syllable>();

    /** The verses whose syllable from a note before is held over this one */
    public final List<Integer> heldVerses = new ArrayList<Integer>();

    /** Only for signs with a ^ or _ in front of them */
    public final List<SignSide> sides = new ArrayList<SignSide>();

    /** Each is a diana_music Technique such as Trill */
    public final List<String> techniques = new ArrayList<String>();

    /** Those that a chord has inside its < > */
    public final List<NoteFinger> noteFingers = new ArrayList<NoteFinger>();

    public final List<ShownAccidental> shownAccidentals = new ArrayList<ShownAccidental>();

    /** Each a diana_music Articulation such as Staccato, in the order they are written */
    public final List<String> articulations = new ArrayList<String>();
  }

  /** A note, or a chord when it has more than one pitch */
  public static class Note extends Event {
    public final List<Pitch> pitches;

    public Note(List<Pitch> pitches, Length length, MarkGroup marks) {
      this(pitches, length, marks, new ChangeGroup());
    }

    private Note(List<Pitch> pitches, Length length, MarkGroup marks, ChangeGroup changes) {
      super(length, marks, changes);
      this.pitches = pitches;
    }

    @Override
    Event withLength(Length other) {
      return new Note(pitches, other, marks, changes);
    }

    @Override
    Event withChanges(ChangeGroup other) {
      return new Note(pitches, length, marks, other);
    }
  }

  public static class Rest extends Event {
    public Rest(Length length, MarkGroup marks) {
      this(length, marks, new ChangeGroup());
    }

    private Rest(Length length, MarkGroup marks, ChangeGroup changes) {
      super(length, marks, changes);
    }

    @Override
    Event withLength(Length other) {
      return new Rest(other, marks, changes);
    }

    @Override
    Event withChanges(ChangeGroup other) {
      return new Rest(length, marks, other);
    }
  }

  /** s4: a rest that is not drawn */
  public static class Skip extends Event {
    public Skip(Length length, MarkGroup marks) {
      this(length, marks, new ChangeGroup());
    }

    private Skip(Length length, MarkGroup marks, ChangeGroup changes) {
      super(length, marks, changes);
    }

    @Override
    Event withLength(Length other) {
      return new Skip(other, marks, changes);
    }

    @Override
    Event withChanges(ChangeGroup other) {
      return new Skip(length, marks, other);
    }
  }

  /** R1: a rest for a whole bar */
  public static class BarRest extends Event {
    /** The time signature of its bar; null as long as it may be for several bars */
    public final Time time;

    private final int ticks;

    BarRest(int ticks, Time time, MarkGroup marks) {
      this(ticks, time, marks, new ChangeGroup());
    }

    private BarRest(int ticks, Time time, MarkGroup marks, ChangeGroup changes) {
      // It looks like a whole rest
      super(new Length("Whole", 0), marks, changes);
      this.ticks = ticks;
      this.time = time;
    }

    @Override
    int ticks() {
      return ticks;
    }

    /** It is as long as its bar */
    @Override
    Event withLength(Length other) {
      return this;
    }

    @Override
    Event withChanges(ChangeGroup other) {
      return new BarRest(ticks, time, marks, other);
    }
  }

  /** \key d \major */
  public static class Key {
    public final String letter;

    /** A diana_music Accidental such as Flat */
    public final String accidental;

    /** A diana_music Mode such as Major */
    public final String mode;

    public Key(String letter, String accidental, String mode) {
      this.letter = letter;
      this.accidental = accidental;
      this.mode = mode;
    }

    boolean isSame(Key other) {
      return letter.equals(other.letter)
          && accidental.equals(other.accidental)
          && mode.equals(other.mode);
    }
  }

  /** \clef "treble_8": the treble clef with an 8 under it, for notes an octave lower */
  public static class Clef {
    /** A constant of the diana_music Clef such as TREBLE */
    public final String name;

    /** -1 for an 8 under it, 2 for a 15 over it, and 0 for neither */
    public final int octaves;

    public Clef(String name, int octaves) {
      this.name = name;
      this.octaves = octaves;
    }

    boolean isSame(Clef other) {
      return name.equals(other.name) && octaves == other.octaves;
    }
  }

  /** \time 7/4: seven beats a bar, each a quarter note (written as beat: 4) */
  public static class Time {
    public final int beats;
    public final String beat;

    public Time(int beats, String beat) {
      this.beats = beats;
      this.beat = beat;
    }

    boolean isSame(Time other) {
      return beats == other.beats && beat.equals(other.beat);
    }

    int barTicks() {
      return beats * beatTicks();
    }

    int beatTicks() {
      return TICKS.get(beatDuration());
    }

    String beatDuration() {
      return DURATIONS.get(beat);
    }

    @Override
    public String toString() {
      return beats + "/" + beat;
    }
  }

  /**
   * \with { instrumentName = "Violin" shortInstrumentName = "Vln." }; null for what is not given
   */
  public static class InstrumentName {
    public String full;
    public String shortened;
  }

  /** \new Staff { ... } */
  public static class Staff {
    public final InstrumentName name;

    public final Clef clef;

    public final Key key;
    public final Time time;

    /** How long the music before the first barline is, or null when there is none */
    public final Length pickup;

    public final List<Event> events;

    public Staff(
        InstrumentName name, Clef clef, Key key, Time time, Length pickup, List<Event> events) {
      this.name = name;
      this.clef = clef;
      this.key = key;
      this.time = time;
      this.pickup = pickup;
      this.events = events;
    }
  }

  /** music name { ... } */
  public static class Block {
    public final String name;
    public final List<Event> events;

    public Block(String name, List<Event> events) {
      this.name = name;
      this.events = events;
    }
  }

  /** \new PianoStaff << ... >>: the places of its top and bottom staff in the score, from 0 */
  public static class PianoStaff {
    public final int first;
    public final int last;
    public final InstrumentName name;

    public PianoStaff(int first, int last, InstrumentName name) {
      this.first = first;
      this.last = last;
      this.name = name;
    }
  }

  /** \header { title = "Little Waltz" composer = "Anna Example" }; null for what is not given */
  public static class Header {
    public String title;
    public String composer;
  }

  /** score name << \new Staff { ... } ... >> */
  public static class Score {
    public final String name;
    public final Header header;
    public final List<Staff> staves;
    public final List<PianoStaff> pianos;
    public final List<ChordLine> chordLines;

    public Score(
        String name,
        Header header,
        List<Staff> staves,
        List<PianoStaff> pianos,
        List<ChordLine> chordLines) {
      this.name = name;
      this.header = header;
      this.staves = staves;
      this.pianos = pianos;
      this.chordLines = chordLines;
    }
  }

  /** The names of chords over a staff, whose chords are played too */
  public static class ChordLine {
    /** The place of the staff in the score, from 0 */
    public final int staff;

    /** Chords, each with its name, rests for N.C. and skips */
    public final List<Event> events;

    ChordLine(int staff, List<Event> events) {
      this.staff = staff;
      this.events = events;
    }
  }

  /** How a chord is named, such as Dm7 or C/E; one without a root is N.C., for no chord */
  public static class ChordName {
    /** A letter such as D, and a diana_music Accidental such as Natural; null for N.C. */
    public final String letter;

    public final String accidental;

    /** Right after the root: m for minor, + for augmented, or nothing */
    public String quality = "";

    /**
     * Smaller and higher after that: words such as 7 and sus4, or the signs Diminished,
     * HalfDiminished and MajorSeventh
     */
    public final List<String> raised = new ArrayList<String>();

    /** The note in the bass after a /, or null */
    public Pitch bass;

    ChordName(String letter, String accidental) {
      this.letter = letter;
      this.accidental = accidental;
    }
  }
}
