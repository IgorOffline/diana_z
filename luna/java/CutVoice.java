package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Music.BarRest;
import luna.Music.Length;
import luna.Music.MarkGroup;
import luna.Music.Skip;
import org.antlr.v4.runtime.ParserRuleContext;

/** One of several voices, which is cut where a repeat sign comes */
final class CutVoice {
  private final List<Item> items;

  /** The first of the items that is not taken yet, and when it starts, in ticks */
  private int next = 0;

  private int position = 0;

  /** The last \change and the last \stemUp, \slurDown and so on of each kind so far */
  private final Map<String, Item> goingOn = new TreeMap<String, Item>();

  CutVoice(List<Item> items) {
    this.items = items;
  }

  /** All that is left */
  List<Item> takeRest() {
    List<Item> part = goingOn();
    part.addAll(items.subList(next, items.size()));
    return part;
  }

  /** What is until this tick, where this \repeat or \alternative has a repeat sign */
  List<Item> take(int end, ParserRuleContext repeat) {
    List<Item> part = goingOn();
    while (position < end) {
      if (position + items.get(next).ticks() > end) {
        cutRest(end - position, repeat);
      }
      Item item = items.get(next);
      if (item.direction != null) {
        goingOn.put(item.direction.getText().replaceAll("(Up|Down|Neutral)$", ""), item);
      } else if (item.staffChange != null) {
        goingOn.put("\\change", item);
      }
      part.add(item);
      position += item.ticks();
      next++;
    }
    Item last = part.get(part.size() - 1);
    if (last.tuplet != null && !last.event.length.tuplet.isLast) {
      throw goesOn(repeat);
    }
    // What belongs to the last note goes with it, and the rest is for the next part
    int i = next;
    while (i < items.size() && items.get(i).event == null) {
      if (items.get(i).isAfterNote()) {
        part.add(items.remove(i));
      } else {
        i++;
      }
    }
    return part;
  }

  private List<Item> goingOn() {
    List<Item> again = new ArrayList<Item>();
    for (Item item : goingOn.values()) {
      again.add(item.goingOn());
    }
    return again;
  }

  /** Cuts the next R or s after so many ticks; nothing else can be cut */
  private void cutRest(int ticks, ParserRuleContext repeat) {
    Item item = items.remove(next);
    int left = item.ticks() - ticks;
    MarkTokenGroup tokens = new MarkTokenGroup();
    if (item.event instanceof BarRest) {
      tokens.barRest = item.marks.barRest;
      items.add(next, Item.event(new BarRest(left, null, new MarkGroup()), tokens));
      items.add(next, Item.event(new BarRest(ticks, null, item.event.marks), item.marks));
      return;
    }
    boolean canBeWritten = ticks % SymbolReader.TICKS_PER_128TH == 0 && item.tuplet == null;
    if (!(item.event instanceof Skip) || !canBeWritten) {
      throw goesOn(repeat);
    }
    List<Length> lengths = SymbolReader.lengths(ticks, null);
    lengths.addAll(SymbolReader.lengths(left, null));
    for (int i = 0; i < lengths.size(); i++) {
      MarkGroup marks = i == 0 ? item.event.marks : new MarkGroup();
      items.add(
          next + i, Item.event(new Skip(lengths.get(i), marks), i == 0 ? item.marks : tokens));
    }
  }

  private static CompileError goesOn(ParserRuleContext repeat) {
    return CompileError.at(
        repeat,
        "a note, rest or tuplet of another voice goes on over a repeat sign of this "
            + repeat.start.getText()
            + ": it must end there");
  }
}
