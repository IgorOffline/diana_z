package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Music.Ending;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/** Reads how often a \repeat is played and its endings, and checks that all staves agree on them */
final class RepeatReader {
  private static final int MAX_PASSES = 9999;

  /** How many times a \repeat is played; with volta, once would be no repeat at all */
  static int passes(LunaParser.RepeatContext ctx) {
    boolean isVolta = ctx.kind.getType() == LunaLexer.VOLTA;
    int least = isVolta ? 2 : 1;
    String text = ctx.times.getText();
    int times = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (times < least || times > MAX_PASSES) {
      String what = isVolta ? "\\repeat volta" : "a repeat";
      throw CompileError.at(
          ctx.times, what + " needs " + least + " to " + MAX_PASSES + " passes, not " + text);
    }
    return times;
  }

  /** The \alternative of a \repeat, in its braces or after them; null without one */
  static LunaParser.EndingsContext endings(LunaParser.RepeatContext ctx) {
    LunaParser.EndingsContext inside = null;
    if (!ctx.event().isEmpty()) {
      inside = endingsOf(ctx, ctx.event().get(ctx.event().size() - 1));
    }
    LunaParser.EndingsContext after = endingsOf(ctx, sibling(ctx.getParent(), 1));
    if (inside != null && after != null) {
      throw CompileError.at(after, "a \\repeat has at most one \\alternative");
    }
    LunaParser.EndingsContext endings = inside == null ? after : inside;
    if (endings == null) {
      return null;
    }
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
    return endings;
  }

  /** This event as the \alternative of this \repeat; null when it is something else */
  private static LunaParser.EndingsContext endingsOf(
      LunaParser.RepeatContext repeat, ParseTree event) {
    if (!(event instanceof LunaParser.EventContext)) {
      return null;
    }
    LunaParser.EndingsContext endings = ((LunaParser.EventContext) event).endings();
    return endings != null && repeatOf(endings) == repeat ? endings : null;
  }

  /**
   * The \repeat right before this \alternative, or the one that it is the last event of, or null
   */
  static LunaParser.RepeatContext repeatOf(LunaParser.EndingsContext endings) {
    ParserRuleContext event = endings.getParent();
    ParseTree before = sibling(event, -1);
    if (before instanceof LunaParser.EventContext) {
      LunaParser.RepeatContext repeat = ((LunaParser.EventContext) before).repeat();
      if (repeat != null) {
        return repeat;
      }
    }
    boolean isLast = !(sibling(event, 1) instanceof LunaParser.EventContext);
    if (isLast && event.getParent() instanceof LunaParser.RepeatContext) {
      return (LunaParser.RepeatContext) event.getParent();
    }
    return null;
  }

  /** What is this many places after it in the same braces, or null */
  private static ParseTree sibling(ParserRuleContext ctx, int places) {
    ParserRuleContext parent = ctx.getParent();
    int index = parent.children.indexOf(ctx) + places;
    return index >= 0 && index < parent.children.size() ? parent.children.get(index) : null;
  }

  /** The first ending is for all passes that the others leave */
  static Ending ending(int index, int count, int passes) {
    int last = passes - count + 1 + index;
    return new Ending(index == 0 ? 1 : last, last, passes);
  }

  /**
   * No \tempo at the very end: it would be unclear whether it holds for the next pass too, or only
   * for what is written after it
   */
  static void checkNoTempoAtEnd(List<Item> items, String message) {
    TempoMark last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.tempo != null) {
        last = item.tempo;
      }
    }
    if (last != null) {
      throw CompileError.at(last.start, message);
    }
  }

  /**
   * No \time in an ending but the last: the next ending would go back to the \time from before the
   * endings without a sign for it
   */
  static void checkNoTime(List<Item> ending) {
    for (Item item : ending) {
      if (item.time != null) {
        throw CompileError.at(item.time, "among the endings only the last one can have a \\time");
      }
    }
  }

  /** Every \repeat volta in these items, in the order they start */
  static List<Volta> voltas(List<Item> items) {
    List<Volta> voltas = new ArrayList<Volta>();
    // Those that are not over yet, the innermost one last
    List<Volta> open = new ArrayList<Volta>();
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      if (item.repeatStart != null) {
        Volta volta = new Volta(item.repeatStart, position);
        voltas.add(volta);
        open.add(volta);
      } else if (item.endingStart != null) {
        open.get(open.size() - 1).endings.add(position);
      } else if (item.repeatEnd != null) {
        open.remove(open.size() - 1).end = position;
      }
    }
    return voltas;
  }

  /**
   * The staves go back together, so each one that is still playing has the same repeats: a repeat
   * sign is drawn on every staff, so every staff that is still playing must have it
   */
  static void checkSameRepeats(List<List<Item>> music) {
    for (List<Item> staff : music) {
      for (Volta volta : voltas(staff)) {
        for (int other = 0; other < music.size(); other++) {
          if (Item.ticks(music.get(other)) > volta.start
              && !hasAsMany(music.get(other), staff, volta)) {
            throw CompileError.at(
                volta.ctx,
                "staff "
                    + (other + 1)
                    + " has no such \\repeat volta at the same time: all staves of a score need the"
                    + " same ones");
          }
        }
      }
    }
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

  /** Adds each \bar of these items, the first of which starts at this position */
  private static void addBarlines(
      int position,
      List<Item> items,
      TreeSet<Integer> repeatSigns,
      TreeMap<Integer, LunaParser.BarlineContext> barlines) {
    for (Item item : items) {
      position += item.ticks();
      if (item.barline == null) {
        continue;
      }
      String kind = SymbolReader.barline(item.barline);
      if (position == 0) {
        throw CompileError.at(item.barline, "a \\bar comes after a note or rest, not at the start");
      }
      if (repeatSigns.contains(position)) {
        throw CompileError.at(
            item.barline, "there is a repeat sign here already, in place of this \\bar");
      }
      LunaParser.BarlineContext other = barlines.get(position);
      if (other != null && !SymbolReader.barline(other).equals(kind)) {
        throw CompileError.at(
            item.barline,
            "another \\bar is at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      barlines.put(position, item.barline);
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
        boolean isFirst = endings.get(ticks).endingStart.first == 1;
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
    Token firstQ = null;
    Token firstLength = null;
    for (Item item : items) {
      boolean isLength = item.repeat != null && !item.isChord;
      boolean isWrittenChord = item.repeat == null && item.isChord;
      if (isWrittenChord && firstQ != null) {
        throw unclearRepeat(firstQ, "q", "chord");
      }
      if (!isLength && firstLength != null) {
        throw unclearRepeat(firstLength, "length", "note");
      }
      hasChord |= isWrittenChord;
      hasNote |= !isLength;
      if (isLength && !hasNote && firstLength == null) {
        firstLength = item.repeat;
      } else if (item.repeat != null && item.isChord && !hasChord && firstQ == null) {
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
