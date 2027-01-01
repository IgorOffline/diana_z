package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.Marking.MarkGroup;
import luna.Music.BarRest;
import luna.Sheet.Time;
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
      if (item.isBarRest()) {
        split.addAll(barRests(item, position, bars));
      } else if (item.isAgain()) {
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
    BarRest rest = (BarRest) item.event.get();
    int end = start + item.ticks();
    List<Item> rests = new ArrayList<Item>();
    int position = start;
    while (position < end) {
      Time time = bars.time(position);
      int next = position + time.barTicks();
      if (bars.hasCadenza(position, next)) {
        throw CompileError.at(
            item.marks.barRest.get(),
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
            item.marks.barRest.get(),
            "an R rests for whole bars, like "
                + (time.barTicks() == SymbolReader.TICKS_PER_WHOLE ? "R1" : "R1*" + time)
                + " in "
                + time
                + ": write r for any other rest");
      }
      boolean isFirst = rests.isEmpty();
      MarkTokenGroup tokens = isFirst ? item.marks : new MarkTokenGroup();
      MarkGroup marks = isFirst ? item.event.get().marks : new MarkGroup();
      Item bar = Item.event(rest.ofBar(time, isFirst, marks), tokens);
      bar.withoutNumber = item.withoutNumber;
      rests.add(bar);
      position = next;
    }
    if (item.marks.words.start.isPresent()) {
      throw CompileError.at(
          item.marks.words.start.get(),
          "an R cannot have a \\startTextSpan: write it after a note, or after an r or s");
    }
    if (rests.size() > 1 && item.marks.fermata.isPresent() && !rest.isCompressed) {
      throw CompileError.at(
          item.marks.fermata.get(),
          "this R rests for "
              + rests.size()
              + " bars: write the one with the "
              + item.marks.fermata.get().getText()
              + " by itself");
    }
    return rests;
  }

  /**
   * Every |, \break and \pageBreak must come where a bar starts, and every tuplet must end in the
   * bar it starts in; the first bar starts after the pickup, if any. A \break may also be inside a
   * bar where it has its own barline, such as \bar ""
   *
   * @param start the position of the first item
   */
  static void checkBars(List<Item> items, BarCounter bars, int start) {
    Set<Integer> barlines = new HashSet<Integer>();
    int at = start;
    for (Item item : items) {
      at += item.ticks();
      if (item.barline.isPresent()) {
        barlines.add(at);
      }
    }
    int position = start;
    int tupletStart = -1;
    for (Item item : items) {
      Optional<Token> tremolo = item.marks.tremoloRepeat;
      if (tremolo.isPresent() && !bars.isSameBar(position, position + 2 * item.ticks() - 1)) {
        throw CompileError.at(
            tremolo.get(),
            "this \\repeat tremolo crosses a barline: it must stay within one "
                + bars.time(position)
                + " bar");
      }
      boolean staysInBar =
          item.ticks() == 0 || bars.isSameBar(position, position + item.ticks() - 1);
      if (!staysInBar && item.event.get().length.isMultiplied()) {
        throw CompileError.at(
            item.marks.start.get(),
            "this lasts longer or shorter than written and crosses a barline: it must stay within"
                + " one "
                + bars.time(position)
                + " bar");
      }
      // It is cut at the barline, and each part lasts some number of 256ths
      boolean isUneven = position % SymbolReader.TICKS_PER_256TH != 0;
      if (!staysInBar && isUneven && !item.tuplet.isPresent() && item.marks.start.isPresent()) {
        throw CompileError.at(
            item.marks.start.get(),
            "this crosses a barline, but starts where no note could be as long as its first part:"
                + " end it there, and go on in the next bar");
      }
      if (item.tuplet.isPresent() && tupletStart < 0) {
        tupletStart = position;
      }
      position += item.ticks();
      if (item.tuplet.isPresent() && item.event.get().length.tuplet.get().isLast) {
        int last = position - 1;
        if (!bars.isSameBar(tupletStart, last)) {
          throw CompileError.at(
              item.tuplet.get(),
              "this tuplet crosses a barline: it must stay within one "
                  + bars.time(tupletStart)
                  + " bar");
        }
        tupletStart = -1;
      }
      int intoBar = bars.intoBar(position);
      Time time = bars.time(position);
      boolean isAfterCadenza = bars.isAfterCadenza(position);
      if (item.barCheck.isPresent()) {
        checkBar(item.barCheck.get(), position, bars);
      }
      if (item.jump.isPresent()) {
        checkJump(item.jump.get().start, position, bars, barlines, tupletStart >= 0);
      }
      if (item.lineBreak.isPresent() && position == bars.start) {
        throw CompileError.at(
            item.lineBreak.get(),
            "a "
                + item.lineBreak.get().getText()
                + " comes after a bar of music, not at the start");
      }
      boolean isAtOwnBarline = intoBar != 0 && barlines.contains(position);
      if (item.lineBreak.isPresent() && (isAfterCadenza || isAtOwnBarline) && tupletStart >= 0) {
        throw CompileError.at(
            item.lineBreak.get(),
            "a " + item.lineBreak.get().getText() + " cannot be inside a tuplet");
      }
      if (item.lineBreak.isPresent() && intoBar != 0 && !isAfterCadenza && !isAtOwnBarline) {
        throw CompileError.at(
            item.lineBreak.get(),
            "a "
                + item.lineBreak.get().getText()
                + " must be at the end of a bar, or at a barline such as \\bar \"\" inside it:"
                + " this one comes "
                + fraction(intoBar, time)
                + " into a "
                + time
                + " bar");
      }
    }
  }

  /** Refuses a | where no bar starts, in the notes or lyrics, and a wrong \barNumberCheck */
  static void checkBar(Token barCheck, int position, BarCounter bars) {
    if (barCheck.getType() == LunaLexer.NUMBER) {
      checkBarNumber(barCheck, bars.number(position));
      return;
    }
    if (bars.isAfterCadenza(position)) {
      throw CompileError.at(
          barCheck,
          "no bar starts in a cadenza or right after it: leave out this |, or write \\bar \"|\""
              + " for a barline");
    }
    int intoBar = bars.intoBar(position);
    if (intoBar != 0) {
      Time time = bars.time(position);
      throw CompileError.at(
          barCheck,
          "bar check failed: this | comes " + fraction(intoBar, time) + " into a " + time + " bar");
    }
  }

  /** That of a \barNumberCheck, which can also be inside a bar */
  private static void checkBarNumber(Token expected, int number) {
    if (!expected.getText().replaceFirst("^0+(?=.)", "").equals(Integer.toString(number))) {
      throw CompileError.at(
          expected,
          "bar number check failed: this is in bar " + number + ", not " + expected.getText());
    }
  }

  /** The words of a \jump end at a barline, which can also be one of its own, as in a cadenza */
  private static void checkJump(
      Token jump, int position, BarCounter bars, Set<Integer> barlines, boolean isInTuplet) {
    if (position == bars.start) {
      throw CompileError.at(jump, "a \\jump comes after a bar of music, not at the start");
    }
    int intoBar = bars.intoBar(position);
    boolean isAtBarline = intoBar == 0 && !bars.isAfterCadenza(position);
    if (isAtBarline || !isInTuplet && barlines.contains(position)) {
      return;
    }
    Time time = bars.time(position);
    throw CompileError.at(
        jump,
        "a \\jump must be at the end of a bar, or at a barline such as \\bar \"||\" inside it: this"
            + " one comes "
            + fraction(intoBar, time)
            + " into a "
            + time
            + " bar");
  }

  /**
   * In beats when it is a whole number of them, otherwise in sixteenths, thirty-seconds or 64ths:
   * 3/4, 3/16, 3/32, 7/64; after a dotted 64th or in the middle of a tuplet none of them fits, so
   * it is as short as it can be: 3/128, 1/12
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
