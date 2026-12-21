package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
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
import org.antlr.v4.runtime.Token;

/**
 * Reads music from the parse tree and checks it, without writing any Rust: notes, rests and
 * settings become Music values, and every error is reported here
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
public class MusicReader {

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

  private static final int TICKS_PER_SIXTEENTH = 4;

  /** Defaults for a staff that does not say otherwise */
  private static final String DEFAULT_CLEF = "Treble";

  private static final Key DEFAULT_KEY = new Key("C", false, "Major");
  private static final Time DEFAULT_TIME = new Time(4, "4");

  /**
   * One written-out event, or a bar check (event is null) to verify once the music is known;
   * pitch (like F#3) is set for notes, tie only when the note is tied to the next one
   */
  private record Item(Event event, Token barCheck, Token tie) {
    static Item barCheck(Token bar) {
      return new Item(null, bar, null);
    }

    int ticks() {
      return event == null ? 0 : event.length().ticks();
    }

    Pitch pitch() {
      return event instanceof Note note ? note.pitch() : null;
    }
  }

  /** A note or rest without a length repeats the previous one, dots included: a quarter at first */
  private String duration = "Quarter";

  private int dots = 0;

  /**
   * Inside \relative: the previous note as a diatonic step count (octave * 7 + letter), else null
   */
  private Integer previous = null;

  /** music name { d4 e fis } */
  public Block block(LunaParser.MusicContext ctx) {
    return new Block(ctx.name.getText(), events(ctx.event(), DEFAULT_TIME));
  }

  /** score name << \new Staff { ... } ... >> */
  public Score score(LunaParser.ScoreContext ctx) {
    List<Staff> staves = new ArrayList<>();
    for (var staff : ctx.staff()) {
      staves.add(staff(staff));
    }
    return new Score(ctx.name.getText(), staves);
  }

  /** \new Staff { \clef bass \key d \major \time 7/4 d4 e }: its settings, then its events */
  private Staff staff(LunaParser.StaffContext ctx) {
    duration = "Quarter";
    dots = 0;

    String clef = DEFAULT_CLEF;
    Key key = DEFAULT_KEY;
    Time time = DEFAULT_TIME;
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
    return new Staff(clef, key, time, events(ctx.event(), time));
  }

  /** The events with repeats written out, once bar checks and ties are verified against time */
  private List<Event> events(List<LunaParser.EventContext> events, Time time) {
    List<Item> items = items(events);
    checkBars(items, time);
    checkTies(items);
    List<Event> checked = new ArrayList<>();
    for (Item item : items) {
      if (item.event() != null) {
        checked.add(item.event());
      }
    }
    return checked;
  }

  /** Every event in playing order, with repeats written out */
  private List<Item> items(List<LunaParser.EventContext> events) {
    List<Item> items = new ArrayList<>();
    for (var event : events) {
      if (event.note() != null) {
        items.add(note(event.note()));
      } else if (event.rest() != null) {
        items.add(new Item(new Rest(length(event.rest().length())), null, null));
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
   * \repeat unfold 3 { d e } -> d e d e d e: the inner events are read once,
   * so a duration carried into them is the same in every pass
   */
  private List<Item> repeat(LunaParser.RepeatContext ctx) {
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
  private static void checkBars(List<Item> items, Time time) {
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
  private List<Item> relative(LunaParser.RelativeContext ctx) {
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
  private static int marks(List<LunaParser.OctaveContext> octave) {
    int marks = 0;
    for (var mark : octave) {
      marks += mark.OCTAVE_UP() != null ? 1 : -1;
    }
    return marks;
  }

  /** fis'4. -> F#4, a dotted quarter */
  private Item note(LunaParser.NoteContext ctx) {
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
    Pitch pitch = new Pitch(letter(name), sharp(name), octave);
    Token tie = ctx.TIE() == null ? null : ctx.TIE().getSymbol();
    return new Item(new Note(pitch, length(ctx.length()), tie != null), null, tie);
  }

  /** 4. -> a dotted quarter; a missing length repeats the previous one */
  private Length length(LunaParser.LengthContext given) {
    if (given != null) {
      String written = Music.DURATIONS.get(given.duration.getText());
      if (written == null) {
        throw CompileError.at(
            given.duration,
            "duration " + given.duration.getText() + " is not supported: use 1, 2, 4, 8 or 16");
      }
      if (given.DOT().size() > MAX_DOTS) {
        throw CompileError.at(
            given.DOT(MAX_DOTS).getSymbol(), "at most " + MAX_DOTS + " dots, like d4..");
      }
      duration = written;
      dots = given.DOT().size();
    }
    return new Length(duration, dots);
  }

  /** \clef bass -> Bass */
  private static String clef(LunaParser.ClefContext ctx) {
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

  /** \key d \major -> D major */
  private static Key key(LunaParser.KeySignatureContext ctx) {
    Token tonic = ctx.NOTE_NAME().getSymbol();
    return new Key(
        letter(tonic), sharp(tonic), ctx.scale.getType() == LunaLexer.MAJOR ? "Major" : "Minor");
  }

  /** \time 7/4 */
  private static Time time(LunaParser.TimeSignatureContext ctx) {
    String text = ctx.beats.getText();
    int beats = text.length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (beats < 1 || beats > MAX_BEATS) {
      throw CompileError.at(
          ctx.beats, "a time signature needs 1 to " + MAX_BEATS + " beats, not " + text);
    }
    if (!Music.DURATIONS.containsKey(ctx.beat.getText())) {
      throw CompileError.at(
          ctx.beat,
          "\\time " + text + "/" + ctx.beat.getText() + ": the beat must be 1, 2, 4, 8 or 16");
    }
    return new Time(beats, ctx.beat.getText());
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
