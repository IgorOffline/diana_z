package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import org.antlr.v4.runtime.ParserRuleContext;

/**
 * Gives the repeats of one staff to the staves that have none, as a repeat is for the whole score:
 * their music is cut where a repeat sign comes
 */
final class SharedRepeat {
  /** The repeat signs, by how many ticks after the start of the music they are */
  private final TreeMap<Integer, List<Item>> signs = new TreeMap<Integer, List<Item>>();

  private final List<Volta> voltas;

  private SharedRepeat(List<Item> items) {
    voltas = RepeatReader.voltas(items);
    int position = 0;
    for (Item item : items) {
      if (item.isRepeat()) {
        if (!signs.containsKey(position)) {
          signs.put(position, new ArrayList<Item>());
        }
        signs.get(position).add(item);
      }
      position += item.ticks();
    }
  }

  /** The first staff with repeats gives them to those without any that have to have them */
  static void addTo(List<List<Item>> music, List<LunaParser.StaffContext> staves) {
    Optional<SharedRepeat> shared = Optional.empty();
    for (int i = 0; i < music.size() && !shared.isPresent(); i++) {
      if (!PassingStaff.isOne(staves.get(i)) && !RepeatReader.voltas(music.get(i)).isEmpty()) {
        shared = Optional.of(new SharedRepeat(music.get(i)));
      }
    }
    if (!shared.isPresent()) {
      return;
    }
    for (int i = 0; i < music.size(); i++) {
      List<Item> items = music.get(i);
      boolean hasNone = RepeatReader.voltas(items).isEmpty();
      if (hasNone && RepeatReader.needsRepeats(items, staves.get(i))) {
        music.set(i, shared.get().in(items, i + 1));
      }
    }
  }

  /**
   * The signs for a staff that lasts for so many ticks: it has no repeat that starts after its end
   */
  private TreeMap<Integer, List<Item>> until(int ticks, int staff) {
    TreeMap<Integer, List<Item>> until = new TreeMap<Integer, List<Item>>();
    int last = 0;
    for (Volta volta : voltas) {
      if (volta.start >= ticks) {
        continue;
      }
      if (volta.end > ticks) {
        throw CompileError.at(
            volta.ctx,
            "staff "
                + staff
                + " ends in the middle of this repeat, which is for all staves: fill it up with"
                + " rests, or with s for silence");
      }
      last = Math.max(last, volta.end);
    }
    for (Map.Entry<Integer, List<Item>> entry : signs.headMap(last, true).entrySet()) {
      List<Item> items = new ArrayList<Item>();
      for (Item item : entry.getValue()) {
        // The next repeat may start where this staff ends
        if (entry.getKey() < ticks || !item.repeatStart.isPresent()) {
          items.add(item);
        }
      }
      if (!items.isEmpty()) {
        until.put(entry.getKey(), items);
      }
    }
    return until;
  }

  private List<Item> in(List<Item> items, int staff) {
    checkNoPassingStaff(items);
    TreeMap<Integer, List<Item>> left = until(Item.ticks(items), staff);
    List<Item> cut = new ArrayList<Item>();
    List<Boolean> goesBack = new ArrayList<Boolean>();
    int position = 0;
    int next = 0;
    while (next < items.size()) {
      Item item = items.get(next);
      if (left.containsKey(position) && !StaffPartReader.endsThere(item)) {
        addSigns(left.remove(position), cut, goesBack);
      }
      if (item.time.isPresent() && goesBack.contains(true)) {
        RepeatReader.checkNoTime(items.subList(next, next + 1));
      }
      int end = item.otherVoices.isEmpty() ? next : endOfVoices(items, next);
      int ticks = Item.ticks(items.subList(next, end + 1));
      TreeMap<Integer, List<Item>> inside = new TreeMap<Integer, List<Item>>();
      for (Integer place :
          new ArrayList<Integer>(left.subMap(position, false, position + ticks, false).keySet())) {
        inside.put(place - position, left.remove(place));
      }
      if (inside.isEmpty()) {
        cut.addAll(items.subList(next, end + 1));
      } else if (end > next) {
        cut.addAll(voices(items.subList(next, end + 1), inside, goesBack));
      } else {
        addCut(item, inside, cut, goesBack);
      }
      position += ticks;
      next = end + 1;
    }
    if (left.containsKey(position)) {
      addSigns(left.get(position), cut, goesBack);
    }
    return cut;
  }

  private static void addSigns(List<Item> signs, List<Item> cut, List<Boolean> goesBack) {
    for (Item sign : signs) {
      cut.add(sign);
      VoiceReader.follow(sign, goesBack);
    }
  }

  private static int endOfVoices(List<Item> items, int start) {
    int end = start + 1;
    while (!items.get(end).isVoicesEdge) {
      end++;
    }
    return end;
  }

  /** From the start of several voices to their end, with these signs in them */
  private static List<Item> voices(
      List<Item> items, TreeMap<Integer, List<Item>> signs, List<Boolean> goesBack) {
    Item start = items.get(0);
    List<List<Item>> voices = new ArrayList<List<Item>>();
    voices.add(new ArrayList<Item>(items.subList(1, items.size() - 1)));
    for (List<Item> voice : start.otherVoices) {
      voices.add(new ArrayList<Item>(voice));
    }
    List<Item> cut = VoiceReader.cut(voices, signs, goesBack);
    for (Item item : cut) {
      item.isSameVoice = start.isSameVoice && item.isVoicesEdge;
      item.hasInnerVoices = start.hasInnerVoices && !item.otherVoices.isEmpty();
    }
    return cut;
  }

  /** An R or s that goes on over these signs */
  private static void addCut(
      Item item, TreeMap<Integer, List<Item>> signs, List<Item> cut, List<Boolean> goesBack) {
    int position = 0;
    Item left = item;
    for (Map.Entry<Integer, List<Item>> entry : signs.entrySet()) {
      ParserRuleContext repeat = VoiceReader.repeatAt(entry.getValue()).get();
      List<Item> parts = CutVoice.cut(left, entry.getKey() - position, repeat);
      int ticks = 0;
      int next = 0;
      while (ticks < entry.getKey() - position) {
        ticks += parts.get(next).ticks();
        next++;
      }
      cut.addAll(parts.subList(0, next));
      addSigns(entry.getValue(), cut, goesBack);
      List<Item> after = parts.subList(next, parts.size());
      // A silence may need several lengths
      left = after.get(after.size() - 1);
      cut.addAll(after.subList(0, after.size() - 1));
      position = entry.getKey() + Item.ticks(after) - left.ticks();
    }
    cut.add(left);
  }

  /** A staff that starts in the middle of the music cannot be in a repeat */
  private void checkNoPassingStaff(List<Item> items) {
    int position = 0;
    for (Item item : items) {
      if (item.passingStaff.isPresent()) {
        PassingStaff staff = item.passingStaff.get();
        for (Volta volta : voltas) {
          if (position < volta.end && position + Item.ticks(staff.items) > volta.start) {
            throw CompileError.at(
                staff.ctx,
                "another staff has a repeat at the same time, which is for all staves, and a staff"
                    + " cannot start in the middle of one");
          }
        }
      }
      position += item.ticks();
    }
  }
}
