package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Marking.SlurPoint;
import luna.Music.Grace;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * Checks what goes from one note to another: ties, slides and slurs here, and lines, beams,
 * hairpins and pedals in SpanCheck
 */
final class LineCheck {
  static final String MELISMA = ", like d4\\melisma e f\\melismaEnd";

  /**
   * A tie goes to a note of the same pitch right after it; only what is between events, such as a
   * bar check, may sit in between. After a chord one pitch that both have is enough, and only what
   * both have is held on; but a ~ inside the chord, as in <c~ e>4, needs its own pitch. One that
   * goes to no such note is left out. Drums go by their order too, as DrumReader.checkTies says
   */
  static void checkTies(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (item.smallNotes.isPresent()) {
        checkSmallTies(items, i);
      }
      if (!item.marks.anyTie().isPresent()) {
        continue;
      }
      Token tie = item.marks.anyTie().get();
      if (item.marks.openTieAfter.isPresent()) {
        throw tiedAlready(item.marks.openTieAfter.get(), "to", "to the next one");
      }
      Optional<Item> after = noteAfter(items, i, tie);
      checkTies(item, after);
      if (item.marks.anyTie().isPresent()) {
        checkOpenTies(item, after.get());
      }
    }
  }

  /** A note of a chord that is tied to one of `after` has no open tie on that side as well */
  private static void checkOpenTies(Item item, Item after) {
    List<Pitch> tied = new ArrayList<Pitch>();
    for (int i = 0; i < item.pitches().size(); i++) {
      boolean isTied = item.marks.tie.isPresent() || item.event.get().marks.tiedNotes.contains(i);
      if (isTied && SpanCheck.isIn(after.pitches(), item.pitches().get(i))) {
        tied.add(item.pitches().get(i));
      }
    }
    List<Integer> open = item.event.get().marks.openNotesAfter;
    for (int i = 0; i < open.size(); i++) {
      if (SpanCheck.isIn(tied, item.pitches().get(open.get(i)))) {
        throw tiedAlready(item.marks.noteOpenTiesAfter.get(i), "to", "to the next one");
      }
    }
    open = after.event.get().marks.openNotesBefore;
    for (int i = 0; i < open.size(); i++) {
      boolean isTied = SpanCheck.isIn(tied, after.pitches().get(open.get(i)));
      if (isTied && !after.marks.isUnfolded) {
        throw tiedAlready(after.marks.noteOpenTiesBefore.get(i), "from", "to the one before");
      }
    }
  }

  private static CompileError tiedAlready(Token open, String way, String other) {
    return CompileError.at(
        open,
        "a "
            + open.getText()
            + " is a tie "
            + way
            + " nothing, but this note is tied "
            + other
            + " already");
  }

  /**
   * The same for the grace notes of the item at this index: the last one is tied to what follows
   */
  private static void checkSmallTies(List<Item> items, int index) {
    List<Item> notes = items.get(index).smallNotes.get();
    for (int i = 0; i < notes.size(); i++) {
      if (!notes.get(i).marks.anyTie().isPresent()) {
        continue;
      }
      Token tie = notes.get(i).marks.anyTie().get();
      if (i + 1 < notes.size()) {
        checkTies(notes.get(i), Optional.of(notes.get(i + 1)));
        continue;
      }
      Optional<Item> after = noteAfter(items, index, tie);
      for (Item between : items.subList(index + 1, nextEvent(items, index))) {
        if (between.grace.isPresent()) {
          throw CompileError.at(
              tie, "a ~ from one group of grace notes to another is not supported");
        }
      }
      checkTies(notes.get(i), after);
    }
  }

  /** The note or rest that this ~ of the item at this index goes to; empty at the end */
  private static Optional<Item> noteAfter(List<Item> items, int index, Token tie) {
    int next = nextEvent(items, index);
    if (next == items.size()) {
      return Optional.empty();
    }
    checkNoVoicesEdge(items.subList(index, next), tie);
    return Optional.of(items.get(next));
  }

  /** The ~ after this item, and each one inside it, going to `after`, if anything */
  private static void checkTies(Item item, Optional<Item> after) {
    List<Pitch> pitches = after.isPresent() ? after.get().pitches() : new ArrayList<Pitch>();
    MarkGroup marks = item.event.get().marks;
    if (item.marks.tie.isPresent() && !SpanCheck.haveOneTogether(item.pitches(), pitches)) {
      item.marks.tie = Optional.empty();
      marks.isTied = false;
      marks.hasLostTie = true;
    }
    for (int i = marks.tiedNotes.size() - 1; i >= 0; i--) {
      if (!SpanCheck.isIn(pitches, item.pitches().get(marks.tiedNotes.get(i)))) {
        item.marks.noteTies.remove(i);
        marks.tiedNotes.remove(i);
        marks.hasLostTie = true;
      }
    }
    if (!item.marks.anyTie().isPresent()) {
      MarkReader.removeSide(marks.sides, "Tie");
      return;
    }
    if (after.get().marks.openTieBefore.isPresent() && !after.get().marks.isUnfolded) {
      throw tiedAlready(after.get().marks.openTieBefore.get(), "from", "to the one before");
    }
    if (DrumReader.areDrums(item.pitches())) {
      DrumReader.checkTies(item, after.get());
    }
  }

  /** A ~ or \glissando goes to a note of its own voice, and what is between voices has none */
  private static void checkNoVoicesEdge(List<Item> items, Token mark) {
    for (Item item : items) {
      if (item.isOuterEdge()) {
        throw acrossVoicesEdge(mark);
      }
    }
  }

  static CompileError acrossVoicesEdge(Token mark) {
    return CompileError.at(
        mark, "a " + mark.getText() + " cannot go into or out of the voices of a << >>");
  }

  /** Where the first event after this one is; the number of items when there is none */
  static int nextEvent(List<Item> items, int index) {
    int next = index + 1;
    while (next < items.size() && !items.get(next).event.isPresent()) {
      next++;
    }
    return next;
  }

  /** A \glissando goes to the note or chord right after it, which may be a grace note */
  static void checkSlides(List<Item> written) {
    List<Item> items = withSmallNotes(written);
    for (int i = 0; i < items.size(); i++) {
      if (!items.get(i).marks.slide.isPresent()) {
        continue;
      }
      Token slide = items.get(i).marks.slide.get();
      int next = nextEvent(items, i);
      if (next == items.size()) {
        throw CompileError.at(slide, "this \\glissando slides to nothing: a note must follow");
      }
      checkNoVoicesEdge(items.subList(i, next), slide);
      if (!(items.get(next).isNote())) {
        throw CompileError.at(slide, "this \\glissando slides to a rest: a note must follow");
      }
    }
  }

  /** Grace notes belong to the note right after them, which can have a \stemUp and so on first */
  static void checkGraces(List<Item> items) {
    Optional<GraceMark> open = Optional.empty();
    for (Item item : items) {
      boolean isBetween = item.barCheck.isPresent() || isForOneNote(item);
      if (open.isPresent() && !isBetween && !canHaveGrace(item)) {
        throw noNoteAfter(open.get());
      }
      if (!isBetween) {
        open = item.grace;
      }
    }
    if (open.isPresent()) {
      throw noNoteAfter(open.get());
    }
  }

  /**
   * Whether it is for the next note only, such as a \stemUp; a \voiceTwo or \oneVoice would be for
   * the small notes before it as well
   */
  private static boolean isForOneNote(Item item) {
    return item.direction.isPresent()
        && item.direction.get().getType() != LunaLexer.VOICE_NUMBER
        && item.direction.get().getType() != LunaLexer.ONE_VOICE;
  }

  /** A silence can have them too, as in << { d'2 } \\ { s4. \grace c'8 s8 } >> */
  private static boolean canHaveGrace(Item item) {
    return item.isNote() || item.isSkip();
  }

  static CompileError noNoteAfter(GraceMark grace) {
    return CompileError.at(
        grace.start,
        "a note or chord must be right after this "
            + grace.start.getText()
            + ": write a \\clef, for example, before it, and all its notes in one { }");
  }

  /**
   * Every ( needs a ) on a later note of the same voice, before the next (; grace notes can have
   * them too, and one from the first of these to the note they belong to becomes a slur of theirs
   */
  static void checkSlurs(List<Item> items) {
    for (int label : slurLabels(items, false)) {
      checkSlurs(items, label);
      SilentSlur.move(items, false, label);
    }
  }

  /** The labels of all slurs, or of all phrasing slurs, each once; below 0 for those without one */
  static List<Integer> slurLabels(List<Item> items, boolean isPhrase) {
    List<Integer> labels = new ArrayList<Integer>();
    for (Item item : withSmallNotes(items)) {
      for (SlurToken slur : item.marks.slurs) {
        if (slur.point.isPhrase == isPhrase && !labels.contains(slur.point.label)) {
          labels.add(slur.point.label);
        }
      }
    }
    return labels;
  }

  static void checkSlurs(List<Item> items, int label) {
    String example =
        ", like d4" + SlurToken.withLabel("(", label) + " e" + SlurToken.withLabel(")", label);
    Optional<SlurToken> open = Optional.empty();
    Optional<GraceMark> before = Optional.empty();
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : withSmallNotes(items)) {
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open.isPresent() && isOpenInVoices) {
          throw acrossVoicesEdge(open.get().token);
        }
      }
      if (item.grace.isPresent()) {
        before = item.grace;
      }
      boolean isAfterGraces =
          before.isPresent()
              && item.event.isPresent()
              && !before.get().grace.notes.contains(item.event.get());
      // Whichever is written first: a note ends the slur before it, and then starts its own
      Optional<SlurToken> ending = item.marks.slur(false, false, label);
      if (ending.isPresent()) {
        SlurToken end = ending.get();
        if (!open.isPresent()) {
          throw CompileError.at(
              end.token,
              "this "
                  + end.text()
                  + " ends no slur: an earlier note needs a "
                  + SlurToken.withLabel("(", label)
                  + example);
        }
        if (isInVoices != isOpenInVoices) {
          throw acrossVoicesEdge(end.token);
        }
        // One at a note inside a chord goes from head to head, as between other chords
        SlurToken started = open.get();
        boolean isInChord = started.point.note >= 0 || end.point.note >= 0;
        Optional<Token> graceSlur =
            before.isPresent() ? before.get().slurStart : Optional.<Token>empty();
        boolean isGraceSlur = graceSlur.isPresent() && started.token == graceSlur.get();
        if (isAfterGraces && !isInChord && isGraceSlur) {
          takeSlur(before.get().grace, started.point);
        }
        open = Optional.empty();
      }
      Optional<SlurToken> start = item.marks.slur(true, false, label);
      if (start.isPresent()) {
        if (open.isPresent()) {
          throw SpanCheck.slurInside(start.get(), open.get());
        }
        open = start;
        isOpenInVoices = isInVoices;
      }
      if (isAfterGraces) {
        before = Optional.empty();
      }
    }
    if (open.isPresent()) {
      throw CompileError.at(
          open.get().token,
          "this slur never ends: a later note needs a "
              + SlurToken.withLabel(")", label)
              + example);
    }
  }

  /** Makes the slur that starts at the first of the grace notes one of all of them */
  private static void takeSlur(Grace grace, SlurPoint start) {
    MarkGroup marks = grace.notes.get(0).marks;
    // Where the grace notes are played again, it is theirs already
    if (marks.slurs.remove(start)) {
      grace.isSlurred = true;
      MarkReader.addSide(marks.sides, "Slur", start.isAbove);
    }
  }

  /** The same items, with the small notes of each \grace or \afterGrace after it */
  static List<Item> withSmallNotes(List<Item> items) {
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      all.add(item);
      if (item.smallNotes.isPresent()) {
        all.addAll(item.smallNotes.get());
      }
    }
    return all;
  }
}
