package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Sheet.Time;
import luna.Timing.Length;

/** Works out the bars of all staves together, from every \time, \partial and \cadenzaOn in them */
final class BarReader {
  private static final Time DEFAULT_TIME = new Time(4, "4", new ArrayList<Integer>());

  /**
   * Adds a \partial before all notes and rests to the settings; every other one needs a note or
   * rest after it, and there is only one at a time
   */
  static void findPickup(List<Item> items, StaffSetup settings) {
    boolean isAtStart = true;
    Optional<LunaParser.PickupContext> last = settings.pickup;
    for (Item item : items) {
      if (item.event.isPresent()) {
        isAtStart = false;
        last = Optional.empty();
      }
      if (!item.pickup.isPresent()) {
        continue;
      }
      if (last.isPresent()) {
        throw CompileError.at(
            item.pickup.get(),
            "\\partial given twice in one staff, first on line " + last.get().start.getLine());
      }
      last = item.pickup;
      if (isAtStart) {
        settings.pickup = item.pickup;
      }
    }
    if (last.isPresent() && !isAtStart) {
      throw StaffCheck.nothingFollows(last.get());
    }
  }

  /**
   * Every \partial after the start of the music, by how many ticks after it is; all staves share
   * them
   */
  static TreeMap<Integer, LunaParser.PickupContext> partials(List<List<Item>> music) {
    TreeMap<Integer, LunaParser.PickupContext> partials =
        new TreeMap<Integer, LunaParser.PickupContext>();
    for (List<Item> staff : music) {
      int position = 0;
      for (Item item : staff) {
        position += item.ticks();
        if (!item.pickup.isPresent() || position == 0) {
          continue;
        }
        boolean isOther =
            partials.containsKey(position)
                && ticks(partials.get(position)) != ticks(item.pickup.get());
        if (isOther) {
          throw anotherPartial(item.pickup.get());
        }
        partials.put(position, item.pickup.get());
      }
    }
    return partials;
  }

  static int ticks(LunaParser.PickupContext partial) {
    return length(partial).ticks();
  }

  /** Three eighths for a \partial 8*3 */
  static Length length(LunaParser.PickupContext partial) {
    Length length = SymbolReader.written(partial.length());
    return Tree.has(partial.factor) ? SymbolReader.multiplied(length, partial.factor) : length;
  }

  private static CompileError anotherPartial(LunaParser.PickupContext partial) {
    return CompileError.at(
        partial, "another staff has another \\partial: all staves of a score share one");
  }

  private static void checkShorterThanBar(LunaParser.PickupContext partial, Time time) {
    if (ticks(partial) >= time.barTicks()) {
      throw CompileError.at(
          partial, "a \\partial must be shorter than a bar, which is " + time + " here");
    }
  }

  /** The \time that the staves start with, empty when none of them gives one */
  static Optional<LunaParser.TimeSignatureContext> sharedTime(List<StaffSetup> settings) {
    Optional<LunaParser.TimeSignatureContext> shared = Optional.empty();
    for (StaffSetup staff : settings) {
      if (!staff.time.isPresent()) {
        continue;
      }
      Time time = SymbolReader.time(staff.time.get());
      if (shared.isPresent() && !time.isSame(SymbolReader.time(shared.get()))) {
        throw CompileError.at(
            staff.time.get(),
            "\\time "
                + time.written()
                + " after \\time "
                + SymbolReader.time(shared.get()).written()
                + " in another staff: all staves of a score share one");
      }
      shared = staff.time;
    }
    return shared;
  }

  /**
   * Adds every \time between these items to times, by how many ticks after the start of the music
   * it comes: there is only one at a time, and it needs a note or rest after it
   */
  static void addTimes(List<Item> items, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    addTimesFrom(0, items, times);
    int position = 0;
    Optional<LunaParser.TimeSignatureContext> last = Optional.empty();
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addTimesFrom(position, voice, times);
      }
      if (item.event.isPresent()) {
        last = Optional.empty();
      } else if (item.time.isPresent()) {
        last = item.time;
      }
      position += item.ticks();
    }
    if (last.isPresent()) {
      throw StaffCheck.nothingFollows(last.get());
    }
  }

  private static void addTimesFrom(
      int position, List<Item> items, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    for (Item item : items) {
      if (item.time.isPresent()) {
        Optional<LunaParser.TimeSignatureContext> other =
            Optional.ofNullable(times.put(position, item.time.get()));
        boolean isOther =
            other.isPresent()
                && !SymbolReader.time(other.get()).isSame(SymbolReader.time(item.time.get()));
        if (isOther) {
          throw CompileError.at(
              item.time.get(),
              "another \\time starts at the same time, on line "
                  + other.get().start.getLine()
                  + ": all staves of a score share one");
        }
      }
      position += item.ticks();
    }
  }

  /** The cadenzas of all staves: each of them is for the whole score, whichever staff it is in */
  static List<Cadenza> sharedCadenzas(List<List<Item>> music) {
    List<Cadenza> shared = new ArrayList<Cadenza>();
    for (List<Item> staff : music) {
      for (Cadenza cadenza : cadenzas(staff)) {
        boolean isNew = true;
        for (Cadenza other : shared) {
          if (cadenza.start == other.start && cadenza.end == other.end) {
            isNew = false;
          } else if (cadenza.start < other.end && other.start < cadenza.end) {
            throw CompileError.at(
                cadenza.token,
                "another cadenza is at the same time, from line "
                    + other.token.getLine()
                    + ": all staves of a score share one, so write it in only one of them, or as"
                    + " long in each");
          }
        }
        if (isNew) {
          shared.add(cadenza);
        }
      }
    }
    return shared;
  }

  private static List<Cadenza> cadenzas(List<Item> items) {
    List<Cadenza> cadenzas = new ArrayList<Cadenza>();
    Optional<Cadenza> open = Optional.empty();
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.startsCadenza()) {
        if (open.isPresent()) {
          throw CompileError.at(
              item.cadenza.get(),
              "this \\cadenzaOn is inside the cadenza from line "
                  + open.get().token.getLine()
                  + ": that one must end with a \\cadenzaOff first");
        }
        Cadenza started = new Cadenza(item.cadenza.get(), position);
        cadenzas.add(started);
        open = Optional.of(started);
      } else if (item.endsCadenza()) {
        if (!open.isPresent()) {
          throw CompileError.at(
              item.cadenza.get(),
              "this \\cadenzaOff ends nothing: a \\cadenzaOn must be before it");
        }
        if (position == open.get().start) {
          throw emptyCadenza(open.get());
        }
        open.get().end = position;
        open = Optional.empty();
      }
    }
    if (open.isPresent() && position == open.get().start) {
      throw emptyCadenza(open.get());
    }
    return cadenzas;
  }

  private static CompileError emptyCadenza(Cadenza cadenza) {
    return CompileError.at(
        cadenza.token, "nothing is played in this cadenza: a note or rest must follow");
  }

  /** The \time at the start of the music, 4/4 when there is none */
  static Time firstTime(TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    return times.containsKey(0) ? SymbolReader.time(times.get(0)) : DEFAULT_TIME;
  }

  /**
   * Every \time after the first one must come at the start of a bar, and so must a first ending;
   * the others start one, even when the ending before them stopped inside a bar
   *
   * @param endings every ending of the score, by how many ticks after the start of the music it is
   */
  static BarCounter bars(
      TreeMap<Integer, LunaParser.TimeSignatureContext> times,
      TreeMap<Integer, Item> endings,
      List<Cadenza> cadenzas,
      TreeMap<Integer, LunaParser.PickupContext> partials,
      Optional<Length> pickup) {
    BarCounter bars = new BarCounter(firstTime(times), pickup);
    for (Cadenza cadenza : cadenzas) {
      boolean isOpen = cadenza.end == BarCounter.OPEN_END;
      bars.addCadenza(
          bars.start + cadenza.start, isOpen ? BarCounter.OPEN_END : bars.start + cadenza.end);
    }
    TreeSet<Integer> places = new TreeSet<Integer>(times.keySet());
    places.addAll(endings.keySet());
    places.addAll(partials.keySet());
    for (Integer ticks : places) {
      int position = bars.start + ticks;
      if (endings.containsKey(ticks)) {
        addEnding(bars, position, endings.get(ticks));
      }
      if (ticks > 0 && times.containsKey(ticks)) {
        addTime(bars, position, times.get(ticks));
      }
      if (partials.containsKey(ticks)) {
        LunaParser.PickupContext partial = partials.get(ticks);
        checkShorterThanBar(partial, bars.time(position));
        bars.addPartial(position, ticks(partial));
      }
    }
    return bars;
  }

  private static void addTime(BarCounter bars, int position, LunaParser.TimeSignatureContext ctx) {
    int intoBar = bars.intoBar(position);
    if (intoBar != 0) {
      Time before = bars.time(position);
      throw CompileError.at(
          ctx,
          "a \\time must come at the start of a bar: this one comes "
              + BarCheck.fraction(intoBar, before)
              + " into a "
              + before
              + " bar");
    }
    bars.change(position, SymbolReader.time(ctx));
  }

  private static void addEnding(BarCounter bars, int position, Item ending) {
    Time time = bars.time(position);
    if (!ending.endingStart.get().isFirst()) {
      bars.change(position, time);
    } else if (bars.intoBar(position) != 0) {
      throw CompileError.at(
          ending.endings.get(),
          "\\alternative must come at the start of a bar: this one comes "
              + BarCheck.fraction(bars.intoBar(position), time)
              + " into a "
              + time
              + " bar");
    }
  }

  static void addEndings(List<Item> items, TreeMap<Integer, Item> endings) {
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.endingStart.isPresent()) {
        endings.put(position, item);
      }
    }
  }

  /** The \partial of the staves, empty when none of them gives one */
  static Optional<Length> sharedPickup(List<StaffSetup> settings, Time time) {
    Optional<Length> shared = Optional.empty();
    for (StaffSetup staff : settings) {
      if (!staff.pickup.isPresent()) {
        continue;
      }
      Length pickup = length(staff.pickup.get());
      if (shared.isPresent() && pickup.ticks() != shared.get().ticks()) {
        throw anotherPartial(staff.pickup.get());
      }
      checkShorterThanBar(staff.pickup.get(), time);
      shared = Optional.of(pickup);
    }
    return shared;
  }
}
