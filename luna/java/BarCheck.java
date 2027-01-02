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
      bar.hasNoNumber = item.hasNoNumber;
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
   * Every |, \break and \pageBreak must come where a bar starts; the first bar starts after the
   * pickup, if any. A \break may also be inside a bar where it has its own barline, such as \bar ""
   * or the sign of a \repeat volta
   *
   * @param start the position of the first item
   */
  static void checkBars(List<Item> items, BarCounter bars, int start) {
    Set<Integer> barlines = new HashSet<Integer>();
    Set<Integer> repeats = new HashSet<Integer>();
    int at = start;
    for (Item item : items) {
      at += item.ticks();
      if (item.barline.isPresent()) {
        barlines.add(at);
      }
      if (hasRepeatSign(item)) {
        repeats.add(at);
      }
    }
    int position = start;
    for (Item item : items) {
      position += item.ticks();
      int intoBar = bars.intoBar(position);
      boolean isAfterCadenza = bars.isAfterCadenza(position);
      if (item.barCheck.isPresent()) {
        checkBar(item.barCheck.get(), position, bars);
      }
      if (item.jump.isPresent()) {
        checkJump(item.jump.get().start, position, bars, barlines);
      }
      if (item.lineBreak.isPresent() && position == bars.start) {
        throw CompileError.at(
            item.lineBreak.get(),
            "a "
                + item.lineBreak.get().getText()
                + " comes after a bar of music, not at the start");
      }
      boolean isAtOwnBarline = barlines.contains(position) || repeats.contains(position);
      if (item.lineBreak.isPresent() && intoBar != 0 && !isAfterCadenza && !isAtOwnBarline) {
        throw CompileError.at(
            item.lineBreak.get(),
            "a "
                + item.lineBreak.get().getText()
                + " must be at the end of a bar, or at a barline such as \\bar \"\" inside it:"
                + " this one comes "
                + place(position, bars));
      }
    }
  }

  /** Whether the sign of a \repeat volta is here; the last of several endings has none */
  private static boolean hasRepeatSign(Item item) {
    Optional<LunaParser.RepeatContext> repeat =
        item.repeatStart.isPresent() ? item.repeatStart : item.repeatEnd;
    return repeat.isPresent()
        && RepeatReader.name(repeat.get()).equals("\\repeat volta")
        && (item.repeatStart.isPresent() || !RepeatReader.endings(repeat.get()).isPresent());
  }

  /** Refuses a | where no bar starts, in the notes or lyrics, and a wrong \barNumberCheck */
  static void checkBar(Token barCheck, int position, BarCounter bars) {
    if (barCheck.getType() == LunaLexer.NUMBER) {
      checkBarNumber(barCheck, bars.number(position));
      return;
    }
    Optional<String> error = WithoutEffect.barStartError(barCheck);
    boolean isBarStart = bars.intoBar(position) == 0 && !bars.isAfterCadenza(position);
    if (error.isPresent() && !isBarStart) {
      throw CompileError.at(barCheck, error.get());
    }
    if (bars.isAfterCadenza(position)) {
      throw CompileError.at(
          barCheck,
          "no bar starts in a cadenza or right after it: leave out this |, or write \\bar \"|\""
              + " for a barline");
    }
    int intoBar = bars.intoBar(position);
    if (intoBar != 0) {
      throw CompileError.at(barCheck, "bar check failed: this | comes " + place(position, bars));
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
  private static void checkJump(Token jump, int position, BarCounter bars, Set<Integer> barlines) {
    if (position == bars.start) {
      throw CompileError.at(jump, "a \\jump comes after a bar of music, not at the start");
    }
    int intoBar = bars.intoBar(position);
    boolean isAtBarline = intoBar == 0 && !bars.isAfterCadenza(position);
    if (isAtBarline || barlines.contains(position)) {
      return;
    }
    throw CompileError.at(
        jump,
        "a \\jump must be at the end of a bar, or at a barline such as \\bar \"||\" inside it: this"
            + " one comes "
            + place(position, bars));
  }

  /** 1/4 into a 4/4 bar, or 1/4 into a bar of 5/4 when a \partial makes it longer than others */
  static String place(int position, BarCounter bars) {
    Time time = bars.time(position);
    Optional<Integer> longTicks = bars.longBarTicks(position);
    if (!longTicks.isPresent()) {
      return fraction(bars.intoBar(position), time) + " into a " + time + " bar";
    }
    return fraction(bars.intoMusicOfBar(position), time)
        + " into a bar of "
        + fraction(longTicks.get(), time);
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
