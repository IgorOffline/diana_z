package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Marking.MarkGroup;
import luna.Marking.SignSide;
import luna.Marking.Syllable;
import luna.Marking.TextPart;
import luna.Marking.VerseNumber;
import luna.Sheet.ChangeGroup;
import luna.Sheet.Time;
import luna.Timing.BeamRule;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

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

    /** A diana_music Drum such as Snare, which is written at this pitch; empty for other notes */
    public final Optional<String> drum;

    /** The diana_music DrumStyle that says where it is written; empty for other notes */
    public final Optional<String> drumStyle;

    /** Its name as it is written, such as sn; empty for other notes */
    private final Optional<String> drumName;

    private Pitch(
        String letter,
        String accidental,
        int octave,
        Optional<String> drum,
        Optional<String> drumStyle,
        Optional<String> drumName) {
      this.letter = letter;
      this.accidental = accidental;
      this.octave = octave;
      this.drum = drum;
      this.drumStyle = drumStyle;
      this.drumName = drumName;
    }

    static final class Builder {
      private Optional<String> letter = Optional.empty();
      private Optional<String> accidental = Optional.empty();
      private Optional<Integer> octave = Optional.empty();
      private Optional<String> drum = Optional.empty();
      private Optional<String> drumStyle = Optional.empty();
      private Optional<String> drumName = Optional.empty();

      Builder letter(String letter) {
        this.letter = Optional.of(letter);
        return this;
      }

      Builder accidental(String accidental) {
        this.accidental = Optional.of(accidental);
        return this;
      }

      Builder octave(int octave) {
        this.octave = Optional.of(octave);
        return this;
      }

      Builder drum(Optional<String> drum) {
        this.drum = drum;
        return this;
      }

      Builder drumStyle(Optional<String> drumStyle) {
        this.drumStyle = drumStyle;
        return this;
      }

      Builder drumName(Optional<String> drumName) {
        this.drumName = drumName;
        return this;
      }

      Pitch build() {
        if (!letter.isPresent() || !accidental.isPresent() || !octave.isPresent()) {
          throw new IllegalStateException("a Pitch needs its letter, accidental and octave");
        }
        return new Pitch(letter.get(), accidental.get(), octave.get(), drum, drumStyle, drumName);
      }
    }

    /** The drum of this name, so many steps over the middle line, where C4 is */
    static Pitch ofDrum(String name, String drum, String style, int place) {
      int steps = 4 * 7 + place;
      int letter = Math.floorMod(steps, 7);
      return new Pitch.Builder()
          .letter(LETTERS.substring(letter, letter + 1))
          .accidental("Natural")
          .octave(Math.floorDiv(steps, 7))
          .drum(Optional.of(drum))
          .drumStyle(Optional.of(style))
          .drumName(Optional.of(name))
          .build();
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
      return new Pitch.Builder()
          .letter(letter)
          .accidental(accidental)
          .octave(Math.floorDiv(moved, 7))
          .build();
    }

    boolean isSame(Pitch other) {
      return drum.equals(other.drum)
          && letter.equals(other.letter)
          && accidental.equals(other.accidental)
          && octave == other.octave;
    }

    /** D3, F#3, Bb3, or sn: as error messages show it */
    @Override
    public String toString() {
      return drumName.orElse(letter + SIGNS.get(accidental) + octave);
    }
  }

  /**
   * How far \transpose moves music, down when it is less than 0. Steps count letters: from c to dis
   * is 1 step and 3 semitones, which are 6 quarter tones, and from c to ees 2 steps and as many
   */
  public static class Interval {
    static final Interval NONE = new Interval.Builder().steps(0).quarterTones(0).build();

    final int steps;
    final int quarterTones;

    private Interval(int steps, int quarterTones) {
      this.steps = steps;
      this.quarterTones = quarterTones;
    }

    static final class Builder {
      private Optional<Integer> steps = Optional.empty();
      private Optional<Integer> quarterTones = Optional.empty();

      Builder steps(int steps) {
        this.steps = Optional.of(steps);
        return this;
      }

      Builder quarterTones(int quarterTones) {
        this.quarterTones = Optional.of(quarterTones);
        return this;
      }

      Interval build() {
        if (!steps.isPresent() || !quarterTones.isPresent()) {
          throw new IllegalStateException("an Interval needs its steps and quarterTones");
        }
        return new Interval(steps.get(), quarterTones.get());
      }
    }

    static Interval ofSemitones(int steps, int semitones) {
      return new Interval.Builder().steps(steps).quarterTones(2 * semitones).build();
    }

    static Interval between(Pitch from, Pitch to) {
      return new Interval.Builder()
          .steps(to.steps() - from.steps())
          .quarterTones(to.quarterTones() - from.quarterTones())
          .build();
    }

    Interval plus(Interval other) {
      return new Interval.Builder()
          .steps(steps + other.steps)
          .quarterTones(quarterTones + other.quarterTones)
          .build();
    }
  }

  /** \mark: a rehearsal mark, such as an A over a barline */
  public static class RehearsalMark {
    /** Empty when it is a number */
    public final Optional<List<TextPart>> words;

    /** 1 is A; 0 with words, and for a \mark \default until all staves are read */
    public int number;

    /** Where it is drawn, as a SignOffset of diana_music; empty where it always is */
    Optional<String> offset = Optional.empty();

    /** The MarkSide that is at its barline; empty where it always is */
    Optional<String> side = Optional.empty();

    /** The TimeMark for where it is at a new time signature; empty when it is at its barline */
    Optional<String> atTime = Optional.empty();

    /** The MarkLine for where it is between two lines; empty when it is on the second one */
    Optional<String> line = Optional.empty();

    boolean isUnder;

    /** The \set that says how its number is written; empty when it is a letter as usual */
    Optional<Token> format = Optional.empty();

    /** What its number is when it is that of its bar */
    Optional<Integer> bar = Optional.empty();

    int shownNumber() {
      return bar.isPresent() ? bar.get() : number;
    }

    public RehearsalMark(Optional<List<TextPart>> words, int number) {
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

    /** The name of its \new Voice when that is inside the music of a staff, with the quotes */
    Optional<String> voiceName = Optional.empty();

    /** Whether \autoBeamOff lets it keep its flag */
    boolean hasOwnFlag;

    /** Cross, Diamond or Slash, by an \xNotesOn, \xNote or the like; empty for the usual heads */
    Optional<String> headShape = Optional.empty();

    /** The sides of the signs of its notes by a \set fingeringOrientations or the like */
    final List<SignSide> fingerSides = new ArrayList<SignSide>();

    /** Left or Right for each of those that are beside their heads, by the name of that sign */
    final Map<String, String> headSides = new TreeMap<String, String>();

    /** A diana_music TupletBracket such as Never; empty for the usual rule */
    Optional<String> tupletBracket = Optional.empty();

    /** A diana_music ShapeNotes such as Aiken, by an \aikenHeads or the like; empty without one */
    Optional<String> shapeNotes = Optional.empty();

    /** Whether it is not drawn, by a \hideNotes before it */
    boolean isHidden;

    /** How many steps larger than others it is, by a \large before it; below 0 it is smaller */
    int size;

    /** The same for what comes while it goes on, which leaves out a \once \large before it */
    int laterSize;

    /** How a \< at it or while it goes on is written, by a \crescTextCresc before it */
    HairpinText louder = HairpinText.wedge("Crescendo");

    /** The same for a \> */
    HairpinText softer = HairpinText.wedge("Decrescendo");

    /** The side of what comes while it goes on, by a \dynamicUp before it; empty without one */
    Optional<Boolean> isLaterAbove = Optional.empty();

    /** Each a diana_music Omission such as Stem, by an \omit before it */
    final List<String> omissions = new ArrayList<String>();

    /** The same for each \hide, which leaves the room of the sign empty */
    final List<String> hiddenSigns = new ArrayList<String>();

    /** Those that hold for what comes while it goes on, which leave out a \once \omit before it */
    final List<String> laterOmitted = new ArrayList<String>();

    final List<String> laterHidden = new ArrayList<String>();

    /** The color of each sign that has one, such as Color::new(..), by the name of that sign */
    final Map<String, String> colors = new TreeMap<String, String>();

    /** Those for what comes while it goes on, which leave out a \once \override before it */
    final Map<String, String> laterColors = new TreeMap<String, String>();

    /** How far some signs are from their places, by the name of each, as a SignOffset */
    final Map<String, String> offsets = new TreeMap<String, String>();

    /** The shape of its slur, phrasing slur and ties by the name of each, as a CurveShape */
    final Map<String, String> curveShapes = new TreeMap<String, String>();

    /** How high its slur and phrasing slur can be, in hundredths of a space, by the same names */
    final Map<String, Long> curveLimits = new TreeMap<String, Long>();

    /** How far their two ends are over the middle line, such as 200, 150, by the same names */
    final Map<String, String> curvePlaces = new TreeMap<String, String>();

    /** How far the two ends of its beam are over the middle line, such as 200, 150 */
    Optional<String> beamPlace = Optional.empty();

    /** How far beams that do not touch its stem are from it, in hundredths; empty when as usual */
    Optional<Long> beamGap = Optional.empty();

    /** How many beams do not touch its stem though they would */
    int beamGapCount = 0;

    /** How far the number of a tuplet from here is over the middle line, in hundredths */
    Optional<Long> tupletNumberPlace = Optional.empty();

    /** How much earlier the line of its trill ends, in hundredths of a space */
    long trillPadding = 0;

    /** How far its words are from the staff at least, in hundredths of a space, or 0 */
    long wordsPadding = 0;

    /** The same for its dynamic and hairpin and what is there; empty when that is as usual */
    Optional<Long> dynamicPadding = Optional.empty();

    /** How long a hairpin from here is at least, in hundredths of a space, or 0 */
    long hairpinLength = 0;

    /** How far fingers over or under it are from the staff and its notes; empty when as usual */
    Optional<Long> fingerPadding = Optional.empty();

    /** How large fingers over, under or beside it are, in hundredths of a step; empty as usual */
    Optional<Long> fingerSize = Optional.empty();

    /** Where its dynamic starts, as in MarkGroup, by an \override */
    Optional<Long> dynamicStart = Optional.empty();

    /** Which point of its dynamic is at the middle of its head, from -100, its start, to 100 */
    long dynamicAlignment = 0;

    /** How far its articulations, fermata and so on are from it; empty when as usual */
    Optional<Long> scriptPadding = Optional.empty();

    /** How its \sustainOn or \sustainOff is written; empty for a Ped. and a star */
    Optional<String> pedalStyle = Optional.empty();

    /** Which point of its Ped. or star is where it starts, as in dynamicAlignment */
    Optional<Long> sustainAlignment = Optional.empty();

    /** The same for its una corda or tre corde */
    Optional<Long> softAlignment = Optional.empty();

    /** Whether its trill, fermata and bow stroke are nearer to it than its other signs */
    boolean hasScriptsFirst = false;

    /** Whether its articulations and the like are beyond the slurs on their side */
    boolean hasScriptsOutsideSlurs = false;

    static final long USUAL_STEM = 100;

    /** In hundredths of the usual length */
    long stemLength = USUAL_STEM;

    /** How long its stem is at one beam, at two and so on, in hundredths of a staff space */
    List<Long> beamStems = new ArrayList<Long>();

    /** How far it stands to the side of the other voices, in hundredths of a head's width */
    Optional<Long> forcedShift = Optional.empty();

    /** The line or space right under an R, counted from the middle; empty for the usual one */
    Optional<Integer> restPlace = Optional.empty();

    /** The \override of each property that holds for what comes while it goes on */
    final Map<String, Token> laterLook = new TreeMap<String, Token>();

    /** The LineStyle of the line after words such as rit. that start here */
    String wordsLineStyle = "Dashed";

    /** What else about those words and their line is not as usual */
    TextLine textLine = new TextLine();

    /** The same after a word such as cresc. */
    String hairpinLineStyle = "Dashed";

    /** Whether a hairpin from here goes on to the note after a barline that ends it */
    boolean hasHairpinOverBarline;

    /** Whether its arpeggio is one long line with those of other voices of the staff */
    boolean joinsArpeggio;

    /** Whether each slur that starts here is drawn twice, over and under the notes */
    boolean hasDoubleSlurs;

    /** Whether its accidentals are over or under the staff, and not in front of its notes */
    boolean hasAccidentalsOutside;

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
      return marks.tremoloPlace.isPresent() ? length.ticks() / 2 : length.ticks();
    }

    abstract Event withLength(Length other);

    abstract Event withChanges(ChangeGroup other);
  }

  /**
   * Small notes that take no time in the bar, right before the note they belong to or at its end
   */
  public static class Grace {
    public final List<Event> notes;

    public final boolean isSlashed;

    /** With a slur from the first of them to the note after them */
    public boolean isSlurred;

    private Grace(List<Event> notes, boolean isSlashed, boolean isSlurred) {
      this.notes = notes;
      this.isSlashed = isSlashed;
      this.isSlurred = isSlurred;
    }

    static final class Builder {
      private Optional<List<Event>> notes = Optional.empty();
      private Optional<Boolean> isSlashed = Optional.empty();
      private Optional<Boolean> isSlurred = Optional.empty();

      Builder notes(List<Event> notes) {
        this.notes = Optional.of(notes);
        return this;
      }

      Builder isSlashed(boolean isSlashed) {
        this.isSlashed = Optional.of(isSlashed);
        return this;
      }

      Builder isSlurred(boolean isSlurred) {
        this.isSlurred = Optional.of(isSlurred);
        return this;
      }

      Grace build() {
        if (!notes.isPresent() || !isSlashed.isPresent() || !isSlurred.isPresent()) {
          throw new IllegalStateException("a Grace needs its notes, isSlashed and isSlurred");
        }
        return new Grace(notes.get(), isSlashed.get(), isSlurred.get());
      }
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
    /** The note that it is as high as, as in a'4\rest; empty when it has its usual place */
    public final Optional<Pitch> pitch;

    public Rest(Length length, Optional<Pitch> pitch, MarkGroup marks) {
      this(length, pitch, marks, new ChangeGroup());
    }

    private Rest(Length length, Optional<Pitch> pitch, MarkGroup marks, ChangeGroup changes) {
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

    private Again(int ticks, int passTicks, String sign, ChangeGroup changes) {
      super(new Length("Whole", 0), new MarkGroup(), changes);
      this.ticks = ticks;
      this.passTicks = passTicks;
      this.sign = sign;
    }

    static final class Builder {
      private Optional<Integer> ticks = Optional.empty();
      private Optional<Integer> passTicks = Optional.empty();
      private Optional<String> sign = Optional.empty();
      private Optional<ChangeGroup> changes = Optional.empty();

      Builder ticks(int ticks) {
        this.ticks = Optional.of(ticks);
        return this;
      }

      Builder passTicks(int passTicks) {
        this.passTicks = Optional.of(passTicks);
        return this;
      }

      Builder sign(String sign) {
        this.sign = Optional.of(sign);
        return this;
      }

      Builder changes(ChangeGroup changes) {
        this.changes = Optional.of(changes);
        return this;
      }

      Again build() {
        if (!ticks.isPresent() || !passTicks.isPresent() || !sign.isPresent()) {
          throw new IllegalStateException("an Again needs its ticks, passTicks and sign");
        }
        ChangeGroup own = changes.isPresent() ? changes.get() : new ChangeGroup();
        return new Again(ticks.get(), passTicks.get(), sign.get(), own);
      }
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
      return new Again.Builder()
          .ticks(ticks)
          .passTicks(passTicks)
          .sign(sign)
          .changes(other)
          .build();
    }
  }

  /** R1: a rest for a whole bar */
  public static class BarRest extends Event {
    /** The time signature of its bar; empty as long as it may be for several bars */
    public final Optional<Time> time;

    /** Whether it is one bar with a number over it when it is for several bars */
    public final boolean isCompressed;

    /** Whether it is a later bar of an R for several bars */
    public final boolean goesOn;

    private final int ticks;

    BarRest(int ticks, boolean isCompressed, MarkGroup marks) {
      this(ticks, Optional.empty(), isCompressed, false, marks, new ChangeGroup());
    }

    private BarRest(
        int ticks,
        Optional<Time> time,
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

    static final class Builder {
      private Optional<Integer> ticks = Optional.empty();
      private Optional<Time> time = Optional.empty();
      private Optional<Boolean> isCompressed = Optional.empty();
      private Optional<Boolean> goesOn = Optional.empty();
      private Optional<MarkGroup> marks = Optional.empty();
      private Optional<ChangeGroup> changes = Optional.empty();

      Builder ticks(int ticks) {
        this.ticks = Optional.of(ticks);
        return this;
      }

      Builder time(Optional<Time> time) {
        this.time = time;
        return this;
      }

      Builder isCompressed(boolean isCompressed) {
        this.isCompressed = Optional.of(isCompressed);
        return this;
      }

      Builder goesOn(boolean goesOn) {
        this.goesOn = Optional.of(goesOn);
        return this;
      }

      Builder marks(MarkGroup marks) {
        this.marks = Optional.of(marks);
        return this;
      }

      Builder changes(ChangeGroup changes) {
        this.changes = Optional.of(changes);
        return this;
      }

      BarRest build() {
        if (!ticks.isPresent()
            || !isCompressed.isPresent()
            || !goesOn.isPresent()
            || !marks.isPresent()
            || !changes.isPresent()) {
          throw new IllegalStateException(
              "a BarRest needs its ticks, isCompressed, goesOn, marks and changes");
        }
        return new BarRest(
            ticks.get(), time, isCompressed.get(), goesOn.get(), marks.get(), changes.get());
      }
    }

    BarRest ofBar(Time bar, boolean isFirst, MarkGroup own) {
      return new BarRest.Builder()
          .ticks(bar.barTicks())
          .time(Optional.of(bar))
          .isCompressed(isCompressed)
          .goesOn(!isFirst)
          .marks(own)
          .changes(new ChangeGroup())
          .build();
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
      return new BarRest.Builder()
          .ticks(ticks)
          .time(time)
          .isCompressed(isCompressed)
          .goesOn(goesOn)
          .marks(marks)
          .changes(other)
          .build();
    }
  }
}
