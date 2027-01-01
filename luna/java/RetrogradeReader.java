package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.IdentityHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Marking.SignSide;
import luna.Marking.SlurPoint;
import luna.Music.Pitch;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.Trees;

/**
 * Reads a \retrograde for ItemReader: its notes from the last one to the first one. What goes from
 * one note to another, such as a slur, then starts where it ended
 */
final class RetrogradeReader {

  private final ItemReader reader;

  RetrogradeReader(ItemReader reader) {
    this.reader = reader;
  }

  /** \retrograde { c4( d8) } -> d8( c4) */
  List<Item> retrograde(LunaParser.RetrogradeContext ctx) {
    TurnReader.checkNotRelative(reader, ctx);
    Optional<List<Pitch>> lastChord = reader.lastChord;
    Optional<List<Pitch>> lastNotes = reader.lastNotes;
    // A q or a length alone at its start would be at its end, and repeat a note of its own there
    reader.lastChord = Optional.empty();
    reader.lastNotes = Optional.empty();
    reader.retrogradesAround++;
    List<Item> items = reader.items(ctx.body());
    reader.retrogradesAround--;
    reader.lastChord = lastChord;
    reader.lastNotes = lastNotes;
    List<Item> events = new ArrayList<Item>();
    for (Item item : items) {
      if (!canBeTurned(item)) {
        throw notTurned(firstNotTurned(ctx));
      }
      check(item, ctx.start);
      if (item.event.isPresent()) {
        events.add(item);
      }
    }
    checkNoneTwice(events, ctx);
    // Before they are turned around, so that an error is about what is written
    SpanCheck.checkLines(events);
    SpanCheck.checkBeams(events, Optional.<BarCounter>empty(), 0);
    LineCheck.checkSlurs(events);
    checkPedal(events, "\\sustainOn", "\\sustainOff");
    checkPedal(events, "\\sostenutoOn", "\\sostenutoOff");
    checkPedal(events, "\\unaCorda", "\\treCorde");
    checkHairpins(events);
    turnTies(events);
    for (Item item : events) {
      turnSpans(item);
    }
    List<Item> turned = turnTuplets(items);
    Collections.reverse(turned);
    keepLast(turned);
    return turned;
  }

  /** Refuses a \relative or \fixed in it with a \fixed around: a length alone could mean either */
  void checkOctaves(ParserRuleContext ctx) {
    boolean isFixed = reader.octaveWithoutMarks != SymbolReader.OCTAVE_WITHOUT_MARKS;
    if (reader.retrogradesAround > 0 && isFixed) {
      throw CompileError.at(
          ctx,
          "a "
              + ctx.start.getText()
              + " inside both \\fixed and \\retrograde is not supported: write the notes in it with"
              + " the octaves of the \\fixed");
    }
  }

  /** The first thing in it that cannot be turned around, for an error; else the command itself */
  private static Token firstNotTurned(LunaParser.RetrogradeContext ctx) {
    for (ParseTree tree : Trees.findAllRuleNodes(ctx, LunaParser.RULE_event)) {
      LunaParser.EventContext event = (LunaParser.EventContext) tree;
      if (Tree.has(event.clef())
          || Tree.has(event.keySignature())
          || Tree.has(event.timeSignature())
          || Tree.has(event.tempo())
          || Tree.has(event.direction())
          || Tree.has(event.grace())
          || Tree.has(event.afterGrace())
          || Tree.has(event.repeat())
          || Tree.has(event.voices())) {
        return event.start;
      }
    }
    return ctx.start;
  }

  private static boolean canBeTurned(Item item) {
    return item.barCheck.isPresent() || item.event.isPresent() && !item.isAgain();
  }

  private static void check(Item item, Token command) {
    if (!item.event.isPresent()) {
      return;
    }
    MarkGroup marks = item.event.get().marks;
    MarkTokenGroup tokens = item.marks;
    Token start = tokens.start.isPresent() ? tokens.start.get() : command;
    if (marks.tremoloPlace.isPresent()) {
      throw refused(start, "a \\repeat tremolo");
    }
    if (!marks.laters.isEmpty()) {
      throw refused(start, "an \\after");
    }
    if (marks.trillNote.isPresent()) {
      throw refused(start, "a \\pitchedTrill");
    }
    if (tokens.words.start.isPresent()) {
      throw refused(tokens.words.start.get(), "a line with words");
    }
    if (tokens.words.end.isPresent()) {
      throw refused(tokens.words.end.get(), "a line with words");
    }
    if (tokens.melismaStart.isPresent()) {
      throw refused(tokens.melismaStart.get(), "a \\melisma");
    }
    if (tokens.melismaEnd.isPresent()) {
      throw refused(tokens.melismaEnd.get(), "a \\melisma");
    }
    if (!tokens.noteTies.isEmpty()) {
      throw CompileError.at(
          tokens.noteTies.get(0),
          "a ~ for one note of a chord is not supported in a \\retrograde: write it after the"
              + " chord, as in <c e>4~");
    }
  }

  private static CompileError notTurned(Token where) {
    return CompileError.at(
        where,
        "a \\retrograde can have only notes, chords, rests, tuplets and bar checks in it: write"
            + " anything else, such as a \\clef, a \\stemUp, grace notes or a \\repeat, before or"
            + " after it");
  }

  private static CompileError refused(Token where, String what) {
    return CompileError.at(where, what + " in a \\retrograde is not supported");
  }

  /** The passes of a \repeat unfold share their notes, and here each needs signs of its own */
  private static void checkNoneTwice(List<Item> events, LunaParser.RetrogradeContext ctx) {
    Map<Item, Boolean> seen = new IdentityHashMap<Item, Boolean>();
    for (Item item : events) {
      if (seen.containsKey(item)) {
        throw CompileError.at(
            ctx,
            "a \\repeat unfold inside \\retrograde is not supported: write it around the"
                + " \\retrograde, or write out its notes");
      }
      seen.put(item, true);
    }
  }

  /** A pedal may stay down at the end of other music, but here that would be the start */
  private static void checkPedal(List<Item> events, String down, String up) {
    SpanCheck.checkPedals(events, down, up);
    Optional<Token> open = Optional.empty();
    for (Item item : events) {
      if (SpanCheck.withText(item.marks.pedalsUp, up).isPresent()) {
        open = Optional.empty();
      }
      Optional<Token> pressed = SpanCheck.withText(item.marks.pedalsDown, down);
      if (pressed.isPresent()) {
        open = pressed;
      }
    }
    if (open.isPresent()) {
      throw CompileError.at(
          open.get(), "a " + down + " in a \\retrograde needs its " + up + " in it too");
    }
  }

  /** A \< becomes the end of a hairpin, so each one needs its own \! that can be the start */
  private static void checkHairpins(List<Item> events) {
    Optional<Token> open = Optional.empty();
    for (Item item : events) {
      MarkTokenGroup tokens = item.marks;
      if (tokens.hairpinEnd.isPresent()) {
        if (!open.isPresent()) {
          throw CompileError.at(
              tokens.hairpinEnd.get(),
              "this \\! in a \\retrograde ends no hairpin of the same \\retrograde");
        }
        open = Optional.empty();
      } else if (open.isPresent() && (tokens.dynamic.isPresent() || tokens.hairpin.isPresent())) {
        throw noHairpinEnd(open.get());
      }
      if (tokens.hairpin.isPresent()) {
        open = tokens.hairpin;
      }
    }
    if (open.isPresent()) {
      throw noHairpinEnd(open.get());
    }
  }

  private static CompileError noHairpinEnd(Token hairpin) {
    return CompileError.at(
        hairpin,
        "a "
            + hairpin.getText()
            + " in a \\retrograde needs a \\! at its end, also where a dynamic such as \\f comes"
            + " there: that is where it starts when it is turned around");
  }

  /** A ~ or \glissando goes on to the next note, and so it is after that one when turned around */
  private static void turnTies(List<Item> events) {
    Optional<Token> tie = Optional.empty();
    Optional<Token> slide = Optional.empty();
    for (Item item : events) {
      if (!item.isNote()) {
        refuseLoose(tie);
        refuseLoose(slide);
      }
      refuseSide(item.marks.tie);
      refuseSide(item.marks.beamStart);
      Optional<Token> nextTie = item.marks.tie;
      Optional<Token> nextSlide = item.marks.slide;
      item.marks.tie = tie;
      item.marks.slide = slide;
      item.event.get().marks.isTied = tie.isPresent();
      item.event.get().marks.slides = slide.isPresent();
      tie = nextTie;
      slide = nextSlide;
    }
    refuseLoose(tie);
    refuseLoose(slide);
  }

  private static void refuseSide(Optional<Token> sign) {
    if (sign.isPresent() && MarkReader.isAbove(sign.get()).isPresent()) {
      throw CompileError.at(
          sign.get(),
          "a "
              + sign.get().getText()
              + " cannot be turned around: leave out its ^ or _ inside a \\retrograde");
    }
  }

  private static void refuseLoose(Optional<Token> sign) {
    if (sign.isPresent()) {
      throw CompileError.at(
          sign.get(),
          "this "
              + sign.get().getText()
              + " goes to no note in the \\retrograde that it is in, so it cannot be turned"
              + " around");
    }
  }

  private static void turnSpans(Item item) {
    MarkGroup marks = item.event.get().marks;
    MarkTokenGroup tokens = item.marks;
    turnSlurs(marks, tokens);

    Optional<Token> beamStart = tokens.beamStart;
    tokens.beamStart = tokens.beamEnd;
    tokens.beamEnd = beamStart;
    marks.startsBeam = tokens.beamStart.isPresent();
    marks.endsBeam = tokens.beamEnd.isPresent();

    Optional<Token> trillStart = tokens.trill.start;
    tokens.trill.start = tokens.trill.end;
    tokens.trill.end = trillStart;
    marks.startsTrillLine = tokens.trill.start.isPresent();
    marks.endsTrillLine = tokens.trill.end.isPresent();

    // Each hairpin gets softer then, also one that got louder: the \! does not say which it was
    Optional<Token> hairpin = tokens.hairpin;
    tokens.hairpin = tokens.hairpinEnd;
    tokens.hairpinEnd = hairpin;
    marks.hairpinWord = Optional.empty();
    marks.hairpin =
        tokens.hairpin.isPresent() ? Optional.of("Decrescendo") : Optional.<String>empty();
    marks.endsHairpin = tokens.hairpinEnd.isPresent();

    swap(tokens.pedalsDown, tokens.pedalsUp);
    swap(marks.pressedPedals, marks.liftedPedals);
    // The ^ or _ was for a start that is now an end
    List<SignSide> sides = new ArrayList<SignSide>(marks.sides);
    for (SignSide side : sides) {
      if (side.sign.equals("TrillLine") || side.sign.equals("Hairpin")) {
        marks.sides.remove(side);
      }
    }
  }

  private static void turnSlurs(MarkGroup marks, MarkTokenGroup tokens) {
    List<SlurToken> slurs = new ArrayList<SlurToken>();
    marks.slurs.clear();
    for (SlurToken slur : tokens.slurs) {
      SlurPoint point =
          new SlurPoint.Builder()
              .isStart(!slur.point.isStart)
              .isPhrase(slur.point.isPhrase)
              .label(slur.point.label)
              .note(slur.point.note)
              .build();
      slurs.add(new SlurToken(slur.token, point));
      marks.slurs.add(point);
    }
    tokens.slurs.clear();
    tokens.slurs.addAll(slurs);
  }

  private static <T> void swap(List<T> one, List<T> other) {
    List<T> before = new ArrayList<T>(one);
    one.clear();
    one.addAll(other);
    other.clear();
    other.addAll(before);
  }

  /** The first note of each tuplet becomes its last one */
  private static List<Item> turnTuplets(List<Item> items) {
    List<Item> turned = new ArrayList<Item>();
    boolean isFirst = true;
    boolean isInnerFirst = true;
    for (Item item : items) {
      if (!item.event.isPresent() || !item.event.get().length.tuplet.isPresent()) {
        turned.add(item);
        continue;
      }
      Length length = item.event.get().length;
      turned.add(item.withLength(length.withTupletEnds(isFirst, isInnerFirst)));
      isFirst = length.tuplet.get().isLast;
      isInnerFirst = !length.innerTuplet.isPresent() || length.innerTuplet.get().isLast;
    }
    return turned;
  }

  /**
   * What a q or a length alone after the \retrograde repeats: its last notes, now the first ones
   */
  private void keepLast(List<Item> turned) {
    for (Item item : turned) {
      if (!item.isNote()) {
        continue;
      }
      reader.lastNotes = Optional.of(item.pitches());
      reader.lastNotesMarks = item.event.get().marks;
      if (item.isChord) {
        reader.lastChord = reader.lastNotes;
        reader.lastChordMarks = reader.lastNotesMarks;
      }
    }
  }
}
