package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Timing.BeamRule;
import org.antlr.v4.runtime.Token;

/**
 * Finds how the beams of each note go after a \set Timing.beatStructure = 3,2,2, a \set
 * Timing.beatBase = #1/8, a \set subdivideBeams = ##t and a \set Timing.beamExceptions = #'()
 *
 * <p>Each of them may be for a voice, for a staff or for all staves, and the one for the least
 * music counts. A \time ends the beats that are for all staves, but no others
 */
final class BeamReader {
  static final String EXAMPLE =
      "write how many beats each beam goes over, two numbers or more, as in"
          + " \\set Timing.beatStructure = 3,2,2";

  static final String BASE_EXAMPLE =
      "write how long the beats of the beatStructure are, as in \\set Timing.beatBase = #1/8";

  private static final int MAX_BEATS = 64;

  /** A \set for a staff or for all of them, or a \time */
  private static final class Change {
    /** The place of the staff that it is for; -1 for all */
    final int staff;

    /** In ticks after the start of the music */
    final int at;

    /** Empty for a \time */
    final Optional<LunaParser.BeamChangeContext> ctx;

    private Change(int staff, int at, Optional<LunaParser.BeamChangeContext> ctx) {
      this.staff = staff;
      this.at = at;
      this.ctx = ctx;
    }

    static final class Builder {
      private Optional<Integer> staff = Optional.empty();
      private Optional<Integer> at = Optional.empty();
      private Optional<LunaParser.BeamChangeContext> ctx = Optional.empty();

      Builder staff(int staff) {
        this.staff = Optional.of(staff);
        return this;
      }

      Builder at(int at) {
        this.at = Optional.of(at);
        return this;
      }

      Builder ctx(Optional<LunaParser.BeamChangeContext> ctx) {
        this.ctx = ctx;
        return this;
      }

      Change build() {
        if (!staff.isPresent() || !at.isPresent()) {
          throw new IllegalStateException("a Change needs its staff and at");
        }
        return new Change(staff.get(), at.get(), ctx);
      }
    }
  }

  /** In the order of their time */
  private final List<Change> changes = new ArrayList<Change>();

  private BeamReader() {}

  /**
   * Gives the notes of all staves their rules
   *
   * @param music what is in each staff
   * @param times the \time before all of it, if there is one, for each staff
   * @param events the notes of each staff
   */
  static void addRules(
      List<List<Item>> music, List<Optional<Token>> times, List<List<Event>> events) {
    BeamReader reader = new BeamReader();
    for (int i = 0; i < music.size(); i++) {
      if (times.get(i).isPresent()) {
        reader.add(new Change.Builder().staff(-1).at(0).build());
      }
      reader.find(music.get(i), i, 0, times.get(i));
    }
    for (int i = 0; i < events.size(); i++) {
      reader.addTo(events.get(i), i, 0);
    }
  }

  private void find(List<Item> items, int staff, int position, Optional<Token> time) {
    for (Item item : items) {
      if (item.time.isPresent()) {
        add(new Change.Builder().staff(-1).at(position).build());
      }
      if (item.beamChange.isPresent() && !isForVoice(item.beamChange.get())) {
        LunaParser.BeamChangeContext ctx = item.beamChange.get();
        boolean isForStaff = isForStaff(ctx);
        // The \time at the start of a staff is not one of its items, but may come after this
        boolean isEnded =
            position == 0
                && time.isPresent()
                && ctx.start.getTokenIndex() < time.get().getTokenIndex();
        if (isForStaff || !isEnded || isDivision(ctx)) {
          add(
              new Change.Builder()
                  .staff(isForStaff ? staff : -1)
                  .at(position)
                  .ctx(Optional.of(ctx))
                  .build());
        }
      }
      for (List<Item> voice : item.otherVoices) {
        find(voice, staff, position, Optional.<Token>empty());
      }
      position += item.ticks();
    }
  }

  private void add(Change change) {
    int place = changes.size();
    while (place > 0 && changes.get(place - 1).at > change.at) {
      place--;
    }
    changes.add(place, change);
  }

  private void addTo(List<Event> events, int staff, int position) {
    for (Event event : events) {
      for (List<Event> voice : event.changes.otherVoices) {
        addTo(voice, staff, position);
      }
      BeamRule around = ruleAt(staff, position);
      // How a beam that is set by hand is divided is up to what it starts at, which may be a rest
      if ((event instanceof Note || event.marks.startsBeam) && SpanCheck.isShort(event)) {
        event.beamRule = event.beamRule.within(around);
        checkHasBeats(event.beamRule);
      } else {
        event.beamRule = new BeamRule();
      }
      addTo(event.changes.grace, around);
      addTo(event.changes.afterGrace, around);
      position += event.ticks();
    }
  }

  /** Small notes share one beam however long they are, so they have no beats */
  private static void addTo(Optional<Grace> grace, BeamRule around) {
    if (!grace.isPresent()) {
      return;
    }
    for (Event note : grace.get().notes) {
      BeamRule rule = new BeamRule();
      if (SpanCheck.isShort(note)) {
        rule.isDivided = note.beamRule.within(around).isDivided;
      }
      note.beamRule = rule;
    }
  }

  /** What holds here for the notes whose voice does not say it */
  private BeamRule ruleAt(int staff, int position) {
    BeamRule ofStaff = new BeamRule();
    BeamRule ofAll = new BeamRule();
    for (Change change : changes) {
      if (change.at > position) {
        break;
      }
      if (!change.ctx.isPresent()) {
        ofAll.beats = Optional.empty();
        ofAll.beatBase = Optional.empty();
        ofAll.isOnlyByBeat = Optional.empty();
      } else if (change.staff == staff) {
        change(ofStaff, change.ctx.get());
      } else if (change.staff < 0) {
        change(ofAll, change.ctx.get());
      }
    }
    return ofStaff.within(ofAll);
  }

  static void change(BeamRule rule, LunaParser.BeamChangeContext ctx) {
    if (Tree.has(ctx.SET_BEATS())) {
      rule.beats = Optional.of(beats(ctx));
    } else if (Tree.has(ctx.BEAT_BASE())) {
      base(ctx.BEAT_BASE().getSymbol());
      rule.beatBase = Optional.of(ctx.BEAT_BASE().getSymbol());
    } else if (isDivision(ctx)) {
      rule.isDivided = Optional.of(ctx.ON_OR_OFF().getText().equals("##t"));
    } else {
      rule.isOnlyByBeat = Optional.of(true);
    }
  }

  /** Without a beatStructure of its own a beatBase would make groups that nobody expects */
  private static void checkHasBeats(BeamRule rule) {
    if (rule.beatBase.isPresent() && !rule.beats.isPresent()) {
      throw CompileError.at(
          rule.beatBase.get(),
          "a beatBase needs a beatStructure, which says how many of these beats each beam goes"
              + " over, as in \\set Timing.beatStructure = 3,3,2; a \\time ends the one for all"
              + " staves");
    }
  }

  /** The Eighth of a #1/8 */
  static String base(Token written) {
    String[] parts = written.getText().substring(1).split("/");
    if (!parts[0].equals("1") || !Music.DURATIONS.containsKey(parts[1])) {
      throw CompileError.at(
          written,
          "a beat is as long as a note without dots, such as #1/4, #1/8 or #1/16, not "
              + written.getText());
    }
    return Music.DURATIONS.get(parts[1]);
  }

  private static List<Integer> beats(LunaParser.BeamChangeContext ctx) {
    if (ctx.beats.size() < 2) {
      throw CompileError.at(ctx.beats.get(0), EXAMPLE);
    }
    List<Integer> beats = new ArrayList<Integer>();
    for (Token written : ctx.beats) {
      String text = written.getText();
      int size = text.length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(text);
      if (size < 1 || size > MAX_BEATS) {
        throw CompileError.at(
            written, "a beam goes over 1 to " + MAX_BEATS + " beats, not " + text);
      }
      beats.add(size);
    }
    return beats;
  }

  private static boolean isDivision(LunaParser.BeamChangeContext ctx) {
    return Tree.has(ctx.SET_DIVIDED());
  }

  /** Whether only the voice that it is written in goes by it */
  static boolean isForVoice(LunaParser.BeamChangeContext ctx) {
    return owner(ctx).isEmpty() || owner(ctx).equals("Voice");
  }

  /** Whether all voices of one staff go by it */
  static boolean isForStaff(LunaParser.BeamChangeContext ctx) {
    return owner(ctx).equals("Staff");
  }

  /** Timing for a \set Timing.beatStructure, and nothing for a \set beatStructure */
  private static String owner(LunaParser.BeamChangeContext ctx) {
    String text = ctx.start.getText();
    int dot = text.indexOf('.');
    return dot < 0 ? "" : text.substring("\\set".length(), dot).trim();
  }
}
