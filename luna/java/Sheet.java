package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import luna.Marking.SignSide;
import luna.Marking.SignStyle;
import luna.Marking.StaffSignChange;
import luna.Marking.TextPart;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.JumpSign;
import luna.Music.Pitch;
import luna.Music.RehearsalMark;
import luna.Timing.Length;
import luna.Timing.Tempo;

/**
 * What holds for a whole staff or score: what changes there, such as a key or a repeat sign, the
 * endings of repeats, the names, the staves themselves and the lines of chord names; a part of
 * Music
 */
public final class Sheet {

  private Sheet() {}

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
      return Music.TICKS.get(beatDuration());
    }

    String beatDuration() {
      return Music.DURATIONS.get(beat);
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
