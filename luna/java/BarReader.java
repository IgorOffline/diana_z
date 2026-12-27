package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Music.Length;
import luna.Music.Time;

/** Works out the bars of all staves together, from every \time, \partial and \cadenzaOn in them */
final class BarReader {
  private static final Time DEFAULT_TIME = new Time(4, "4");

  /**
   * Adds a \partial before all notes and rests to the settings; every other one needs a note or
   * rest after it, and there is only one at a time
   */
  static void findPickup(List<Item> items, StaffSetup settings) {
    boolean isAtStart = true;
    LunaParser.PickupContext last = settings.pickup;
    for (Item item : items) {
      if (item.event != null) {
        isAtStart = false;
        last = null;
      }
      if (item.pickup == null) {
        continue;
      }
      if (last != null) {
        throw CompileError.at(
            item.pickup,
            "\\partial given twice in one staff, first on line " + last.start.getLine());
      }
      last = item.pickup;
      if (isAtStart) {
        settings.pickup = item.pickup;
      }
    }
    if (last != null && !isAtStart) {
      throw StaffCheck.nothingFollows(last);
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
        if (item.pickup == null || position == 0) {
          continue;
        }
        LunaParser.PickupContext other = partials.get(position);
        if (other != null && ticks(other) != ticks(item.pickup)) {
          throw anotherPartial(item.pickup);
        }
        partials.put(position, item.pickup);
      }
    }
    return partials;
  }

  static int ticks(LunaParser.PickupContext partial) {
    return SymbolReader.written(partial.length()).ticks();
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

  /** The \time that the staves start with, null when none of them gives one */
  static LunaParser.TimeSignatureContext sharedTime(List<StaffSetup> settings) {
    LunaParser.TimeSignatureContext shared = null;
    for (StaffSetup staff : settings) {
      if (staff.time == null) {
        continue;
      }
      Time time = SymbolReader.time(staff.time);
      if (shared != null && !time.isSame(SymbolReader.time(shared))) {
        throw CompileError.at(
            staff.time,
            "\\time "
                + time
                + " after \\time "
                + SymbolReader.time(shared)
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
    LunaParser.TimeSignatureContext last = null;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addTimesFrom(position, voice, times);
      }
      if (item.event != null) {
        last = null;
      } else if (item.time != null) {
        last = item.time;
      }
      position += item.ticks();
    }
    if (last != null) {
      throw StaffCheck.nothingFollows(last);
    }
  }

  /** Adds those of the items of one voice, the first of which starts at this position */
  private static void addTimesFrom(
      int position, List<Item> items, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    for (Item item : items) {
      if (item.time != null) {
        LunaParser.TimeSignatureContext other = times.put(position, item.time);
        if (other != null && !SymbolReader.time(other).isSame(SymbolReader.time(item.time))) {
          throw CompileError.at(
              item.time,
              "another \\time starts at the same time, on line "
                  + other.start.getLine()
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
    Cadenza open = null;
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.startsCadenza()) {
        if (open != null) {
          throw CompileError.at(
              item.cadenza,
              "this \\cadenzaOn is inside the cadenza from line "
                  + open.token.getLine()
                  + ": that one must end with a \\cadenzaOff first");
        }
        open = new Cadenza(item.cadenza, position);
        cadenzas.add(open);
      } else if (item.endsCadenza()) {
        if (open == null) {
          throw CompileError.at(
              item.cadenza, "this \\cadenzaOff ends nothing: a \\cadenzaOn must be before it");
        }
        if (position == open.start) {
          throw emptyCadenza(open);
        }
        open.end = position;
        open = null;
      }
    }
    if (open != null && position == open.start) {
      throw emptyCadenza(open);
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
      Length pickup) {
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
    if (ending.endingStart.first > 1) {
      bars.change(position, time);
    } else if (bars.intoBar(position) != 0) {
      throw CompileError.at(
          ending.endings,
          "\\alternative must come at the start of a bar: this one comes "
              + BarCheck.fraction(bars.intoBar(position), time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** Adds every ending in these items to endings, by how many ticks after the start it is */
  static void addEndings(List<Item> items, TreeMap<Integer, Item> endings) {
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.endingStart != null) {
        endings.put(position, item);
      }
    }
  }

  /** The \partial of the staves, null when none of them gives one */
  static Length sharedPickup(List<StaffSetup> settings, Time time) {
    Length shared = null;
    for (StaffSetup staff : settings) {
      if (staff.pickup == null) {
        continue;
      }
      Length pickup = SymbolReader.written(staff.pickup.length());
      if (shared != null && pickup.ticks() != shared.ticks()) {
        throw anotherPartial(staff.pickup);
      }
      checkShorterThanBar(staff.pickup, time);
      shared = pickup;
    }
    return shared;
  }
}
