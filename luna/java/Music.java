package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Marking.MarkGroup;
import luna.Marking.Syllable;
import luna.Marking.TextPart;
import luna.Marking.VerseNumber;
import luna.Sheet.ChangeGroup;
import luna.Sheet.Time;
import luna.Timing.BeamRule;
import luna.Timing.Length;

/**
 * Music as Luna understands it, already checked: what MusicReader reads and RustMusic writes;
 * Marking has what is written at notes, Sheet what holds for a whole staff or score, and Timing how
 * long notes last
 */
public final class Music {

  private Music() {}

  static final Map<String, String> DURATIONS = new HashMap<String, String>();

  /**
   * Lengths in 1260ths of a 64th note, so that a double-dotted 64th (1260 + 630 + 315), a dotted
   * 128th and the notes of tuplets are whole numbers
   */
  static final Map<String, Integer> TICKS = new HashMap<String, Integer>();

  /** The letters in the order of their steps, from the start of an octave */
  private static final String LETTERS = "CDEFGAB";

  /** How far each letter is above C, without an accidental */
  private static final int[] SEMITONES = {0, 2, 4, 5, 7, 9, 11};

  /** Each diana_music Accidental from the lowest to the highest, a quarter tone apart */
  private static final String[] BY_QUARTER_TONES = {
    "DoubleFlat",
    "FlatAndHalf",
    "Flat",
    "HalfFlat",
    "Natural",
    "HalfSharp",
    "Sharp",
    "SharpAndHalf",
    "DoubleSharp"
  };

  private static final int NATURAL = 4;

  /** How many quarter tones an accidental can raise or lower a note, which are two sharps */
  static final int MOST_QUARTER_TONES = 4;

  /** How error messages show each Accidental */
  private static final Map<String, String> SIGNS = new HashMap<String, String>();

  static {
    SIGNS.put("Natural", "");
    SIGNS.put("Sharp", "#");
    SIGNS.put("DoubleSharp", "##");
    SIGNS.put("Flat", "b");
    SIGNS.put("DoubleFlat", "bb");
    SIGNS.put("HalfSharp", " half sharp ");
    SIGNS.put("SharpAndHalf", " sharp and a half ");
    SIGNS.put("HalfFlat", " half flat ");
    SIGNS.put("FlatAndHalf", " flat and a half ");

    DURATIONS.put("\\breve", "DoubleWhole");
    DURATIONS.put("1", "Whole");
    DURATIONS.put("2", "Half");
    DURATIONS.put("4", "Quarter");
    DURATIONS.put("8", "Eighth");
    DURATIONS.put("16", "Sixteenth");
    DURATIONS.put("32", "ThirtySecond");
    DURATIONS.put("64", "SixtyFourth");
    DURATIONS.put("128", "HundredTwentyEighth");
    DURATIONS.put("256", "TwoHundredFiftySixth");
    DURATIONS.put("\\longa", "Longa");

    TICKS.put("Longa", 322560);
    TICKS.put("DoubleWhole", 161280);
    TICKS.put("Whole", 80640);
    TICKS.put("Half", 40320);
    TICKS.put("Quarter", 20160);
    TICKS.put("Eighth", 10080);
    TICKS.put("Sixteenth", 5040);
    TICKS.put("ThirtySecond", 2520);
    TICKS.put("SixtyFourth", 1260);
    TICKS.put("HundredTwentyEighth", 630);
    TICKS.put("TwoHundredFiftySixth", 315);
  }

  /** A pitch in absolute octaves: F#3 is letter F, Sharp, octave 3; or a drum at its place */
  public static class Pitch {
    public final String letter;

    /** A diana_music Accidental such as Sharp */
    public final String accidental;

    public final int octave;

    /** A diana_music Drum such as Snare, which is written at this pitch; null for other notes */
    public final String drum;

    /** The diana_music DrumStyle that says where it is written; null for other notes */
    public final String drumStyle;

    /** Its name as it is written, such as sn; null for other notes */
    private final String drumName;

    public Pitch(String letter, String accidental, int octave) {
      this(letter, accidental, octave, null, null, null);
    }

    private Pitch(
        String letter,
        String accidental,
        int octave,
        String drum,
        String drumStyle,
        String drumName) {
      this.letter = letter;
      this.accidental = accidental;
      this.octave = octave;
      this.drum = drum;
      this.drumStyle = drumStyle;
      this.drumName = drumName;
    }

    /** The drum of this name, so many steps over the middle line, where C4 is */
    static Pitch ofDrum(String name, String drum, String style, int place) {
      int steps = 4 * 7 + place;
      int letter = Math.floorMod(steps, 7);
      return new Pitch(
          LETTERS.substring(letter, letter + 1),
          "Natural",
          Math.floorDiv(steps, 7),
          drum,
          style,
          name);
    }

    /** How many letters it is above C0: C4 is 28, and so are C#4 and Cb4 */
    int steps() {
      return octave * 7 + LETTERS.indexOf(letter);
    }

    /** How high it sounds above C0, in quarter tones: C#4 is 98 */
    int quarterTones() {
      int accidental = Arrays.asList(BY_QUARTER_TONES).indexOf(this.accidental) - NATURAL;
      return 2 * naturalSemitones(steps()) + accidental;
    }

    /** Whether it is between two keys of a piano, as cih is */
    boolean isBetweenKeys() {
      return quarterTones() % 2 != 0;
    }

    /** As high as this without an accidental: 28 steps are 48 semitones */
    private static int naturalSemitones(int steps) {
      return Math.floorDiv(steps, 7) * 12 + SEMITONES[Math.floorMod(steps, 7)];
    }

    /** How many quarter tones its accidental would be when moved by this: 2 for a sharp */
    int accidentalAfter(Interval interval) {
      return quarterTones()
          + interval.quarterTones
          - 2 * naturalSemitones(steps() + interval.steps);
    }

    /** 6 -> 3 sharps, -5 -> 2.5 flats: how errors name so many quarter tones */
    static String signs(int quarterTones) {
      int size = Math.abs(quarterTones);
      String count = size / 2 + (size % 2 == 1 ? ".5" : "");
      return count + (quarterTones > 0 ? " sharps" : " flats");
    }

    /** Moved by this; it must have no more than two sharps or flats there */
    Pitch movedBy(Interval interval) {
      int moved = steps() + interval.steps;
      String letter = LETTERS.substring(Math.floorMod(moved, 7), Math.floorMod(moved, 7) + 1);
      String accidental = BY_QUARTER_TONES[accidentalAfter(interval) + NATURAL];
      return new Pitch(letter, accidental, Math.floorDiv(moved, 7));
    }

    boolean isSame(Pitch other) {
      boolean isSameDrum = drum == null ? other.drum == null : drum.equals(other.drum);
      return isSameDrum
          && letter.equals(other.letter)
          && accidental.equals(other.accidental)
          && octave == other.octave;
    }

    /** D3, F#3, Bb3, or sn: as error messages show it */
    @Override
    public String toString() {
      return drumName != null ? drumName : letter + SIGNS.get(accidental) + octave;
    }
  }

  /**
   * How far \transpose moves music, down when it is less than 0. Steps count letters: from c to dis
   * is 1 step and 3 semitones, which are 6 quarter tones, and from c to ees 2 steps and as many
   */
  public static class Interval {
    static final Interval NONE = new Interval(0, 0);

    final int steps;
    final int quarterTones;

    private Interval(int steps, int quarterTones) {
      this.steps = steps;
      this.quarterTones = quarterTones;
    }

    static Interval ofSemitones(int steps, int semitones) {
      return new Interval(steps, 2 * semitones);
    }

    static Interval between(Pitch from, Pitch to) {
      return new Interval(to.steps() - from.steps(), to.quarterTones() - from.quarterTones());
    }

    Interval plus(Interval other) {
      return new Interval(steps + other.steps, quarterTones + other.quarterTones);
    }
  }

  /** \mark: a rehearsal mark, such as an A over a barline */
  public static class RehearsalMark {
    /** Null when it is a number */
    public final List<TextPart> words;

    /** 1 is A; 0 with words, and for a \mark \default until all staves are read */
    public int number;

    public RehearsalMark(List<TextPart> words, int number) {
      this.words = words;
      this.number = number;
    }

    boolean isSame(RehearsalMark other) {
      return TextPart.areSame(words, other.words) && number == other.number;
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

    /** Whether \autoBeamOff lets it keep its flag */
    boolean hasOwnFlag;

    /** Cross, Diamond or Slash, by an \xNotesOn, \xNote or the like; null for the usual heads */
    String headShape;

    /** Whether it is not drawn, by a \hideNotes before it */
    boolean isHidden;

    /** How many steps larger than others it is, by a \large before it; below 0 it is smaller */
    int size;

    /** The same for what comes while it goes on, which leaves out a \once \large before it */
    int laterSize;

    /** The HairpinWord that is written for a \< at it or while it goes on, by a \crescTextCresc */
    String louderWord;

    /** The same for a \>; both are null for a wedge */
    String softerWord;

    /** The side of what comes while it goes on, by a \dynamicUp before it; null without one */
    Boolean isLaterAbove;

    /** Each a diana_music Omission such as Stem, by an \omit before it */
    final List<String> omissions = new ArrayList<String>();

    /** The same for each \hide, which leaves the room of the sign empty */
    final List<String> hiddenSigns = new ArrayList<String>();

    /** Those that hold for what comes while it goes on, which leave out a \once \omit before it */
    final List<String> laterOmitted = new ArrayList<String>();

    final List<String> laterHidden = new ArrayList<String>();

    /** Whether it is under a beam after its first note, which \autoBeamOff sings to one syllable */
    boolean isHeldByBeam;

    /**
     * By the \set subdivideBeams of its voice, and then also by those of its staff and all staves
     */
    BeamRule beamRule = new BeamRule();

    /** One for each verse that has a syllable here */
    public final List<Syllable> syllables = new ArrayList<Syllable>();

    /** Those in front of what is sung here */
    public final List<VerseNumber> verseNumbers = new ArrayList<VerseNumber>();

    /** The verses whose syllable from a note before is held over this one */
    public final List<Integer> heldVerses = new ArrayList<Integer>();

    /** Silences with the syllables that come while it goes on, by how many ticks after its start */
    public final TreeMap<Integer, Skip> sungLater = new TreeMap<Integer, Skip>();

    Event(Length length, MarkGroup marks, ChangeGroup changes) {
      this.length = length;
      this.marks = marks;
      this.changes = changes;
    }

    int ticks() {
      return marks.tremoloPlace == null ? length.ticks() : length.ticks() / 2;
    }

    abstract Event withLength(Length other);

    abstract Event withChanges(ChangeGroup other);
  }

  /**
   * Small notes that take no time of their own in the bar, right before the note they belong to or
   * at its end
   */
  public static class Grace {
    public final List<Event> notes;

    public final boolean isSlashed;

    /** With a slur from the first of them to the note after them */
    public boolean isSlurred;

    Grace(List<Event> notes, boolean isSlashed, boolean isSlurred) {
      this.notes = notes;
      this.isSlashed = isSlashed;
      this.isSlurred = isSlurred;
    }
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
    /** The note that it is as high as, as in a'4\rest; null when it has its usual place */
    public final Pitch pitch;

    public Rest(Length length, Pitch pitch, MarkGroup marks) {
      this(length, pitch, marks, new ChangeGroup());
    }

    private Rest(Length length, Pitch pitch, MarkGroup marks, ChangeGroup changes) {
      super(length, marks, changes);
      this.pitch = pitch;
    }

    @Override
    Event withLength(Length other) {
      return new Rest(other, pitch, marks, changes);
    }

    @Override
    Event withChanges(ChangeGroup other) {
      return new Rest(length, pitch, marks, other);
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

  /** The sign of a \repeat percent that plays its music again */
  public static class Again extends Event {
    /** A diana_music AgainSign such as Slashes(1) */
    public final String sign;

    /** How long the music is that it plays again: longer than the sign when that has two bars */
    public final int passTicks;

    private final int ticks;

    Again(int ticks, int passTicks, String sign) {
      this(ticks, passTicks, sign, new ChangeGroup());
    }

    private Again(int ticks, int passTicks, String sign, ChangeGroup changes) {
      super(new Length("Whole", 0), new MarkGroup(), changes);
      this.ticks = ticks;
      this.passTicks = passTicks;
      this.sign = sign;
    }

    @Override
    int ticks() {
      return ticks;
    }

    /** It is as long as what it plays again */
    @Override
    Event withLength(Length other) {
      return this;
    }

    @Override
    Event withChanges(ChangeGroup other) {
      return new Again(ticks, passTicks, sign, other);
    }
  }

  /** R1: a rest for a whole bar */
  public static class BarRest extends Event {
    /** The time signature of its bar; null as long as it may be for several bars */
    public final Time time;

    /** Whether it is one bar with a number over it when it is for several bars */
    public final boolean isCompressed;

    /** Whether it is a later bar of an R for several bars */
    public final boolean goesOn;

    private final int ticks;

    /** An R as it is written, for one bar or several */
    BarRest(int ticks, boolean isCompressed, MarkGroup marks) {
      this(ticks, null, isCompressed, false, marks, new ChangeGroup());
    }

    private BarRest(
        int ticks,
        Time time,
        boolean isCompressed,
        boolean goesOn,
        MarkGroup marks,
        ChangeGroup changes) {
      // It looks like a whole rest
      super(new Length("Whole", 0), marks, changes);
      this.ticks = ticks;
      this.time = time;
      this.isCompressed = isCompressed;
      this.goesOn = goesOn;
    }

    /** The rest for one of its bars */
    BarRest ofBar(Time bar, boolean isFirst, MarkGroup own) {
      return new BarRest(bar.barTicks(), bar, isCompressed, !isFirst, own, new ChangeGroup());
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
      return new BarRest(ticks, time, isCompressed, goesOn, marks, other);
    }
  }
}
