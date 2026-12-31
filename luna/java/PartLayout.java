package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import java.util.TreeSet;

/**
 * Where the notes and rests of a \partCombine are: in the only voice of the staff, or in two of
 * them wherever the parts are apart or something of one goes on when something of the other starts
 */
final class PartLayout {
  /** What starts at each tick, for the first voice and for the second one */
  private final List<TreeMap<Integer, Item>> events =
      Arrays.asList(new TreeMap<Integer, Item>(), new TreeMap<Integer, Item>());

  /** Each \key, \bar and so on, by the tick that it is at */
  private final TreeMap<Integer, List<Item>> signs = new TreeMap<Integer, List<Item>>();

  /** The ticks of notes that a slur or line goes on to while the parts are apart */
  private final TreeSet<Integer> kept = new TreeSet<Integer>();

  /** How long all of it is */
  private final int end;

  /** A stretch between two ticks where nothing goes on over either */
  private static final class Stretch {
    final int start;
    boolean hasTwoVoices;

    Stretch(int start, boolean hasTwoVoices) {
      this.start = start;
      this.hasTwoVoices = hasTwoVoices;
    }
  }

  PartLayout(int end) {
    this.end = end;
  }

  void add(int voice, int tick, Item item) {
    events.get(voice).put(tick, item);
  }

  /** Something goes on in the voice of one part from one of these ticks to the other */
  void keepTwoVoices(int from, int to) {
    for (int tick = from; tick <= to; tick++) {
      kept.add(tick);
    }
  }

  void addSign(int tick, Item sign) {
    if (!signs.containsKey(tick)) {
      signs.put(tick, new ArrayList<Item>());
    }
    signs.get(tick).add(sign);
  }

  boolean hasSign(int tick, Item sign) {
    for (Item each : signsAt(tick)) {
      if (each.written.get().getText().equals(sign.written.get().getText())) {
        // A \transpose around only one part gives it another key
        return !sign.key.isPresent() || each.key.get().key.isSame(sign.key.get().key);
      }
    }
    return false;
  }

  private List<Item> signsAt(int tick) {
    return signs.containsKey(tick) ? signs.get(tick) : new ArrayList<Item>();
  }

  List<Item> items() {
    List<Stretch> stretches = stretches();
    List<Item> items = new ArrayList<Item>();
    int i = 0;
    while (i < stretches.size()) {
      Stretch stretch = stretches.get(i);
      items.addAll(signsAt(stretch.start));
      int next = i + 1;
      while (stretch.hasTwoVoices && next < stretches.size() && stretches.get(next).hasTwoVoices) {
        next++;
      }
      int stop = next < stretches.size() ? stretches.get(next).start : end;
      if (stretch.hasTwoVoices) {
        items.addAll(VoiceReader.together(twoVoices(stretch.start, stop)));
      } else if (events.get(1).containsKey(stretch.start)) {
        items.add(events.get(1).get(stretch.start));
      } else if (events.get(0).containsKey(stretch.start)) {
        items.add(events.get(0).get(stretch.start));
      } else {
        items.addAll(PartCombineReader.silence(stop - stretch.start));
      }
      i = next;
    }
    items.addAll(signsAt(end));
    return items;
  }

  private List<Stretch> stretches() {
    TreeSet<Integer> ticks = new TreeSet<Integer>();
    TreeSet<Integer> inside = new TreeSet<Integer>();
    ticks.add(0);
    for (TreeMap<Integer, Item> voice : events) {
      for (Map.Entry<Integer, Item> each : voice.entrySet()) {
        ticks.add(each.getKey());
        ticks.add(each.getKey() + each.getValue().ticks());
      }
    }
    ticks.addAll(signs.keySet());
    ticks.remove(end);
    for (TreeMap<Integer, Item> voice : events) {
      for (Map.Entry<Integer, Item> each : voice.entrySet()) {
        int stop = each.getKey() + each.getValue().ticks();
        inside.addAll(ticks.subSet(each.getKey() + 1, stop));
      }
    }
    List<Stretch> stretches = new ArrayList<Stretch>();
    for (int tick : ticks) {
      if (!inside.contains(tick)) {
        stretches.add(new Stretch(tick, false));
      }
    }
    for (int i = 0; i < stretches.size(); i++) {
      int start = stretches.get(i).start;
      int stop = i + 1 < stretches.size() ? stretches.get(i + 1).start : end;
      stretches.get(i).hasTwoVoices = needsTwoVoices(start, stop, inside);
    }
    joinVoices(stretches);
    return stretches;
  }

  private boolean needsTwoVoices(int start, int stop, TreeSet<Integer> inside) {
    boolean isAlone = inside.subSet(start, stop).isEmpty() && kept.subSet(start, stop).isEmpty();
    for (TreeMap<Integer, Item> voice : events) {
      for (Item item : voice.subMap(start, stop).values()) {
        isAlone &= item.partVoice.get().isAlone();
      }
    }
    return !isAlone;
  }

  /** So that slurs and beams never go into or out of two voices: what is in one stays together */
  private void joinVoices(List<Stretch> stretches) {
    for (int i = 1; i < stretches.size(); i++) {
      if (stretches.get(i - 1).hasTwoVoices && isOneVoice(stretches.get(i).start)) {
        stretches.get(i).hasTwoVoices = true;
      }
    }
    for (int i = stretches.size() - 1; i > 0; i--) {
      if (stretches.get(i).hasTwoVoices && isOneVoice(stretches.get(i).start)) {
        stretches.get(i - 1).hasTwoVoices = true;
      }
    }
  }

  /** Whether some voice goes on from before this tick to after it */
  private boolean isOneVoice(int tick) {
    for (TreeMap<Integer, Item> voice : events) {
      if (voice.containsKey(tick) && !voice.headMap(tick).isEmpty()) {
        Map.Entry<Integer, Item> before = voice.lowerEntry(tick);
        boolean isNext = before.getKey() + before.getValue().ticks() == tick;
        Optional<PartVoice> now = voice.get(tick).partVoice;
        if (isNext && now.get().isAlone() && now.equals(before.getValue().partVoice)) {
          return true;
        }
      }
    }
    return false;
  }

  private List<List<Item>> twoVoices(int start, int stop) {
    List<List<Item>> voices = new ArrayList<List<Item>>();
    for (int i = 0; i < 2; i++) {
      List<Item> voice = new ArrayList<Item>();
      TreeSet<Integer> ticks = new TreeSet<Integer>(events.get(i).subMap(start, stop).keySet());
      if (i == 0) {
        ticks.addAll(signs.subMap(start, false, stop, false).keySet());
      }
      int position = start;
      for (int tick : ticks) {
        // A sign may also be inside a note of its voice, when it is for a rest that is not drawn
        voice.addAll(PartCombineReader.silence(tick - position));
        position = Math.max(position, tick);
        if (i == 0 && tick > start) {
          voice.addAll(signsAt(tick));
        }
        if (events.get(i).containsKey(tick)) {
          voice.add(events.get(i).get(tick));
          position = tick + events.get(i).get(tick).ticks();
        }
      }
      voice.addAll(PartCombineReader.silence(stop - position));
      voices.add(voice);
    }
    return voices;
  }
}
