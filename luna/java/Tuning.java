package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/** The strings of a \new TabStaff: string 1 is the highest one of a guitar */
final class Tuning {
  static final String EXAMPLE = "\\stringTuning <c g d' a'>";

  static final int MOST_STRINGS = 12;

  static final String DEFAULT = "guitar-tuning";

  /** Each from its last string to its first one; e2 is the lowest string of a guitar */
  private static final Map<String, String> TUNINGS = new HashMap<String, String>();

  static {
    TUNINGS.put("guitar-tuning", "e2 a2 d3 g3 b3 e4");
    TUNINGS.put("guitar-seven-string-tuning", "b1 e2 a2 d3 g3 b3 e4");
    TUNINGS.put("guitar-drop-d-tuning", "d2 a2 d3 g3 b3 e4");
    TUNINGS.put("guitar-drop-c-tuning", "c2 g2 c3 f3 a3 d4");
    TUNINGS.put("guitar-open-g-tuning", "d2 g2 d3 g3 b3 d4");
    TUNINGS.put("guitar-open-d-tuning", "d2 a2 d3 f#3 a3 d4");
    TUNINGS.put("guitar-dadgad-tuning", "d2 a2 d3 g3 a3 d4");
    TUNINGS.put("guitar-lute-tuning", "e2 a2 d3 f#3 b3 e4");
    TUNINGS.put("guitar-asus4-tuning", "e2 a2 d3 e3 a3 e4");
    TUNINGS.put("bass-tuning", "e1 a1 d2 g2");
    TUNINGS.put("bass-four-string-tuning", "e1 a1 d2 g2");
    TUNINGS.put("bass-drop-d-tuning", "d1 a1 d2 g2");
    TUNINGS.put("bass-five-string-tuning", "b0 e1 a1 d2 g2");
    TUNINGS.put("bass-six-string-tuning", "b0 e1 a1 d2 g2 c3");
    TUNINGS.put("mandolin-tuning", "g3 d4 a4 e5");
    TUNINGS.put("banjo-open-g-tuning", "g4 d3 g3 b3 d4");
    TUNINGS.put("banjo-c-tuning", "g4 c3 g3 b3 d4");
    TUNINGS.put("banjo-modal-tuning", "g4 d3 g3 c4 d4");
    TUNINGS.put("banjo-open-d-tuning", "a4 d3 f#3 a3 d4");
    TUNINGS.put("banjo-open-dm-tuning", "a4 d3 f3 a3 d4");
    TUNINGS.put("banjo-double-c-tuning", "g4 c3 g3 c4 d4");
    TUNINGS.put("banjo-double-d-tuning", "a4 d3 g3 d4 e4");
    TUNINGS.put("ukulele-tuning", "g4 c4 e4 a4");
    TUNINGS.put("ukulele-d-tuning", "a4 d4 f#4 b4");
    TUNINGS.put("tenor-ukulele-tuning", "g3 c4 e4 a4");
    TUNINGS.put("baritone-ukulele-tuning", "d3 g3 b3 e4");
    TUNINGS.put("violin-tuning", "g3 d4 a4 e5");
    TUNINGS.put("viola-tuning", "c3 g3 d4 a4");
    TUNINGS.put("cello-tuning", "c2 g2 d3 a3");
    TUNINGS.put("double-bass-tuning", "e1 a1 d2 g2");
  }

  /** From string 1 on */
  final List<Pitch> strings;

  private Tuning(List<Pitch> strings) {
    this.strings = strings;
  }

  /** bass-tuning -> its four strings; empty for a name that is none of these */
  static Optional<Tuning> of(String name) {
    if (!TUNINGS.containsKey(name)) {
      return Optional.empty();
    }
    List<Pitch> strings = new ArrayList<Pitch>();
    for (String string : TUNINGS.get(name).split(" ")) {
      strings.add(
          new Pitch.Builder()
              .letter(string.substring(0, 1).toUpperCase())
              .accidental(string.contains("#") ? "Sharp" : "Natural")
              .octave(Integer.parseInt(string.substring(string.length() - 1)))
              .build());
    }
    Collections.reverse(strings);
    return Optional.of(new Tuning(strings));
  }

  /**
   * \stringTuning <c g d' a'> -> a string for each note, from the lowest string on. They are as
   * high as written, also inside a \transpose or \relative
   */
  static Tuning own(String text, Token at) {
    if (!text.endsWith(">")) {
      throw onlyNotes(at);
    }
    String notes = text.substring(text.indexOf('<') + 1, text.length() - 1).trim();
    List<Pitch> strings = new ArrayList<Pitch>();
    for (String note : notes.split("\\s+")) {
      strings.add(string(note, at));
    }
    if (strings.size() > MOST_STRINGS) {
      throw CompileError.at(at, "an instrument has " + MOST_STRINGS + " strings at most here");
    }
    Collections.reverse(strings);
    return new Tuning(strings);
  }

  static CompileError onlyNotes(Token at) {
    return CompileError.at(
        at, "a \\stringTuning has only the note of each string, as in " + EXAMPLE);
  }

  /** d' -> D4 */
  private static Pitch string(String note, Token at) {
    String name = note.replaceAll("[',]+$", "");
    String octaves = note.substring(name.length());
    boolean isMixed = octaves.contains("'") && octaves.contains(",");
    if (!name.matches("[a-z]+") || isMixed) {
      throw CompileError.at(
          at,
          "'"
              + note
              + "' is not the note of a string: a \\stringTuning has only notes, with a space"
              + " between them, as in "
              + EXAMPLE);
    }
    String[] found = NoteName.find(name, at);
    int octave = 3 + (octaves.contains(",") ? -octaves.length() : octaves.length());
    Pitch pitch = new Pitch.Builder().letter(found[0]).accidental(found[1]).octave(octave).build();
    if (pitch.quarterTones() % 2 != 0) {
      throw CompileError.at(at, "a string cannot have a quarter tone here, as " + note + " does");
    }
    return pitch;
  }

  /** #banjo-c-tuning, #cello-tuning and so on, for an error */
  static String names() {
    List<String> names = new ArrayList<String>();
    for (String name : TUNINGS.keySet()) {
      names.add("#" + name);
    }
    Collections.sort(names);
    return String.join(", ", names);
  }

  /** Whether it is the same, also by another name */
  boolean hasStringsOf(Tuning other) {
    return strings.toString().equals(other.strings.toString());
  }

  int stringCount() {
    return strings.size();
  }

  /** What this string sounds like without a finger on it */
  Pitch open(int string) {
    return strings.get(string - 1);
  }

  /** How many frets this note is above the open string: below 0 it is too low for it */
  int fret(int string, Pitch pitch) {
    return (pitch.quarterTones() - open(string).quarterTones()) / 2;
  }
}
