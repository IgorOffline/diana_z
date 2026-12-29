package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Music.Again;
import luna.Music.BarRest;
import luna.Music.MarkGroup;
import luna.Music.Time;
import org.antlr.v4.runtime.Token;

/**
 * Checks each | against the bars, and writes a rest over several bars, or the sign of a \repeat
 * percent, as one for each bar
 */
final class BarCheck {
  /**
   * The same items, but with each R as one rest for every bar that it fills, and each pass of a
   * \repeat percent with the sign for its place in the bars
   */
  static List<Item> withBars(List<Item> items, BarCounter bars, int start) {
    List<Item> split = new ArrayList<Item>();
    int position = start;
    for (Item item : items) {
      if (item.event instanceof BarRest) {
        split.addAll(barRests(item, position, bars));
      } else if (item.event instanceof Again) {
        split.addAll(PercentReader.signs(item, position, bars));
      } else {
        split.add(item);
      }
      position += item.ticks();
    }
    return split;
  }

  /** R1*2 -> R1 R1, where the first one has its marks */
  private static List<Item> barRests(Item item, int start, BarCounter bars) {
    BarRest rest = (BarRest) item.event;
    int end = start + item.ticks();
    List<Item> rests = new ArrayList<Item>();
    int position = start;
    while (position < end) {
      Time time = bars.time(position);
      int next = position + time.barTicks();
      if (bars.hasCadenza(position, next)) {
        throw CompileError.at(
            item.marks.barRest,
            "an R rests for whole bars, and there are none in a cadenza or right after it: write"
                + " r or s here");
      }
      // An ending of a repeat starts a bar even inside the one before it, and with a \partial a bar
      // may be shorter or longer
      boolean isWholeBar =
          bars.intoBar(position) == 0
              && bars.intoBar(next - 1) == next - 1 - position
              && bars.intoBar(next) == 0;
      if (!isWholeBar || next > end) {
        throw CompileError.at(
            item.marks.barRest,
            "an R rests for whole bars, like "
                + (time.barTicks() == SymbolReader.TICKS_PER_WHOLE ? "R1" : "R1*" + time)
                + " in "
                + time
                + ": write r for any other rest");
      }
      boolean isFirst = rests.isEmpty();
      MarkTokenGroup tokens = isFirst ? item.marks : new MarkTokenGroup();
      MarkGroup marks = isFirst ? item.event.marks : new MarkGroup();
      rests.add(Item.event(rest.ofBar(time, isFirst, marks), tokens));
      position = next;
    }
    if (item.marks.words.start != null) {
      throw CompileError.at(
          item.marks.words.start,
          "an R cannot have a \\startTextSpan: write it after a note, or after an r or s");
    }
    if (rests.size() > 1 && item.marks.fermata != null && !rest.isCompressed) {
      throw CompileError.at(
          item.marks.fermata,
          "this R rests for "
              + rests.size()
              + " bars: write the one with the "
              + item.marks.fermata.getText()
              + " by itself");
    }
    return rests;
  }

  /**
   * Every |, \break and \pageBreak must come where a bar starts, and every tuplet must end in the
   * bar it starts in; the first bar starts after the pickup, if any
   *
   * @param start the position of the first item
   */
  static void checkBars(List<Item> items, BarCounter bars, int start) {
    int position = start;
    int tupletStart = -1;
    for (Item item : items) {
      Token tremolo = item.marks.tremoloRepeat;
      if (tremolo != null && !bars.isSameBar(position, position + 2 * item.ticks() - 1)) {
        throw CompileError.at(
            tremolo,
            "this \\repeat tremolo crosses a barline: it must stay within one "
                + bars.time(position)
                + " bar");
      }
      boolean staysInBar =
          item.ticks() == 0 || bars.isSameBar(position, position + item.ticks() - 1);
      if (!staysInBar && item.event.length.isMultiplied()) {
        throw CompileError.at(
            item.marks.start,
            "with its * this crosses a barline: it must stay within one "
                + bars.time(position)
                + " bar");
      }
      // It is cut at the barline, and each part lasts some number of 256ths
      boolean isUneven = position % SymbolReader.TICKS_PER_256TH != 0;
      if (!staysInBar && isUneven && item.tuplet == null && item.marks.start != null) {
        throw CompileError.at(
            item.marks.start,
            "this crosses a barline, but starts where no note could be as long as its first part:"
                + " end it there, and go on in the next bar");
      }
      if (item.tuplet != null && tupletStart < 0) {
        tupletStart = position;
      }
      position += item.ticks();
      if (item.tuplet != null && item.event.length.tuplet.isLast) {
        int last = position - 1;
        if (!bars.isSameBar(tupletStart, last)) {
          throw CompileError.at(
              item.tuplet,
              "this tuplet crosses a barline: it must stay within one "
                  + bars.time(tupletStart)
                  + " bar");
        }
        tupletStart = -1;
      }
      int intoBar = bars.intoBar(position);
      Time time = bars.time(position);
      boolean isAfterCadenza = bars.isAfterCadenza(position);
      if (item.barCheck != null && isAfterCadenza) {
        throw CompileError.at(
            item.barCheck,
            "no bar starts in a cadenza or right after it: leave out this |, or write \\bar \"|\""
                + " for a barline");
      }
      if (item.barCheck != null && intoBar != 0) {
        throw CompileError.at(
            item.barCheck,
            "bar check failed: this | comes "
                + fraction(intoBar, time)
                + " into a "
                + time
                + " bar");
      }
      if (item.lineBreak != null && position == bars.start) {
        throw CompileError.at(
            item.lineBreak,
            "a " + item.lineBreak.getText() + " comes after a bar of music, not at the start");
      }
      if (item.lineBreak != null && isAfterCadenza && tupletStart >= 0) {
        throw CompileError.at(
            item.lineBreak, "a " + item.lineBreak.getText() + " cannot be inside a tuplet");
      }
      if (item.lineBreak != null && intoBar != 0 && !isAfterCadenza) {
        throw CompileError.at(
            item.lineBreak,
            "a "
                + item.lineBreak.getText()
                + " must be at the end of a bar: this one comes "
                + fraction(intoBar, time)
                + " into a "
                + time
                + " bar");
      }
    }
  }

  /**
   * In beats when it is a whole number of them, else in sixteenths, thirty-seconds or 64ths: 3/4,
   * 3/16, 3/32, 7/64; after a dotted 64th or in the middle of a tuplet none of them fits, so it is
   * as short as it can be: 3/128, 1/12
   */
  static String fraction(int ticks, Time time) {
    if (ticks % time.beatTicks() == 0) {
      return ticks / time.beatTicks() + "/" + time.beat;
    }
    for (int part = 16; part <= 64; part *= 2) {
      int ticksPerPart = SymbolReader.TICKS_PER_WHOLE / part;
      if (ticks % ticksPerPart == 0) {
        return ticks / ticksPerPart + "/" + part;
      }
    }
    int parts = SymbolReader.TICKS_PER_WHOLE;
    for (int prime : new int[] {2, 3, 5, 7}) {
      while (ticks % prime == 0 && parts % prime == 0) {
        ticks /= prime;
        parts /= prime;
      }
    }
    return ticks + "/" + parts;
  }
}
