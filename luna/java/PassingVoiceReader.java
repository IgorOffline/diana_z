package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.PassingVoice.Line;
import luna.PassingVoice.Part;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Reads each voice that starts inside one of the voices of a \new Staff << >>, and makes it one
 * more voice of that staff, which is silent before and after its music. Those that are not there at
 * the same time share a place, as a staff has only four
 */
final class PassingVoiceReader {
  private final ItemReader reader;

  /** Those that are read, but not in the staff yet */
  private final List<PassingVoice> waiting = new ArrayList<PassingVoice>();

  /** What was in music that JoinReader.java put into a voice, or could not be one chord there */
  private final List<Part> others = new ArrayList<Part>();

  /** Voices that only had others in them, and so are not in the staff */
  private final Set<ParserRuleContext> leftOut = new HashSet<ParserRuleContext>();

  PassingVoiceReader(ItemReader reader) {
    this.reader = reader;
  }

  /** c'2 \new Voice { d' } e'1: silence for as long as its music, which waits at the start of it */
  List<Item> inTurn(LunaParser.PassingContext ctx) {
    PassingVoice voice = voice(ctx, ctx.name, ctx.body(), false);
    List<Item> silence = silence(Item.ticks(voice.items), ctx.start);
    if (silence.isEmpty()) {
      throw CompileError.at(ctx, "nothing is played in this voice: write s1, for example");
    }
    silence.get(0).passing = Optional.of(voice);
    return silence;
  }

  /** << { c'2 } \new Voice { d' } >>: the music in the braces, with all voices beside it before */
  List<Item> beside(LunaParser.VoicesContext ctx) {
    List<Item> main = new ArrayList<Item>();
    List<List<Item>> all = new ArrayList<List<Item>>();
    List<Item> waitingHere = new ArrayList<Item>();
    // They are read in the order they are written in, as a length or octave carries over
    boolean isFirst = Tree.has(ctx.body()) && ctx.body().start == firstMusic(ctx);
    if (isFirst) {
      main = reader.items(ctx.body());
    }
    for (LunaParser.VoiceContext written : ctx.voice()) {
      reader.voiceItemReader.checkVoiceKind(written);
      PassingVoice voice = voice(written, written.name, written.body(), true);
      all.add(voice.items);
      waitingHere.add(Item.passing(voice));
    }
    if (Tree.has(ctx.body()) && !isFirst) {
      main = reader.items(ctx.body());
    }
    all.add(main);
    Meeting.fill(all);
    int longest = 0;
    for (List<Item> one : all) {
      longest = Math.max(longest, Item.ticks(one));
    }
    waitingHere.addAll(main);
    waitingHere.addAll(silence(longest - Item.ticks(main), ctx.start));
    return waitingHere;
  }

  private static Token firstMusic(LunaParser.VoicesContext ctx) {
    Token body = ctx.body().start;
    Token voice = ctx.voice(0).start;
    return body.getTokenIndex() < voice.getTokenIndex() ? body : voice;
  }

  private static List<Item> silence(int ticks, Token start) {
    return ticks > 0 ? InnerVoices.silence(ticks, Optional.of(start)) : new ArrayList<Item>();
  }

  private PassingVoice voice(
      ParserRuleContext ctx, Token name, LunaParser.BodyContext body, boolean isBeside) {
    boolean isTimed = reader.tupletsAround > 0 || reader.scaling.isPresent();
    if (isTimed || reader.retrogradesAround > 0 || reader.isInGrace) {
      throw CompileError.at(
          ctx,
          "a voice that starts inside another one cannot be inside of a \\tuplet or the like: write"
              + " the \\tuplet in its braces");
    }
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    reader.tupletSpan = Optional.empty();
    reader.emptyChord.checkBeforeVoices();
    List<Item> items = reader.items(body);
    reader.emptyChord.checkEnd();
    reader.tupletSpan = spanBefore;
    for (Item item : items) {
      checkItem(item, ctx);
    }
    for (Item item : items) {
      item.voiceName = Tree.has(name) ? Optional.of(name.getText()) : Optional.<String>empty();
    }
    Optional<Token> named = Tree.has(name) ? Optional.of(name) : Optional.<Token>empty();
    PassingVoice voice = new PassingVoice(ctx, named, isBeside, items);
    waiting.add(voice);
    return voice;
  }

  private static void checkItem(Item item, ParserRuleContext ctx) {
    boolean isPlayed = item.event.isPresent() || item.passing.isPresent();
    boolean isSign = item.barCheck.isPresent() || item.direction.isPresent();
    boolean isPlain = item.otherVoices.isEmpty() && !item.joined.isPresent() && !item.isAgain();
    boolean isKnown = isPlayed || isSign || item.voiceNumber.isPresent();
    if (isPlain && (isKnown || item.meeting.isPresent())) {
      return;
    }
    throw CompileError.at(
        item.written.isPresent() ? item.written.get().start : ctx.start,
        "a voice that starts inside another one can only have notes, rests, their signs and a"
            + " \\stemUp or the like: write all else in the voice around it");
  }

  /** Takes the voices out of music that starts at this time, for the next spread */
  List<Item> takeOut(List<Item> items, int start) {
    return take(items, start, others);
  }

  /** Adds notes that are at the same time as others in their own voice, for the next spread */
  void add(Token start, List<Item> items, int from) {
    ParserRuleContext written = new ParserRuleContext();
    written.start = start;
    written.stop = start;
    others.add(
        new Part(new PassingVoice(written, Optional.<Token>empty(), false, items), from, items));
  }

  /** Takes what waits in these voices out of them, and adds it as voices of its own */
  void spread(List<List<Item>> voices, List<ParserRuleContext> written) {
    if (waiting.isEmpty() && others.isEmpty()) {
      return;
    }
    List<Part> parts = new ArrayList<Part>();
    List<List<Item>> around = new ArrayList<List<Item>>();
    for (List<Item> voice : voices) {
      int before = parts.size();
      List<Item> others = take(voice, 0, parts);
      voice.clear();
      voice.addAll(others);
      if (parts.size() > before) {
        around.add(voice);
      }
    }
    for (Part part : others) {
      addInOrder(parts, part);
    }
    others.clear();
    List<List<Line>> places = new ArrayList<List<Line>>();
    for (Line line : lines(parts, written)) {
      addTo(places, line);
    }
    for (List<Item> voice : around) {
      dropSilent(voice, voices, written);
    }
    for (List<Line> lines : places) {
      ParserRuleContext first = lines.get(0).parts.get(0).voice.written;
      VoiceItemReader.checkCount(first, voices);
      voices.add(items(lines));
      written.add(first);
    }
  }

  /** What stays of these, which start at this time; the parts that are taken out are in order */
  private List<Item> take(List<Item> items, int start, List<Part> parts) {
    List<Item> others = new ArrayList<Item>();
    int position = start;
    for (Item item : items) {
      if (!item.passing.isPresent()) {
        others.add(item);
        position += item.ticks();
        continue;
      }
      PassingVoice voice = item.passing.get();
      waiting.remove(voice);
      List<Part> inside = new ArrayList<Part>();
      Part part = new Part(voice, position, take(voice.items, position, inside));
      addInOrder(parts, part);
      for (Part one : inside) {
        addInOrder(parts, one);
      }
      if (item.event.isPresent()) {
        others.add(item.again());
      }
      position += item.ticks();
    }
    return others;
  }

  /** Adds it after all that start before it or together with it */
  private static void addInOrder(List<Part> parts, Part part) {
    int place = parts.size();
    while (place > 0 && parts.get(place - 1).start > part.start) {
      place--;
    }
    parts.add(place, part);
  }

  /** Each of the voices with all of its parts */
  private static List<Line> lines(List<Part> parts, List<ParserRuleContext> written) {
    List<Line> lines = new ArrayList<Line>();
    for (Part part : parts) {
      checkName(part.voice, written);
      Optional<Line> same = Optional.empty();
      for (Line line : lines) {
        if (line.parts.get(0).voice.hasName(part.voice.name)) {
          same = Optional.of(line);
        }
      }
      if (same.isPresent() && same.get().end() > part.start) {
        throw CompileError.at(
            part.voice.written,
            "the voice "
                + part.voice.name.get().getText()
                + " is not over yet where this starts: give this one a name of its own");
      }
      // Between << >> a voice is over with them, and only goes on in others right after these
      boolean isOver = same.isPresent() && part.voice.isBeside && same.get().end() < part.start;
      if (!same.isPresent() || isOver) {
        same = Optional.of(new Line());
        lines.add(same.get());
      }
      same.get().parts.add(part);
    }
    return lines;
  }

  private static void checkName(PassingVoice voice, List<ParserRuleContext> written) {
    for (ParserRuleContext other : written) {
      if (!(other instanceof LunaParser.VoiceContext)) {
        continue;
      }
      Token name = ((LunaParser.VoiceContext) other).name;
      if (Tree.has(name) && voice.hasName(Optional.of(name))) {
        throw CompileError.at(
            voice.written,
            "the voice on line "
                + other.start.getLine()
                + " is "
                + name.getText()
                + " already: write these notes there, or give this one a name of its own");
      }
    }
  }

  /** Puts it where others are that it can share a place with, or else at a new place */
  private static void addTo(List<List<Line>> places, Line line) {
    for (List<Line> place : places) {
      boolean canShare = canShare(line);
      for (Line other : place) {
        canShare &= canShare(other) && !other.overlaps(line);
      }
      if (canShare) {
        place.add(line);
        return;
      }
    }
    List<Line> place = new ArrayList<Line>();
    place.add(line);
    places.add(place);
  }

  /** Whether nothing of it goes on into the next voice at its place, or over one between it */
  private static boolean canShare(Line line) {
    for (Part part : line.parts) {
      for (Item item : part.items) {
        boolean goesOn = item.voiceNumber.isPresent() && line.parts.size() > 1;
        if (item.direction.isPresent() || goesOn) {
          return false;
        }
      }
      try {
        EventReader.checkLines(part.items);
      } catch (CompileError open) {
        // A slur, for example, that ends in a later part, or a mistake that is found later
        return false;
      }
    }
    return true;
  }

  /** The voices at one place, one after the other, each of them without the number of another */
  private static List<Item> items(List<Line> lines) {
    List<Part> parts = new ArrayList<Part>();
    for (Line line : lines) {
      for (Part part : line.parts) {
        addInOrder(parts, part);
      }
    }
    List<Item> items = new ArrayList<Item>();
    for (Part part : parts) {
      items.addAll(silence(part.start - Item.ticks(items), part.voice.written.start));
      if (lines.size() > 1 && VoiceNumber.isAtEnd(items)) {
        items.add(Item.voiceNumber(VoiceNumber.oneVoice(part.voice.written.start)));
      }
      List<Item> music = new ArrayList<Item>(part.items);
      if (lines.size() > 1) {
        VoiceItemReader.noteEnd(music);
      }
      items.addAll(music);
    }
    return items;
  }

  /** Gives lyrics the place that their voice has without those that are left out */
  void findPlace(LyricsLine line, List<ParserRuleContext> written) {
    int before = 0;
    for (int i = 0; i < line.voice; i++) {
      before += leftOut.contains(written.get(i)) ? 1 : 0;
    }
    if (line.voice >= 0 && leftOut.contains(written.get(line.voice))) {
      throw CompileError.at(
          line.written.get(),
          "the voice of these lyrics has no notes of its own, only other voices inside it");
    }
    line.voice -= before;
  }

  /** Leaves out a voice that only had others in it */
  private void dropSilent(
      List<Item> voice, List<List<Item>> voices, List<ParserRuleContext> written) {
    for (Item item : voice) {
      boolean isSilent = item.isSkip() && item.marks.isEmpty() || item.barCheck.isPresent();
      if (!isSilent) {
        return;
      }
    }
    // Two lists may be equal, so this looks for the same one
    int place = 0;
    while (voices.get(place) != voice) {
      place++;
    }
    voices.remove(place);
    leftOut.add(written.remove(place));
  }

  /** Stops at one that did not get to its staff, as its notes would be lost */
  void checkAllPlaced() {
    if (!waiting.isEmpty()) {
      throw CompileError.at(
          waiting.get(0).written,
          "a voice can only start inside one of the voices that a \\new Staff << >> has from its"
              + " start: write this one beside them, with s for silence before it");
    }
  }
}
