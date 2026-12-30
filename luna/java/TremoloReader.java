package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Event;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Reads what a \repeat tremolo repeats: one note, which becomes one like c4:16, or two that it goes
 * to and fro between
 */
final class TremoloReader {
  private static final String EXAMPLE = ", like \\repeat tremolo 4 { c16 e }";

  /** The notes, as they are written: as long as all passes together, and without other items */
  static List<Item> tremolo(LunaParser.RepeatContext ctx, List<Item> items) {
    for (Item item : items) {
      if (!(item.isNote())) {
        throw onlyNotes(ctx);
      }
      check(ctx, item);
    }
    if (items.isEmpty() || items.size() > 2) {
      throw onlyNotes(ctx);
    }
    Length each = items.get(0).event.get().length;
    boolean isPair = items.size() == 2;
    if (isPair && !each.isWrittenAs(items.get(1).event.get().length)) {
      throw CompileError.at(ctx, "both notes of a \\repeat tremolo are equally long" + EXAMPLE);
    }
    boolean isStroke = MarkReader.isTremolo(each.duration);
    if (!isStroke || each.dots > 0) {
      throw CompileError.at(
          ctx, "the notes of a \\repeat tremolo are 8, 16, 32 or 64, without a dot" + EXAMPLE);
    }
    if (each.isMultiplied()) {
      throw CompileError.at(ctx, "the notes of a \\repeat tremolo cannot have a *" + EXAMPLE);
    }
    int passes = RepeatReader.passes(ctx);
    Optional<Length> written = written((long) passes * Item.ticks(items));
    if (!written.isPresent()) {
      throw CompileError.at(
          ctx.times,
          "no note is as long as " + passes + " passes of this: use 2, 4, 8 or 16, or 3, 6 or 12");
    }
    Length all = written.get();
    List<Item> notes = new ArrayList<Item>();
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      Event event = item.event.get().withLength(all);
      event.marks.tremolo = Optional.of(each.duration);
      if (isPair) {
        event.marks.tremoloPlace = Optional.of(i == 0 ? "Start" : "End");
        item.marks.tremoloRepeat = i == 0 ? Optional.of(ctx.start) : Optional.<Token>empty();
      }
      notes.add(Item.event(event, item.marks));
    }
    return notes;
  }

  private static void check(LunaParser.RepeatContext ctx, Item item) {
    if (item.marks.tremolo.isPresent() || item.event.get().marks.tremoloPlace.isPresent()) {
      throw CompileError.at(
          ctx, "a note in a \\repeat tremolo cannot have another tremolo of its own");
    }
    if (!item.marks.laters.isEmpty()) {
      throw CompileError.at(ctx, "a note in a \\repeat tremolo cannot have an \\after");
    }
    MarkTokenGroup marks = item.marks;
    if (marks.beamStart.isPresent() || marks.beamEnd.isPresent() || marks.noBeam.isPresent()) {
      throw CompileError.at(
          ctx, "a \\repeat tremolo has beams of its own: leave out the [, ] or \\noBeam");
    }
  }

  private static CompileError onlyNotes(LunaParser.RepeatContext ctx) {
    return CompileError.at(
        ctx, "a \\repeat tremolo has one or two notes or chords, and nothing else" + EXAMPLE);
  }

  /**
   * The one note, with up to two dots, that is this long; empty when there is none, or only a longa
   */
  private static Optional<Length> written(long ticks) {
    for (String duration : Music.TICKS.keySet()) {
      if (duration.equals("Longa")) {
        continue;
      }
      for (int dots = 0; dots <= 2; dots++) {
        Length length = new Length(duration, dots);
        if (length.ticks() == ticks) {
          return Optional.of(length);
        }
      }
    }
    return Optional.empty();
  }
}
