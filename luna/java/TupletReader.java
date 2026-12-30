package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Timing.Tuplet;

/** Puts notes into a tuplet, or into several equal ones after each other */
final class TupletReader {
  private final LunaParser.TupletContext ctx;
  private final int notes;
  private final int normal;

  private final long total;

  /** How long each one is, as it is written; null for only one */
  private final LunaParser.LengthContext written;

  /** How long each one lasts, when a new one starts that often */
  private final long span;

  TupletReader(
      LunaParser.TupletContext ctx,
      int notes,
      int normal,
      long total,
      LunaParser.LengthContext written) {
    this.ctx = ctx;
    this.notes = notes;
    this.normal = normal;
    this.total = total;
    // This length is not repeated by the notes, so it is not kept as theirs
    this.written = written;
    this.span = written == null ? total : SymbolReader.written(written).ticks();
  }

  /**
   * The same items in it. Not all of them may last a whole number of ticks there, so each one goes
   * up to the last tick before its end, and all together are as long as the tuplet. A voice that is
   * there for only a part of a tuplet does not show its number: the first voice does, which has all
   * of it
   *
   * @param start where they start in it, as it is written
   */
  List<Item> inTuplet(List<Item> plain, long start) {
    long voiceEnd = start + Item.ticks(plain);
    // In parts of a tick, so that nothing is rounded
    long part = span * notes;
    List<Item> items = new ArrayList<Item>();
    long position = start;
    for (Item item : plain) {
      for (List<Item> voice : item.otherVoices) {
        List<Item> inside = inTuplet(voice, position);
        voice.clear();
        voice.addAll(inside);
      }
      if (item.event == null) {
        items.add(item);
        continue;
      }
      long end = position + item.ticks();
      boolean isLast = end == voiceEnd || end * normal % part == 0;
      Tuplet inner = item.event.length.tuplet;
      boolean isCut = position * normal / part != (end * normal - 1) / part;
      if (isCut || isLast && inner != null && !inner.isLast) {
        throw CompileError.at(
            ctx.span == null ? ctx.start : ctx.span.start,
            "a new tuplet starts every "
                + written.getText()
                + " here, but a note, rest or tuplet goes on past the start of one");
      }
      long tupletStart = position * normal / part * part;
      long tupletEnd = Math.min(tupletStart + part, total * notes);
      boolean hasAll = tupletStart >= start * normal && tupletEnd <= voiceEnd * normal;
      Tuplet tuplet = new Tuplet(notes, normal, isLast, !hasAll);
      int ticks = (int) (end * normal / notes - position * normal / notes);
      items.add(item.inTuplet(ctx.start, tuplet, ticks));
      position = end;
    }
    return items;
  }
}
