package luna;

import compiler.RustName;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Set;
import luna.Music.Block;
import luna.Music.Changes;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.Key;
import luna.Music.Length;
import luna.Music.Marks;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Score;
import luna.Music.Staff;
import luna.Music.Tempo;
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

  /** The whole function of a music block, as lines of Rust */
  public List<String> function(Block block) {
    List<String> lines = new ArrayList<String>();
    lines.add("pub fn " + RustName.of(block.name) + "() -> Vec<Event> {");
    lines.addAll(eventVec("    ", "", block.events));
    lines.add("}");
    return lines;
  }

  /** The whole function of a score, as lines of Rust */
  public List<String> function(Score score) {
    imports.add("Score");
    List<String> lines = new ArrayList<String>();
    lines.add("pub fn " + RustName.of(score.name) + "() -> Score {");
    lines.add("    Score {");
    lines.add("        staves: vec![");
    for (Staff staff : score.staves) {
      lines.addAll(staff(staff, "            "));
    }
    lines.add("        ],");
    lines.add("    }");
    lines.add("}");
    return lines;
  }

  /** Staff { clef, key, time, pickup, events } */
  private List<String> staff(Staff staff, String indent) {
    imports.addAll(
        Arrays.asList("Accidental", "Staff", "Clef", "Key", "Letter", "Mode", "Time", "Duration"));
    List<String> lines = new ArrayList<String>();
    lines.add(indent + "Staff {");
    lines.add(indent + "    clef: Clef::" + staff.clef + ",");
    lines.add(indent + "    key: " + key(staff.key) + ",");
    lines.add(indent + "    time: " + time(staff.time) + ",");
    String pickup = staff.pickup == null ? "None" : "Some(" + length(staff.pickup) + ")";
    lines.add(indent + "    pickup: " + pickup + ",");
    lines.addAll(eventVec(indent + "    ", "events: ", staff.events));
    lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
    lines.add(indent + "},");
    return lines;
  }

  /** vec![...] of the events */
  private List<String> eventVec(String indent, String field, List<Event> events) {
    imports.add("Event");
    List<String> lines = new ArrayList<String>();
    lines.add(indent + field + "vec![");
    for (Event event : events) {
      lines.add(indent + "    " + event(event) + ",");
    }
    lines.add(indent + "]");
    return lines;
  }

  /**
   * Event::note(Pitch::new(Letter::F, Accidental::Sharp, 4), Length::new(Duration::Quarter, 1)), or
   * a rest; Event::chord(vec![Pitch::new(...), ...], Length::new(...)) for more than one pitch;
   * then its changes and marks
   */
  private String event(Event event) {
    if (!(event instanceof Note)) {
      return "Event::rest("
          + length(event.length)
          + ")"
          + changes(event.changes)
          + marks(event.marks);
    }
    Note note = (Note) event;
    List<String> pitches = new ArrayList<String>();
    for (Pitch pitch : note.pitches) {
      pitches.add(pitch(pitch));
    }
    String all = String.join(", ", pitches);
    boolean isChord = pitches.size() > 1;
    return (isChord ? "Event::chord(vec![" + all + "]" : "Event::note(" + all)
        + ", "
        + length(note.length)
        + ")"
        + changes(event.changes)
        + marks(event.marks);
  }

  /**
   * .with_tempo(Tempo::new(Length::new(Duration::Quarter, 0), 90)), .with_key(Key { ... }),
   * .with_clef(Clef::Bass), .with_time(Time { ... }), .repeat_start(), .repeat_end(2),
   * .ending_start(Ending { ... }) and .ending_end(), or nothing without them
   */
  private String changes(Changes changes) {
    String rust = "";
    if (changes.tempo != null) {
      Tempo tempo = changes.tempo;
      imports.add("Tempo");
      rust += ".with_tempo(Tempo::new(" + length(tempo.beat) + ", " + tempo.perMinute + "))";
    }
    if (changes.key != null) {
      imports.addAll(Arrays.asList("Accidental", "Key", "Letter", "Mode"));
      rust += ".with_key(" + key(changes.key) + ")";
    }
    if (changes.clef != null) {
      imports.add("Clef");
      rust += ".with_clef(Clef::" + changes.clef + ")";
    }
    if (changes.time != null) {
      imports.addAll(Arrays.asList("Time", "Duration"));
      rust += ".with_time(" + time(changes.time) + ")";
    }
    rust += changes.startsRepeat ? ".repeat_start()" : "";
    rust += changes.passes > 0 ? ".repeat_end(" + changes.passes + ")" : "";
    if (changes.ending != null) {
      Ending ending = changes.ending;
      imports.add("Ending");
      rust +=
          ".ending_start(Ending { first: "
              + ending.first
              + ", last: "
              + ending.last
              + ", passes: "
              + ending.passes
              + " })";
    }
    rust += changes.endsEnding ? ".ending_end()" : "";
    return rust;
  }

  /** .tied().with_dynamic(Dynamic::P) for ~\p, and so on */
  private String marks(Marks marks) {
    String rust = marks.isTied ? ".tied()" : "";
    rust += marks.endsSlur ? ".slur_end()" : "";
    rust += marks.startsSlur ? ".slur_start()" : "";
    rust += marks.endsHairpin ? ".hairpin_end()" : "";
    if (marks.dynamic != null) {
      imports.add("Dynamic");
      rust += ".with_dynamic(Dynamic::" + marks.dynamic + ")";
    }
    if (marks.hairpin != null) {
      imports.add("Hairpin");
      rust += ".hairpin_start(Hairpin::" + marks.hairpin + ")";
    }
    rust += marks.hasFermata ? ".with_fermata()" : "";
    for (String articulation : marks.articulations) {
      imports.add("Articulation");
      rust += ".articulated(Articulation::" + articulation + ")";
    }
    return rust;
  }

  private String pitch(Pitch pitch) {
    imports.addAll(Arrays.asList("Accidental", "Letter", "Pitch"));
    return "Pitch::new(Letter::"
        + pitch.letter
        + ", Accidental::"
        + pitch.accidental
        + ", "
        + pitch.octave
        + ")";
  }

  /**
   * Length::new(Duration::Eighth, 0), with .in_triplet() or .ends_triplet() after it in a triplet
   */
  private String length(Length length) {
    imports.addAll(Arrays.asList("Length", "Duration"));
    String plain = "Length::new(Duration::" + length.duration + ", " + length.dots + ")";
    if (length.isLastInTriplet) {
      return plain + ".ends_triplet()";
    }
    return length.isInTriplet ? plain + ".in_triplet()" : plain;
  }

  private static String key(Key key) {
    return "Key { letter: Letter::"
        + key.letter
        + ", accidental: Accidental::"
        + key.accidental
        + ", mode: Mode::"
        + key.mode
        + " }";
  }

  private static String time(Time time) {
    return "Time { beats: " + time.beats + ", beat: Duration::" + time.beatDuration() + " }";
  }
}
