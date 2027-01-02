package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * Places where a staff or voice goes on only once all that is beside it is over. StaffTurns.java
 * and InnerVoiceAgain.java write a MEETING there, as lengths are not known before the parser
 */
final class Meeting {
  /** When each of those of several staves is, in ticks, for the staves read so far */
  private final Map<String, Integer> times = new HashMap<String, Integer>();

  /**
   * Takes those of a staff out of these, and checks that they are at the same time as in the staves
   * before it
   */
  void take(List<Item> items, int start) {
    int position = start;
    List<Item> others = new ArrayList<Item>();
    for (Item item : items) {
      if (item.meeting.isPresent()) {
        check(item.meeting.get(), position);
      } else {
        others.add(item);
      }
      position += item.ticks();
    }
    if (others.size() < items.size()) {
      items.clear();
      items.addAll(others);
    }
  }

  private void check(Token meeting, int position) {
    Optional<Integer> before = Optional.ofNullable(times.put(meeting.getText(), position));
    if (before.isPresent() && before.get() != position) {
      throw CompileError.at(
          meeting,
          "the staves go on here at the same time, but the music before this is not equally long in"
              + " all of them: add rests or skips, as in s1, where it is shorter");
    }
  }

  /** Takes those of voices beside each other out, and is silent there until the others are over */
  static void fill(List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      for (int i = 0; i < voice.size(); i++) {
        if (!voice.get(i).meeting.isPresent()) {
          continue;
        }
        Token meeting = voice.remove(i).meeting.get();
        int longest = 0;
        for (List<Item> other : voices) {
          longest = other == voice ? longest : Math.max(longest, Item.ticks(other));
        }
        int silent = longest - Item.ticks(voice.subList(0, i));
        if (silent > 0) {
          voice.addAll(i, InnerVoices.silence(silent, Optional.of(meeting)));
        }
        i--;
      }
    }
  }
}
