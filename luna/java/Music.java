package luna;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/** Music as Luna understands it, already checked: what MusicReader reads and RustMusic writes */
public final class Music {

  private Music() {}

  /** Each written duration and the diana_music Duration it is */
  static final Map<String, String> DURATIONS = new HashMap<String, String>();

  /**
   * Lengths in twelfths of a 64th note, so that a double-dotted 64th (12 + 6 + 3) and the notes of
   * triplets are whole numbers
   */
  static final Map<String, Integer> TICKS = new HashMap<String, Integer>();

  /** Each ending of a note name and the diana_music Accidental it is */
  static final Map<String, String> ACCIDENTALS = new HashMap<String, String>();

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

    DURATIONS.put("1", "Whole");
    DURATIONS.put("2", "Half");
    DURATIONS.put("4", "Quarter");
    DURATIONS.put("8", "Eighth");
    DURATIONS.put("16", "Sixteenth");
    DURATIONS.put("32", "ThirtySecond");
    DURATIONS.put("64", "SixtyFourth");

    TICKS.put("Whole", 768);
    TICKS.put("Half", 384);
    TICKS.put("Quarter", 192);
    TICKS.put("Eighth", 96);
    TICKS.put("Sixteenth", 48);
    TICKS.put("ThirtySecond", 24);
    TICKS.put("SixtyFourth", 12);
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

  /** A note value with its dots */
  public static class Length {
    /** A diana_music Duration such as Quarter */
    public final String duration;

    public final int dots;

    /** Three such lengths last as long as two plain ones */
    public final boolean isInTriplet;

    /** The triplet ends with this one */
    public final boolean isLastInTriplet;

    public Length(String duration, int dots) {
      this(duration, dots, false, false);
    }

    private Length(String duration, int dots, boolean isInTriplet, boolean isLastInTriplet) {
      this.duration = duration;
      this.dots = dots;
      this.isInTriplet = isInTriplet;
      this.isLastInTriplet = isLastInTriplet;
    }

    Length inTriplet(boolean isLast) {
      return new Length(duration, dots, true, isLast);
    }

    /** How long it sounds */
    int ticks() {
      return isInTriplet ? writtenTicks() * 2 / 3 : writtenTicks();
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

  /** \tempo 4. = 60: how many of its beats there are in a minute */
  public static class Tempo {
    public final Length beat;
    public final int perMinute;

    public Tempo(Length beat, int perMinute) {
      this.beat = beat;
      this.perMinute = perMinute;
    }

    boolean isSame(Tempo other) {
      return beat.ticks() == other.beat.ticks() && perMinute == other.perMinute;
    }
  }

  /** A note or a rest, with its length and marks */
  public abstract static class Event {
    public final Length length;

    /** Those of a rest are only a fermata, a dynamic and hairpins, for what follows it */
    public final Marks marks;

    public final Changes changes;

    Event(Length length, Marks marks, Changes changes) {
      this.length = length;
      this.marks = marks;
      this.changes = changes;
    }

    /** The same note or rest with another length */
    abstract Event withLength(Length other);

    /** The same note or rest with these changes */
    abstract Event withChanges(Changes other);
  }

  /**
   * What starts at a note or rest and holds from there on, null for what stays as before; and the
   * repeat signs around it
   */
  public static class Changes {
    public Tempo tempo;
    public Key key;

    /** A diana_music Clef such as Bass */
    public String clef;

    /** For every staff of the score */
    public Time time;

    /** Has a repeat sign before it, which a later repeat sign goes back to */
    public boolean startsRepeat;

    /** With a repeat sign after it, how many times the repeat is played in all; 0 without one */
    public int passes;

    /** The ending of a repeat that starts here, or null */
    public Ending ending;

    /** Whether an ending of a repeat ends after it */
    public boolean endsEnding;
  }

  /** An ending of a repeat, for the passes from first to last, counted from 1 */
  public static class Ending {
    public final int first;
    public final int last;

    /** How many passes the whole repeat has */
    public final int passes;

    Ending(int first, int last, int passes) {
      this.first = first;
      this.last = last;
      this.passes = passes;
    }
  }

  /** What is written after a note or rest */
  public static class Marks {
    /** Held on into the next note, as far as that one has the same pitches */
    public boolean isTied;

    public boolean startsSlur;

    /** The slur before it ends here; it may start the next one too */
    public boolean endsSlur;

    /** How loud it is from here on, a diana_music Dynamic such as Mf, or null */
    public String dynamic;

    /** What starts here, a diana_music Hairpin such as Crescendo, or null */
    public String hairpin;

    /** Has a \!, which ends the hairpin before it */
    public boolean endsHairpin;

    public boolean hasFermata;

    /** Each a diana_music Articulation such as Staccato, in the order they are written */
    public final List<String> articulations = new ArrayList<String>();
  }

  /** A note, or a chord when it has more than one pitch */
  public static class Note extends Event {
    public final List<Pitch> pitches;

    public Note(List<Pitch> pitches, Length length, Marks marks) {
      this(pitches, length, marks, new Changes());
    }

    private Note(List<Pitch> pitches, Length length, Marks marks, Changes changes) {
      super(length, marks, changes);
      this.pitches = pitches;
    }

    @Override
    Event withLength(Length other) {
      return new Note(pitches, other, marks, changes);
    }

    @Override
    Event withChanges(Changes other) {
      return new Note(pitches, length, marks, other);
    }
  }

  public static class Rest extends Event {
    public Rest(Length length, Marks marks) {
      this(length, marks, new Changes());
    }

    private Rest(Length length, Marks marks, Changes changes) {
      super(length, marks, changes);
    }

    @Override
    Event withLength(Length other) {
      return new Rest(other, marks, changes);
    }

    @Override
    Event withChanges(Changes other) {
      return new Rest(length, marks, other);
    }
  }

  /** \key d \major */
  public static class Key {
    public final String letter;

    /** A diana_music Accidental such as Flat */
    public final String accidental;

    /** Major or Minor */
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

  /** \new Staff { ... } */
  public static class Staff {
    /** A diana_music Clef such as Bass */
    public final String clef;

    public final Key key;
    public final Time time;

    /** How long the music before the first barline is, or null when there is none */
    public final Length pickup;

    public final List<Event> events;

    public Staff(String clef, Key key, Time time, Length pickup, List<Event> events) {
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

  /** score name << \new Staff { ... } ... >> */
  public static class Score {
    public final String name;
    public final List<Staff> staves;

    public Score(String name, List<Staff> staves) {
      this.name = name;
      this.staves = staves;
    }
  }
}
