package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Sheet.Ending;
import org.antlr.v4.runtime.Token;

/**
 * Reads each \repeat and \alternative for ItemReader, which writes out what is played again;
 * RepeatReader checks them
 */
final class RepeatItemReader {

  private final ItemReader reader;

  RepeatItemReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * \repeat unfold 3 { d e } -> d e d e d e: the inner events are read once, so a duration carried
   * into them is the same in every pass; with an \alternative each pass ends in its own ending
   */
  List<Item> repeat(LunaParser.RepeatContext ctx) {
    if (!reader.isUnfolding && RepeatReader.hasSigns(ctx)) {
      return volta(ctx);
    }
    if (!reader.isUnfolding && RepeatReader.isTremolo(ctx)) {
      return tremolo(ctx);
    }
    if (!reader.isUnfolding && RepeatReader.isPercent(ctx)) {
      return percent(ctx);
    }
    int times = RepeatReader.passes(ctx);
    Optional<LunaParser.EndingsContext> alternative = RepeatReader.endings(ctx);
    List<Ending> endingPasses = RepeatReader.endingPasses(ctx);
    checkAlternative(ctx, alternative);
    reader.fineParts.addAll(RepeatReader.fineParts(ctx));
    boolean isAfterEmpty = reader.emptyChord.first().isPresent();
    ReaderState before = new ReaderState(reader);
    reader.repeatsAround++;
    List<Item> once = repeated(ctx);
    List<Item> later = once;
    if (isAfterEmpty || reader.emptyChord.first().isPresent()) {
      // <>\p \repeat unfold 2 { d e }, where only the first d has the \p, or { d e <>\p }, where
      // it is at the second d and at what follows
      reader.emptyChord.checkPassEnd(alternative.isPresent());
      before.restore(reader);
      later = repeated(ctx);
    }
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative.isPresent()) {
      endings = endingItems(alternative.get(), true);
    }
    reader.repeatsAround--;
    // Before they are written out, as repeats in repeats could soon be too much for the memory
    MusicReader.checkTotal(once, times, ctx.start);
    List<Item> all = new ArrayList<Item>();
    for (int pass = 1; pass <= times; pass++) {
      addPass(all, pass == 1 ? once : later, pass == times);
      for (int i = 0; i < endings.size(); i++) {
        if (endingPasses.get(i).plays(pass)) {
          all.addAll(endings.get(i));
        }
      }
    }
    return all;
  }

  /** What a \repeat has once: the events in its braces, or those of its music or its only note */
  private List<Item> repeated(LunaParser.RepeatContext ctx) {
    if (!Tree.has(ctx.note()) && !Tree.has(ctx.chord())) {
      return reader.items(ctx.event(), ctx.named());
    }
    List<Item> items = new ArrayList<Item>();
    items.add(
        !Tree.has(ctx.note())
            ? reader.noteReader.chord(ctx.chord())
            : reader.noteReader.note(ctx.note()));
    return items;
  }

  /**
   * Adds these items once more; the last time they end at their \volta 2 \fine, if they have one
   */
  private static void addPass(List<Item> all, List<Item> once, boolean isLast) {
    for (Item item : once) {
      if (!item.fine.isPresent() || !item.isPassFine) {
        all.add(item);
      } else if (isLast) {
        all.add(Item.fine(item.fine.get(), false));
        return;
      }
    }
  }

  private static void checkAlternative(
      LunaParser.RepeatContext ctx, Optional<LunaParser.EndingsContext> alternative) {
    boolean hasNone = RepeatReader.isTremolo(ctx) || RepeatReader.isPercent(ctx);
    if (hasNone && alternative.isPresent()) {
      throw CompileError.at(
          alternative.get(), "a " + RepeatReader.name(ctx) + " has no \\alternative");
    }
  }

  /** unfoldRepeats { ... } -> what is in it, with all repeats as if they were a \repeat unfold */
  List<Item> unfolded(LunaParser.UnfoldedContext ctx) {
    checkKind(Optional.ofNullable(ctx.kind));
    boolean wasUnfolding = reader.isUnfolding;
    reader.isUnfolding = true;
    List<Item> items = reader.items(ctx.event());
    reader.isUnfolding = wasUnfolding;
    return marked(items);
  }

  /** The same for all music of a staff or a voice */
  List<Item> unfolded(LunaParser.UnfoldedBodyContext ctx) {
    checkKind(Optional.ofNullable(ctx.kind));
    boolean wasUnfolding = reader.isUnfolding;
    reader.isUnfolding = true;
    List<Item> items = reader.items(ctx.body());
    reader.isUnfolding = wasUnfolding;
    return marked(items);
  }

  private static List<Item> marked(List<Item> unfolded) {
    for (Item item : unfolded) {
      item.marks.isUnfolded = true;
    }
    return unfolded;
  }

  private static void checkKind(Optional<Token> kind) {
    if (kind.isPresent()) {
      throw CompileError.at(
          kind.get(),
          "an \\unfoldRepeats is for repeats of every kind: leave out this "
              + kind.get().getText());
    }
  }

  /** \repeat tremolo 4 { c16 e } -> the two notes, each written as a half note */
  private List<Item> tremolo(LunaParser.RepeatContext ctx) {
    if (reader.isInGrace) {
      throw CompileError.at(ctx, "grace notes cannot have a \\repeat tremolo");
    }
    if (reader.scaling.isPresent()) {
      throw CompileError.at(
          ctx, "\\repeat tremolo inside " + reader.scaling.get().getText() + " is not supported");
    }
    if (reader.tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat tremolo inside \\tuplet is not supported");
    }
    checkAlternative(ctx, RepeatReader.endings(ctx));
    List<Item> items = repeated(ctx);
    reader.emptyChord.checkPassEnd(true);
    return TremoloReader.tremolo(ctx, items);
  }

  /** \repeat percent 3 { d e } -> d e, and then a sign for each pass after the first one */
  private List<Item> percent(LunaParser.RepeatContext ctx) {
    int passes = RepeatReader.passes(ctx);
    if (reader.scaling.isPresent()) {
      throw CompileError.at(
          ctx, "\\repeat percent inside " + reader.scaling.get().getText() + " is not supported");
    }
    if (reader.tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat percent inside \\tuplet is not supported");
    }
    checkAlternative(ctx, RepeatReader.endings(ctx));
    reader.repeatsAround++;
    List<Item> items = reader.items(ctx.event(), ctx.named());
    reader.repeatsAround--;
    reader.emptyChord.checkPassEnd(true);
    PercentReader.check(ctx, items);
    Item sign = PercentReader.sign(ctx, items);
    for (int pass = 2; pass <= passes; pass++) {
      items.add(sign);
    }
    return items;
  }

  /**
   * @param isUnfold whether they are written out, each after a pass of its own
   */
  private List<List<Item>> endingItems(LunaParser.EndingsContext ctx, boolean isUnfold) {
    List<List<Item>> endings = new ArrayList<List<Item>>();
    for (LunaParser.EndingContext ending : ctx.ending()) {
      List<Item> items = reader.items(ending.event(), ending.named());
      reader.emptyChord.checkPassEnd(isUnfold);
      if (!Item.hasEvent(items)) {
        throw CompileError.at(ending, "this ending has nothing to play: it needs a note or rest");
      }
      endings.add(items);
    }
    return endings;
  }

  /**
   * \repeat volta 2 { d e } -> d e, between two repeat signs; with an \alternative the endings are
   * after it, and there is a repeat sign after each of them but the one of just the last pass
   *
   * <p>\repeat segno is read the same way, and SharedReader writes its signs
   */
  private List<Item> volta(LunaParser.RepeatContext ctx) {
    // Before anything else, this refuses a number of passes that no repeat can have
    RepeatReader.passes(ctx);
    String name = RepeatReader.name(ctx);
    if (reader.tupletsAround > 0) {
      throw CompileError.at(ctx, name + " inside \\tuplet is not supported");
    }
    Optional<LunaParser.EndingsContext> alternative = RepeatReader.endings(ctx);
    List<Ending> endingPasses = RepeatReader.endingPasses(ctx);
    reader.fineParts.addAll(RepeatReader.fineParts(ctx));
    reader.repeatsAround++;
    List<Item> body = reader.items(ctx.event(), ctx.named());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative.isPresent()) {
      endings = endingItems(alternative.get(), false);
    }
    reader.repeatsAround--;

    if (!Item.hasEvent(body)) {
      throw CompileError.at(
          ctx, "this " + name + " has nothing to repeat: it needs a note or rest");
    }
    checkNoSegnoAround(ctx, body);
    for (List<Item> ending : endings) {
      checkNoSegnoAround(ctx, ending);
    }
    RepeatReader.checkNoTempoAtEnd(
        body,
        alternative.isPresent()
            ? "a \\tempo right before the endings goes into each of them"
            : "a \\tempo at the end of a " + name + " goes after its }");
    List<Item> items = new ArrayList<Item>();
    items.add(Item.repeatStart(ctx));
    items.addAll(body);
    for (int i = 0; i < endings.size(); i++) {
      if (endingPasses.get(i).goesBack()) {
        RepeatReader.checkNoTempoAtEnd(
            endings.get(i),
            "a \\tempo at the end of an ending is only for the one of just the last pass");
        RepeatReader.checkNoTime(endings.get(i));
      }
      items.add(Item.endingStart(alternative.get(), endingPasses.get(i)));
      items.addAll(endings.get(i));
      items.add(Item.endingEnd());
    }
    items.add(Item.repeatEnd(ctx));
    return items;
  }

  /**
   * \volta 2 \fine -> where the music ends in the last pass; \volta 1 { e4 } -> e4, which the last
   * pass does not get to
   */
  List<Item> inPasses(LunaParser.InPassesContext ctx) {
    if (!reader.fineParts.contains(ctx)) {
      throw RepeatReader.onlyForFine(ctx);
    }
    List<Item> items = new ArrayList<Item>();
    if (RepeatReader.isFine(ctx)) {
      items.add(Item.fine(ctx.event(0).start, true));
      return items;
    }
    items.addAll(reader.items(ctx.event()));
    if (!Item.hasEvent(items)) {
      throw CompileError.at(ctx, "this \\volta has nothing to play: it needs a note or rest");
    }
    return items;
  }

  /** A \repeat segno has no repeat with signs inside it, and is inside none */
  private static void checkNoSegnoAround(LunaParser.RepeatContext outer, List<Item> inside) {
    for (Item item : inside) {
      if (!item.repeatStart.isPresent()) {
        continue;
      }
      LunaParser.RepeatContext inner = item.repeatStart.get();
      if (RepeatReader.isSegno(outer)) {
        throw CompileError.at(
            inner, "a \\repeat segno has no " + RepeatReader.name(inner) + " inside it");
      }
      if (RepeatReader.isSegno(inner)) {
        throw CompileError.at(inner, "a \\repeat segno cannot be inside a \\repeat volta");
      }
    }
  }
}
