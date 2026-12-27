package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Music.Tuplet;

/** Puts notes into a tuplet, or into several equal ones after each other */
final class TupletReader {
  private final LunaParser.TupletContext ctx;
  private final int notes;
  private final int normal;

  /** How long all of it lasts */
  private final long total;

  /** How long each one lasts, when a new one starts that often */
  private final long span;

  TupletReader(LunaParser.TupletContext ctx, int notes, int normal, long total) {
    this.ctx = ctx;
    this.notes = notes;
    this.normal = normal;
    this.total = total;
    // This length is not repeated by the notes, so it is not kept as theirs
    this.span = ctx.span == null ? total : SymbolReader.written(ctx.span).ticks();
  }

  /**
   * The same items in it. A voice that is there for only a part of a tuplet does not show its
   * number: the first voice does, which has all of it
   *
   * @param start where they start in it
   */
  List<Item> inTuplet(List<Item> plain, long start) {
    long voiceEnd = start + (long) Item.ticks(plain) * normal / notes;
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
      long end = position + (long) item.ticks() * normal / notes;
      boolean isLast = end == voiceEnd || end % span == 0;
      Tuplet inner = item.event.length.tuplet;
      if (position / span != (end - 1) / span || isLast && inner != null && !inner.isLast) {
        throw CompileError.at(
            ctx.span,
            "a new tuplet starts every "
                + ctx.span.getText()
                + " here, but a note, rest or tuplet goes on past the start of one");
      }
      long tupletStart = position - position % span;
      boolean hasAll = tupletStart >= start && Math.min(tupletStart + span, total) <= voiceEnd;
      Tuplet tuplet = new Tuplet(notes, normal, isLast, !hasAll);
      items.add(item.inTuplet(ctx.TUPLET().getSymbol(), tuplet));
      position = end;
    }
    return items;
  }
}
