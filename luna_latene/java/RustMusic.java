package luna;

import compiler.RustNames;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;
import luna.Music.Block;
import luna.Music.Event;
import luna.Music.Key;
import luna.Music.Length;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.Score;
import luna.Music.Staff;
import luna.Music.Time;

/**
 * Writes checked music as Rust functions, without any checks of its own: music d_major_scale { d4 e
 * fis } -> pub fn d_major_scale() -> Vec<Event> { vec![...] }, and score practice << ... >> -> pub
 * fn practice() -> Score
 */
public class RustMusic {

  /** diana_music names the emitted code uses, for the `use diana_music::{...}` line */
  private final Set<String> imports;

  public RustMusic(Set<String> imports) {
    this.imports = imports;
  }

  /** The whole function of a music block, one line per entry */
  public List<String> function(Block block) {
    List<String> lines = new ArrayList<>();
    lines.add("pub fn " + RustNames.of(block.name()) + "() -> Vec<Event> {");
    lines.addAll(eventVec("    ", "", block.events()));
    lines.add("}");
    return lines;
  }

  /** The whole function of a score, one line per entry */
  public List<String> function(Score score) {
    imports.add("Score");
    List<String> lines = new ArrayList<>();
    lines.add("pub fn " + RustNames.of(score.name()) + "() -> Score {");
    lines.add("    Score {");
    lines.add("        staves: vec![");
    for (Staff staff : score.staves()) {
      lines.addAll(staff(staff, "            "));
    }
    lines.add("        ],");
    lines.add("    }");
    lines.add("}");
    return lines;
  }

  /** Staff { clef, key, time, events } */
  private List<String> staff(Staff staff, String indent) {
    imports.addAll(List.of("Staff", "Clef", "Key", "Letter", "Mode", "Time", "Duration"));
    List<String> lines = new ArrayList<>();
    lines.add(indent + "Staff {");
    lines.add(indent + "    clef: Clef::" + staff.clef() + ",");
    lines.add(indent + "    key: " + key(staff.key()) + ",");
    lines.add(indent + "    time: " + time(staff.time()) + ",");
    lines.addAll(eventVec(indent + "    ", "events: ", staff.events()));
    lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
    lines.add(indent + "},");
    return lines;
  }

  /** vec![...] of the events */
  private List<String> eventVec(String indent, String field, List<Event> events) {
    imports.add("Event");
    List<String> lines = new ArrayList<>();
    lines.add(indent + field + "vec![");
    for (Event event : events) {
      lines.add(indent + "    " + event(event) + ",");
    }
    lines.add(indent + "]");
    return lines;
  }

  /** Event::Note(Pitch::sharp(Letter::F, 4), Length::new(Duration::Quarter, 1)), or a rest */
  private String event(Event event) {
    return switch (event) {
      case Note note ->
          (note.tied() ? "Event::TiedNote(" : "Event::Note(")
              + pitch(note.pitch())
              + ", "
              + length(note.length())
              + ")";
      case Rest rest -> "Event::Rest(" + length(rest.length()) + ")";
    };
  }

  private String pitch(Pitch pitch) {
    imports.addAll(List.of("Letter", "Pitch"));
    return "Pitch::"
        + (pitch.sharp() ? "sharp" : "natural")
        + "(Letter::"
        + pitch.letter()
        + ", "
        + pitch.octave()
        + ")";
  }

  private String length(Length length) {
    imports.addAll(List.of("Length", "Duration"));
    return "Length::new(Duration::" + length.duration() + ", " + length.dots() + ")";
  }

  private static String key(Key key) {
    return "Key { letter: Letter::"
        + key.letter()
        + ", sharp: "
        + key.sharp()
        + ", mode: Mode::"
        + key.mode()
        + " }";
  }

  private static String time(Time time) {
    return "Time { beats: " + time.beats() + ", beat: Duration::" + time.beatDuration() + " }";
  }
}
