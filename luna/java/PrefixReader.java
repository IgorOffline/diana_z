package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Marking.LaterMark;
import luna.Marking.MarkGroup;
import luna.Marking.ShownAccidental;
import luna.Marking.TrillNote;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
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

  /** \grace { d16 e } c4 -> the two that belong to c */
  Item grace(LunaParser.GraceContext ctx) {
    Token kind = ctx.GRACE().getSymbol();
    String name = kind.getText();
    List<Item> items = graceNotes(kind, ctx.graceNotes());
    RepeatReader.checkGraceRepeats(items);
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event);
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
    Grace grace = new Grace(notes, isSlashed, hasSlur);
    return Item.grace(new GraceMark(grace, kind, items.get(0).marks.onlySlurStart()), items);
  }

  /** The notes and chords after a \grace, for example, of which there is at least one */
  private List<Item> graceNotes(Token kind, LunaParser.GraceNotesContext ctx) {
    boolean wasInGrace = reader.isInGrace;
    reader.isInGrace = true;
    List<Item> items = new ArrayList<Item>();
    if (ctx.parenthesized() != null) {
      items.add(parenthesized(ctx.parenthesized()));
    } else if (ctx.pitchedTrill() != null) {
      // Its \startTrillSpan gets a clear error
      items.add(pitchedTrill(ctx.pitchedTrill()));
    } else if (ctx.crossed() != null) {
      items.addAll(crossed(ctx.crossed()));
    } else if (ctx.hidden() != null) {
      items.add(hidden(ctx.hidden()));
    } else if (ctx.note() != null) {
      items.add(reader.noteReader.note(ctx.note()));
    } else if (ctx.sameNote() != null) {
      items.add(reader.noteReader.sameNote(ctx.sameNote()));
    } else if (ctx.chord() != null) {
      items.add(reader.noteReader.chord(ctx.chord()));
    } else if (ctx.sameChord() != null) {
      items.add(reader.noteReader.sameChord(ctx.sameChord()));
    } else {
      items.addAll(reader.items(ctx.event(), ctx.named()));
    }
    reader.isInGrace = wasInGrace;
    if (items.isEmpty()) {
      throw CompileError.at(kind, "this " + kind.getText() + " has no notes in its { }");
    }
    for (Item item : items) {
      if (!(item.event instanceof Note) || item.tuplet != null) {
        throw CompileError.at(
            kind, kind.getText() + " can only have plain notes and chords in its { }");
      }
    }
    SpanCheck.checkBeams(items, null, 0);
    return items;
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
    for (LunaParser.AfterContext each = ctx; each != null; each = each.after()) {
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
    for (LunaParser.AfterContext each = ctx; each != null; each = each.after()) {
      checkWait(each, main);
    }
    for (Map.Entry<Integer, Length> wait : waits.entrySet()) {
      MarkTokenGroup tokens =
          MarkTokenReader.marksAfter(signs.get(wait.getKey()), "moment after the start of a note");
      tokens.start = main.marks.start;
      main.marks.laters.add(tokens);
      main.event.marks.laters.add(new LaterMark(wait.getValue(), MarkReader.marks(tokens)));
    }
    return items;
  }

  /** The note, chord or rest that an \after is for, with its small notes in an \afterGrace */
  private List<Item> noteAfter(LunaParser.AfterContext ctx) {
    List<Item> items = new ArrayList<Item>();
    if (ctx.afterGrace() != null) {
      items.addAll(afterGrace(ctx.afterGrace()));
    } else if (ctx.crossed() != null) {
      items.add(oneCrossed(ctx.crossed()));
    } else if (ctx.hidden() != null) {
      items.add(hidden(ctx.hidden()));
    } else if (ctx.parenthesized() != null) {
      items.add(parenthesized(ctx.parenthesized()));
    } else if (ctx.pitchedTrill() != null) {
      items.add(pitchedTrill(ctx.pitchedTrill()));
    } else if (ctx.note() != null) {
      items.add(reader.noteReader.note(ctx.note()));
    } else if (ctx.sameNote() != null) {
      items.add(reader.noteReader.sameNote(ctx.sameNote()));
    } else if (ctx.chord() != null) {
      items.add(reader.noteReader.chord(ctx.chord()));
    } else if (ctx.sameChord() != null) {
      items.add(reader.noteReader.sameChord(ctx.sameChord()));
    } else if (ctx.rest() != null) {
      items.add(reader.noteReader.rest(ctx.rest()));
    } else if (ctx.skipRest() != null) {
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
    return factor == null ? wait : SymbolReader.multiplied(wait, factor);
  }

  /** Refuses a wait as long as the note or longer: what comes then belongs to the next note */
  private static void checkWait(LunaParser.AfterContext ctx, Item main) {
    if (waitOf(ctx).ticks() >= main.event.length.ticks()) {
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

  /**
   * \afterGrace c2 { d16 e } -> c, and then the two that belong to it; they are read in this order,
   * so a length or octave carries over from c to d, and from e to what follows
   */
  List<Item> afterGrace(LunaParser.AfterGraceContext ctx) {
    Token kind = ctx.AFTER_GRACE().getSymbol();
    if (ctx.FRACTION() != null) {
      throw CompileError.at(
          ctx.FRACTION().getSymbol(),
          "leave out this "
              + ctx.FRACTION().getText()
              + ": the small notes of an \\afterGrace always come right before what follows them");
    }
    if (ctx.graceNotes().sameNote() != null) {
      throw CompileError.at(
          ctx.graceNotes(),
          "an \\afterGrace needs small notes after its note, like \\afterGrace c2 { d16 e }; a"
              + " length alone can only be inside the { }");
    }
    Item main;
    if (ctx.after() != null) {
      List<Item> items = after(ctx.after());
      if (items.size() > 1) {
        throw CompileError.at(kind, "write only one \\afterGrace for a note");
      }
      main = items.get(0);
    } else if (ctx.parenthesized() != null) {
      main = parenthesized(ctx.parenthesized());
    } else if (ctx.pitchedTrill() != null) {
      main = pitchedTrill(ctx.pitchedTrill());
    } else if (ctx.crossed() != null) {
      main = oneCrossed(ctx.crossed());
    } else if (ctx.hidden() != null) {
      main = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      main = reader.noteReader.note(ctx.note());
    } else if (ctx.chord() != null) {
      main = reader.noteReader.chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      main = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          kind,
          "an \\afterGrace starts with the note or chord that its small notes belong to, like"
              + " \\afterGrace c2 { d16 e }");
    }
    if (!(main.event instanceof Note)) {
      throw CompileError.at(kind, "an \\afterGrace starts with a note or chord, not a rest");
    }
    reader.isInAfterGrace = true;
    List<Item> items = graceNotes(kind, ctx.graceNotes());
    reader.isInAfterGrace = false;
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event);
    }
    return Arrays.asList(main, Item.afterGrace(new Grace(notes, false, false), items));
  }

  /** \parenthesize c4 -> the same note, in parentheses */
  Item parenthesized(LunaParser.ParenthesizedContext ctx) {
    Item item;
    if (ctx.crossed() != null) {
      item = oneCrossed(ctx.crossed());
    } else if (ctx.hidden() != null) {
      item = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      item = reader.noteReader.note(ctx.note());
    } else if (ctx.sameNote() != null) {
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = reader.noteReader.chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      item = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      item = reader.noteReader.rest(ctx.rest());
    }
    item.event.marks.isInParentheses = true;
    return item;
  }

  /** \xNote { c4 d } -> the same notes, each with an x as its head */
  List<Item> crossed(LunaParser.CrossedContext ctx) {
    Token cross = ctx.CROSS().getSymbol();
    List<Item> items = new ArrayList<Item>();
    if (ctx.body() != null) {
      checkCrossed(ctx.body(), cross);
      items.addAll(reader.items(ctx.body()));
    } else if (ctx.tuplet() != null) {
      checkCrossed(ctx.tuplet(), cross);
      items.addAll(reader.scaledReader.tuplet(ctx.tuplet()));
    } else {
      items.add(oneCrossed(ctx));
    }
    for (Item item : items) {
      if (item.event instanceof Note) {
        item.event.marks.hasCross = true;
      }
      Grace grace = item.grace == null ? item.afterGrace : item.grace.grace;
      if (grace != null) {
        for (Event note : grace.notes) {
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
    if (ctx.parenthesized() != null) {
      item = parenthesized(ctx.parenthesized());
    } else if (ctx.pitchedTrill() != null) {
      item = pitchedTrill(ctx.pitchedTrill());
    } else if (ctx.hidden() != null) {
      item = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      item = reader.noteReader.note(ctx.note());
    } else if (ctx.sameNote() != null) {
      if (reader.lastNotes != null && reader.lastNotes.size() > 1) {
        throw noChordAfter(cross, ctx.sameNote());
      }
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = reader.noteReader.chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      item = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          cross,
          "only one note or chord can be here after this " + cross.getText() + ", without { }");
    }
    if (!(item.event instanceof Note)) {
      throw CompileError.at(
          cross, "this " + cross.getText() + " goes in front of a note, not a rest");
    }
    if (item.marks.harmonic != null) {
      throw CompileError.at(item.marks.harmonic, bothHeads(cross));
    }
    item.event.marks.hasCross = true;
    return item;
  }

  private static CompileError noChordAfter(Token sign, LunaParser.SameNoteContext length) {
    return CompileError.at(
        length,
        "a length alone after this " + sign.getText() + " cannot repeat a chord: write a q");
  }

  /** \hide c4 -> the same note, with an empty place for its head; all heads of a chord or a rest */
  Item hidden(LunaParser.HiddenContext ctx) {
    Token hide = ctx.HIDE_HEAD().getSymbol();
    Item item;
    if (ctx.parenthesized() != null) {
      item = parenthesized(ctx.parenthesized());
    } else if (ctx.pitchedTrill() != null) {
      item = pitchedTrill(ctx.pitchedTrill());
    } else if (ctx.crossed() != null) {
      item = oneCrossed(ctx.crossed());
    } else if (ctx.note() != null) {
      item = reader.noteReader.note(ctx.note());
    } else if (ctx.sameNote() != null) {
      if (reader.lastNotes != null && reader.lastNotes.size() > 1) {
        throw noChordAfter(hide, ctx.sameNote());
      }
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = reader.noteReader.chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      item = reader.noteReader.sameChord(ctx.sameChord());
    } else {
      item = reader.noteReader.rest(ctx.rest());
    }
    MarkGroup marks = item.event.marks;
    if (!(item.event instanceof Note)) {
      marks.hidesRest = true;
      return item;
    }
    // Each one only once, as \hide <\hide c e>4 is the same as \hide <c e>4
    marks.hiddenHeads.clear();
    for (int note = 0; note < ((Note) item.event).pitches.size(); note++) {
      marks.hiddenHeads.add(note);
    }
    return item;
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
        && ((LunaParser.DirectionContext) tree).HEAD_SHAPE() != null) {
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
    if (reader.staff != null && StaffReader.isRhythmic(reader.staff)) {
      throw CompileError.at(
          ctx, "a \\new RhythmicStaff shows no pitches, so it cannot have a \\pitchedTrill");
    }
    reader.lastInChord = null;
    Item item;
    if (ctx.parenthesized() != null) {
      item = parenthesized(ctx.parenthesized());
    } else if (ctx.hidden() != null) {
      item = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      item = reader.noteReader.note(ctx.note());
    } else if (ctx.sameNote() != null) {
      item = reader.noteReader.sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = reader.noteReader.chord(ctx.chord());
    } else {
      item = reader.noteReader.sameChord(ctx.sameChord());
    }
    if (!(item.event instanceof Note) || !item.event.marks.startsTrillLine) {
      throw CompileError.at(
          ctx,
          "a \\pitchedTrill needs a note with a \\startTrillSpan"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    if (ctx.trillNote() == null) {
      throw CompileError.at(
          ctx,
          "a \\pitchedTrill needs the second note of its trill after the first one"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    LunaParser.NoteContext second = ctx.trillNote().note();
    if (second == null || second.noteLength() != null || !second.mark().isEmpty()) {
      throw CompileError.at(
          ctx.trillNote(),
          "the second note of a \\pitchedTrill is only a pitch, without a length or signs"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    List<ShownAccidental> shown = new ArrayList<ShownAccidental>();
    NoteReader.addShown(shown, 0, second.shown());
    if (reader.previous != null
        && item.event.marks.endsTrillLine
        && !second.pitch().octave().isEmpty()) {
      throw CompileError.at(
          second,
          "inside \\relative this second note cannot have a ' or ,, as its trill starts where"
              + " another one ends: write these notes in absolute octaves, after the }");
    }
    Integer main = reader.previous;
    if (reader.lastInChord != null) {
      reader.previous = reader.lastInChord;
    }
    item.event.marks.trillNote =
        new TrillNote(reader.pitchReader.pitch(second.pitch()), !shown.isEmpty());
    reader.previous = main;
    return item;
  }
}
