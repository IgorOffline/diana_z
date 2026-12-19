import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/**
 * Emits Rust functions from music: music d_major_scale { d4 e fis } -> pub fn d_major_scale() ->
 * Vec<Event> { vec![Event::Note(Pitch::natural(Letter::D, 3), Duration::Quarter), ...] }, and score
 * practice << \new Staff { ... } >> -> pub fn practice() -> Score
 *
 * <p>Octaves are absolute: d is D3, d' is D4 and d, is D2
 *
 * <p>\repeat unfold 12 { ... } writes its events out 12 times
 *
 * <p>A bar check | must fall at the start of a bar of the staff's \time, 4/4 when none is given
 *
 * <p>d4. and d4.. are dotted, d2~ d4 is tied (the same pitch must follow), and \relative { ... }
 * puts each note in the octave nearest the note before it
 */
public class MusicVisitor {

  private static final int OCTAVE_WITHOUT_MARKS = 3;
  private static final int MAX_PASSES = 9999;
  private static final int MAX_BEATS = 64;
  private static final int MAX_DOTS = 2;
  private static final String LETTERS = "cdefgab";

  /**
   * \relative without a start pitch starts from f (F3),
   * so its first note means what it does in absolute octaves
   */
  private static final int RELATIVE_DEFAULT_START = OCTAVE_WITHOUT_MARKS * 7 + LETTERS.indexOf('f');

  private static final Map<String, String> DURATIONS =
      Map.of("1", "Whole", "2", "Half", "4", "Quarter", "8", "Eighth", "16", "Sixteenth");

  /** Lengths in 64th notes, so a double-dotted sixteenth (4 + 2 + 1) is still a whole number */
  private static final Map<String, Integer> TICKS =
      Map.of("Whole", 64, "Half", 32, "Quarter", 16, "Eighth", 8, "Sixteenth", 4);

  private static final int TICKS_PER_SIXTEENTH = 4;

  /** Defaults for a staff that does not say otherwise */
  private static final String DEFAULT_CLEF = "Treble";
  private static final String DEFAULT_KEY = key("C", false, "Major");
  private static final TimeSignature DEFAULT_TIME = new TimeSignature(4, "4");

  /** \time 7/4: seven beats a bar, each a quarter note (written as duration: 4) */
  private record TimeSignature(int beats, String beat) {
    int barTicks() {
      return beats * beatTicks();
    }

    int beatTicks() {
      return TICKS.get(DURATIONS.get(beat));
    }

    String rust() {
      return "Time { beats: " + beats + ", beat: Duration::" + DURATIONS.get(beat) + " }";
    }

    @Override
    public String toString() {
      return beats + "/" + beat;
    }
  }

  /**
   * One written-out event, or a bar check (rust is null) to verify once the music is known;
   * pitch (like F#3) is set for notes, tie only when the note is tied to the next one
   */
  private record Item(String rust, int ticks, Token barCheck, String pitch, Token tie) {
    static Item barCheck(Token bar) {
      return new Item(null, 0, bar, null, null);
    }
  }

  /** diana_music names the emitted code uses, for the `use diana_music::{...}` line */
  private final Set<String> imports;

  /** A note or rest without a length repeats the previous one, dots included: a quarter at first */
  private String duration = "Quarter";

  private int dots = 0;

  /**
   * Inside \relative: the previous note as a diatonic step count (octave * 7 + letter), else null
   */
  private Integer previous = null;

  public MusicVisitor(Set<String> imports) {
    this.imports = imports;
  }

  /** The whole function of a music block, one line per entry */
  public List<String> function(DianaParser.MusicContext ctx) {
    List<String> lines = new ArrayList<>();
    lines.add("pub fn " + ctx.name.getText() + "() -> Vec<Event> {");
    lines.addAll(eventVec("    ", "", ctx.event(), DEFAULT_TIME));
    lines.add("}");
    return lines;
  }

  /** The whole function of a score, one line per entry */
  public List<String> function(DianaParser.ScoreContext ctx) {
    imports.add("Score");
    List<String> lines = new ArrayList<>();
    lines.add("pub fn " + ctx.name.getText() + "() -> Score {");
    lines.add("    Score {");
    lines.add("        staves: vec![");
    for (var staff : ctx.staff()) {
      lines.addAll(staff(staff, "            "));
    }
    lines.add("        ],");
    lines.add("    }");
    lines.add("}");
    return lines;
  }

  /** \new Staff { \clef bass \key d \major \time 7/4 d4 e } -> Staff { clef, key, time, events } */
  private List<String> staff(DianaParser.StaffContext ctx, String indent) {
    imports.add("Staff");
    imports.add("Clef");
    imports.add("Key");
    imports.add("Letter");
    imports.add("Mode");
    imports.add("Time");
    imports.add("Duration");
    duration = "Quarter";
    dots = 0;

    String clef = DEFAULT_CLEF;
    String key = DEFAULT_KEY;
    TimeSignature time = DEFAULT_TIME;
    Map<String, Integer> given = new HashMap<>();
    for (var setting : ctx.setting()) {
      String what = setting.start.getText();
      Integer first = given.putIfAbsent(what, setting.start.getLine());
      if (first != null) {
        throw CompileError.at(setting, what + " given twice in one staff, first on line " + first);
      }
      if (setting.clef() != null) {
        clef = clef(setting.clef());
      } else if (setting.keySignature() != null) {
        key = key(setting.keySignature());
      } else if (setting.timeSignature() != null) {
        time = time(setting.timeSignature());
      }
    }

    List<String> lines = new ArrayList<>();
    lines.add(indent + "Staff {");
    lines.add(indent + "    clef: Clef::" + clef + ",");
    lines.add(indent + "    key: " + key + ",");
    lines.add(indent + "    time: " + time.rust() + ",");
    lines.addAll(eventVec(indent + "    ", "events: ", ctx.event(), time));
    lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
    lines.add(indent + "},");
    return lines;
  }

  /** vec![...] of the events, with repeats written out and bar checks verified against time */
  private List<String> eventVec(
      String indent, String field, List<DianaParser.EventContext> events, TimeSignature time) {
    imports.add("Event");
    List<Item> items = items(events);
    checkBars(items, time);
    checkTies(items);
    List<String> lines = new ArrayList<>();
    lines.add(indent + field + "vec![");
    for (Item item : items) {
      if (item.rust() != null) {
        lines.add(indent + "    " + item.rust() + ",");
      }
    }
    lines.add(indent + "]");
    return lines;
  }

  /** Every event in playing order, with repeats written out */
  private List<Item> items(List<DianaParser.EventContext> events) {
    List<Item> items = new ArrayList<>();
    for (var event : events) {
      if (event.note() != null) {
        items.add(note(event.note()));
      } else if (event.rest() != null) {
        Length length = length(event.rest().length());
        items.add(new Item("Event::Rest(" + length.rust() + ")", length.ticks(), null, null, null));
      } else if (event.repeat() != null) {
        items.addAll(repeat(event.repeat()));
      } else if (event.relative() != null) {
        items.addAll(relative(event.relative()));
      } else if (event.barCheck() != null) {
        items.add(Item.barCheck(event.barCheck().BAR_CHECK().getSymbol()));
      }
    }
    return items;
  }

  /**
   * \repeat unfold 3 { d e } -> d e d e d e: the inner events are read once, so a duration carried
   * into them is the same in every pass
   */
  private List<Item> repeat(DianaParser.RepeatContext ctx) {
    String text = ctx.times.getText();
    int times = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (times < 1 || times > MAX_PASSES) {
      throw CompileError.at(
          ctx.times, "a repeat needs 1 to " + MAX_PASSES + " passes, not " + text);
    }
    List<Item> once = items(ctx.event());
    List<Item> all = new ArrayList<>();
    for (int pass = 0; pass < times; pass++) {
      all.addAll(once);
    }
    return all;
  }

  /** Every | must come where a bar of time starts */
  private static void checkBars(List<Item> items, TimeSignature time) {
    int bar = time.barTicks();
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      int intoBar = position % bar;
      if (item.barCheck() != null && intoBar != 0) {
        String where =
            intoBar % time.beatTicks() == 0
                ? intoBar / time.beatTicks() + "/" + time.beat()
                : intoBar % TICKS_PER_SIXTEENTH == 0
                    ? intoBar / TICKS_PER_SIXTEENTH + "/16"
                    : intoBar + "/64";
        throw CompileError.at(
            item.barCheck(),
            "bar check failed: this | comes " + where + " into a " + time + " bar");
      }
    }
  }

  /** A tied note must be followed by a note of the same pitch; bar checks may sit in between */
  private static void checkTies(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Token tie = items.get(i).tie();
      if (tie == null) {
        continue;
      }
      int next = i + 1;
      while (next < items.size() && items.get(next).barCheck() != null) {
        next++;
      }
      if (next == items.size()) {
        throw CompileError.at(tie, "this ~ ties to nothing: a note of the same pitch must follow");
      }
      Item after = items.get(next);
      if (after.pitch() == null) {
        throw CompileError.at(tie, "this ~ ties to a rest: a note of the same pitch must follow");
      }
      if (!after.pitch().equals(items.get(i).pitch())) {
        throw CompileError.at(
            tie,
            "this ~ ties "
                + items.get(i).pitch()
                + " to "
                + after.pitch()
                + ": a tie needs the same pitch on both sides");
      }
    }
  }

  /**
   * \relative c' { ... }: each note is put in the octave nearest the previous one (at most a fourth
   * away), then moved by its own ' and , marks; the start pitch is written in absolute octaves, f
   * (F3) when none is given
   */
  private List<Item> relative(DianaParser.RelativeContext ctx) {
    if (previous != null) {
      throw CompileError.at(ctx, "\\relative inside \\relative is not supported");
    }
    previous =
        ctx.start == null
            ? RELATIVE_DEFAULT_START
            : (OCTAVE_WITHOUT_MARKS + marks(ctx.octave())) * 7
                + LETTERS.indexOf(ctx.start.getText().charAt(0));
    List<Item> items = items(ctx.event());
    previous = null;
    return items;
  }

  /** d'' -> 2, d, -> -1 */
  private static int marks(List<DianaParser.OctaveContext> octave) {
    int marks = 0;
    for (var mark : octave) {
      marks += mark.OCTAVE_UP() != null ? 1 : -1;
    }
    return marks;
  }

  /** fis'4. -> Event::Note(Pitch::sharp(Letter::F, 4), Length::new(Duration::Quarter, 1)) */
  private Item note(DianaParser.NoteContext ctx) {
    Token name = ctx.NOTE_NAME().getSymbol();
    int step = LETTERS.indexOf(name.getText().charAt(0));
    int octave;
    if (previous == null) {
      octave = OCTAVE_WITHOUT_MARKS + marks(ctx.octave());
    } else {
      int up = Math.floorMod(step - previous, 7);
      int nearest = previous + (up <= 3 ? up : up - 7);
      previous = nearest + 7 * marks(ctx.octave());
      octave = Math.floorDiv(previous, 7);
    }

    imports.add("Letter");
    imports.add("Pitch");
    String pitch =
        "Pitch::"
            + (sharp(name) ? "sharp" : "natural")
            + "(Letter::"
            + letter(name)
            + ", "
            + octave
            + ")";
    Length length = length(ctx.length());
    Token tie = ctx.TIE() == null ? null : ctx.TIE().getSymbol();
    String shown = letter(name) + (sharp(name) ? "#" : "") + octave; // D3, F#3: for tie errors
    String event = tie == null ? "Event::Note(" : "Event::TiedNote(";
    return new Item(event + pitch + ", " + length.rust() + ")", length.ticks(), null, shown, tie);
  }

  /** A note value with its dots, as Rust and in 64th notes */
  private record Length(String rust, int ticks) {}

  /** 4. -> Length::new(Duration::Quarter, 1); a missing length repeats the previous one */
  private Length length(DianaParser.LengthContext given) {
    if (given != null) {
      String rust = DURATIONS.get(given.duration.getText());
      if (rust == null) {
        throw CompileError.at(
            given.duration,
            "duration " + given.duration.getText() + " is not supported: use 1, 2, 4, 8 or 16");
      }
      if (given.DOT().size() > MAX_DOTS) {
        throw CompileError.at(
            given.DOT(MAX_DOTS).getSymbol(), "at most " + MAX_DOTS + " dots, like d4..");
      }
      duration = rust;
      dots = given.DOT().size();
    }
    imports.add("Length");
    imports.add("Duration");
    int base = TICKS.get(duration);
    int ticks = base;
    for (int dot = 1; dot <= dots; dot++) {
      ticks += base >> dot;
    }
    return new Length("Length::new(Duration::" + duration + ", " + dots + ")", ticks);
  }

  /** \clef bass -> Bass */
  private static String clef(DianaParser.ClefContext ctx) {
    String name = ctx.CLEF_NAME().getText();
    return switch (name) {
      case "treble" -> "Treble";
      case "bass" -> "Bass";
      default ->
          throw CompileError.at(
              ctx.CLEF_NAME().getSymbol(),
              "'"
                  + name
                  + "': only treble and bass clefs for now, diana_music has no "
                  + name
                  + " clef yet");
    };
  }

  /** \key d \major -> Key { letter: Letter::D, sharp: false, mode: Mode::Major } */
  private static String key(DianaParser.KeySignatureContext ctx) {
    Token tonic = ctx.NOTE_NAME().getSymbol();
    return key(
        letter(tonic), sharp(tonic), ctx.scale.getType() == DianaLexer.MAJOR ? "Major" : "Minor");
  }

  private static String key(String letter, boolean sharp, String mode) {
    return "Key { letter: Letter::" + letter + ", sharp: " + sharp + ", mode: Mode::" + mode + " }";
  }

  /** \time 7/4 */
  private static TimeSignature time(DianaParser.TimeSignatureContext ctx) {
    String text = ctx.beats.getText();
    int beats = text.length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (beats < 1 || beats > MAX_BEATS) {
      throw CompileError.at(
          ctx.beats, "a time signature needs 1 to " + MAX_BEATS + " beats, not " + text);
    }
    if (!DURATIONS.containsKey(ctx.beat.getText())) {
      throw CompileError.at(
          ctx.beat,
          "\\time " + text + "/" + ctx.beat.getText() + ": the beat must be 1, 2, 4, 8 or 16");
    }
    return new TimeSignature(beats, ctx.beat.getText());
  }

  /** fis -> F */
  private static String letter(Token name) {
    return name.getText().substring(0, 1).toUpperCase();
  }

  /** fis -> true, d -> false; flats and double sharps are an error */
  private static boolean sharp(Token name) {
    String accidental = name.getText().substring(1);
    return switch (accidental) {
      case "" -> false;
      case "is" -> true;
      default ->
          throw CompileError.at(
              name,
              "'"
                  + name.getText()
                  + "': only naturals and sharps (like fis) for now, diana_music has no flats"
                  + " or double sharps yet");
    };
  }
}
