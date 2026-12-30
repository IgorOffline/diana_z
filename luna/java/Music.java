package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.TreeMap;

/** Music as Luna understands it, already checked: what MusicReader reads and RustMusic writes */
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

  /** How beams go after a \set for them; null for what none of them says */
  static class BeamRule {
    /** How many beats each beam may go over */
    List<Integer> beats;

    /** Whether eighths too go by these beats, or by those of the time signature */
    Boolean isOnlyByBeat;

    /** Whether fewer beams go on between the parts of a long group */
    Boolean isDivided;

    /** What this one does not say is as in the other one */
    BeamRule within(BeamRule around) {
      BeamRule rule = new BeamRule();
      rule.beats = beats == null ? around.beats : beats;
      rule.isOnlyByBeat = isOnlyByBeat == null ? around.isOnlyByBeat : isOnlyByBeat;
      rule.isDivided = isDivided == null ? around.isDivided : isDivided;
      return rule;
    }
  }

  /** A note value with its dots */
  public static class Length {
    /** A diana_music Duration such as Quarter */
    public final String duration;

    public final int dots;

    /** It lasts times / parts of what is written: 2 and 3 for c4*2/3, and 1 and 1 without a * */
    public final int times;

    public final int parts;

    public final Tuplet tuplet;

    public final Tuplet innerTuplet;

    /** How long it is where the rest does not say it exactly, otherwise 0 */
    public final int exactTicks;

    public Length(String duration, int dots) {
      this(duration, dots, 1, 1, null, null, 0);
    }

    private Length(
        String duration,
        int dots,
        int times,
        int parts,
        Tuplet tuplet,
        Tuplet innerTuplet,
        int exactTicks) {
      this.duration = duration;
      this.dots = dots;
      this.times = times;
      this.parts = parts;
      this.tuplet = tuplet;
      this.innerTuplet = innerTuplet;
      this.exactTicks = exactTicks;
    }

    /** Written the same, but times / parts as long */
    Length multiplied(int times, int parts) {
      return new Length(duration, dots, times, parts, tuplet, innerTuplet, 0);
    }

    /** Written the same, but so many ticks long: not all notes of a \tuplet 13/8 have the same */
    Length lasting(int ticks) {
      Length plain = new Length(duration, dots, times, parts, tuplet, innerTuplet, 0);
      if (plain.ticks() == ticks) {
        return plain;
      }
      return new Length(duration, dots, times, parts, tuplet, innerTuplet, ticks);
    }

    /** Whether it lasts longer or shorter than it is written, and not by a tuplet */
    boolean isMultiplied() {
      return times != parts || exactTicks > 0 && tuplet == null;
    }

    /** The same length in a tuplet, which goes around the one that it is in already, if any */
    Length inTuplet(Tuplet around) {
      return new Length(duration, dots, times, parts, around, tuplet, 0);
    }

    int ticks() {
      return exactTicks > 0 ? exactTicks : inTuplets(writtenTicks() * times / parts);
    }

    boolean isWrittenAs(Length other) {
      return ticks() == other.ticks() && writtenTicks() == other.writtenTicks();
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
    /** Null without any */
    public final List<TextPart> words;

    /** Null when it has only words, which leave the music as fast as it was */
    public final Length beat;

    /** 0 when it has only words */
    public final int perMinute;

    /** The same number again, unless it is a range such as 72 - 80 */
    public final int fastest;

    public Tempo(List<TextPart> words, Length beat, int perMinute, int fastest) {
      this.words = words;
      this.beat = beat;
      this.perMinute = perMinute;
      this.fastest = fastest;
    }

    boolean isSame(Tempo other) {
      return TextPart.areSame(words, other.words)
          && perMinute == other.perMinute
          && fastest == other.fastest
          && (beat == null || beat.ticks() == other.beat.ticks());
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

    /** How its slur, phrasing slur and ties are drawn, by a \slurDashed and so on before it */
    public final List<SignStyle> styles = new ArrayList<SignStyle>();

    /** Whether it looks like the first of several voices, not the second; null for only one */
    public Boolean isUpperVoice;

    /** How far aside it stands, by a \shiftOn before it; null when its voice says it */
    public Integer shift;

    /** Whether what comes after it waits for the end of its words */
    public boolean hasRoomForWords;

    /** Wave, ArrowUp, ArrowDown, Bracket or Parenthesis for its \arpeggio; null without one */
    public String arpeggio;

    /** For every staff of the score */
    public Time time;

    /**
     * Whether every time signature from here on is only numbers, or null when it stays as it was
     */
    public Boolean numericTimes;

    /** A diana_music AccidentalStyle such as Modern, or null when it stays as it was */
    public String accidentalStyle;

    /** Which clefs, barlines and so on of the staff are not drawn, from here on or only here */
    public final List<StaffSignChange> staffSigns = new ArrayList<StaffSignChange>();

    /**
     * A diana_music Instrument such as Violin, for the whole staff; null when it stays as it was
     */
    public String instrument;

    /**
     * What a written c' sounds like from here on, for the whole staff; null when it stays as it was
     */
    public Pitch transposition;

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

    /** Whether the line goes on after it, after \noBreak */
    public boolean hasNoBreak;

    /** Whether the page goes on after it, after \noPageBreak */
    public boolean hasNoPageBreak;

    /** The sign at the barline after it, or null; staves with one at the same time share it */
    public JumpSign sign;

    /** The words over the staff that start where it does, or null */
    public List<TextPart> startWords;

    public List<TextPart> endWords;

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
    public boolean isSlurred;

    Grace(List<Event> notes, boolean isSlashed, boolean isSlurred) {
      this.notes = notes;
      this.isSlashed = isSlashed;
      this.isSlurred = isSlurred;
    }
  }

  /** An ending of a repeat, for some of its passes, counted from 1 */
  public static class Ending {
    /** The first and the last one of all passes that follow each other, in order */
    public final List<int[]> ranges = new ArrayList<int[]>();

    /** How many passes the whole repeat has */
    public final int passes;

    Ending(int passes) {
      this.passes = passes;
    }

    /** Adds this pass, which comes after those it has */
    void add(int pass) {
      int[] last = ranges.isEmpty() ? null : ranges.get(ranges.size() - 1);
      if (last != null && last[1] == pass - 1) {
        last[1] = pass;
      } else {
        ranges.add(new int[] {pass, pass});
      }
    }

    boolean plays(int pass) {
      for (int[] range : ranges) {
        if (pass >= range[0] && pass <= range[1]) {
          return true;
        }
      }
      return false;
    }

    /** Whether it is the one that is written first */
    boolean isFirst() {
      return plays(1);
    }

    /** Whether the music goes back to the start of the repeat after it, the first time at least */
    boolean goesBack() {
      return ranges.get(0)[0] < passes;
    }

    /** How many passes it is for */
    int count() {
      int count = 0;
      for (int[] range : ranges) {
        count += range[1] - range[0] + 1;
      }
      return count;
    }

    boolean isSame(Ending other) {
      boolean isSame = passes == other.passes && ranges.size() == other.ranges.size();
      for (int i = 0; isSame && i < ranges.size(); i++) {
        isSame = Arrays.equals(ranges.get(i), other.ranges.get(i));
      }
      return isSame;
    }
  }

  /** One syllable of lyrics, sung to a note */
  public static class Syllable {
    /** Which \addlyrics it is in, from 0 */
    public final int verse;

    public final List<TextPart> parts;

    /** Plain, Hyphen to the next syllable, or Extender: a line under the notes it is held for */
    public String end = "Plain";

    Syllable(int verse, List<TextPart> parts) {
      this.verse = verse;
      this.parts = parts;
    }
  }

  /** 1. in front of a syllable, or any other words that say who sings it or when */
  public static class VerseNumber {
    /** Which \addlyrics it is in, from 0 */
    public final int verse;

    public final String text;

    VerseNumber(int verse, String text) {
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

  public static class NoteArticulation {
    /** Which one of the chord's notes, counted from 0 */
    public final int note;

    /** A diana_music Articulation such as Staccato */
    public final String articulation;

    NoteArticulation(int note, String articulation) {
      this.note = note;
      this.articulation = articulation;
    }
  }

  public static class NoteTechnique {
    /** Which one of the chord's notes, counted from 0 */
    public final int note;

    /** A diana_music Technique such as Trill */
    public final String technique;

    NoteTechnique(int note, String technique) {
      this.note = note;
      this.technique = technique;
    }
  }

  /** The string that one note is played on, as on a guitar */
  public static class NoteString {
    /** Which one of the chord's notes, counted from 0 */
    public final int note;

    /** 1 is the highest one */
    public final int string;

    NoteString(int note, int string) {
      this.note = note;
      this.string = string;
    }
  }

  /** The finger of the right hand that plucks one note, as on a guitar */
  public static class NotePluck {
    /** Which one of the chord's notes, counted from 0 */
    public final int note;

    /** 1 is the thumb */
    public final int finger;

    NotePluck(int note, int finger) {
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

  /** The second note of a trill */
  public static class TrillNote {
    public final Pitch pitch;

    /** Whether its accidental is drawn even where it would not be needed */
    public final boolean showsAccidental;

    TrillNote(Pitch pitch, boolean showsAccidental) {
      this.pitch = pitch;
      this.showsAccidental = showsAccidental;
    }
  }

  /** Where a slur starts or ends */
  public static class SlurPoint {
    public final boolean isStart;

    /** Whether it is a longer one, around others */
    public final boolean isPhrase;

    /** The 1 of a \=1( that can overlap other slurs; below 0 without one */
    public final int label;

    /** The note in its chord that it is at; below 0 when it is at the whole chord */
    public final int note;

    /** The side for a ^( or _(, and null for any other */
    public final Boolean isAbove;

    SlurPoint(boolean isStart, boolean isPhrase, int label, int note, Boolean isAbove) {
      this.isStart = isStart;
      this.isPhrase = isPhrase;
      this.label = label;
      this.note = note;
      this.isAbove = isAbove;
    }

    /** A diana_music Sign: Slur, Phrase, LabeledSlur(1) or LabeledPhrase(1) */
    public String sign() {
      String kind = isPhrase ? "Phrase" : "Slur";
      return label < 0 ? kind : "Labeled" + kind + "(" + label + ")";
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

  /** An \omit or \hide for a sign of a whole staff or score */
  public static class StaffSignChange {
    /** A diana_music StaffSign such as Clef */
    public final String sign;

    /** A diana_music SignLook: Omitted or Hidden */
    public final String look;

    /** A diana_music LookSpan: Here, FromHere or UntilHere */
    public final String span;

    StaffSignChange(String sign, String look, String span) {
      this.sign = sign;
      this.look = look;
      this.span = span;
    }
  }

  public static class SignStyle {
    /** Slur, Phrase or Tie */
    public final String sign;

    /** A diana_music CurveStyle such as Dashed */
    public final String style;

    SignStyle(String sign, String style) {
      this.sign = sign;
      this.style = style;
    }
  }

  /** Words of one style over or under a note, with a space before the next ones */
  public static class TextPart {
    /** A diana_music TextKind: Words, or another one such as Box or Column for a group of parts */
    public final String kind;

    /** Empty for a group */
    public final String words;

    /** Those of a group, such as the lines of a column; empty for words */
    public final List<TextPart> parts;

    public final boolean isBold;

    public final boolean isItalic;

    /** Whether it is a dynamic such as f, in the letters of dynamics */
    public final boolean isDynamic;

    /** Each step is about an eighth larger, and six are twice as large; 0 is that of plain words */
    public final int size;

    /** A diana_music TextSign such as Fermata, when the kind is Sign; otherwise null */
    public String sign;

    /** What it looks like and on which side its stem is, when the kind is Note; otherwise null */
    public Length note;

    public boolean isStemUp;

    TextPart(String words, boolean isBold, boolean isItalic, boolean isDynamic, int size) {
      this.kind = "Words";
      this.words = words;
      this.parts = new ArrayList<TextPart>();
      this.isBold = isBold;
      this.isItalic = isItalic;
      this.isDynamic = isDynamic;
      this.size = size;
    }

    /**
     * A group
     *
     * @param size that of the letters around it, or how many steps farther its lines or words are
     *     apart
     */
    TextPart(String kind, List<TextPart> parts, int size) {
      this.kind = kind;
      this.words = "";
      this.parts = parts;
      this.isBold = false;
      this.isItalic = false;
      this.isDynamic = false;
      this.size = size;
    }

    static TextPart sign(String sign, int size) {
      TextPart part = new TextPart("Sign", new ArrayList<TextPart>(), size);
      part.sign = sign;
      return part;
    }

    static TextPart note(Length note, boolean isStemUp, int size) {
      TextPart part = new TextPart("Note", new ArrayList<TextPart>(), size);
      part.note = note;
      part.isStemUp = isStemUp;
      return part;
    }

    boolean isWords() {
      return kind.equals("Words");
    }

    boolean isPlain() {
      return isWords() && !isBold && !isItalic && !isDynamic && size == 0;
    }

    TextPart withWords(String others) {
      return new TextPart(others, isBold, isItalic, isDynamic, size);
    }

    /** Whether both are words, of one style */
    boolean hasSameStyle(TextPart other) {
      return isWords()
          && other.isWords()
          && isBold == other.isBold
          && isItalic == other.isItalic
          && isDynamic == other.isDynamic
          && size == other.size;
    }

    /** How many groups are inside each other here */
    int depth() {
      int most = 0;
      for (TextPart part : parts) {
        most = Math.max(most, part.depth());
      }
      return parts.isEmpty() ? 0 : most + 1;
    }

    private boolean isSame(TextPart other) {
      if (!isWords()) {
        return kind.equals(other.kind)
            && size == other.size
            && Objects.equals(sign, other.sign)
            && isSameNote(other)
            && areSame(parts, other.parts);
      }
      return hasSameStyle(other) && words.equals(other.words);
    }

    private boolean isSameNote(TextPart other) {
      return note == null
          || note.duration.equals(other.note.duration)
              && note.dots == other.note.dots
              && isStemUp == other.isStemUp;
    }

    /** Either can be null, for no words */
    static boolean areSame(List<TextPart> parts, List<TextPart> others) {
      if (parts == null || others == null) {
        return parts == others;
      }
      if (parts.size() != others.size()) {
        return false;
      }
      for (int i = 0; i < parts.size(); i++) {
        if (!parts.get(i).isSame(others.get(i))) {
          return false;
        }
      }
      return true;
    }
  }

  /** What is written after a note or rest */
  public static class MarkGroup {
    /** Held on into the next note, as far as that one has the same pitches */
    public boolean isTied;

    /** Which of its notes are held on by a ~ of their own, by their places in the chord */
    public final List<Integer> tiedNotes = new ArrayList<Integer>();

    /** Whether a tie starts at it, at all of its notes or only at some */
    public boolean hasTie() {
      return isTied || !tiedNotes.isEmpty();
    }

    public boolean slides;

    /** How many steps of the staff it rises after it, below 0 when it falls; 0 without that */
    public int bend;

    /** Has a short tie to nothing after it, to ring on */
    public boolean hasOpenTieAfter;

    /** Has a short tie from nothing before it */
    public boolean hasOpenTieBefore;

    /** Which of its notes have open ties of their own, by their places in the chord */
    public final List<Integer> openNotesAfter = new ArrayList<Integer>();

    public final List<Integer> openNotesBefore = new ArrayList<Integer>();

    /** Has a wavy line in front of it, for notes played one after another */
    public boolean hasArpeggio;

    /** Whether an \xNote is for it, or for the { } that it is in */
    public boolean hasCross;

    /** Which of its notes have an \xNote of their own, by their places in the chord */
    public final List<Integer> crosses = new ArrayList<Integer>();

    /** Which of its notes have heads that are not drawn, by their places in the chord */
    public final List<Integer> hiddenHeads = new ArrayList<Integer>();

    /** The same for a rest */
    public boolean hidesRest;

    /** Where slurs start and end at it, phrasing slurs too */
    public final List<SlurPoint> slurs = new ArrayList<SlurPoint>();

    /** A trill with a wavy line goes from here to the next note with endsTrillLine */
    public boolean startsTrillLine;

    /** The second note of that trill, or null when it is the next one of the scale */
    public TrillNote trillNote;

    public boolean endsTrillLine;

    /** Words such as rit. with a dashed line to the next event with endsWordsLine, or null */
    public String wordsWithLine;

    public boolean endsWordsLine;

    /** One syllable is sung to all notes from here to the next one with endsMelisma */
    public boolean startsMelisma;

    public boolean endsMelisma;

    /** One beam goes from here to the next note with endsBeam */
    public boolean startsBeam;

    public boolean endsBeam;

    /** Keeps its flag */
    public boolean hasNoBeam;

    /** How loud it is from here on, a diana_music Dynamic such as Mf, or null */
    public String dynamic;

    /** What starts here with a \< or \>, a diana_music Hairpin such as Crescendo, or null */
    public String hairpin;

    /**
     * What starts here with a word such as \dim, a diana_music HairpinWord such as Diminuendo, or
     * null
     */
    public String hairpinWord;

    public boolean endsHairpin;

    /** What comes while it goes on, in order */
    public final List<LaterMark> laters = new ArrayList<LaterMark>();

    /** The pedals that go down here, each a diana_music Pedal; one that is in both goes up first */
    public final List<String> pressedPedals = new ArrayList<String>();

    public final List<String> liftedPedals = new ArrayList<String>();

    /** How long it is held, a diana_music Fermata such as Normal, or null */
    public String fermata;

    /** Struck again and again, each time for a diana_music Duration such as Sixteenth, or null */
    public String tremolo;

    /**
     * "Start" or "End" for the first or second of two notes that the tremolo goes between: each is
     * written as long as both of them last
     */
    public String tremoloPlace;

    /** A diana_music Bow, Down or Up, or null */
    public String bow;

    /** From 0 to 5, for all of the note or chord, in the order they are written */
    public final List<Integer> fingers = new ArrayList<Integer>();

    /** The words of ^"pizz.", in the order they are written */
    public final List<List<TextPart>> textsOver = new ArrayList<List<TextPart>>();

    public final List<List<TextPart>> textsUnder = new ArrayList<List<TextPart>>();

    /** The name of the chord or N.C., in a line of chord names; null for anything else */
    public ChordName chordName;

    /**
     * What a chord of a \chordmode is named after, where a line of chord names has it: its notes
     * from the root up, however they are played, and the note after a /; null for other notes
     */
    List<Pitch> namedNotes;

    Pitch namedBass;

    /** Only for signs with a ^ or _ in front of them */
    public final List<SignSide> sides = new ArrayList<SignSide>();

    /** Each is a diana_music Technique such as Trill */
    public final List<String> techniques = new ArrayList<String>();

    /** Those that a chord has inside its < >, each for one note */
    public final List<NoteTechnique> noteTechniques = new ArrayList<NoteTechnique>();

    /** Whether all of it is in one pair of parentheses */
    public boolean isInParentheses;

    /** Which of its notes have a pair of their own, by their places in the chord */
    public final List<Integer> notesInParentheses = new ArrayList<Integer>();

    /** Which of its notes have the head of a harmonic, by their places in the chord */
    public final List<Integer> harmonics = new ArrayList<Integer>();

    /** Those that a chord has inside its < > */
    public final List<NoteFinger> noteFingers = new ArrayList<NoteFinger>();

    /** Those of a chord's notes, or the one of a single note */
    public final List<NoteString> noteStrings = new ArrayList<NoteString>();

    public final List<NotePluck> notePlucks = new ArrayList<NotePluck>();

    public final List<ShownAccidental> shownAccidentals = new ArrayList<ShownAccidental>();

    /** Each a diana_music Articulation such as Staccato, in the order they are written */
    public final List<String> articulations = new ArrayList<String>();

    /** Those that a chord has inside its < >, each for one note */
    public final List<NoteArticulation> noteArticulations = new ArrayList<NoteArticulation>();
  }

  /** The dynamic or hairpin of an \after, which comes while a note goes on */
  public static class LaterMark {
    /** How long after the start of the note it comes */
    public final Length wait;

    public final MarkGroup marks;

    LaterMark(Length wait, MarkGroup marks) {
      this.wait = wait;
      this.marks = marks;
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

    /** The diana_music ClefNumber: Plain, or InParentheses for an (8) and InBrackets for an [8] */
    public final String number;

    public Clef(String name, int octaves, String number) {
      this.name = name;
      this.octaves = octaves;
      this.number = number;
    }

    boolean isSame(Clef other) {
      return name.equals(other.name) && octaves == other.octaves && number.equals(other.number);
    }
  }

  /** \time 7/4: seven beats a bar, each a quarter note (written as beat: 4) */
  public static class Time {
    public final int beats;
    public final String beat;

    /** How many beats are in each group, as in \time 2,2,3 7/8; empty when nothing says so */
    public final List<Integer> groups;

    public Time(int beats, String beat, List<Integer> groups) {
      this.beats = beats;
      this.beat = beat;
      this.groups = groups;
    }

    boolean isSame(Time other) {
      return beats == other.beats && beat.equals(other.beat) && groups.equals(other.groups);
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

    /** With its groups, as after a \time: 2,2,3 7/8 */
    String written() {
      String text = "";
      for (int group : groups) {
        text += (text.isEmpty() ? "" : ",") + group;
      }
      return text + (text.isEmpty() ? "" : " ") + this;
    }

    @Override
    public String toString() {
      return beats + "/" + beat;
    }
  }

  /**
   * \with { instrumentName = "Violin" shortInstrumentName = "Vln." }; no words for what is not
   * given
   */
  public static class InstrumentName {
    public List<TextPart> full = new ArrayList<TextPart>();
    public List<TextPart> shortened = new ArrayList<TextPart>();

    /** The short names that come later in the music, in order */
    public final List<NameChange> later = new ArrayList<NameChange>();
  }

  /** \set Staff.shortInstrumentName = "Picc." in the middle of the music */
  public static class NameChange {
    /** In ticks after the start of the music */
    public final int at;

    /** None where the staff has no name from there on */
    public final List<TextPart> words;

    NameChange(int at, List<TextPart> words) {
      this.at = at;
      this.words = words;
    }
  }

  /**
   * \new Staff { ... }, \new DrumStaff \drummode { ... }, \new RhythmicStaff { ... } or \new
   * Dynamics { ... }
   */
  public static class Staff {
    public final InstrumentName name;

    /** A diana_music StaffKind such as Usual or Lines(2) */
    public final String kind;

    /** Kept, or LeftOut in the systems where it is empty: a diana_music WhenEmpty */
    public final String whenEmpty;

    /** A diana_music Instrument such as Violin */
    public final String instrument;

    public final Clef clef;

    public final Key key;
    public final Time time;

    /** How long the music before the first barline is, or null when there is none */
    public final Length pickup;

    /** How many verses of its lyrics are over it, from the first one on */
    public final int versesOver;

    public final List<Event> events;

    public Staff(
        InstrumentName name,
        String kind,
        String whenEmpty,
        String instrument,
        Clef clef,
        Key key,
        Time time,
        Length pickup,
        int versesOver,
        List<Event> events) {
      this.name = name;
      this.kind = kind;
      this.whenEmpty = whenEmpty;
      this.instrument = instrument;
      this.clef = clef;
      this.key = key;
      this.time = time;
      this.pickup = pickup;
      this.versesOver = versesOver;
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

  /**
   * \new PianoStaff << ... >> or \new GrandStaff << ... >>: the places of its top and bottom staff
   * in the score, from 0
   */
  public static class PianoStaff {
    public final int first;
    public final int last;
    public final InstrumentName name;

    /** Whether its staves are only left out together, as those of a GrandStaff are not */
    public final boolean staysTogether;

    public PianoStaff(int first, int last, InstrumentName name, boolean staysTogether) {
      this.first = first;
      this.last = last;
      this.name = name;
      this.staysTogether = staysTogether;
    }
  }

  /** \new StaffGroup << ... >> or \new ChoirStaff << ... >>, with its staves as in PianoStaff */
  public static class StaffGroup {
    public final int first;
    public final int last;
    public final InstrumentName name;

    /** Whether its barlines go from staff to staff, which those of a ChoirStaff do not */
    public final boolean joinsBarlines;

    public StaffGroup(int first, int last, InstrumentName name, boolean joinsBarlines) {
      this.first = first;
      this.last = last;
      this.name = name;
      this.joinsBarlines = joinsBarlines;
    }
  }

  /** \header { title = "Little Waltz" composer = "Anna Example" } */
  public static class Header {
    /** The names of all fields, which are the same in Rust, from the top of a page down */
    public static final List<String> FIELDS =
        Arrays.asList(
            "dedication",
            "title",
            "subtitle",
            "subsubtitle",
            "poet",
            "instrument",
            "composer",
            "meter",
            "arranger",
            "piece",
            "opus",
            "copyright",
            "tagline");

    /** The words of each field that is given, by its name */
    public final Map<String, String> words = new HashMap<String, String>();
  }

  /** score name << \new Staff { ... } ... >> */
  public static class Score {
    public final String name;
    public final Header header;
    public final List<Staff> staves;
    public final List<PianoStaff> pianos;
    public final List<StaffGroup> groups;
    public final List<ChordLine> chordLines;

    public Score(
        String name,
        Header header,
        List<Staff> staves,
        List<PianoStaff> pianos,
        List<StaffGroup> groups,
        List<ChordLine> chordLines) {
      this.name = name;
      this.header = header;
      this.staves = staves;
      this.pianos = pianos;
      this.groups = groups;
      this.chordLines = chordLines;
    }
  }

  /** The names of chords over or under a staff, whose chords are played too */
  public static class ChordLine {
    /** The place of the staff in the score, from 0 */
    public final int staff;

    /** Whether they are under that staff, which is the last one */
    public final boolean isUnder;

    /** Chords, each with its name, rests for N.C. and skips */
    public final List<Event> events;

    ChordLine(int staff, boolean isUnder, List<Event> events) {
      this.staff = staff;
      this.isUnder = isUnder;
      this.events = events;
    }
  }

  /** Smaller and higher in a chord name: words, a sign, or a step with an accidental */
  public static class RaisedStep {
    /** Words such as 7 or sus4, or sus or add in front of an accidental */
    public final String before;

    /** A diana_music Accidental such as Flat, or null */
    public final String accidental;

    /** The number of the step after the accidental, or null */
    public final String number;

    /** A diana_music ChordSign such as Diminished instead of all that, or null */
    public final String sign;

    RaisedStep(String before, String accidental, String number) {
      this(before, accidental, number, null);
    }

    private RaisedStep(String before, String accidental, String number, String sign) {
      this.before = before;
      this.accidental = accidental;
      this.number = number;
      this.sign = sign;
    }

    static RaisedStep words(String words) {
      return new RaisedStep(words, null, null, null);
    }

    static RaisedStep sign(String sign) {
      return new RaisedStep("", null, null, sign);
    }
  }

  /** How a chord is named, such as Dm7 or C/E; one without a root is N.C., for no chord */
  public static class ChordName {
    /** D or Re, for example, and a diana_music Accidental such as Natural; null for N.C. */
    public final String root;

    public final String accidental;

    /** Right after the root: m for minor, + for augmented, or nothing */
    public String quality = "";

    /** Smaller and higher after that, such as 7 and sus4 */
    public final List<RaisedStep> raised = new ArrayList<RaisedStep>();

    /** The note in the bass after a / and its accidental, or null */
    public String bass;

    public String bassAccidental;

    ChordName(String root, String accidental) {
      this.root = root;
      this.accidental = accidental;
    }
  }
}
