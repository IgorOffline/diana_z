package luna;

import java.util.TreeMap;
import luna.Music.Length;
import luna.Music.Time;

/**
 * Where the bars of a staff or music block are, through all changes of its \time
 *
 * <p>The time in a cadenza is not counted: a bar that it interrupts goes on after it. A \partial
 * says how much later its bar ends
 */
final class BarCounter {

  /** Until the end of the music */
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

  BarCounter(Time first, Length pickup) {
    times.put(0, first);
    start = pickup == null ? 0 : first.barTicks() - pickup.ticks();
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

  /** The \time that holds at this position */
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
    Integer partial = partials.floorKey(counted);
    if (partial != null && partial >= start) {
      return counted - partials.get(partial);
    }
    return (counted - start) % time(position).barTicks();
  }

  boolean isSameBar(int position, int other) {
    return counted(position) - intoBar(position) == counted(other) - intoBar(other);
  }

  /** Whether some of a cadenza is right before this position */
  boolean isAfterCadenza(int position) {
    Integer from = cadenzas.lowerKey(position);
    return from != null && cadenzas.get(from) >= position;
  }

  /** Whether some of a cadenza is between these positions, or right before them */
  boolean hasCadenza(int from, int to) {
    Integer start = cadenzas.lowerKey(to);
    return start != null && cadenzas.get(start) >= from;
  }

  /** The position without the time in the cadenzas before it */
  private int counted(int position) {
    int counted = position;
    for (int from : cadenzas.headMap(position).keySet()) {
      counted -= Math.min(position, cadenzas.get(from)) - from;
    }
    return counted;
  }
}
