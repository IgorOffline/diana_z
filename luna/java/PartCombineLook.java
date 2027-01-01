package luna;

import compiler.CompileError;
import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Marking.SignSide;
import luna.Music.Event;
import org.antlr.v4.runtime.Token;

/** What the notes and rests of a \partCombine look like, by the voice that each one is in */
final class PartCombineLook {
  private PartCombineLook() {}

  /** Its voices are its own, so no slur or tie from before it goes on in it */
  static void checkBefore(List<Item> items) {
    OpenMarks open = new OpenMarks();
    boolean isInParts = false;
    for (Item item : items) {
      if (item.partsStart.isPresent() && !open.all().isEmpty()) {
        Token mark = open.all().get(0);
        throw CompileError.at(
            mark,
            "this "
                + mark.getText()
                + " goes on into a \\partCombine, whose voices are its own: end it before, or write"
                + " its first note in both parts too");
      }
      isInParts = item.partsStart.isPresent() || isInParts && !item.isPartsEnd;
      if (item.event.isPresent() && !isInParts) {
        open.add(item);
      }
    }
  }

  /**
   * @param isInVoices whether it is in one of two voices, and not in the only one
   * @param before the voice of what is before it, if that is in a \partCombine
   */
  static void addTo(Event event, Item item, boolean isInVoices, Optional<PartVoice> before) {
    event.changes.endsVoice = item.endsVoice;
    event.changes.startsPart = !item.partVoice.equals(before);
    event.changes.partWords = item.partWords;
    event.changes.isAlone = item.hasNoNumber;
    if (!item.partVoice.isPresent()) {
      return;
    }
    event.changes.isAlone = isInVoices && item.partVoice.get().isAlone();
    if (item.partVoice.get() == PartVoice.UPPER) {
      MarkGroup marks = event.marks;
      addUp(event, "Dynamic", marks.dynamic.isPresent());
      addUp(event, "Hairpin", marks.hairpin.isPresent() || marks.hairpinWord.isPresent());
    }
  }

  /** Those of the lower voice are under the staff, as they are in one voice */
  private static void addUp(Event event, String sign, boolean hasSign) {
    if (hasSign && !DirectionRule.hasSide(event.marks.sides, sign)) {
      event.changes.sides.add(new SignSide(sign, true));
    }
  }
}
