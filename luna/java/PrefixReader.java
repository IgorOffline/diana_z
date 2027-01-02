package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Marking.LaterMark;
import luna.Marking.MarkGroup;
import luna.Marking.ShownAccidental;
import luna.Marking.TrillNote;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads the commands in front of a note that change it, for ItemReader: \grace, \after,
 * \afterGrace, \parenthesize, \xNote, \hide and \pitchedTrill
 */
final class PrefixReader {

  private final ItemReader reader;

  PrefixReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * \grace { d16 e } c4 -> the two that belong to c; nothing for a \grace s8, which only keeps the
   * staves together, as they always are here
   */
  List<Item> grace(LunaParser.GraceContext ctx) {
    Token kind = ctx.GRACE().getSymbol();
    String name = kind.getText();
    List<Item> all = new ArrayList<Item>();
    List<Item> items = graceNotes(kind, ctx.graceNotes(), all);
    if (items.isEmpty()) {
      return all;
    }
    RepeatReader.checkGraceRepeats(items);
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event.get());
    }
    boolean isSlashed = name.equals("\\slashedGrace") || name.equals("\\acciaccatura");
    boolean hasSlur = name.equals("\\acciaccatura") || name.equals("\\appoggiatura");
    for (Item item : items) {
      for (SlurToken slur : item.marks.slurs) {
        if (hasSlur && !slur.point.isPhrase) {
          throw CompileError.at(
              slur.token, name + " has a slur already: leave out this " + slur.text());
        }
      }
    }
    Grace grace = new Grace.Builder().notes(notes).isSlashed(isSlashed).isSlurred(hasSlur).build();
    all.add(Item.grace(new GraceMark(grace, kind, items.get(0).marks.onlySlurStart()), items));
    return all;
  }

  /**
   * The notes and chords after a \grace, for example, of which there is at least one
   *
   * @param before gets each \slurUp or the like that they start with, as it also counts after them
   */
  private List<Item> graceNotes(Token kind, LunaParser.GraceNotesContext ctx, List<Item> before) {
    boolean wasInGrace = reader.isInGrace;
    reader.isInGrace = true;
    List<Item> items = new ArrayList<Item>();
    if (Tree.has(ctx.parenthesized())) {
      items.add(parenthesized(ctx.parenthesized()));
    } else if (Tree.has(ctx.pitchedTrill())) {
      // Its \startTrillSpan gets a clear error
      items.add(pitchedTrill(ctx.pitchedTrill()));
    } else if (Tree.has(ctx.crossed())) {
      items.addAll(crossed(ctx.crossed()));
    } else if (Tree.has(ctx.headLook())) {
      items.add(headLook(ctx.headLook()));
    } else if (Tree.has(ctx.note())) {
      items.add(reader.noteReader.note(ctx.note()));
    } else if (Tree.has(ctx.sameNote())) {
      items.add(reader.noteReader.sameNote(ctx.sameNote()));
    } else if (Tree.has(ctx.chord())) {
      items.add(reader.noteReader.chord(ctx.chord()));
    } else if (Tree.has(ctx.sameChord())) {
      items.add(reader.noteReader.sameChord(ctx.sameChord()));
    } else if (Tree.has(ctx.skipRest())) {
      items.addAll(reader.noteReader.skips(ctx.skipRest()));
    } else {
      items.addAll(reader.items(ctx.event(), ctx.named()));
    }
    reader.isInGrace = wasInGrace;
    if (items.isEmpty()) {
      throw CompileError.at(kind, "this " + kind.getText() + " has no notes in its { }");
    }
    // Nothing is drawn for the silence that they start with
    boolean canSkip = kind.getText().equals("\\grace");
    boolean isAfter = kind.getText().equals("\\afterGrace");
    while (!items.isEmpty()) {
      Item first = items.get(0);
      if (!isAfter && isCurveSide(first)) {
        before.add(first);
      } else if (!canSkip || !isSkip(first)) {
        break;
      }
      items.remove(0);
    }
    for (Item item : items) {
      if (!(item.isNote()) || item.tuplet.isPresent()) {
        throw CompileError.at(
            kind, kind.getText() + " can only have plain notes and chords in its { }");
      }
    }
    SpanCheck.checkBeams(items);
    return items;
  }

  /** Whether it is a \slurUp or the like, which grace notes do not set themselves as a \stemUp */
  private static boolean isCurveSide(Item item) {
    return item.direction.isPresent()
        && item.direction.get().getText().matches("\\\\(slur|phrasingSlur|tie)(Up|Down|Neutral)");
  }

  private static boolean isSkip(Item item) {
    return item.event.isPresent() && item.event.get() instanceof Skip;
  }

  /** \after 8 \f c4 -> the same note, with an \f that comes an eighth after it starts */
  List<Item> after(LunaParser.AfterContext ctx) {
    if (reader.isInGrace) {
      throw CompileError.at(ctx, "a grace note cannot have an \\after: write its signs after it");
    }
    // By how long after the start of the note they come: those at one time are together
    Map<Integer, Length> waits = new TreeMap<Integer, Length>();
    Map<Integer, List<LunaParser.MarkContext>> signs =
        new TreeMap<Integer, List<LunaParser.MarkContext>>();
    LunaParser.AfterContext last = ctx;
    for (LunaParser.AfterContext each = ctx; Tree.has(each); each = each.after()) {
      MarkTokenReader.checkAfter(each);
      Length wait = waitOf(each);
      if (!waits.containsKey(wait.ticks())) {
        waits.put(wait.ticks(), wait);
        signs.put(wait.ticks(), new ArrayList<LunaParser.MarkContext>());
      }
      signs.get(wait.ticks()).add(each.mark(0));
      last = each;
    }
    List<Item> items = noteAfter(last);
    Item main = items.get(0);
    if (!main.marks.laters.isEmpty()) {
      throw CompileError.at(
          ctx,
          "this note has an \\after on both sides of its \\afterGrace: write them all on one, as in"
              + " \\afterGrace \\after 8 \\p \\after 4 \\f c2 { d16 }");
    }
    for (LunaParser.AfterContext each = ctx; Tree.has(each); each = each.after()) {
      checkWait(each, main);
    }
    for (Map.Entry<Integer, Length> wait : waits.entrySet()) {
      MarkTokenGroup tokens =
          MarkTokenReader.marksAfter(signs.get(wait.getKey()), "moment after the start of a note");
      tokens.start = main.marks.start;
      main.marks.laters.add(tokens);
      main.event.get().marks.laters.add(new LaterMark(wait.getValue(), MarkReader.marks(tokens)));
    }
    return items;
  }

  /** The note, chord or rest that an \after is for, with its small notes in an \afterGrace */
  private List<Item> noteAfter(LunaParser.AfterContext ctx) {
    List<Item> items = new ArrayList<Item>();
    if (Tree.has(ctx.afterGrace())) {
      items.addAll(afterGrace(ctx.afterGrace()));
    } else if (Tree.has(ctx.crossed())) {
      items.add(oneCrossed(ctx.crossed()));
    } else if (Tree.has(ctx.headLook())) {
      items.add(headLook(ctx.headLook()));
    } else if (Tree.has(ctx.parenthesized())) {
      items.add(parenthesized(ctx.parenthesized()));
    } else if (Tree.has(ctx.pitchedTrill())) {
      items.add(pitchedTrill(ctx.pitchedTrill()));
    } else if (Tree.has(ctx.note())) {
      items.add(reader.noteReader.note(ctx.note()));
    } else if (Tree.has(ctx.sameNote())) {
      items.add(reader.noteReader.sameNote(ctx.sameNote()));
    } else if (Tree.has(ctx.chord())) {
      items.add(reader.noteReader.chord(ctx.chord()));
    } else if (Tree.has(ctx.sameChord())) {
      items.add(reader.noteReader.sameChord(ctx.sameChord()));
    } else if (Tree.has(ctx.rest())) {
      items.add(reader.noteReader.rest(ctx.rest()));
    } else if (Tree.has(ctx.skipRest())) {
      items.addAll(reader.noteReader.skips(ctx.skipRest()));
    } else {
      throw MarkTokenReader.noNoteAfter(ctx);
    }
    return items;
  }

  /** The wait of an \after: unlike the length of a note, the notes after it do not repeat it */
  private static Length waitOf(LunaParser.AfterContext ctx) {
    Length wait = SymbolReader.written(ctx.noteLength().length());
    Token factor = ctx.noteLength().factor;
    return Tree.has(factor) ? SymbolReader.multiplied(wait, factor) : wait;
  }

  /** Refuses a wait as long as the note or longer: what comes then belongs to the next note */
  private static void checkWait(LunaParser.AfterContext ctx, Item main) {
    if (waitOf(ctx).ticks() >= main.event.get().length.ticks()) {
      String sign = ctx.mark(0).getText();
      throw CompileError.at(
          ctx.noteLength(),
          "this "
              + sign
              + " comes when its note is over: write a length after the \\after that is shorter"
              + " than the note, or the "
              + sign
              + " at the next note");
    }
  }

  /** The 15/16 of an \afterGrace 15/16 c2 { d16 e }, of which any late enough looks the same */
  private static void checkIsLate(Token fraction) {
    String[] parts = fraction.getText().split("/");
    boolean isShort = fraction.getText().length() <= "1000/1000".length();
    long part = isShort ? Long.parseLong(parts[0]) : 0;
    long whole = isShort ? Long.parseLong(parts[1]) : 1;
    if (part >= whole || part * 4 < whole * PartGrace.LEAST_QUARTERS) {
      throw CompileError.at(
          fraction,
          "the small notes of an \\afterGrace are drawn right before what follows them, so this can"
              + " only be from 3/4 up to less than 1, like 15/16");
    }
  }

  /**
   * \afterGrace c2 { d16 e } -> c, and then the two that belong to it; they are read in this order,
   * so a length or octave carries over from c to d, and from e to what follows
   */
  List<Item> afterGrace(LunaParser.AfterGraceContext ctx) {
    Token kind = ctx.AFTER_GRACE().getSymbol();
    if (Tree.has(ctx.FRACTION())) {
      checkIsLate(ctx.FRACTION().getSymbol());
    }
    if (Tree.has(ctx.graceNotes().sameNote())) {
      throw CompileError.at(
          ctx.graceNotes(),
          "an \\afterGrace needs small notes after its note, like \\afterGrace c2 { d16 e }; a"
              + " length alone can only be inside the { }");
    }
    Item main;
    if (Tree.has(ctx.after())) {
      List<Item> items = after(ctx.after());
      if (items.size() > 1) {
        throw CompileError.at(kind, "write only one \\afterGrace for a note");
      }
      main = items.get(0);
    } else if (Tree.has(ctx.parenthesized())) {
      main = parenthesized(ctx.parenthesized());
    } else if (Tree.has(ctx.pitchedTrill())) {
      main = pitchedTrill(ctx.pitchedTrill());
    } else if (Tree.has(ctx.crossed())) {
      main = oneCrossed(ctx.crossed());
    } else if (Tree.has(ctx.headLook())) {
      main = headLook(ctx.headLook());
    } else if (Tree.has(ctx.note())) {
      main = reader.noteReader.note(ctx.note());
    } else if (Tree.has(ctx.chord())) {
      main = reader.noteReader.chord(ctx.chord());
    } else if (Tree.has(ctx.sameChord())) {
      main = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          kind,
          "an \\afterGrace starts with the note or chord that its small notes belong to, like"
              + " \\afterGrace c2 { d16 e }");
    }
    if (!(main.isNote())) {
      throw CompileError.at(kind, "an \\afterGrace starts with a note or chord, not a rest");
    }
    reader.isInAfterGrace = true;
    List<Item> items = graceNotes(kind, ctx.graceNotes(), new ArrayList<Item>());
    reader.isInAfterGrace = false;
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event.get());
    }
    return Arrays.asList(
        main,
        Item.afterGrace(
            new Grace.Builder().notes(notes).isSlashed(false).isSlurred(false).build(), items));
  }

  /** \parenthesize c4 -> the same note, in parentheses */
  Item parenthesized(LunaParser.ParenthesizedContext ctx) {
    Item item;
    if (Tree.has(ctx.crossed())) {
      item = oneCrossed(ctx.crossed());
    } else if (Tree.has(ctx.headLook())) {
      item = headLook(ctx.headLook());
    } else if (Tree.has(ctx.note())) {
      item = reader.noteReader.note(ctx.note());
    } else if (Tree.has(ctx.sameNote())) {
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (Tree.has(ctx.chord())) {
      item = reader.noteReader.chord(ctx.chord());
    } else if (Tree.has(ctx.sameChord())) {
      item = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      item = reader.noteReader.rest(ctx.rest());
    }
    item.event.get().marks.isInParentheses = true;
    return item;
  }

  /** \xNote { c4 d } -> the same notes, each with an x as its head */
  List<Item> crossed(LunaParser.CrossedContext ctx) {
    Token cross = ctx.CROSS().getSymbol();
    List<Item> items = new ArrayList<Item>();
    if (Tree.has(ctx.body())) {
      checkCrossed(ctx.body(), cross);
      items.addAll(reader.items(ctx.body()));
    } else if (Tree.has(ctx.tuplet())) {
      checkCrossed(ctx.tuplet(), cross);
      items.addAll(reader.scaledReader.tuplet(ctx.tuplet()));
    } else {
      items.add(oneCrossed(ctx));
    }
    for (Item item : items) {
      if (item.isNote()) {
        item.event.get().marks.hasCross = true;
      }
      Optional<Grace> grace =
          item.grace.isPresent() ? Optional.of(item.grace.get().grace) : item.afterGrace;
      if (grace.isPresent()) {
        for (Event note : grace.get().notes) {
          note.marks.hasCross = true;
        }
      }
    }
    return items;
  }

  /** \xNote c4, where a { } would be too much */
  private Item oneCrossed(LunaParser.CrossedContext ctx) {
    Token cross = ctx.CROSS().getSymbol();
    Item item;
    if (Tree.has(ctx.parenthesized())) {
      item = parenthesized(ctx.parenthesized());
    } else if (Tree.has(ctx.pitchedTrill())) {
      item = pitchedTrill(ctx.pitchedTrill());
    } else if (Tree.has(ctx.headLook())) {
      item = headLook(ctx.headLook());
    } else if (Tree.has(ctx.note())) {
      item = reader.noteReader.note(ctx.note());
    } else if (Tree.has(ctx.sameNote())) {
      if (reader.lastNotes.isPresent() && reader.lastNotes.get().size() > 1) {
        throw noChordAfter(cross, ctx.sameNote());
      }
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (Tree.has(ctx.chord())) {
      item = reader.noteReader.chord(ctx.chord());
    } else if (Tree.has(ctx.sameChord())) {
      item = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          cross,
          "only one note or chord can be here after this " + cross.getText() + ", without { }");
    }
    if (!(item.isNote())) {
      throw CompileError.at(
          cross, "this " + cross.getText() + " goes in front of a note, not a rest");
    }
    if (item.marks.harmonic.isPresent()) {
      throw CompileError.at(item.marks.harmonic.get(), bothHeads(cross));
    }
    item.event.get().marks.hasCross = true;
    return item;
  }

  private static CompileError noChordAfter(Token sign, LunaParser.SameNoteContext length) {
    return CompileError.at(
        length,
        "a length alone after this " + sign.getText() + " cannot repeat a chord: write a q");
  }

  /**
   * \hide c4 -> the same note, with an empty place for its head, and \tweak color "red" c4 with one
   * in a color; the same for all heads of a chord, or for a rest
   */
  Item headLook(LunaParser.HeadLookContext ctx) {
    Token look = ctx.start;
    Item item;
    if (Tree.has(ctx.parenthesized())) {
      item = parenthesized(ctx.parenthesized());
    } else if (Tree.has(ctx.pitchedTrill())) {
      item = pitchedTrill(ctx.pitchedTrill());
    } else if (Tree.has(ctx.crossed())) {
      item = oneCrossed(ctx.crossed());
    } else if (Tree.has(ctx.note())) {
      item = reader.noteReader.note(ctx.note());
    } else if (Tree.has(ctx.sameNote())) {
      if (reader.lastNotes.isPresent() && reader.lastNotes.get().size() > 1) {
        throw noChordAfter(look, ctx.sameNote());
      }
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (Tree.has(ctx.chord())) {
      item = reader.noteReader.chord(ctx.chord());
    } else if (Tree.has(ctx.sameChord())) {
      item = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      item = reader.noteReader.rest(ctx.rest());
    }
    MarkGroup marks = item.event.get().marks;
    if (look.getType() == LunaLexer.TWEAK_COLOR) {
      addColor(item, ColorName.rust(look));
      return item;
    }
    if (!(item.isNote())) {
      marks.hidesRest = true;
      return item;
    }
    // Each one only once, as \hide <\hide c e>4 is the same as \hide <c e>4
    marks.hiddenHeads.clear();
    for (int note = 0; note < ((Note) item.event.get()).pitches.size(); note++) {
      marks.hiddenHeads.add(note);
    }
    return item;
  }

  /** One note of a chord keeps a color of its own */
  private static void addColor(Item item, String color) {
    MarkGroup marks = item.event.get().marks;
    if (!item.isNote()) {
      marks.restColor = Optional.of(color);
      return;
    }
    for (int note = 0; note < ((Note) item.event.get()).pitches.size(); note++) {
      if (!marks.headColors.containsKey(note)) {
        marks.headColors.put(note, color);
      }
    }
  }

  static String bothHeads(Token cross) {
    return "a note is an x or a diamond, not both: leave out this \\harmonic, or its "
        + cross.getText();
  }

  /** What holds for the notes after it has no clear end in an \xNote { } */
  private void checkCrossed(ParseTree tree, Token cross) {
    if (tree instanceof LunaParser.VoicesContext) {
      throw CompileError.at(
          (LunaParser.VoicesContext) tree,
          "this " + cross.getText() + " { } cannot have several voices: write one in each of them");
    }
    if (tree instanceof LunaParser.DirectionContext
        && Tree.has(((LunaParser.DirectionContext) tree).HEAD_SHAPE())) {
      LunaParser.DirectionContext direction = (LunaParser.DirectionContext) tree;
      throw CompileError.at(
          direction,
          "a "
              + direction.getText()
              + " cannot be in the { } of this "
              + cross.getText()
              + ": write it before or after them");
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : reader.eventsOf((LunaParser.NamedContext) tree)) {
        checkCrossed(event, cross);
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      checkCrossed(tree.getChild(i), cross);
    }
  }

  /**
   * \pitchedTrill c4\startTrillSpan es -> the c, whose trill has an E flat as its second note;
   * inside \relative both that one and what comes after it are near the c; after a chord it is near
   * the last note written in it
   */
  Item pitchedTrill(LunaParser.PitchedTrillContext ctx) {
    reader.checkNotForDrums(ctx);
    if (reader.staff.isPresent() && StaffReader.isRhythmic(reader.staff.get())) {
      throw CompileError.at(
          ctx, "a \\new RhythmicStaff shows no pitches, so it cannot have a \\pitchedTrill");
    }
    reader.lastInChord = Optional.empty();
    Item item;
    if (Tree.has(ctx.parenthesized())) {
      item = parenthesized(ctx.parenthesized());
    } else if (Tree.has(ctx.headLook())) {
      item = headLook(ctx.headLook());
    } else if (Tree.has(ctx.note())) {
      item = reader.noteReader.note(ctx.note());
    } else if (Tree.has(ctx.sameNote())) {
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (Tree.has(ctx.chord())) {
      item = reader.noteReader.chord(ctx.chord());
    } else {
      item = reader.noteReader.sameChord(ctx.sameChord());
    }
    if (!(item.isNote()) || !item.event.get().marks.startsTrillLine) {
      throw CompileError.at(
          ctx,
          "a \\pitchedTrill needs a note with a \\startTrillSpan"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    if (!Tree.has(ctx.trillNote())) {
      throw CompileError.at(
          ctx,
          "a \\pitchedTrill needs the second note of its trill after the first one"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    LunaParser.NoteContext second = ctx.trillNote().note();
    if (!Tree.has(second) || Tree.has(second.noteLength()) || !second.mark().isEmpty()) {
      throw CompileError.at(
          ctx.trillNote(),
          "the second note of a \\pitchedTrill is only a pitch, without a length or signs"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    List<ShownAccidental> shown = new ArrayList<ShownAccidental>();
    NoteReader.addShown(shown, 0, second.shown());
    if (reader.previous.isPresent()
        && item.event.get().marks.endsTrillLine
        && !second.pitch().octave().isEmpty()) {
      throw CompileError.at(
          second,
          "inside \\relative this second note cannot have a ' or ,, as its trill starts where"
              + " another one ends: write these notes in absolute octaves, after the }");
    }
    Optional<Integer> main = reader.previous;
    if (reader.lastInChord.isPresent()) {
      reader.previous = reader.lastInChord;
    }
    Pitch pitch =
        reader.pitchReader.pitch(second.pitch(), Optional.ofNullable(second.octaveEquals()));
    item.event.get().marks.trillNote = Optional.of(new TrillNote(pitch, !shown.isEmpty()));
    reader.previous = main;
    return item;
  }

  /** \breathe, whose marks would be for the note before it */
  static Item breath(LunaParser.BreathContext ctx) {
    if (!ctx.mark().isEmpty()) {
      LunaParser.MarkContext mark = ctx.mark(0);
      throw CompileError.at(
          mark,
          "a "
              + ctx.kind.getText()
              + " cannot have a "
              + mark.getText()
              + ": write it at the note before, like c4"
              + mark.getText()
              + " "
              + ctx.kind.getText());
    }
    return Item.breath(ctx.kind);
  }
}
