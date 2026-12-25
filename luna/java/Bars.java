package luna;

import java.util.TreeMap;
import luna.Music.Length;
import luna.Music.Time;

/** Where the bars of a staff or music block are, through all changes of its \time */
final class Bars {

  /** By the position each one starts at, which is where a bar starts */
  private final TreeMap<Integer, Time> times = new TreeMap<Integer, Time>();

  /** Where the music starts: 0, or later in the first bar when it has a pickup */
  final int start;

  Bars(Time first, Length pickup) {
    times.put(0, first);
    start = pickup == null ? 0 : first.barTicks() - pickup.ticks();
  }

  void change(int position, Time time) {
    times.put(position, time);
  }

  /** The \time that holds at this position */
  Time time(int position) {
    return times.floorEntry(position).getValue();
  }

  /** How far this position is into its bar, in ticks: 0 where one starts */
  int intoBar(int position) {
    return (position - times.floorKey(position)) % time(position).barTicks();
  }
}
