package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.TreeSet;
import luna.Music.Event;
import luna.Music.Pitch;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Finds out how the two parts of a \partCombine go together at each moment where something starts
 * in one of them: in three rounds over all moments, where each one goes by what the round before
 * found
 */
final class PartMoments {
  /** How far apart two notes on one stem may be, in steps of the staff: a ninth */
  private static final int MOST_STEPS = 8;

  /** Each moment in ticks after the start */
  final List<Integer> ticks;

  /** What is found for each moment; empty as long as it goes by a later one */
  private final List<Optional<PartState>> states = new ArrayList<Optional<PartState>>();

  private final Part first;
  private final Part second;

  /** Something that is open after a moment, such as a slur, and the moment where it started */
  private static final class Span {
    final String kind;
    final int moment;

    Span(String kind, int moment) {
      this.kind = kind;
      this.moment = moment;
    }

    boolean isBefore(Span other) {
      int order = kind.compareTo(other.kind);
      return order < 0 || order == 0 && moment < other.moment;
    }
  }

  /** The notes and rests of one part, with where each one starts and what is open after it */
  private static final class Part {
    final List<Item> events = new ArrayList<Item>();
    final List<Integer> starts = new ArrayList<Integer>();
    final List<List<Span>> open = new ArrayList<List<Span>>();

    Part(List<Item> items) {
      int position = 0;
      for (Item item : items) {
        if (item.event.isPresent()) {
          events.add(item);
          starts.add(position);
          position += item.ticks();
        }
      }
    }

    /** The place of the event that goes on at this tick, or starts there */
    int at(int tick) {
      int place = 0;
      while (place + 1 < starts.size() && starts.get(place + 1) <= tick) {
        place++;
      }
      return place;
    }

    boolean startsAt(int tick) {
      return starts.get(at(tick)) == tick;
    }

    Item event(int tick) {
      return events.get(at(tick));
    }

    boolean hasNotes(int tick) {
      return event(tick).isNote();
    }

    List<Span> openAfter(int tick) {
      return open.get(at(tick));
    }

    /** What is open when something starts at this tick */
    List<Span> openBefore(int tick) {
      int place = at(tick);
      return place == 0 ? new ArrayList<Span>() : open.get(place - 1);
    }
  }

  PartMoments(List<Item> first, List<Item> second) {
    this.first = new Part(first);
    this.second = new Part(second);
    TreeSet<Integer> all = new TreeSet<Integer>(this.first.starts);
    all.addAll(this.second.starts);
    ticks = new ArrayList<Integer>(all);
    findSpans(this.first);
    findSpans(this.second);
    for (int i = 0; i < ticks.size(); i++) {
      states.add(Optional.<PartState>empty());
    }
    for (int i = 0; i < ticks.size(); i++) {
      compareNotes(i);
    }
    putBack(ticks.size() - 1, PartState.APART);
    for (int i = 0; i < ticks.size(); i++) {
      findUnison(i);
    }
    int next = 0;
    while (next < ticks.size()) {
      next = findSolo(next);
    }
  }

  PartState state(int moment) {
    return states.get(moment).get();
  }

  private void findSpans(Part part) {
    List<Span> open = new ArrayList<Span>();
    for (int i = 0; i < part.events.size(); i++) {
      open = new ArrayList<Span>(open);
      change(open, part.events.get(i), ticks.indexOf(part.starts.get(i)));
      part.open.add(open);
    }
  }

  private static void change(List<Span> open, Item item, int moment) {
    MarkTokenGroup marks = item.marks;
    if (marks.dynamic.isPresent() || marks.hairpinEnd.isPresent()) {
      end(open, "crescendo");
      end(open, "decrescendo");
    }
    if (marks.hairpin.isPresent()) {
      add(open, new Span(isLouder(marks.hairpin.get()) ? "crescendo" : "decrescendo", moment));
    }
    for (SlurToken slur : marks.slurs) {
      if (slur.point.isPhrase) {
        continue;
      }
      if (slur.point.isStart) {
        add(open, new Span("slur", moment));
      } else {
        end(open, "slur");
      }
    }
    if (marks.beamEnd.isPresent()) {
      end(open, "beam");
    }
    if (marks.beamStart.isPresent()) {
      add(open, new Span("beam", moment));
    }
    if (item.isNote()) {
      end(open, "tie");
    }
    if (marks.anyTie().isPresent()) {
      add(open, new Span("tie", moment));
    }
  }

  static boolean isLouder(Token hairpin) {
    return hairpin.getType() == LunaLexer.CRESCENDO || hairpin.getText().equals("\\cresc");
  }

  private static void end(List<Span> open, String kind) {
    for (int i = 0; i < open.size(); i++) {
      if (open.get(i).kind.equals(kind)) {
        open.remove(i);
        return;
      }
    }
  }

  /** In order, so that the same ones are equal in both parts */
  private static void add(List<Span> open, Span span) {
    int place = 0;
    while (place < open.size() && open.get(place).isBefore(span)) {
      place++;
    }
    open.add(place, span);
  }

  private static boolean isSame(List<Span> one, List<Span> other) {
    if (one.size() != other.size()) {
      return false;
    }
    for (int i = 0; i < one.size(); i++) {
      boolean isSameKind = one.get(i).kind.equals(other.get(i).kind);
      if (!isSameKind || one.get(i).moment != other.get(i).moment) {
        return false;
      }
    }
    return true;
  }

  /** Whether something starts in both parts here */
  private boolean isTogether(int moment) {
    int tick = ticks.get(moment);
    return first.startsAt(tick) && second.startsAt(tick);
  }

  /** For this moment, and for all before it that go by a later one */
  private void putBack(int moment, PartState state) {
    for (int i = moment; i >= 0 && !states.get(i).isPresent(); i--) {
      states.set(i, Optional.of(state));
    }
  }

  private void compareNotes(int moment) {
    int tick = ticks.get(moment);
    if (!isTogether(moment)
        || !isSame(first.openBefore(tick), second.openBefore(tick))
        || !isSame(first.openAfter(tick), second.openAfter(tick))) {
      putBack(moment, PartState.APART);
      return;
    }
    Item one = first.event(tick);
    Item other = second.event(tick);
    if (!one.isNote() && !other.isNote()) {
      return;
    }
    if (one.isNote() && other.isNote() && canShareStem(one, other)) {
      for (Span span : first.openBefore(tick)) {
        if (states.get(span.moment).isPresent()) {
          putBack(moment, states.get(span.moment).get());
        }
      }
      if (first.openAfter(tick).isEmpty()) {
        putBack(moment, PartState.CHORD);
      }
      return;
    }
    putBack(moment, PartState.APART);
  }

  private static boolean canShareStem(Item one, Item other) {
    if (one.pitches().size() > 1 || other.pitches().size() > 1) {
      return isSameNote(one, other);
    }
    int steps = one.pitches().get(0).steps() - other.pitches().get(0).steps();
    return isSameLength(one, other) && steps >= 0 && steps <= MOST_STEPS;
  }

  private static boolean isSameLength(Item one, Item other) {
    Length length = one.event.get().length;
    return length.isWrittenAs(other.event.get().length);
  }

  private static boolean isSameNote(Item one, Item other) {
    if (!isSameLength(one, other) || one.pitches().size() != other.pitches().size()) {
      return false;
    }
    List<String> names = names(one);
    names.removeAll(names(other));
    return names.isEmpty();
  }

  private static List<String> names(Item note) {
    List<String> names = new ArrayList<String>();
    for (Pitch pitch : note.pitches()) {
      names.add(pitch.letter + pitch.accidental + pitch.octave);
    }
    return names;
  }

  private void findUnison(int moment) {
    int tick = ticks.get(moment);
    Item one = first.event(tick);
    Item other = second.event(tick);
    boolean isChord = states.get(moment).equals(Optional.of(PartState.CHORD));
    if (isChord && one.isNote() && other.isNote() && isSameNote(one, other)) {
      put(moment, PartState.UNISON);
    } else if (one.isNote() || other.isNote()) {
      return;
    } else if (isTogether(moment)) {
      put(moment, isSameRest(one, other) ? PartState.BOTH_SILENT : PartState.SILENT_APART);
    } else if (one.isBarRest() && other.isBarRest()) {
      put(moment, first.startsAt(tick) ? PartState.FIRST_SILENT : PartState.SECOND_SILENT);
    }
  }

  private static boolean isSameRest(Item one, Item other) {
    return one.event.get().getClass().equals(other.event.get().getClass())
        && one.ticks() == other.ticks()
        && (one.isBarRest() || isSameLength(one, other));
  }

  private void put(int moment, PartState state) {
    states.set(moment, Optional.of(state));
  }

  /** Returns the next moment to look at */
  private int findSolo(int moment) {
    PartState state = state(moment);
    if (state != PartState.APART && state != PartState.SILENT_APART) {
      return moment + 1;
    }
    int tick = ticks.get(moment);
    boolean firstPlays = first.hasNotes(tick);
    boolean secondPlays = second.hasNotes(tick);
    if (state == PartState.SILENT_APART || !firstPlays && !secondPlays) {
      put(moment, silence(moment));
    } else if (!secondPlays && first.startsAt(tick) && first.openBefore(tick).isEmpty()) {
      return Math.max(moment + 1, addSolo(PartState.FIRST_SOLO, moment));
    } else if (!firstPlays && second.startsAt(tick) && second.openBefore(tick).isEmpty()) {
      return Math.max(moment + 1, addSolo(PartState.SECOND_SOLO, moment));
    }
    return moment + 1;
  }

  /** As long as the other part has no notes, but only up to where nothing in it is open */
  private int addSolo(PartState solo, int start) {
    Part player = solo == PartState.FIRST_SOLO ? first : second;
    Part silent = solo == PartState.FIRST_SOLO ? second : first;
    int next = start;
    for (int i = start; i < ticks.size(); i++) {
      int tick = ticks.get(i);
      if (!states.get(i).equals(Optional.of(PartState.APART))) {
        return i;
      }
      if (silent.hasNotes(tick)) {
        return next;
      }
      if (player.openAfter(tick).isEmpty()) {
        while (next <= i) {
          put(next, solo);
          next++;
        }
      }
    }
    return next;
  }

  /** Which rests are drawn where neither part has notes */
  private PartState silence(int moment) {
    int tick = ticks.get(moment);
    if (!isTogether(moment)) {
      PartState before = moment == 0 ? PartState.SILENT_APART : state(moment - 1);
      boolean goesOn = before == PartState.FIRST_SILENT || before == PartState.SECOND_SILENT;
      return goesOn ? before : PartState.SILENT_APART;
    }
    Event one = first.event(tick).event.get();
    Event other = second.event(tick).event.get();
    boolean hasSkip = one instanceof Music.Skip || other instanceof Music.Skip;
    boolean isOneBar = one instanceof Music.BarRest;
    boolean isOtherBar = other instanceof Music.BarRest;
    if (hasSkip || !isOneBar && !isOtherBar) {
      return PartState.SILENT_APART;
    }
    if (isOneBar != isOtherBar) {
      return isOneBar ? PartState.SECOND_SILENT : PartState.FIRST_SILENT;
    }
    return one.ticks() < other.ticks() ? PartState.FIRST_SILENT : PartState.SECOND_SILENT;
  }

  /** In which voice each event of a part is, or empty for one that is not drawn */
  List<Optional<PartVoice>> voices(boolean isFirst) {
    Part part = isFirst ? first : second;
    // For what both play or rest alike, one part is drawn: the one that was drawn alone last
    boolean isLeading = isFirst;
    List<Optional<PartVoice>> voices = new ArrayList<Optional<PartVoice>>();
    int event = 0;
    for (int i = 0; i < ticks.size(); i++) {
      PartState state = state(i);
      if (Arrays.asList(PartState.FIRST_SOLO, PartState.FIRST_SILENT).contains(state)) {
        isLeading = isFirst;
      } else if (Arrays.asList(PartState.SECOND_SOLO, PartState.SECOND_SILENT).contains(state)) {
        isLeading = !isFirst;
      }
      if (event < part.starts.size() && part.starts.get(event).equals(ticks.get(i))) {
        voices.add(state.voice(isFirst, isLeading));
        event++;
      }
    }
    return voices;
  }

  /** The words over each moment where a solo or unison starts, and empty for all others */
  List<Optional<String>> words(boolean hasTexts) {
    List<Optional<String>> words = new ArrayList<Optional<String>>();
    Optional<String> last = Optional.empty();
    for (int i = 0; i < ticks.size(); i++) {
      boolean isSilent = state(i).isSilent();
      Optional<String> now = isSilent ? last : state(i).words();
      words.add(!hasTexts || now.equals(last) ? Optional.<String>empty() : now);
      last = now;
    }
    return words;
  }
}
