package luna;

import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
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
import org.antlr.v4.runtime.Token;

/**
 * What holds for a whole staff or score: what changes there, such as a key or a repeat sign, the
 * endings of repeats, the names, the staves themselves and the lines of chord names; a part of
 * Music
 */
public final class Sheet {

  private Sheet() {}

  /**
   * What starts at a note or rest and holds from there on, empty for what stays as before; and the
   * repeat signs around it
   */
  public static class ChangeGroup {
    public Optional<Tempo> tempo = Optional.empty();

    /** Empty without one; staves with one at the same time share it */
    public Optional<RehearsalMark> mark = Optional.empty();

    public Optional<Key> key = Optional.empty();

    public Optional<Clef> clef = Optional.empty();

    /** The place in the score of the staff that the notes are on, from 0 */
    public Optional<Integer> staff = Optional.empty();

    /** How many octaves lower than they sound the notes are written; below 0 it is higher */
    public Optional<Integer> ottava = Optional.empty();

    /** How far its bracket is from the notes, in hundredths; empty when it is as usual */
    Optional<Long> ottavaPadding = Optional.empty();

    /** The sides that its stem, slur and tie are on, by a \stemUp, \slurDown and so on before it */
    public final List<SignSide> sides = new ArrayList<SignSide>();

    /** How its slur, phrasing slur and ties are drawn, by a \slurDashed and so on before it */
    public final List<SignStyle> styles = new ArrayList<SignStyle>();

    /** Whether it looks like the first of several voices, not the second; empty for only one */
    public Optional<Boolean> isUpperVoice = Optional.empty();

    /** How far aside it stands, by a \shiftOn before it; empty when its voice says it */
    public Optional<Integer> shift = Optional.empty();

    /** Whether what comes after it waits for the end of its words */
    public boolean hasRoomForWords;

    /** Wave, ArrowUp, ArrowDown, Bracket or Parenthesis for its \arpeggio; empty without one */
    public Optional<String> arpeggio = Optional.empty();

    /** The new time signature, for every staff of the score */
    public Optional<Time> time = Optional.empty();

    /**
     * Whether every time signature from here on is only numbers, or empty when it stays as it was
     */
    public Optional<Boolean> numericTimes = Optional.empty();

    /** The same for those of its own staff, as an Option<TimeStyle> of diana_music */
    public Optional<String> staffTimes = Optional.empty();

    /** \numericTimeSignature, \defaultTimeSignature or \override Staff.TimeSignature.style */
    void takeTimes(LunaParser.TimeStyleContext ctx) {
      if (Tree.has(ctx.STAFF_TIMES())) {
        staffTimes = Optional.of(TimeStyle.ofStaff(ctx.start));
      } else {
        numericTimes = Optional.of(Tree.has(ctx.NUMERIC_TIMES()));
      }
    }

    /** A diana_music AccidentalStyle such as Modern, or empty when it stays as it was */
    public Optional<String> accidentalStyle = Optional.empty();

    /** Which clefs, barlines and so on of the staff are not drawn, from here on or only here */
    public final List<StaffSignChange> staffSigns = new ArrayList<StaffSignChange>();

    /** Which different notes of the staff share one place, from here on or only here */
    final List<HeadMerge> merges = new ArrayList<HeadMerge>();

    /**
     * A diana_music Instrument such as Violin, for the whole staff; empty when it stays as it was
     */
    public Optional<String> instrument = Optional.empty();

    /** What a written c' sounds like from here on, for the whole staff; empty when it stays */
    public Optional<Pitch> transposition = Optional.empty();

    /** How long after its start the bar that it is in ends, by a \partial before it, if any */
    public Optional<Length> partial = Optional.empty();

    /** Whether free music without bars starts with it */
    public boolean startsCadenza;

    public boolean endsCadenza;

    public Optional<Grace> grace = Optional.empty();

    /** The events of each other voice on the same staff that starts here; empty without any */
    public final List<List<Event>> otherVoices = new ArrayList<List<Event>>();

    /** Whether the first two of all these voices are from inside the last two */
    boolean hasInnerVoices;

    /** How many repeats start with it: each has a later repeat sign that goes back to here */
    public int repeatStarts;

    /** How many times each repeat that ends after it is played in all, the innermost one first */
    public final List<Integer> passes = new ArrayList<Integer>();

    public Optional<Ending> ending = Optional.empty();

    public int endingEnds;

    /** Whether its repeat starts, ends and endings belong to a \repeat segno */
    public boolean bySegno;

    /** Whether the music ends after it, the last time it is played */
    public boolean isFine;

    public boolean hasLineBreak;

    public boolean hasPageBreak;

    public boolean hasNoBreak;

    public boolean hasNoPageBreak;

    /** The sign at the barline after it, if any; staves with one at the same time share it */
    public Optional<JumpSign> sign = Optional.empty();

    /** The words over the staff that start where it does, if any */
    public Optional<List<TextPart>> startWords = Optional.empty();

    public Optional<List<TextPart>> endWords = Optional.empty();

    public Optional<RehearsalMark> endMark = Optional.empty();

    /** The D.S. or D.C. under the staff that ends where it does, if any */
    public Optional<String> jumpWords = Optional.empty();

    public Optional<Grace> afterGrace = Optional.empty();

    /** The diana_music BreathMark after it, such as Comma, if any */
    public Optional<String> breath = Optional.empty();

    /** A diana_music Barline such as Double, which is right after it, if any */
    public Optional<String> barline = Optional.empty();

    /** Whether it is in another voice of a \partCombine than what is before it */
    public boolean startsPart;

    /** Whether others start beside it, while its own voice goes on from before */
    public boolean goesOnInVoices;

    /** Whether its voice ends with it, also where the others beside it go on */
    public boolean endsVoice;

    /** Whether it looks like the only voice, although it is in one of several */
    public boolean isAlone;

    /** Whether its stem goes by its notes, although the other signs go by its voice */
    public boolean hasFreeStem;

    /** The same for its ties */
    public boolean hasFreeTies;

    /** What a \partCombine has over it, such as Solo, if anything */
    public Optional<String> partWords = Optional.empty();

    void addMerge(Token merge) {
      merges.add(HeadMerge.read(merge));
    }
  }

  /** An ending of a repeat, for some of its passes, counted from 1 */
  public static class Ending {
    /** The first and the last one of all passes that follow each other, in order */
    public final List<int[]> ranges = new ArrayList<int[]>();

    public final int passes;

    Ending(int passes) {
      this.passes = passes;
    }

    /** Adds this pass, which comes after those it has */
    void add(int pass) {
      if (!ranges.isEmpty() && ranges.get(ranges.size() - 1)[1] == pass - 1) {
        ranges.get(ranges.size() - 1)[1] = pass;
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

    boolean isFirst() {
      return plays(1);
    }

    boolean goesBack() {
      return ranges.get(0)[0] < passes;
    }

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

    private Key(String letter, String accidental, String mode) {
      this.letter = letter;
      this.accidental = accidental;
      this.mode = mode;
    }

    public static final class Builder {
      private Optional<String> letter = Optional.empty();
      private Optional<String> accidental = Optional.empty();
      private Optional<String> mode = Optional.empty();

      public Builder letter(String letter) {
        this.letter = Optional.of(letter);
        return this;
      }

      public Builder accidental(String accidental) {
        this.accidental = Optional.of(accidental);
        return this;
      }

      public Builder mode(String mode) {
        this.mode = Optional.of(mode);
        return this;
      }

      public Key build() {
        if (!letter.isPresent() || !accidental.isPresent() || !mode.isPresent()) {
          throw new IllegalStateException("a Key needs its letter, accidental and mode");
        }
        return new Key(letter.get(), accidental.get(), mode.get());
      }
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

    private Clef(String name, int octaves, String number) {
      this.name = name;
      this.octaves = octaves;
      this.number = number;
    }

    public static final class Builder {
      private Optional<String> name = Optional.empty();
      private Optional<Integer> octaves = Optional.empty();
      private Optional<String> number = Optional.empty();

      public Builder name(String name) {
        this.name = Optional.of(name);
        return this;
      }

      public Builder octaves(int octaves) {
        this.octaves = Optional.of(octaves);
        return this;
      }

      public Builder number(String number) {
        this.number = Optional.of(number);
        return this;
      }

      public Clef build() {
        if (!name.isPresent() || !octaves.isPresent() || !number.isPresent()) {
          throw new IllegalStateException("a Clef needs its name, octaves and number");
        }
        return new Clef(name.get(), octaves.get(), number.get());
      }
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
   * \with { instrumentName = "Violin" shortInstrumentName = "Vln." }; none for what is not given
   */
  public static class InstrumentName {
    public List<TextPart> full = new ArrayList<TextPart>();
    public List<TextPart> shortened = new ArrayList<TextPart>();

    public final List<NameChange> later = new ArrayList<NameChange>();
  }

  /** \set Staff.shortInstrumentName = "Picc." in the middle of the music */
  public static class NameChange {
    /** In ticks after the start of the music */
    public final int at;

    /** Empty where the staff has no name from there on */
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

    /** How long the music before the first barline is, if there is one */
    public final Optional<Length> pickup;

    /** How many verses of its lyrics are over it, from the first one on */
    public final int versesOver;

    /** The tick where a staff for only a part of the music comes; empty for all others */
    public final Optional<Integer> startsAt;

    /** -4 for one that is four steps smaller than usual; 0 for all others */
    public final int size;

    public final List<Event> events;

    private Staff(
        InstrumentName name,
        String kind,
        String whenEmpty,
        String instrument,
        Clef clef,
        Key key,
        Time time,
        Optional<Length> pickup,
        int versesOver,
        Optional<Integer> startsAt,
        int size,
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
      this.startsAt = startsAt;
      this.size = size;
      this.events = events;
    }

    public static final class Builder {
      private Optional<InstrumentName> name = Optional.empty();
      private Optional<String> kind = Optional.empty();
      private Optional<String> whenEmpty = Optional.empty();
      private Optional<String> instrument = Optional.empty();
      private Optional<Clef> clef = Optional.empty();
      private Optional<Key> key = Optional.empty();
      private Optional<Time> time = Optional.empty();
      private Optional<Length> pickup = Optional.empty();
      private Optional<Integer> versesOver = Optional.empty();
      private Optional<Integer> startsAt = Optional.empty();
      private int size = 0;
      private Optional<List<Event>> events = Optional.empty();

      public Builder name(InstrumentName name) {
        this.name = Optional.of(name);
        return this;
      }

      public Builder kind(String kind) {
        this.kind = Optional.of(kind);
        return this;
      }

      public Builder whenEmpty(String whenEmpty) {
        this.whenEmpty = Optional.of(whenEmpty);
        return this;
      }

      public Builder instrument(String instrument) {
        this.instrument = Optional.of(instrument);
        return this;
      }

      public Builder clef(Clef clef) {
        this.clef = Optional.of(clef);
        return this;
      }

      public Builder key(Key key) {
        this.key = Optional.of(key);
        return this;
      }

      public Builder time(Time time) {
        this.time = Optional.of(time);
        return this;
      }

      public Builder pickup(Optional<Length> pickup) {
        this.pickup = pickup;
        return this;
      }

      public Builder versesOver(int versesOver) {
        this.versesOver = Optional.of(versesOver);
        return this;
      }

      public Builder startsAt(Optional<Integer> startsAt) {
        this.startsAt = startsAt;
        return this;
      }

      public Builder size(int size) {
        this.size = size;
        return this;
      }

      public Builder events(List<Event> events) {
        this.events = Optional.of(events);
        return this;
      }

      public Staff build() {
        if (!name.isPresent()
            || !kind.isPresent()
            || !whenEmpty.isPresent()
            || !instrument.isPresent()
            || !clef.isPresent()
            || !key.isPresent()
            || !time.isPresent()
            || !versesOver.isPresent()
            || !events.isPresent()) {
          throw new IllegalStateException(
              "a Staff needs its name, kind, whenEmpty, instrument, clef, key, time, versesOver and"
                  + " events");
        }
        return new Staff(
            name.get(),
            kind.get(),
            whenEmpty.get(),
            instrument.get(),
            clef.get(),
            key.get(),
            time.get(),
            pickup,
            versesOver.get(),
            startsAt,
            size,
            events.get());
      }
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
   * \new PianoStaff << ... >> or \new GrandStaff << ... >>: its outer staves in the score, from 0
   */
  public static class PianoStaff {
    public final int first;
    public final int last;
    public final InstrumentName name;

    /** A diana_music GroupSign, which is in front of its staves */
    public final String sign;

    /** Whether its staves are only left out together, as those of a GrandStaff are not */
    public final boolean staysTogether;

    /** Those that its \with gives, see GroupDistance.java */
    public final Map<String, Integer> distances;

    private PianoStaff(
        int first,
        int last,
        InstrumentName name,
        String sign,
        boolean staysTogether,
        Map<String, Integer> distances) {
      this.distances = distances;
      this.first = first;
      this.last = last;
      this.name = name;
      this.sign = sign;
      this.staysTogether = staysTogether;
    }

    public static final class Builder {
      private Optional<Integer> first = Optional.empty();
      private Optional<Integer> last = Optional.empty();
      private Optional<InstrumentName> name = Optional.empty();
      private Optional<String> sign = Optional.empty();
      private Optional<Boolean> staysTogether = Optional.empty();
      private Map<String, Integer> distances = new HashMap<String, Integer>();

      public Builder first(int first) {
        this.first = Optional.of(first);
        return this;
      }

      public Builder last(int last) {
        this.last = Optional.of(last);
        return this;
      }

      public Builder name(InstrumentName name) {
        this.name = Optional.of(name);
        return this;
      }

      public Builder sign(String sign) {
        this.sign = Optional.of(sign);
        return this;
      }

      public Builder staysTogether(boolean staysTogether) {
        this.staysTogether = Optional.of(staysTogether);
        return this;
      }

      public Builder distances(Map<String, Integer> distances) {
        this.distances = distances;
        return this;
      }

      public PianoStaff build() {
        if (!first.isPresent()
            || !last.isPresent()
            || !name.isPresent()
            || !sign.isPresent()
            || !staysTogether.isPresent()) {
          throw new IllegalStateException(
              "a PianoStaff needs its first, last, name, sign and staysTogether");
        }
        return new PianoStaff(
            first.get(), last.get(), name.get(), sign.get(), staysTogether.get(), distances);
      }
    }
  }

  /** \new StaffGroup << ... >> or \new ChoirStaff << ... >>, with its staves as in PianoStaff */
  public static class StaffGroup {
    public final int first;
    public final int last;
    public final InstrumentName name;

    /** A diana_music GroupSign, which is in front of its staves */
    public final String sign;

    /** Whether its barlines go from staff to staff, which those of a ChoirStaff do not */
    public final boolean joinsBarlines;

    /** Those that its \with gives, see GroupDistance.java */
    public final Map<String, Integer> distances;

    private StaffGroup(
        int first,
        int last,
        InstrumentName name,
        String sign,
        boolean joinsBarlines,
        Map<String, Integer> distances) {
      this.distances = distances;
      this.first = first;
      this.last = last;
      this.name = name;
      this.sign = sign;
      this.joinsBarlines = joinsBarlines;
    }

    public static final class Builder {
      private Optional<Integer> first = Optional.empty();
      private Optional<Integer> last = Optional.empty();
      private Optional<InstrumentName> name = Optional.empty();
      private Optional<String> sign = Optional.empty();
      private Optional<Boolean> joinsBarlines = Optional.empty();
      private Map<String, Integer> distances = new HashMap<String, Integer>();

      public Builder first(int first) {
        this.first = Optional.of(first);
        return this;
      }

      public Builder last(int last) {
        this.last = Optional.of(last);
        return this;
      }

      public Builder name(InstrumentName name) {
        this.name = Optional.of(name);
        return this;
      }

      public Builder sign(String sign) {
        this.sign = Optional.of(sign);
        return this;
      }

      public Builder joinsBarlines(boolean joinsBarlines) {
        this.joinsBarlines = Optional.of(joinsBarlines);
        return this;
      }

      public Builder distances(Map<String, Integer> distances) {
        this.distances = distances;
        return this;
      }

      public StaffGroup build() {
        if (!first.isPresent()
            || !last.isPresent()
            || !name.isPresent()
            || !sign.isPresent()
            || !joinsBarlines.isPresent()) {
          throw new IllegalStateException(
              "a StaffGroup needs its first, last, name, sign and joinsBarlines");
        }
        return new StaffGroup(
            first.get(), last.get(), name.get(), sign.get(), joinsBarlines.get(), distances);
      }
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
    public final List<FigureLine> figureLines;
    public final List<StaffDistance> staffDistances;
    public final List<LyricsPlace> lyricsPlaces;
    public final NoteSpacing spacing;

    public Score(
        String name,
        Header header,
        List<Staff> staves,
        List<PianoStaff> pianos,
        List<StaffGroup> groups,
        List<ChordLine> chordLines,
        List<FigureLine> figureLines,
        List<StaffDistance> staffDistances,
        List<LyricsPlace> lyricsPlaces,
        NoteSpacing spacing) {
      this.name = name;
      this.header = header;
      this.staves = staves;
      this.pianos = pianos;
      this.groups = groups;
      this.chordLines = chordLines;
      this.figureLines = figureLines;
      this.staffDistances = staffDistances;
      this.lyricsPlaces = lyricsPlaces;
      this.spacing = spacing;
    }
  }

  /** How far under a staff the next one is, where that is not as usual; see diana_music */
  public static class StaffDistance {
    public final int staff;
    public final boolean isAfterGroup;
    public final int middles;
    public final int clearance;

    StaffDistance(int staff, boolean isAfterGroup, int middles, int clearance) {
      this.staff = staff;
      this.isAfterGroup = isAfterGroup;
      this.middles = middles;
      this.clearance = clearance;
    }
  }

  /** A line of lyrics that is not at the staff over it, see diana_music */
  public static class LyricsPlace {
    public final int staff;
    public final int verse;

    /** A diana_music LyricsSide */
    public final String side;

    LyricsPlace(int staff, int verse, String side) {
      this.staff = staff;
      this.verse = verse;
      this.side = side;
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

    /** A diana_music Accidental such as Flat, if any */
    public final Optional<String> accidental;

    /** The number of the step after the accidental, if any */
    public final Optional<String> number;

    /** A diana_music ChordSign such as Diminished instead of all that, if any */
    public final Optional<String> sign;

    private RaisedStep(
        String before,
        Optional<String> accidental,
        Optional<String> number,
        Optional<String> sign) {
      this.before = before;
      this.accidental = accidental;
      this.number = number;
      this.sign = sign;
    }

    static final class Builder {
      private Optional<String> before = Optional.empty();
      private Optional<String> accidental = Optional.empty();
      private Optional<String> number = Optional.empty();
      private Optional<String> sign = Optional.empty();

      Builder before(String before) {
        this.before = Optional.of(before);
        return this;
      }

      Builder accidental(Optional<String> accidental) {
        this.accidental = accidental;
        return this;
      }

      Builder number(Optional<String> number) {
        this.number = number;
        return this;
      }

      Builder sign(Optional<String> sign) {
        this.sign = sign;
        return this;
      }

      RaisedStep build() {
        if (!before.isPresent()) {
          throw new IllegalStateException("a RaisedStep needs its before");
        }
        return new RaisedStep(before.get(), accidental, number, sign);
      }
    }

    static RaisedStep words(String words) {
      return new RaisedStep.Builder().before(words).build();
    }

    static RaisedStep sign(String sign) {
      return new RaisedStep.Builder().before("").sign(Optional.of(sign)).build();
    }
  }

  /** How a chord is named, such as Dm7 or C/E; one without a root is N.C., for no chord */
  public static class ChordName {
    /** D or Re, for example, and a diana_music Accidental such as Natural; empty for N.C. */
    public final Optional<String> root;

    public final Optional<String> accidental;

    public String quality = "";

    /** Smaller and higher after that, such as 7 and sus4 */
    public final List<RaisedStep> raised = new ArrayList<RaisedStep>();

    /** The note in the bass after a / and its accidental, if any */
    public Optional<String> bass = Optional.empty();

    public Optional<String> bassAccidental = Optional.empty();

    /** How many steps of size larger it is than usual, in hundredths */
    public long size = 0;

    private ChordName(Optional<String> root, Optional<String> accidental) {
      this.root = root;
      this.accidental = accidental;
    }

    static final class Builder {
      private Optional<String> root = Optional.empty();
      private Optional<String> accidental = Optional.empty();

      Builder root(Optional<String> root) {
        this.root = root;
        return this;
      }

      Builder accidental(Optional<String> accidental) {
        this.accidental = accidental;
        return this;
      }

      ChordName build() {
        return new ChordName(root, accidental);
      }
    }
  }
}
