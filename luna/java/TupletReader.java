package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Timing.Tuplet;

/** Puts notes into a tuplet, or into several equal ones after each other */
final class TupletReader {
  private final LunaParser.TupletContext ctx;
  private final int notes;
  private final int normal;

  /** How long each one is, as it is written; empty for only one */
  private final Optional<LunaParser.LengthContext> written;

  /** How long each one lasts, when a new one starts that often */
  private final long span;

  private TupletReader(
      LunaParser.TupletContext ctx,
      int notes,
      int normal,
      long total,
      Optional<LunaParser.LengthContext> written) {
    this.ctx = ctx;
    this.notes = notes;
    this.normal = normal;
    // This length is not repeated by the notes, so it is not kept as theirs
    this.written = written;
    this.span = written.isPresent() ? SymbolReader.written(written.get()).ticks() : total;
  }

  static final class Builder {
    private Optional<LunaParser.TupletContext> ctx = Optional.empty();
    private Optional<Integer> notes = Optional.empty();
    private Optional<Integer> normal = Optional.empty();
    private Optional<Long> total = Optional.empty();
    private Optional<LunaParser.LengthContext> written = Optional.empty();

    Builder ctx(LunaParser.TupletContext ctx) {
      this.ctx = Optional.of(ctx);
      return this;
    }

    Builder notes(int notes) {
      this.notes = Optional.of(notes);
      return this;
    }

    Builder normal(int normal) {
      this.normal = Optional.of(normal);
      return this;
    }

    Builder total(long total) {
      this.total = Optional.of(total);
      return this;
    }

    Builder written(Optional<LunaParser.LengthContext> written) {
      this.written = written;
      return this;
    }

    TupletReader build() {
      if (!ctx.isPresent() || !notes.isPresent() || !normal.isPresent() || !total.isPresent()) {
        throw new IllegalStateException("a TupletReader needs its ctx, notes, normal and total");
      }
      return new TupletReader(ctx.get(), notes.get(), normal.get(), total.get(), written);
    }
  }

  /**
   * The same items in it. Not all of them may last a whole number of ticks there, so each one goes
   * up to the last tick before its end, and all together are as long as the tuplet. Its number is
   * only for the notes of the voice that it is written in, not for other voices inside of it
   *
   * @param start where they start in it, as it is written
   */
  List<Item> inTuplet(List<Item> plain, long start) {
    return inTuplet(plain, start, start + Item.ticks(plain));
  }

  /**
   * @param voiceEnd where their voice ends, or the tuplet if that is first
   */
  private List<Item> inTuplet(List<Item> plain, long start, long voiceEnd) {
    // In parts of a tick, so that nothing is rounded
    long part = span * notes;
    List<Item> items = new ArrayList<Item>();
    long position = start;
    for (Item item : plain) {
      for (List<Item> voice : item.otherVoices) {
        // One that is the voice around it itself may go on after it
        boolean isOther = voice.get(0).isInOtherVoice;
        long end = isOther ? position + Item.ticks(voice) : voiceEnd;
        List<Item> inside = inTuplet(voice, position, end);
        voice.clear();
        voice.addAll(inside);
      }
      if (!item.event.isPresent()) {
        items.add(item);
        continue;
      }
      long end = position + item.ticks();
      boolean isLast = end == voiceEnd || end * normal % part == 0;
      Optional<Tuplet> inner = item.event.get().length.tuplet;
      boolean isCut = position * normal / part != (end * normal - 1) / part;
      if (isCut || isLast && inner.isPresent() && !inner.get().isLast) {
        throw CompileError.at(
            Tree.has(ctx.span) ? ctx.span.start : ctx.start,
            "a new tuplet starts every "
                + written.get().getText()
                + " here, but a note, rest or tuplet goes on past the start of one");
      }
      Tuplet tuplet =
          new Tuplet.Builder()
              .notes(notes)
              .normal(normal)
              .isLast(isLast)
              .isPart(item.isInOtherVoice)
              .build();
      int ticks = (int) (end * normal / notes - position * normal / notes);
      items.add(item.inTuplet(ctx.start, tuplet, ticks));
      position = end;
    }
    return items;
  }
}
