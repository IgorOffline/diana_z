package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * \new PianoStaff << \new Staff << \set PianoStaff.midiInstrument = "harp" { c'1 } >> >>: at the
 * very start of a staff it is the same as before that staff, where it is put before the parser
 */
final class PianoInstrument {
  private static final List<String> GROUPS =
      Arrays.asList("PianoStaff", "GrandStaff", "StaffGroup", "ChoirStaff");

  private static final List<Integer> GROUP_TYPES =
      Arrays.asList(
          LunaLexer.PIANO_STAFF,
          LunaLexer.GRAND_STAFF,
          LunaLexer.STAFF_GROUP,
          LunaLexer.CHOIR_STAFF);

  private final VoiceContext words;
  private final List<Token> all;

  PianoInstrument(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 1; i + 2 < all.size(); i++) {
      if (all.get(i).getType() == LunaLexer.SET_INSTRUMENT) {
        move(i);
      }
    }
  }

  private void move(int place) {
    boolean isNamed =
        all.get(place + 1).getType() == LunaLexer.EQUALS
            && all.get(place + 2).getType() == LunaLexer.STRING;
    // Other ones may be there already, or have been before it
    int start = place - 1;
    while (start > 2 && all.get(start).getType() == LunaLexer.STRING && isSet(start - 2)) {
      start -= 3;
    }
    if (!isNamed || TokenCheck.depthChange(all.get(start)) <= 0) {
      return;
    }
    if (words.kindBefore(start) != LunaLexer.STAFF) {
      return;
    }
    int around = ContextAgain.around(all, start);
    while (around >= 0 && !GROUP_TYPES.contains(words.kindBefore(around))) {
      around = ContextAgain.around(all, around);
    }
    if (around < 0 || !isFor(all.get(place).getText(), words.kindBefore(around))) {
      return;
    }
    List<Token> setting = new ArrayList<Token>(all.subList(place, place + 3));
    all.subList(place, place + 3).clear();
    // After those that are there, as the last one counts
    int end = around + 1;
    while (isSet(end)) {
      end += 3;
    }
    all.addAll(end, setting);
  }

  private boolean isSet(int place) {
    return all.get(place).getType() == LunaLexer.SET_INSTRUMENT;
  }

  /** Whether it is \set PianoStaff. and so on, for a group of this type */
  private static boolean isFor(String text, int type) {
    String name = GROUPS.get(GROUP_TYPES.indexOf(type));
    return text.matches("(?s).*\\s" + name + "\\s*\\..*");
  }
}
