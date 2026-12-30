package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * Reads music whose notes last longer or shorter than written, for ItemReader: \tuplet, \times,
 * \scaleDurations and \featherDurations
 */
final class ScaledReader {

  private final ItemReader reader;

  ScaledReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * \tuplet 3/2 { c8 d e } -> three eighths in the time of two; what follows them is plain again.
   * \tuplet 3/2 4 { c8 d e f g a } -> two such triplets, each as long as the 4; and \times 2/3 is
   * the same as \tuplet 3/2
   */
  List<Item> tuplet(LunaParser.TupletContext ctx) {
    Token tuplet = ctx.start;
    boolean isTimes = Tree.has(ctx.TIMES());
    if (isTimes && Tree.has(ctx.span)) {
      throw CompileError.at(
          ctx.span,
          "a \\times has no length after its fraction: use \\tuplet, as in \\tuplet 3/2 4"
              + " { c8 d e f g a }");
    }
    Token fraction = ctx.FRACTION().getSymbol();
    if (reader.tupletsAround == 2) {
      throw CompileError.at(
          tuplet,
          "this " + tuplet.getText() + " is inside two others: only one around it is supported");
    }
    String[] parts = fraction.getText().split("/");
    int notes = SymbolReader.factor(parts[isTimes ? 1 : 0]);
    int normal = SymbolReader.factor(parts[isTimes ? 0 : 1]);
    if (notes < 2
        || notes > ItemReader.MAX_IN_TUPLET
        || normal < 1
        || normal > ItemReader.MAX_NORMAL) {
      throw CompileError.at(
          fraction,
          tuplet.getText()
              + " "
              + fraction.getText()
              + " is not supported: use 2 to "
              + ItemReader.MAX_IN_TUPLET
              + " notes in the time of 1 to "
              + ItemReader.MAX_NORMAL
              + (isTimes
                  ? ", like \\times 2/3 or \\times 4/5"
                  : ", like \\tuplet 3/2 or \\tuplet 5/4"));
    }
    reader.tupletsAround++;
    List<Item> plain = reader.items(ctx.event(), ctx.named());
    reader.tupletsAround--;

    checkFitTuplet(plain, tuplet.getText() + " " + fraction.getText(), fraction, notes, normal);
    long written = Item.ticks(plain);
    // Then it lasts a whole number of 256ths, so what follows it can be written without a tuplet
    if (written == 0 || written * normal % ((long) notes * SymbolReader.TICKS_PER_256TH) != 0) {
      throw CompileError.at(
          tuplet,
          notes == 3 && normal == 2
              ? "a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }"
              : tuplet.getText()
                  + " "
                  + fraction.getText()
                  + " must fill "
                  + notes
                  + " equal parts, such as "
                  + notes
                  + " eighths");
    }
    Optional<LunaParser.LengthContext> span =
        Tree.has(ctx.span) ? Optional.ofNullable(ctx.span) : reader.tupletSpan;
    return new TupletReader.Builder()
        .ctx(ctx)
        .notes(notes)
        .normal(normal)
        .total(written * normal / notes)
        .written(span)
        .build()
        .inTuplet(plain, 0);
  }

  /**
   * Every note must still last at least one tick in the tuplet, in all voices, and the strokes of a
   * tremolo a whole number of them
   *
   * @param name \tuplet 3/2 or \times 2/3, as it is written
   */
  private static void checkFitTuplet(
      List<Item> items, String name, Token fraction, int notes, int normal) {
    for (Item item : items) {
      if (item.pickup.isPresent()) {
        throw CompileError.at(
            item.pickup.get(), "a \\partial goes before the " + name.split(" ")[0]);
      }
      for (List<Item> voice : item.otherVoices) {
        checkFitTuplet(voice, name, fraction, notes, normal);
      }
      if (!item.event.isPresent()) {
        continue;
      }
      Length length = item.event.get().length;
      if ((long) length.ticks() * normal < notes) {
        throw CompileError.at(
            fraction, "a note in this tuplet is too short: use longer ones in " + name);
      }
      Optional<String> tremolo = item.event.get().marks.tremolo;
      long stroke = tremolo.isPresent() ? length.inTuplets(Music.TICKS.get(tremolo.get())) : 0;
      if (length.exactTicks > 0 && tremolo.isPresent() || stroke * normal % notes != 0) {
        throw CompileError.at(
            fraction,
            "the strokes of a tremolo do not come out even in "
                + name
                + ": write it on notes without this tuplet");
      }
    }
  }

  /** \scaleDurations 2/3 { c4 d } -> notes that last two thirds of what is written */
  List<Item> scaled(LunaParser.ScaledContext ctx) {
    int[] factor = factor(ctx.factor);
    List<Item> plain = insideOf(ctx.start, ctx.body());
    long total = (long) Item.ticks(plain) * factor[0];
    if (total == 0 || total % factor[1] != 0) {
      throw CompileError.at(
          ctx.factor,
          total == 0
              ? "nothing in this \\scaleDurations is played: it needs a note or a rest"
              : ctx.factor.getText()
                  + " of all these notes does not come out even: write more or fewer of them");
    }
    return scaled(plain, 0, factor, ctx.start);
  }

  /**
   * @param start where they start in all of it, as it is written
   */
  static List<Item> scaled(List<Item> plain, long start, int[] factor, Token command) {
    List<Item> items = new ArrayList<Item>();
    long position = start;
    for (Item item : plain) {
      checkScaled(item, command);
      for (List<Item> voice : item.otherVoices) {
        List<Item> inside = scaled(voice, position, factor, command);
        voice.clear();
        voice.addAll(inside);
      }
      if (!item.event.isPresent()) {
        items.add(item);
        continue;
      }
      long end = position + item.ticks();
      int ticks = (int) (end * factor[0] / factor[1] - position * factor[0] / factor[1]);
      Length length = item.event.get().length;
      int times = length.times * factor[0];
      int parts = length.parts * factor[1];
      int common = SymbolReader.commonDivisor(times, parts);
      if (ticks < 1
          || times / common > ItemReader.MAX_SCALE
          || parts / common > ItemReader.MAX_SCALE) {
        throw CompileError.at(
            item.marks.start.isPresent() ? item.marks.start.get() : command,
            "with the " + command.getText() + " around it this is too short or too long");
      }
      items.add(item.withLength(length.multiplied(times / common, parts / common).lasting(ticks)));
      position = end;
    }
    return items;
  }

  /** 2/3 -> 2 and 3, and 2 -> 2 and 1 */
  private static int[] factor(Token written) {
    String[] parts = written.getText().split("/");
    int times = SymbolReader.factor(parts[0]);
    int part = parts.length == 1 ? 1 : SymbolReader.factor(parts[1]);
    if (times < 1 || times > ItemReader.MAX_SCALE || part < 1 || part > ItemReader.MAX_SCALE) {
      throw CompileError.at(
          written,
          "this goes from 1/"
              + ItemReader.MAX_SCALE
              + " to "
              + ItemReader.MAX_SCALE
              + ", not "
              + written.getText());
    }
    return new int[] {times, part};
  }

  /** The music in a \scaleDurations or \featherDurations */
  private List<Item> insideOf(Token command, LunaParser.BodyContext body) {
    Optional<Token> before = reader.scaling;
    reader.scaling = Optional.of(command);
    List<Item> items = reader.items(body);
    reader.scaling = before;
    return items;
  }

  private static void checkScaled(Item item, Token command) {
    if (item.pickup.isPresent()) {
      throw CompileError.at(item.pickup.get(), "a \\partial goes before the " + command.getText());
    }
    if (item.grace.isPresent() || item.afterGrace.isPresent()) {
      throw CompileError.at(
          command, "grace notes in a " + command.getText() + " are not supported yet");
    }
    if (item.event.isPresent() && !item.event.get().marks.laters.isEmpty()) {
      throw CompileError.at(
          command, "an \\after in a " + command.getText() + " is not supported yet");
    }
  }

  /**
   * \featherDurations 2/1 { c16[ d e f] } -> notes that last twice as long as the one before each,
   * and together as long as they are written
   */
  List<Item> feathered(LunaParser.FeatheredContext ctx) {
    int[] factor = factor(ctx.factor);
    List<Item> plain = insideOf(ctx.start, ctx.body());
    double each = 1;
    double sum = 0;
    for (Item item : plain) {
      checkScaled(item, ctx.start);
      boolean isEvent = item.event.isPresent();
      if (!item.otherVoices.isEmpty()
          || item.repeatStart.isPresent()
          || isEvent && (item.tuplet.isPresent() || item.event.get().length.isMultiplied())) {
        throw CompileError.at(
            ctx,
            "a \\featherDurations can have only plain notes and rests: c16[ d e f], for example");
      }
      if (isEvent) {
        sum += item.ticks() * each;
        each = each * factor[0] / factor[1];
      }
    }
    int total = Item.ticks(plain);
    List<Item> items = new ArrayList<Item>();
    double reached = 0;
    long position = 0;
    each = 1;
    for (Item item : plain) {
      if (!item.event.isPresent()) {
        items.add(item);
        continue;
      }
      reached += item.ticks() * each;
      each = each * factor[0] / factor[1];
      long end = Math.round(total * reached / sum);
      if (end <= position) {
        throw CompileError.at(
            ctx.factor, "with this some of the notes are too short: use a number nearer to 1");
      }
      items.add(item.withLength(item.event.get().length.lasting((int) (end - position))));
      position = end;
    }
    return items;
  }
}
