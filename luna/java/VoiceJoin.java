package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/** Voices that go on from one << >> into the next one */
final class VoiceJoin {
  private VoiceJoin() {}

  /**
   * A << { } \\ { } >> right after another one goes on with the same voices, so these do not end
   * there, and slurs, ties, beams and so on go from one to the other
   */
  static void joinNext(List<Item> items) {
    Optional<Item> start = Optional.empty();
    Optional<Item> end = Optional.empty();
    Optional<Item> last = Optional.empty();
    for (Item item : items) {
      if (item.event.isPresent()) {
        last = Optional.of(item);
        end = Optional.empty();
      } else if (item.isVoicesEdge && item.otherVoices.isEmpty()) {
        end = Optional.of(item);
      } else if (item.isVoicesEdge) {
        boolean isSame = end.isPresent() && canJoin(start.get(), item);
        if (isSame) {
          last.get().endsVoice = false;
          boolean isWhole = !item.isCut && !end.get().isCut;
          if (isWhole && start.get().wholeVoices.size() == item.wholeVoices.size()) {
            joinWhole(start.get(), item);
            end.get().isCut = !item.isSameVoice;
            item.isCut = !item.isSameVoice;
            // The first one keeps them all, so that a third one right after goes on with them too
            continue;
          }
        }
        start = Optional.of(item);
      }
    }
  }

  /** Whether next goes on with the voices of start; those that both have do not end in start */
  private static boolean canJoin(Item start, Item next) {
    boolean areUnnamed = start.voicesToken.isPresent() && next.voicesToken.isPresent();
    if (!areUnnamed || start.isSameVoice != next.isSameVoice) {
      return false;
    }
    int count = Math.min(start.otherVoices.size(), next.otherVoices.size());
    for (List<Item> voice : start.otherVoices.subList(0, count)) {
      VoiceItemReader.lastEvent(voice).get().endsVoice = false;
    }
    return true;
  }

  /** Puts the voices of next after those of start, so that the checks read them as one */
  private static void joinWhole(Item start, Item next) {
    List<List<Item>> joined = new ArrayList<List<Item>>();
    for (int i = 0; i < start.wholeVoices.size(); i++) {
      joined.add(new ArrayList<Item>(start.wholeVoices.get(i)));
      joined.get(i).addAll(next.wholeVoices.get(i));
    }
    start.wholeVoices = joined;
    next.wholeVoices = new ArrayList<List<Item>>();
  }
}
