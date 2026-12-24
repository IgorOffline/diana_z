package luna;

import java.util.HashMap;
import java.util.List;
import java.util.Map;

/** Music as Luna understands it, already checked: what MusicReader reads and RustMusic writes */
public final class Music {

  private Music() {}

  /** Each written duration and the diana_music Duration it is */
  static final Map<String, String> DURATIONS = new HashMap<String, String>();

  /** Lengths in 64th notes, so a double-dotted sixteenth (4 + 2 + 1) is still a whole number */
  static final Map<String, Integer> TICKS = new HashMap<String, Integer>();

  static {
    DURATIONS.put("1", "Whole");
    DURATIONS.put("2", "Half");
    DURATIONS.put("4", "Quarter");
    DURATIONS.put("8", "Eighth");
    DURATIONS.put("16", "Sixteenth");

    TICKS.put("Whole", 64);
    TICKS.put("Half", 32);
    TICKS.put("Quarter", 16);
    TICKS.put("Eighth", 8);
    TICKS.put("Sixteenth", 4);
  }

  /** A pitch in absolute octaves: F#3 is letter F, sharp, octave 3 */
  public static class Pitch {
    public final String letter;
    public final boolean sharp;
    public final int octave;

    public Pitch(String letter, boolean sharp, int octave) {
      this.letter = letter;
      this.sharp = sharp;
      this.octave = octave;
    }

    boolean isSame(Pitch other) {
      return letter.equals(other.letter) && sharp == other.sharp && octave == other.octave;
    }

    /** D3, F#3: as error messages show it */
    @Override
    public String toString() {
      return letter + (sharp ? "#" : "") + octave;
    }
  }

  /** A note value with its dots */
  public static class Length {
    /** A diana_music Duration such as Quarter */
    public final String duration;

    public final int dots;

    public Length(String duration, int dots) {
      this.duration = duration;
      this.dots = dots;
    }

    /** Each dot adds half of what was added before it */
    int ticks() {
      int added = TICKS.get(duration);
      int ticks = added;
      for (int dot = 1; dot <= dots; dot++) {
        added = added / 2;
        ticks += added;
      }
      return ticks;
    }
  }

  /** A note or a rest, with its length */
  public abstract static class Event {
    public final Length length;

    Event(Length length) {
      this.length = length;
    }
  }

  public static class Note extends Event {
    public final Pitch pitch;

    /** Held on into the next note, which has the same pitch */
    public final boolean tied;

    public Note(Pitch pitch, Length length, boolean tied) {
      super(length);
      this.pitch = pitch;
      this.tied = tied;
    }
  }

  public static class Rest extends Event {
    public Rest(Length length) {
      super(length);
    }
  }

  /** \key d \major */
  public static class Key {
    public final String letter;
    public final boolean sharp;

    /** Major or Minor */
    public final String mode;

    public Key(String letter, boolean sharp, String mode) {
      this.letter = letter;
      this.sharp = sharp;
      this.mode = mode;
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
    public final List<Event> events;

    public Staff(String clef, Key key, Time time, List<Event> events) {
      this.clef = clef;
      this.key = key;
      this.time = time;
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
