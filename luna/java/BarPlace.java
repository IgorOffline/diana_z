package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Optional;
import java.util.TreeMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Sheet.Time;
import luna.Timing.Length;

/**
 * How much later the bar around a \partial 4 ends, or around a \set Timing.measurePosition =
 * \musicLength 2., which says how much of the bar is over instead: in 4/4 both are the same
 */
final class BarPlace {
  /** The numbers of a (ly:make-moment 3/4), which may also be 3 4 */
  private static final Pattern MOMENT = Pattern.compile("([0-9]+)[ \t\r\n/]+([0-9]+)");

  private static final int MOST_DOTS = 2;

  private BarPlace() {}

  /** Whether it says how much of the bar is over, and not how much of it comes */
  static boolean isFromStart(LunaParser.PickupContext partial) {
    return partial.start.getType() != LunaLexer.PARTIAL;
  }

  /** The time here, by where each one starts */
  static Time time(TreeMap<Integer, LunaParser.TimeSignatureContext> times, int position) {
    Optional<Integer> start = Optional.ofNullable(times.floorKey(position));
    return start.isPresent()
        ? SymbolReader.time(times.get(start.get()))
        : BarReader.firstTime(times);
  }

  /** What is still to come of the bar, in this time */
  static Length rest(LunaParser.PickupContext partial, Time time) {
    if (!isFromStart(partial)) {
      return written(partial);
    }
    int rest = time.barTicks() - ticks(partial);
    if (rest <= 0) {
      throw CompileError.at(
          partial,
          "nothing of a "
              + time.written()
              + " bar is left here: this must be shorter than the bar, as in \\set"
              + " Timing.measurePosition = \\musicLength 4");
    }
    return ofTicks(rest);
  }

  static boolean isSame(LunaParser.PickupContext one, LunaParser.PickupContext other) {
    return isFromStart(one) == isFromStart(other) && ticks(one) == ticks(other);
  }

  /** At the start the bar would be number 1, where that of a \partial has no number */
  static void checkNotAtStart(LunaParser.PickupContext partial) {
    if (isFromStart(partial)) {
      throw CompileError.at(
          partial,
          "a \\set Timing.measurePosition is not supported at the start of the music: write how"
              + " long the first bar is, as in \\partial 2.");
    }
  }

  private static int ticks(LunaParser.PickupContext partial) {
    if (!Tree.has(partial.MOMENT())) {
      return written(partial).ticks();
    }
    Matcher moment = MOMENT.matcher(partial.MOMENT().getText());
    moment.find();
    long parts = SymbolReader.factor(moment.group(2));
    long ticks = (long) SymbolReader.factor(moment.group(1)) * SymbolReader.TICKS_PER_WHOLE;
    if (parts == 0 || ticks % parts != 0 || ticks / parts > Integer.MAX_VALUE) {
      throw CompileError.at(
          partial.MOMENT().getSymbol(),
          "there is no such place in a bar: write a fraction of a whole note, such as 3/4");
    }
    return (int) (ticks / parts);
  }

  /** Three eighths for a \partial 8*3 */
  private static Length written(LunaParser.PickupContext partial) {
    Length length = SymbolReader.written(partial.length());
    return Tree.has(partial.factor) ? SymbolReader.multiplied(length, partial.factor) : length;
  }

  /** As one note, such as a dotted half, or else as a part of a whole one */
  private static Length ofTicks(int ticks) {
    for (String duration : Music.DURATIONS.values()) {
      for (int dots = 0; dots <= MOST_DOTS; dots++) {
        Length length = new Length(duration, dots);
        if (length.ticks() == ticks) {
          return length;
        }
      }
    }
    int whole = SymbolReader.TICKS_PER_WHOLE;
    int common = SymbolReader.commonDivisor(ticks, whole);
    return new Length("Whole", 0).multiplied(ticks / common, whole / common);
  }
}
