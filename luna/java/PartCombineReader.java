package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Music.Skip;
import luna.Timing.Length;
import luna.Timing.Tuplet;
import org.antlr.v4.runtime.Token;

/** Reads a \partCombine: two parts, such as those of two flutes, on one staff */
final class PartCombineReader {
  private static final String AS_VOICES = ": write the two parts as << { } \\\\ { } >>";

  private final ItemReader reader;

  /** Whether the next one in this staff has its Solo and a2 */
  boolean hasTexts = true;

  PartCombineReader(ItemReader reader) {
    this.reader = reader;
  }

  /** \set Staff.printPartCombineTexts = ##f */
  void readTexts(LunaParser.PartTextsContext texts) {
    hasTexts = texts.getText().endsWith("##t");
  }

  /** \partCombine { c''4 e'' } { a'4 e'' } -> a chord, and one e'' with an a2 over it */
  List<Item> partCombine(LunaParser.PartCombineContext ctx) {
    String name = ctx.start.getText();
    if (!name.equals("\\partCombine")) {
      throw CompileError.at(
          ctx,
          "a "
              + name
              + " is not supported: a plain \\partCombine chooses by itself where its parts are"
              + " together, and to choose it yourself"
              + AS_VOICES.substring(1));
    }
    checkAround(ctx);
    reader.emptyChord.checkBeforeVoices();
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    List<List<Item>> parts = new ArrayList<List<Item>>();
    for (LunaParser.BodyContext body : ctx.body()) {
      reader.tupletSpan = Optional.empty();
      reader.voicesAround++;
      parts.add(reader.items(body));
      reader.emptyChord.checkEnd();
      reader.voicesAround--;
    }
    reader.tupletSpan = spanBefore;
    if (parts.size() != 2) {
      throw CompileError.at(
          ctx, "a \\partCombine has two parts, like \\partCombine { c''4 } { a'4 }");
    }
    List<Item> atStart = takeStyles(parts);
    for (int i = 0; i < 2; i++) {
      if (!Item.hasEvent(parts.get(i))) {
        throw CompileError.at(
            ctx.body(i), "nothing is played in this part: write R1 or s1, for example");
      }
      for (Item item : parts.get(i)) {
        checkItem(item, ctx.start);
      }
      EventReader.checkLines(parts.get(i));
    }
    int ticks = Item.ticks(parts.get(0));
    int otherTicks = Item.ticks(parts.get(1));
    if (ticks != otherTicks) {
      throw CompileError.at(
          ctx.body(1),
          "both parts of a \\partCombine must be equally long, but this one is "
              + (otherTicks < ticks ? "shorter" : "longer")
              + " than the first: fill the shorter one with rests");
    }
    List<Item> items = new ArrayList<Item>(atStart);
    items.add(Item.partsStart(PartPair.of(ctx.start, parts)));
    items.addAll(together(parts, ctx.start, hasTexts));
    items.add(Item.partsEnd());
    return items;
  }

  /**
   * Takes each \accidentalStyle, \partial and \numericTimeSignature before the first note out of
   * the parts: they are for the whole staff, so it is enough to have those of the first part once
   */
  private static List<Item> takeStyles(List<List<Item>> parts) {
    List<Item> taken = new ArrayList<Item>();
    for (List<Item> part : parts) {
      List<Item> others = new ArrayList<Item>();
      boolean isAtStart = true;
      for (Item item : part) {
        isAtStart &= !item.event.isPresent();
        boolean isStyle =
            item.accidentalStyle.isPresent()
                || item.pickup.isPresent()
                || item.timeStyle.isPresent();
        if (!isAtStart || !isStyle) {
          others.add(item);
        } else if (!hasSame(taken, item)) {
          taken.add(item);
        }
      }
      part.clear();
      part.addAll(others);
    }
    return taken;
  }

  private static boolean hasSame(List<Item> items, Item item) {
    for (Item other : items) {
      if (other.written.get().getText().equals(item.written.get().getText())) {
        return true;
      }
    }
    return false;
  }

  /** What is around it would be done after it, and move the notes away from what they look like */
  private void checkAround(LunaParser.PartCombineContext ctx) {
    Token start = ctx.start;
    boolean isTurned = reader.octavesAround > 0 || reader.retrogradesAround > 0;
    boolean isTimed = reader.tupletsAround > 0 || reader.scaling.isPresent();
    if (isTurned || isTimed || reader.turn.isPresent()) {
      throw CompileError.at(
          start,
          "write the \\relative, \\tuplet or the like that this \\partCombine is in inside of it,"
              + " for each part, as in \\partCombine \\relative { c''4 d } \\relative { a'4 b }");
    }
    if (reader.voicesAround > 0) {
      throw CompileError.at(
          start, "a \\partCombine is for all of its staff, so it cannot be in one of its voices");
    }
    if (reader.isInGrace) {
      throw CompileError.at(start, "grace notes cannot have a \\partCombine");
    }
    boolean isPlainStaff = !reader.isInChordNames && !reader.isInDrumMode;
    if (reader.staff.isPresent()) {
      isPlainStaff &= !StaffReader.isForDrums(reader.staff.get());
      isPlainStaff &= !StaffReader.isDynamics(reader.staff.get());
      isPlainStaff &= !StaffReader.isTab(reader.staff.get());
      if (!reader.staff.get().lyrics().isEmpty()) {
        throw CompileError.at(
            start,
            "a staff with an \\addlyrics cannot have a \\partCombine, as it would not be clear"
                + " which part has the words"
                + AS_VOICES);
      }
    }
    if (!isPlainStaff) {
      throw CompileError.at(start, "a \\partCombine is only for the notes of a \\new Staff");
    }
  }

  private static void checkItem(Item item, Token start) {
    if (item.isRepeat()) {
      throw CompileError.at(
          start,
          "a \\repeat with repeat signs is for both parts of a \\partCombine: write it around the"
              + " \\partCombine, as in \\repeat volta 2 { \\partCombine { c''1 } { a'1 } }");
    }
    if (item.isVoicesEdge) {
      throw CompileError.at(
          start, "each part of a \\partCombine is one voice, without a << >> of voices in it");
    }
    if (!item.event.isPresent()) {
      boolean isForStaff = item.key.isPresent() || item.clef.isPresent() || item.time.isPresent();
      isForStaff |= item.tempo.isPresent() || item.rehearsalMark.isPresent();
      isForStaff |= item.barline.isPresent() || item.lineBreak.isPresent();
      if (!isForStaff && !item.barCheck.isPresent()) {
        Token sign = item.written.isPresent() ? item.written.get().start : start;
        throw CompileError.at(
            sign,
            "a "
                + sign.getText()
                + " cannot be in a part of a \\partCombine, only notes, rests, and signs such as"
                + " \\key and \\bar"
                + AS_VOICES);
      }
      return;
    }
    MarkTokenGroup marks = item.marks;
    if (item.isAgain() || item.event.get().marks.tremoloPlace.isPresent()) {
      throw CompileError.at(
          marks.again.orElse(marks.tremoloRepeat.orElse(start)),
          "a part of a \\partCombine cannot have this repeat: write its notes out");
    }
    List<Token> refused = new ArrayList<Token>(marks.pedalsDown);
    refused.addAll(marks.pedalsUp);
    if (!refused.isEmpty()) {
      throw CompileError.at(
          refused.get(0),
          "a part of a \\partCombine cannot have a " + refused.get(0).getText() + AS_VOICES);
    }
    if (!marks.laters.isEmpty()) {
      throw CompileError.at(
          marks.start.orElse(start),
          "a part of a \\partCombine cannot have an \\after: write its dynamics at a note");
    }
  }

  /** The notes, rests and signs of both parts, in one voice or two as they go together */
  private static List<Item> together(List<List<Item>> parts, Token start, boolean hasTexts) {
    PartMoments moments = new PartMoments(parts.get(0), parts.get(1));
    PartLayout layout = new PartLayout(Item.ticks(parts.get(0)));
    List<List<Optional<PartVoice>>> voices = new ArrayList<List<Optional<PartVoice>>>();
    for (int part = 0; part < 2; part++) {
      voices.add(moments.voices(part == 0));
      checkLines(parts.get(part), voices.get(part), layout);
      addSigns(parts.get(part), part, layout);
    }
    for (int part = 0; part < 2; part++) {
      checkTuplets(parts, voices, part, start);
    }
    List<Optional<String>> words = moments.words(hasTexts);
    int[] next = {0, 0};
    List<List<Item>> events = Arrays.asList(events(parts.get(0)), events(parts.get(1)));
    int[] ends = {0, 0};
    for (int i = 0; i < moments.ticks.size(); i++) {
      int tick = moments.ticks.get(i);
      List<Optional<Item>> now = new ArrayList<Optional<Item>>();
      for (int part = 0; part < 2; part++) {
        Optional<Item> item = Optional.empty();
        if (ends[part] == tick && next[part] < events.get(part).size()) {
          Item event = events.get(part).get(next[part]);
          Optional<PartVoice> voice = voices.get(part).get(next[part]);
          if (voice.isPresent()) {
            item = Optional.of(event.inPart(voice.get(), words.get(i)));
          }
          ends[part] += event.ticks();
          next[part]++;
        }
        now.add(item);
      }
      if (moments.state(i) == PartState.CHORD) {
        layout.add(0, tick, PartChord.of(now.get(0).get(), now.get(1).get(), words.get(i)));
        continue;
      }
      for (int part = 0; part < 2; part++) {
        if (now.get(part).isPresent()) {
          layout.add(part, tick, now.get(part).get());
        }
      }
    }
    return layout.items();
  }

  private static List<Item> events(List<Item> items) {
    List<Item> events = new ArrayList<Item>();
    for (Item item : items) {
      if (item.event.isPresent()) {
        events.add(item);
      }
    }
    return events;
  }

  /** A \key or \bar is for the whole staff, so what the second part has the first one has too */
  private static void addSigns(List<Item> items, int part, PartLayout layout) {
    int position = 0;
    for (Item item : items) {
      if (item.event.isPresent()) {
        position += item.ticks();
      } else if (!item.barCheck.isPresent()) {
        if (part == 0) {
          layout.addSign(position, item);
        } else if (!layout.hasSign(position, item)) {
          Token start = item.written.get().start;
          throw CompileError.at(
              start,
              "a "
                  + start.getText()
                  + " is for both parts of a \\partCombine: write the same one at this place of the"
                  + " first part, where it is enough");
        }
      }
    }
  }

  /**
   * A slur, for example, ends in the voice where it started. Rests that both parts have may be
   * between, and then there are two voices all the way, so that it stays in one of them
   */
  private static void checkLines(
      List<Item> items, List<Optional<PartVoice>> voices, PartLayout layout) {
    OpenMarks open = new OpenMarks();
    List<Item> events = events(items);
    Map<Token, Integer> starts = new HashMap<Token, Integer>();
    int[] ticks = new int[events.size()];
    for (int i = 0; i < events.size(); i++) {
      ticks[i] = i == 0 ? 0 : ticks[i - 1] + events.get(i - 1).ticks();
      List<Token> before = open.all();
      List<Token> shared = new ArrayList<Token>();
      for (Token start : before) {
        if (open.isShared(start)) {
          shared.add(start);
        }
      }
      open.add(events.get(i));
      for (Token start : before) {
        if (open.all().contains(start)) {
          continue;
        }
        int first = starts.get(start);
        List<Optional<PartVoice>> around = voices.subList(first, i + 1);
        if (isInOneVoice(around, shared.contains(start))) {
          continue;
        }
        if (!voices.get(i).isPresent() || !voices.get(i).equals(voices.get(first))) {
          throw CompileError.at(
              start,
              "this "
                  + start.getText()
                  + " goes on where the \\partCombine puts the parts together or apart"
                  + AS_VOICES);
        }
        layout.keepTwoVoices(ticks[first], ticks[i]);
      }
      for (Token start : open.all()) {
        if (!before.contains(start)) {
          starts.put(start, i);
        }
      }
    }
  }

  /**
   * @param isShared whether it is something that both parts have wherever they are together: there
   *     the signs of only one part are drawn, or those of both as one
   */
  private static boolean isInOneVoice(List<Optional<PartVoice>> voices, boolean isShared) {
    boolean isOne = true;
    boolean isTogether = true;
    for (Optional<PartVoice> voice : voices) {
      isOne &= voice.equals(voices.get(0));
      isTogether &= !voice.isPresent() || voice.get() == PartVoice.SHARED;
    }
    return isOne || isShared && isTogether;
  }

  /** All of a tuplet is in one voice, or in the one that both parts share */
  private static void checkTuplets(
      List<List<Item>> parts, List<List<Optional<PartVoice>>> voices, int part, Token start) {
    List<Item> events = events(parts.get(part));
    List<Optional<PartVoice>> inTuplet = new ArrayList<Optional<PartVoice>>();
    int position = 0;
    int from = 0;
    for (int i = 0; i < events.size(); i++) {
      Optional<Tuplet> tuplet = events.get(i).event.get().length.tuplet;
      if (inTuplet.isEmpty()) {
        from = position;
      }
      position += events.get(i).ticks();
      if (!tuplet.isPresent()) {
        continue;
      }
      inTuplet.add(voices.get(part).get(i));
      if (!tuplet.get().isLast) {
        continue;
      }
      boolean isOne = true;
      for (Optional<PartVoice> voice : inTuplet) {
        isOne &= voice.equals(inTuplet.get(0));
      }
      if (!isOne
          && !isAllShared(events(parts.get(1 - part)), voices.get(1 - part), from, position)) {
        throw CompileError.at(
            events.get(i).tuplet.orElse(start),
            "the \\partCombine puts the parts together or apart inside this tuplet" + AS_VOICES);
      }
      inTuplet.clear();
    }
  }

  /** Whether all of this part is drawn for both parts between these ticks */
  private static boolean isAllShared(
      List<Item> events, List<Optional<PartVoice>> voices, int from, int to) {
    int position = 0;
    for (int i = 0; i < events.size(); i++) {
      boolean isInside = position >= from && position < to;
      if (isInside && !voices.get(i).equals(Optional.of(PartVoice.SHARED))) {
        return false;
      }
      position += events.get(i).ticks();
    }
    return true;
  }

  /** Nothing for so many ticks */
  static List<Item> silence(int ticks) {
    List<Item> silence = new ArrayList<Item>();
    List<Length> lengths = SymbolReader.lengths(ticks);
    int left = ticks;
    for (Length length : lengths) {
      left -= length.ticks();
    }
    if (left > 0) {
      // Part of a tuplet, which no plain lengths fill
      lengths.add(new Length("TwoHundredFiftySixth", 0).lasting(left));
    }
    for (Length length : lengths) {
      silence.add(Item.event(new Skip(length, new Marking.MarkGroup()), new MarkTokenGroup()));
    }
    return silence;
  }
}
