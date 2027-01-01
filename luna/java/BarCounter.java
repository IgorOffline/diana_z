package luna;

import java.util.Optional;
import java.util.TreeMap;
import luna.Sheet.Time;
import luna.Timing.Length;

/**
 * Where the bars of a staff or music block are, through all changes of its \time
 *
 * <p>The time in a cadenza is not counted: a bar that it interrupts goes on after it. A \partial
 * says how much later its bar ends
 */
final class BarCounter {

  static final int OPEN_END = Integer.MAX_VALUE;

  /**
   * The time of the bars from each of these positions on, not counting cadenzas; each is where a
   * bar starts, and so is the end of the bar of each \partial
   */
  private final TreeMap<Integer, Time> times = new TreeMap<Integer, Time>();

  /** Where each cadenza ends, by where it starts */
  private final TreeMap<Integer, Integer> cadenzas = new TreeMap<Integer, Integer>();

  /** Where the bar of each \partial starts, by where that one is, not counting cadenzas */
  private final TreeMap<Integer, Integer> partials = new TreeMap<Integer, Integer>();

  /** Where the music starts: 0, or later in the first bar when it has a pickup */
  final int start;

  /** A pickup is not counted as a bar */
  private final int firstNumber;

  BarCounter(Time first, Optional<Length> pickup) {
    times.put(0, first);
    firstNumber = pickup.isPresent() ? 0 : 1;
    start = pickup.isPresent() ? first.barTicks() - pickup.get().ticks() : 0;
  }

  /** All of these are added before anything else is added or asked */
  void addCadenza(int from, int to) {
    cadenzas.put(from, to);
  }

  /** A bar starts here, with this time; added in order, together with each \partial */
  void change(int position, Time time) {
    startBar(counted(position), time);
  }

  /** The bar that this position is in ends so many ticks later */
  void addPartial(int position, int ticks) {
    Time time = time(position);
    int counted = counted(position);
    partials.put(counted, counted - intoBar(position));
    startBar(counted + ticks, time);
  }

  private void startBar(int counted, Time time) {
    // Where the bar of a \partial would have ended without this
    times.tailMap(counted - 1, false).clear();
    times.put(counted, time);
  }

  Time time(int position) {
    return times.floorEntry(counted(position)).getValue();
  }

  /**
   * How far this position is into its bar, in ticks: 0 where one starts, and all through a cadenza
   * that starts there
   */
  int intoBar(int position) {
    int counted = counted(position);
    int start = times.floorKey(counted);
    Optional<Integer> partial = Optional.ofNullable(partials.floorKey(counted));
    if (partial.isPresent() && partial.get() >= start) {
      return counted - partials.get(partial.get());
    }
    return (counted - start) % time(position).barTicks();
  }

  /** The number of the bar that this position is in, where the first whole one is 1 */
  int number(int position) {
    int counted = counted(position);
    int number = firstNumber;
    int last = times.firstKey();
    for (int next : times.headMap(counted, true).tailMap(last, false).keySet()) {
      number += barsBetween(last, next);
      last = next;
    }
    number += wholeBars(last, counted);
    return firstNumber == 0 ? Math.max(number, 1) : number;
  }

  /** How many bars there are from where one starts to where another one does */
  private int barsBetween(int from, int to) {
    int whole = wholeBars(from, to);
    // The bar of a \partial ends with it, however long it is
    return partials.subMap(from, to).isEmpty() ? whole : whole + 1;
  }

  /** How many bars are over between the start of one and this place, without that of a \partial */
  private int wholeBars(int from, int to) {
    Optional<Integer> partial = Optional.ofNullable(partials.ceilingKey(from));
    boolean isBefore = partial.isPresent() && partial.get() < to;
    int end = isBefore ? partial.get() : to;
    return (end - from) / times.get(from).barTicks();
  }

  boolean isSameBar(int position, int other) {
    return counted(position) - intoBar(position) == counted(other) - intoBar(other);
  }

  boolean isAfterCadenza(int position) {
    Optional<Integer> from = Optional.ofNullable(cadenzas.lowerKey(position));
    return from.isPresent() && cadenzas.get(from.get()) >= position;
  }

  /** Whether some of a cadenza is between these positions, or right before them */
  boolean hasCadenza(int from, int to) {
    Optional<Integer> start = Optional.ofNullable(cadenzas.lowerKey(to));
    return start.isPresent() && cadenzas.get(start.get()) >= from;
  }

  private int counted(int position) {
    int counted = position;
    for (int from : cadenzas.headMap(position).keySet()) {
      counted -= Math.min(position, cadenzas.get(from)) - from;
    }
    return counted;
  }
}
