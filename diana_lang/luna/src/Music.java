package luna;

import java.util.List;
import java.util.Map;

/** Music as Luna understands it, already checked: what MusicReader reads and RustMusic writes */
public final class Music {

  private Music() {}

  /** Each written duration and the diana_music Duration it is */
  static final Map<String, String> DURATIONS =
      Map.of("1", "Whole", "2", "Half", "4", "Quarter", "8", "Eighth", "16", "Sixteenth");

  /** Lengths in 64th notes, so a double-dotted sixteenth (4 + 2 + 1) is still a whole number */
  static final Map<String, Integer> TICKS =
      Map.of("Whole", 64, "Half", 32, "Quarter", 16, "Eighth", 8, "Sixteenth", 4);

  /** A pitch in absolute octaves: F#3 is letter F, sharp, octave 3 */
  public record Pitch(String letter, boolean sharp, int octave) {
    /** D3, F#3: as error messages show it */
    @Override
    public String toString() {
      return letter + (sharp ? "#" : "") + octave;
    }
  }

  /** A note value with its dots; duration is a diana_music Duration such as Quarter */
  public record Length(String duration, int dots) {
    int ticks() {
      int base = TICKS.get(duration);
      int ticks = base;
      for (int dot = 1; dot <= dots; dot++) {
        ticks += base >> dot;
      }
      return ticks;
    }
  }

  /** A note or a rest, in playing order */
  public sealed interface Event permits Note, Rest {
    Length length();
  }

  /** tied: held on into the next note, which has the same pitch */
  public record Note(Pitch pitch, Length length, boolean tied) implements Event {}

  public record Rest(Length length) implements Event {}

  /** \key d \major: mode is Major or Minor */
  public record Key(String letter, boolean sharp, String mode) {}

  /** \time 7/4: seven beats a bar, each a quarter note (written as beat: 4) */
  public record Time(int beats, String beat) {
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

  /** \new Staff { ... }: clef is a diana_music Clef such as Bass */
  public record Staff(String clef, Key key, Time time, List<Event> events) {}

  /** music name { ... } */
  public record Block(String name, List<Event> events) {}

  /** score name << \new Staff { ... } ... >> */
  public record Score(String name, List<Staff> staves) {}
}
