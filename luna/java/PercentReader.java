package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Again;
import luna.Timing.Length;

/**
 * Finds the signs of a \repeat percent: a percent sign for one bar, one on the barline between two
 * bars, and slashes for less than a bar
 */
final class PercentReader {
  /** The lengths with more than one slash, from the one with two on */
  private static final String[] SHORT = {
    "Sixteenth", "ThirtySecond", "SixtyFourth", "HundredTwentyEighth", "TwoHundredFiftySixth"
  };

  /** Checks what is in a \repeat percent, which a sign must be able to stand for */
  static void check(LunaParser.RepeatContext ctx, List<Item> items) {
    if (!Item.hasEvent(items)) {
      throw CompileError.at(
          ctx, "this \\repeat percent has nothing to repeat: it needs a note or rest");
    }
    boolean isGraceLast = false;
    for (Item item : items) {
      if (item.repeatStart.isPresent()) {
        throw CompileError.at(
            item.repeatStart.get(),
            "a \\repeat percent has no "
                + RepeatReader.name(item.repeatStart.get())
                + " inside it");
      }
      if (item.grace.isPresent()) {
        isGraceLast = true;
      } else if (item.event.isPresent()) {
        isGraceLast = false;
      }
    }
    if (isGraceLast) {
      throw CompileError.at(
          ctx, "a \\repeat percent cannot end with grace notes: a note or rest must follow them");
    }
    RepeatReader.checkNoTempoAtEnd(
        items, "a \\tempo at the end of a \\repeat percent goes after its }");
  }

  /** The sign for all of these items, as if they were less than a bar */
  static Item sign(LunaParser.RepeatContext ctx, List<Item> items) {
    int ticks = Item.ticks(items);
    MarkTokenGroup tokens = new MarkTokenGroup();
    tokens.again = Optional.of(ctx.start);
    return Item.event(
        new Again.Builder().ticks(ticks).passTicks(ticks).sign(slashes(items)).build(), tokens);
  }

  /** One slash for quarters, eighths and what is longer, two for sixteenths, three for 32nds */
  private static String slashes(List<Item> items) {
    Optional<Length> first = Optional.empty();
    for (Item item : items) {
      if (!item.event.isPresent() || item.isAgain() || item.isBarRest()) {
        continue;
      }
      Length length = item.event.get().length;
      if (item.event.get().marks.tremoloPlace.isPresent()) {
        length = new Length(item.event.get().marks.tremolo.get(), 0);
      }
      if (!first.isPresent()) {
        first = Optional.of(length);
      } else if (!length.isWrittenAs(first.get())) {
        return "Mixed";
      }
    }
    int slashes = 1;
    for (int i = 0; first.isPresent() && i < SHORT.length; i++) {
      if (SHORT[i].equals(first.get().duration)) {
        slashes = i + 2;
      }
    }
    return "Slashes(" + slashes + ")";
  }

  /** The same sign for its place in the bars; one for two bars becomes an item in each of them */
  static List<Item> signs(Item item, int start, BarCounter bars) {
    int ticks = item.ticks();
    int end = start + ticks;
    List<Item> signs = new ArrayList<Item>();
    int next = start + bars.time(start).barTicks();
    boolean isFree = bars.hasCadenza(start, end);
    if (!isFree && isBar(start, next, bars)) {
      if (next == end) {
        signs.add(
            Item.event(
                new Again.Builder().ticks(ticks).passTicks(ticks).sign("Bar").build(), item.marks));
        return signs;
      }
      if (next < end && end == next + bars.time(next).barTicks() && isBar(next, end, bars)) {
        signs.add(
            Item.event(
                new Again.Builder().ticks(next - start).passTicks(ticks).sign("TwoBars").build(),
                item.marks));
        signs.add(
            Item.event(
                new Again.Builder().ticks(end - next).passTicks(ticks).sign("TwoBarsEnd").build(),
                item.marks));
        return signs;
      }
    }
    if (!isFree && !bars.isSameBar(start, end - 1)) {
      throw CompileError.at(
          item.marks.again.get(),
          "a \\repeat percent repeats one or two whole bars, or a part of a bar, but a pass of"
              + " this one goes over a barline: use \\repeat unfold for it");
    }
    signs.add(item);
    return signs;
  }

  /** Whether a whole bar starts and ends there, also where a \partial or an ending changes it */
  private static boolean isBar(int start, int end, BarCounter bars) {
    return bars.intoBar(start) == 0
        && bars.intoBar(end - 1) == end - 1 - start
        && bars.intoBar(end) == 0;
  }
}
