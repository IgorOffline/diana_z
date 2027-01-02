package luna;

import compiler.CompileError;
import java.util.List;
import luna.Music.Note;
import luna.Music.Rest;

/**
 * Moves the slurs that start or end at an s or R, where nothing is drawn for them to go to, for
 * LineCheck: they start at the next note or r, or end at the last one before
 */
final class SilentSlur {

  private SilentSlur() {}

  /**
   * @param label the label of the slurs to move, which have been checked; below 0 for those without
   *     one
   */
  static void move(List<Item> items, boolean isPhrase, int label) {
    List<Item> all = LineCheck.withSmallNotes(items);
    int open = -1;
    for (int i = 0; i < all.size(); i++) {
      MarkTokenGroup marks = all.get(i).marks;
      if (marks.slur(false, isPhrase, label).isPresent()) {
        SlurToken end = marks.slur(false, isPhrase, label).get();
        if (!canHaveSlur(all.get(i))) {
          int last = i - 1;
          while (last > open && !canHaveSlur(all.get(last))) {
            checkNoEdge(all.get(last), end);
            last--;
          }
          if (last <= open) {
            throw oneNote(end);
          }
          move(end, all.get(i), all.get(last));
        }
      }
      if (marks.slur(true, isPhrase, label).isPresent()) {
        open = i;
        SlurToken start = marks.slur(true, isPhrase, label).get();
        if (!canHaveSlur(all.get(i))) {
          open = nextNote(items, all, i, start);
          move(start, all.get(i), all.get(open));
          all.get(open).event.get().marks.isHeldBySlur |= !isPhrase;
        }
      }
    }
  }

  /** Where the first note or r after this start is, which the slur must go on after */
  private static int nextNote(List<Item> items, List<Item> all, int index, SlurToken start) {
    int next = index;
    do {
      next++;
      checkNoEdge(all.get(next), start);
      if (all.get(next).marks.slur(false, start.point.isPhrase, start.point.label).isPresent()) {
        throw oneNote(start);
      }
      // It does not start at the grace notes before a note
    } while (!canHaveSlur(all.get(next)) || !items.contains(all.get(next)));
    return next;
  }

  private static boolean canHaveSlur(Item item) {
    return item.event.isPresent()
        && (item.event.get() instanceof Note || item.event.get() instanceof Rest);
  }

  private static void move(SlurToken slur, Item from, Item to) {
    from.marks.slurs.remove(slur);
    from.event.get().marks.slurs.remove(slur.point);
    to.marks.slurs.add(slur);
    to.event.get().marks.slurs.add(slur.point);
  }

  private static void checkNoEdge(Item item, SlurToken slur) {
    if (item.isOuterEdge()) {
      throw LineCheck.acrossVoicesEdge(slur.token);
    }
  }

  private static CompileError oneNote(SlurToken slur) {
    return CompileError.at(
        slur.token,
        "nothing is seen where this "
            + slur.text()
            + " is, and without that its slur has only one note: write it at a note or r");
  }
}
