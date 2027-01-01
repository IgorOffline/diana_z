package luna;

import compiler.CompileError;
import java.util.List;
import luna.Music.Grace;

/**
 * The \grace in a part with only skips: << { d'2\startTrillSpan } { s4. \grace { c'16
 * d'\stopTrillSpan } } >> is \afterGrace d'2\startTrillSpan { c'16 d'\stopTrillSpan }
 */
final class PartGrace {

  /**
   * How many quarters of a note are over before small notes come in it: later ones look the same,
   * as they are always right before what follows
   */
  static final int LEAST_QUARTERS = 3;

  private PartGrace() {}

  /**
   * Puts the small notes before the note that starts at the same time, or at the end of one that
   * goes on then
   *
   * @param position how many ticks after the start of the voices they come
   */
  static void add(Item item, int position, List<List<Item>> voices) {
    GraceMark mark = item.grace.get();
    if (voices.size() > 1) {
      throw LineCheck.noNoteAfter(mark);
    }
    List<Item> voice = voices.get(0);
    int start = 0;
    for (int i = 0; i < voice.size(); i++) {
      Item note = voice.get(i);
      if (note.ticks() == 0) {
        continue;
      }
      if (start + note.ticks() <= position) {
        start += note.ticks();
        continue;
      }
      if (!note.isNote()) {
        throw LineCheck.noNoteAfter(mark);
      }
      if (start == position) {
        voice.add(i, item);
      } else {
        addAfter(item, i, position - start, voice);
      }
      return;
    }
    throw LineCheck.noNoteAfter(mark);
  }

  private static void addAfter(Item item, int place, int ticks, List<Item> voice) {
    GraceMark mark = item.grace.get();
    Grace grace = mark.grace;
    boolean isOther = grace.isSlashed || grace.isSlurred;
    boolean hasOthers = place + 1 < voice.size() && voice.get(place + 1).afterGrace.isPresent();
    if (isOther || hasOthers || ticks * 4 < voice.get(place).ticks() * LEAST_QUARTERS) {
      throw CompileError.at(
          mark.start,
          "a note goes on here: only the small notes of one \\grace can come in it, after three"
              + " quarters of it or later, as they are drawn right before what follows, like those"
              + " of an \\afterGrace");
    }
    voice.add(place + 1, Item.afterGrace(grace, item.smallNotes.get()));
  }
}
