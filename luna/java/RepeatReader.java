package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Sheet.Ending;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/** Reads how often a \repeat is played and its endings, and checks that all staves agree on them */
final class RepeatReader {
  private static final int MAX_PASSES = 9999;

  /** How many times a \repeat is played; with volta or segno, once would be no repeat at all */
  static int passes(LunaParser.RepeatContext ctx) {
    boolean isVolta = hasSigns(ctx) || isTremolo(ctx);
    int least = isVolta ? 2 : 1;
    String text = ctx.times.getText();
    int times = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (times < least || times > MAX_PASSES) {
      String what = isVolta ? name(ctx) : "a repeat";
      throw CompileError.at(
          ctx.times, what + " needs " + least + " to " + MAX_PASSES + " passes, not " + text);
    }
    return times;
  }

  /** Whether it is written with signs: a volta or a segno, which are played where they are */
  static boolean hasSigns(LunaParser.RepeatContext ctx) {
    return ctx.kind.getType() == LunaLexer.VOLTA || isSegno(ctx);
  }

  static boolean isSegno(LunaParser.RepeatContext ctx) {
    return ctx.kind.getType() == LunaLexer.SEGNO_REPEAT;
  }

  static boolean isTremolo(LunaParser.RepeatContext ctx) {
    return ctx.kind.getType() == LunaLexer.TREMOLO_REPEAT;
  }

  static boolean isPercent(LunaParser.RepeatContext ctx) {
    return ctx.kind.getType() == LunaLexer.PERCENT;
  }

  /**
   * The \volta 2 \fine and \volta 1 { ... } that this repeat ends with, which ItemReader may read;
   * checks that they are written so, and only in a \repeat segno without endings
   */
  static List<LunaParser.InPassesContext> fineParts(LunaParser.RepeatContext ctx) {
    List<LunaParser.InPassesContext> parts = new ArrayList<LunaParser.InPassesContext>();
    List<LunaParser.EventContext> events = ctx.event();
    for (int i = 0; i < events.size(); i++) {
      if (!Tree.has(events.get(i).inPasses())) {
        continue;
      }
      LunaParser.InPassesContext part = events.get(i).inPasses();
      if (!isSegno(ctx)) {
        throw onlyForFine(part);
      }
      if (endings(ctx).isPresent()) {
        throw CompileError.at(part, "a \\repeat segno with a \\fine has no \\alternative");
      }
      boolean isFine = isFine(part);
      boolean isRight = parts.isEmpty() ? isFine && i == events.size() - 2 : !isFine;
      if (!isRight) {
        throw onlyForFine(part);
      }
      parts.add(part);
    }
    if (parts.isEmpty()) {
      return parts;
    }
    if (parts.size() == 1) {
      throw onlyForFine(parts.get(0));
    }
    int passes = passes(ctx);
    LunaParser.InPassesContext fine = parts.get(0);
    if (fine.passes.size() != 1 || number(fine.passes.get(0)) != passes) {
      throw CompileError.at(
          fine, "the \\fine is for the last pass: write \\volta " + passes + " \\fine");
    }
    LunaParser.InPassesContext after = parts.get(1);
    String others = "1";
    for (int pass = 2; pass < passes; pass++) {
      others += "," + pass;
    }
    boolean isOthers = after.passes.size() == passes - 1;
    for (int i = 0; isOthers && i < after.passes.size(); i++) {
      isOthers = number(after.passes.get(i)) == i + 1;
    }
    if (!isOthers) {
      throw CompileError.at(
          after,
          "what comes after the \\fine is for the other passes: write \\volta "
              + others
              + " { ... }");
    }
    return parts;
  }

  /** \volta 2 \fine, without braces */
  static boolean isFine(LunaParser.InPassesContext part) {
    return !Tree.has(part.MUSIC_LBRACE()) && Tree.has(part.event(0).fine());
  }

  private static int number(Token token) {
    String text = token.getText();
    return text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
  }

  static CompileError onlyForFine(ParserRuleContext part) {
    return CompileError.at(
        part,
        "\\volta is only for the end of a \\repeat segno, as in"
            + " \\repeat segno 2 { c1 d \\volta 2 \\fine \\volta 1 { e } }");
  }

  /** Whether the music of this \repeat segno ends at a \fine in its last pass */
  static boolean hasFine(LunaParser.RepeatContext ctx) {
    for (LunaParser.EventContext event : ctx.event()) {
      if (Tree.has(event.inPasses())) {
        return true;
      }
    }
    return false;
  }

  /** \repeat volta or \repeat segno, for error messages */
  static String name(LunaParser.RepeatContext ctx) {
    return "\\repeat " + ctx.kind.getText();
  }

  /**
   * The words at the end of a \repeat segno, or of an ending of it: D.S. goes back to the segno,
   * and D.C. to the start of the music; 2 V. says to go back twice
   *
   * @param times how many times it goes back there
   */
  static String jumpWords(int times, boolean isEnding, boolean hasFine, boolean isAtStart) {
    String words = isAtStart ? "D.C." : "D.S.";
    if (times > 1) {
      words += " " + times + " V.";
    }
    if (isEnding) {
      return words + (times > 1 ? " e poi la Coda" : " al Coda");
    }
    if (hasFine) {
      words += " al Fine";
    }
    return words;
  }

  /** The \alternative of a \repeat, in its braces or after them; empty without one */
  static Optional<LunaParser.EndingsContext> endings(LunaParser.RepeatContext ctx) {
    Optional<LunaParser.EndingsContext> inside = Optional.empty();
    if (!ctx.event().isEmpty()) {
      inside = endingsOf(ctx, Optional.<ParseTree>of(ctx.event().get(ctx.event().size() - 1)));
    }
    ParserRuleContext event = ctx.getParent();
    while (isAroundOne(event.getParent())) {
      event = event.getParent().getParent();
    }
    Optional<LunaParser.EndingsContext> after = endingsOf(ctx, sibling(event, 1));
    if (inside.isPresent() && after.isPresent()) {
      throw CompileError.at(after.get(), "a \\repeat has at most one \\alternative");
    }
    if (!inside.isPresent() && !after.isPresent()) {
      return Optional.empty();
    }
    LunaParser.EndingsContext endings = inside.isPresent() ? inside.get() : after.get();
    int count = endings.ending().size();
    if (count < 2) {
      throw CompileError.at(
          endings, "\\alternative needs two endings or more, like { { d4 } { e4 } }");
    }
    if (count > passes(ctx)) {
      throw CompileError.at(
          endings,
          "this \\alternative has "
              + count
              + " endings, but the \\repeat has only "
              + passes(ctx)
              + " passes");
    }
    return Optional.of(endings);
  }

  /** unfoldRepeats \repeat volta 2 { c1 }, without braces around the repeat */
  private static boolean isAroundOne(ParserRuleContext ctx) {
    if (ctx instanceof LunaParser.TaggedContext) {
      return !Tree.has(((LunaParser.TaggedContext) ctx).MUSIC_LBRACE());
    }
    return ctx instanceof LunaParser.UnfoldedContext
        && !Tree.has(((LunaParser.UnfoldedContext) ctx).MUSIC_LBRACE());
  }

  /** This event as the \alternative of this \repeat; empty when it is something else */
  private static Optional<LunaParser.EndingsContext> endingsOf(
      LunaParser.RepeatContext repeat, Optional<ParseTree> event) {
    if (!isEvent(event)) {
      return Optional.empty();
    }
    LunaParser.EndingsContext endings = ((LunaParser.EventContext) event.get()).endings();
    if (!Tree.has(endings)) {
      return Optional.empty();
    }
    Optional<LunaParser.RepeatContext> owner = repeatOf(endings);
    return owner.isPresent() && owner.get() == repeat
        ? Optional.of(endings)
        : Optional.<LunaParser.EndingsContext>empty();
  }

  private static boolean isEvent(Optional<ParseTree> tree) {
    return tree.isPresent() && tree.get() instanceof LunaParser.EventContext;
  }

  /**
   * The \repeat right before this \alternative, or the one that it is the last event of; empty
   * without one
   */
  static Optional<LunaParser.RepeatContext> repeatOf(LunaParser.EndingsContext endings) {
    ParserRuleContext event = endings.getParent();
    Optional<ParseTree> before = sibling(event, -1);
    if (isEvent(before)) {
      Optional<LunaParser.RepeatContext> repeat = repeatIn((LunaParser.EventContext) before.get());
      if (repeat.isPresent()) {
        return repeat;
      }
    }
    boolean isLast = !isEvent(sibling(event, 1));
    if (isLast && event.getParent() instanceof LunaParser.RepeatContext) {
      return Optional.of((LunaParser.RepeatContext) event.getParent());
    }
    return Optional.empty();
  }

  /**
   * This \repeat, or the one of an unfoldRepeats or \tag without braces; empty for anything else
   */
  private static Optional<LunaParser.RepeatContext> repeatIn(LunaParser.EventContext event) {
    LunaParser.UnfoldedContext unfolded = event.unfolded();
    if (Tree.has(unfolded) && !Tree.has(unfolded.MUSIC_LBRACE())) {
      return repeatIn(unfolded.event(0));
    }
    LunaParser.TaggedContext tagged = event.tagged();
    if (Tree.has(tagged) && !Tree.has(tagged.MUSIC_LBRACE()) && !tagged.event().isEmpty()) {
      return repeatIn(tagged.event(0));
    }
    return Optional.ofNullable(event.repeat());
  }

  private static Optional<ParseTree> sibling(ParserRuleContext ctx, int places) {
    ParserRuleContext parent = ctx.getParent();
    int index = parent.children.indexOf(ctx) + places;
    if (index < 0 || index >= parent.children.size()) {
      return Optional.empty();
    }
    return Optional.of(parent.children.get(index));
  }

  static List<Ending> endingPasses(LunaParser.RepeatContext repeat) {
    Optional<LunaParser.EndingsContext> found = endings(repeat);
    if (!found.isPresent()) {
      return new ArrayList<Ending>();
    }
    LunaParser.EndingsContext ctx = found.get();
    List<Ending> usual = usualPasses(ctx.ending().size(), passes(repeat));
    boolean hasLists = false;
    for (LunaParser.EndingContext ending : ctx.ending()) {
      hasLists |= Tree.has(ending.IN_PASSES());
    }
    if (!hasLists) {
      return usual;
    }
    List<Ending> written = writtenPasses(ctx, passes(repeat));
    for (int i = 0; isSegno(repeat) && i < written.size(); i++) {
      if (!written.get(i).isSame(usual.get(i))) {
        throw CompileError.at(
            ctx.ending(i),
            "the endings of a \\repeat segno are for one pass each, in order, but the first one may"
                + " be for more: write "
                + volta(usual.get(i)));
      }
    }
    return written;
  }

  /** Without lists of passes, the first ending is for all that the others leave */
  private static List<Ending> usualPasses(int count, int passes) {
    List<Ending> endings = new ArrayList<Ending>();
    int pass = 1;
    for (int i = 0; i < count; i++) {
      Ending ending = new Ending(passes);
      int last = passes - count + 1 + i;
      while (pass <= last) {
        ending.add(pass);
        pass++;
      }
      endings.add(ending);
    }
    return endings;
  }

  /** \volta 1,3 { d4 } \volta 2 { e4 }: each pass is in one of the lists */
  private static List<Ending> writtenPasses(LunaParser.EndingsContext ctx, int passes) {
    List<Ending> endings = new ArrayList<Ending>();
    TreeSet<Integer> all = new TreeSet<Integer>();
    for (LunaParser.EndingContext written : ctx.ending()) {
      if (!Tree.has(written.IN_PASSES())) {
        throw CompileError.at(
            written, "this ending needs a \\volta too, as others have one: \\volta 2 { ... }");
      }
      TreeSet<Integer> own = new TreeSet<Integer>();
      for (Token token : written.passes) {
        int pass = number(token);
        if (pass < 1 || pass > passes) {
          throw CompileError.at(
              token, "the \\repeat has the passes 1 to " + passes + ", but no " + token.getText());
        }
        if (!all.add(pass)) {
          throw CompileError.at(
              token, "pass " + pass + " has its ending already: each pass ends in one of them");
        }
        own.add(pass);
      }
      if (endings.isEmpty() && !own.contains(1)) {
        throw CompileError.at(
            written, "the ending for the first pass comes first, as in \\volta 1,3 { ... }");
      }
      Ending ending = new Ending(passes);
      for (Integer pass : own) {
        ending.add(pass);
      }
      endings.add(ending);
    }
    for (int pass = 1; pass <= passes; pass++) {
      if (!all.contains(pass)) {
        throw CompileError.at(
            ctx, "pass " + pass + " has no ending: write it after the \\volta of one of them");
      }
    }
    return endings;
  }

  /** \volta 1,2, for error messages */
  private static String volta(Ending ending) {
    String passes = "";
    for (int[] range : ending.ranges) {
      for (int pass = range[0]; pass <= range[1]; pass++) {
        passes += (passes.isEmpty() ? "" : ",") + pass;
      }
    }
    return "\\volta " + passes;
  }

  /**
   * No \tempo at the very end: it would be unclear whether it holds for the next pass too, or only
   * for what is written after it
   */
  static void checkNoTempoAtEnd(List<Item> items, String message) {
    Optional<TempoMark> last = Optional.empty();
    for (Item item : items) {
      if (item.event.isPresent()) {
        last = Optional.empty();
      } else if (item.tempo.isPresent()) {
        last = item.tempo;
      }
    }
    if (last.isPresent()) {
      throw CompileError.at(last.get().start, message);
    }
  }

  /**
   * No \time in an ending that goes back: what comes next would go back to the \time from before
   * the endings without a sign for it
   */
  static void checkNoTime(List<Item> ending) {
    for (Item item : ending) {
      if (item.time.isPresent()) {
        throw CompileError.at(
            item.time.get(),
            "among the endings only the one of just the last pass can have a \\time");
      }
    }
  }

  /** Every \repeat volta or segno in these items, in the order they start */
  static List<Volta> voltas(List<Item> items) {
    List<Volta> voltas = new ArrayList<Volta>();
    List<Volta> open = new ArrayList<Volta>();
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.repeatStart.isPresent()) {
        Volta volta = new Volta(item.repeatStart.get(), position);
        voltas.add(volta);
        open.add(volta);
      } else if (item.endingStart.isPresent()) {
        open.get(open.size() - 1).endings.add(position);
        open.get(open.size() - 1).passes.add(item.endingStart.get());
      } else if (item.repeatEnd.isPresent()) {
        open.remove(open.size() - 1).end = position;
      }
    }
    return voltas;
  }

  /**
   * The staves go back together, so each one that is still playing has the same repeats: a repeat
   * sign is drawn on every staff, so every staff that is still playing must have it. One without
   * any has those of another staff already
   */
  static void checkSameRepeats(List<List<Item>> music, List<LunaParser.StaffContext> staves) {
    for (List<Item> staff : music) {
      for (Volta volta : voltas(staff)) {
        for (int other = 0; other < music.size(); other++) {
          if (needsRepeats(music.get(other), staves.get(other))
              && Item.ticks(music.get(other)) > volta.start
              && !hasAsMany(music.get(other), staff, volta)) {
            throw CompileError.at(
                volta.ctx,
                "staff "
                    + (other + 1)
                    + " has no such \\repeat volta at the same time: write the same ones in every"
                    + " staff, or in only one of them, which is enough");
          }
        }
      }
    }
  }

  /**
   * Whether a staff has the repeats of the others: only a \new Dynamics may go without, as it is
   * not played, unless it has a \tempo, which is; so may a staff for a part of the music, which is
   * played with the others
   */
  static boolean needsRepeats(List<Item> items, LunaParser.StaffContext staff) {
    boolean isPlayed = !StaffReader.isDynamics(staff) || hasTempo(items);
    return isPlayed && !PassingStaff.isOne(staff);
  }

  private static boolean hasTempo(List<Item> items) {
    for (Item item : items) {
      if (item.tempo.isPresent()) {
        return true;
      }
    }
    return false;
  }

  /**
   * Each \bar needs music before it in its staff, and is for all staves, so there is only one kind
   * of barline at a time; a repeat sign is drawn in place of a barline, so there is no \bar with it
   */
  static void checkBarlines(List<List<Item>> music) {
    TreeSet<Integer> repeatSigns = new TreeSet<Integer>();
    for (List<Item> staff : music) {
      for (Volta volta : voltas(staff)) {
        repeatSigns.add(volta.start);
        if (volta.endings.isEmpty()) {
          repeatSigns.add(volta.end);
        } else {
          // An ending goes back where the next one starts
          repeatSigns.addAll(volta.endings.subList(1, volta.endings.size()));
          if (volta.lastGoesBack()) {
            repeatSigns.add(volta.end);
          }
        }
      }
    }
    TreeMap<Integer, LunaParser.BarlineContext> barlines =
        new TreeMap<Integer, LunaParser.BarlineContext>();
    for (List<Item> staff : music) {
      addBarlines(0, staff, repeatSigns, barlines);
      int position = 0;
      for (Item item : staff) {
        for (List<Item> voice : item.otherVoices) {
          addBarlines(position, voice, repeatSigns, barlines);
        }
        position += item.ticks();
      }
    }
  }

  private static void addBarlines(
      int position,
      List<Item> items,
      TreeSet<Integer> repeatSigns,
      TreeMap<Integer, LunaParser.BarlineContext> barlines) {
    for (Item item : items) {
      position += item.ticks();
      if (!item.barline.isPresent()) {
        continue;
      }
      String kind = SymbolReader.barline(item.barline.get());
      if (position == 0) {
        throw CompileError.at(
            item.barline.get(),
            "a "
                + item.barline.get().start.getText()
                + " comes after a note or rest, not at the start");
      }
      // A repeat sign by hand joins the one of a \repeat volta, as .|: and :|. make :..:
      if (repeatSigns.contains(position) && !kind.startsWith("Repeat")) {
        throw CompileError.at(
            item.barline.get(),
            "there is a repeat sign here already, in place of this "
                + item.barline.get().start.getText());
      }
      boolean isOther =
          barlines.containsKey(position)
              && !SymbolReader.barline(barlines.get(position)).equals(kind);
      if (isOther) {
        LunaParser.BarlineContext other = barlines.get(position);
        throw CompileError.at(
            item.barline.get(),
            "another "
                + other.start.getText()
                + " is at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      barlines.put(position, item.barline.get());
    }
  }

  /**
   * Each ending after the first one goes back to the \time from before the endings, in every staff;
   * so a new \time at its start must be in every staff, or it would hold for only some of them
   *
   * @param times every \time of the score, by how many ticks after the start of the music it is
   */
  static void checkTimesOfEndings(
      List<List<Item>> music, TreeMap<Integer, LunaParser.TimeSignatureContext> times) {
    for (int i = 0; i < music.size(); i++) {
      TreeMap<Integer, Item> endings = new TreeMap<Integer, Item>();
      BarReader.addEndings(music.get(i), endings);
      TreeMap<Integer, LunaParser.TimeSignatureContext> own =
          new TreeMap<Integer, LunaParser.TimeSignatureContext>();
      BarReader.addTimes(music.get(i), own);
      for (Integer ticks : endings.keySet()) {
        boolean isFirst = endings.get(ticks).endingStart.get().isFirst();
        if (!isFirst && times.containsKey(ticks) && !own.containsKey(ticks)) {
          throw CompileError.at(
              times.get(ticks),
              "a \\time at the start of an ending must be in every staff: staff "
                  + (i + 1)
                  + " has none there");
        }
      }
    }
  }

  /**
   * Whether there are at least as many like this one as in the other items: one may be in another
   */
  static boolean hasAsMany(List<Item> items, List<Item> others, Volta wanted) {
    return count(items, wanted) >= count(others, wanted);
  }

  private static int count(List<Item> items, Volta wanted) {
    int count = 0;
    for (Volta volta : voltas(items)) {
      if (volta.isSame(wanted)) {
        count++;
      }
    }
    return count;
  }

  /**
   * Refuses \grace { q8 <d f> }, as it is not clear whether the q is the chord before the grace
   * notes or the one after it; \grace { 8 d } is the same with a note
   */
  static void checkGraceRepeats(List<Item> items) {
    // Whether what a q, or a length alone, repeats is among the grace notes
    boolean hasChord = false;
    boolean hasNote = false;
    Optional<Token> firstQ = Optional.empty();
    Optional<Token> firstLength = Optional.empty();
    for (Item item : items) {
      boolean isLength = item.repeat.isPresent() && !item.isChord;
      boolean isWrittenChord = !item.repeat.isPresent() && item.isChord;
      if (isWrittenChord && firstQ.isPresent()) {
        throw unclearRepeat(firstQ.get(), "q", "chord");
      }
      if (!isLength && firstLength.isPresent()) {
        throw unclearRepeat(firstLength.get(), "length", "note");
      }
      hasChord |= isWrittenChord;
      hasNote |= !isLength;
      if (isLength && !hasNote && !firstLength.isPresent()) {
        firstLength = item.repeat;
      } else if (item.repeat.isPresent() && item.isChord && !hasChord && !firstQ.isPresent()) {
        firstQ = item.repeat;
      }
    }
  }

  private static CompileError unclearRepeat(Token repeat, String what, String repeated) {
    return CompileError.at(
        repeat,
        "this "
            + what
            + " could mean the "
            + repeated
            + " before these grace notes or the one after it: write out its notes");
  }
}
