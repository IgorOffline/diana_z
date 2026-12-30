package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Marking.MarkGroup;
import luna.Marking.SlurPoint;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * Checks what goes from one note to another: ties, slides and slurs here, and lines, beams,
 * hairpins and pedals in SpanCheck
 */
final class LineCheck {
  static final String MELISMA = ", like d4\\melisma e f\\melismaEnd";

  /**
   * A tied note must be followed by a note of the same pitch; only what is between events, such as
   * a bar check, may sit in between. After a chord one pitch that both have is enough, and only
   * what both have is held on; but a ~ inside the chord, as in <c~ e>4, needs its own pitch. Drums
   * go by their order instead, as DrumReader.checkTies says
   */
  static void checkTies(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (item.smallNotes != null) {
        checkSmallTies(items, i);
      }
      Token tie = item.marks.anyTie();
      if (tie == null) {
        continue;
      }
      if (item.marks.openTieAfter != null) {
        throw tiedAlready(item.marks.openTieAfter, "to", "to the next one");
      }
      Item after = noteAfter(items, i, tie);
      checkTies(item, after);
      checkOpenTies(item, after);
    }
  }

  /** A note of a chord that is tied to one of `after` has no open tie on that side as well */
  private static void checkOpenTies(Item item, Item after) {
    List<Pitch> tied = new ArrayList<Pitch>();
    for (int i = 0; i < item.pitches().size(); i++) {
      boolean isTied = item.marks.tie != null || item.event.marks.tiedNotes.contains(i);
      if (isTied && SpanCheck.isIn(after.pitches(), item.pitches().get(i))) {
        tied.add(item.pitches().get(i));
      }
    }
    List<Integer> open = item.event.marks.openNotesAfter;
    for (int i = 0; i < open.size(); i++) {
      if (SpanCheck.isIn(tied, item.pitches().get(open.get(i)))) {
        throw tiedAlready(item.marks.noteOpenTiesAfter.get(i), "to", "to the next one");
      }
    }
    open = after.event.marks.openNotesBefore;
    for (int i = 0; i < open.size(); i++) {
      if (SpanCheck.isIn(tied, after.pitches().get(open.get(i)))) {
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
    List<Item> notes = items.get(index).smallNotes;
    for (int i = 0; i < notes.size(); i++) {
      Token tie = notes.get(i).marks.anyTie();
      if (tie == null) {
        continue;
      }
      if (i + 1 < notes.size()) {
        checkTies(notes.get(i), notes.get(i + 1));
        continue;
      }
      Item after = noteAfter(items, index, tie);
      for (Item between : items.subList(index + 1, nextEvent(items, index))) {
        if (between.grace != null) {
          throw CompileError.at(
              tie, "a ~ from one group of grace notes to another is not supported");
        }
      }
      checkTies(notes.get(i), after);
    }
  }

  /** The note or rest that this ~ of the item at this index goes to */
  private static Item noteAfter(List<Item> items, int index, Token tie) {
    int next = nextEvent(items, index);
    if (next == items.size()) {
      throw CompileError.at(tie, "this ~ ties to nothing: a note of the same pitch must follow");
    }
    checkNoVoicesEdge(items.subList(index, next), tie);
    return items.get(next);
  }

  /** The ~ after this item, and each one inside it, going to `after` */
  static void checkTies(Item item, Item after) {
    if (item.marks.tie != null) {
      checkTie(item.marks.tie, item.pitches(), after);
    }
    List<Integer> tied = item.event.marks.tiedNotes;
    for (int i = 0; i < tied.size(); i++) {
      List<Pitch> one = new ArrayList<Pitch>();
      one.add(item.pitches().get(tied.get(i)));
      checkTie(item.marks.noteTies.get(i), one, after);
    }
    if (DrumReader.areDrums(item.pitches())) {
      DrumReader.checkTies(item, after);
    }
  }

  /** A ~ that holds these pitches on into `after`, which must have one of them at least */
  private static void checkTie(Token tie, List<Pitch> pitches, Item after) {
    if (after.pitches().isEmpty()) {
      throw CompileError.at(tie, "this ~ ties to a rest: a note of the same pitch must follow");
    }
    if (!SpanCheck.haveOneTogether(pitches, after.pitches())) {
      throw CompileError.at(
          tie,
          "this ~ ties "
              + SpanCheck.show(pitches)
              + " to "
              + SpanCheck.show(after.pitches())
              + ": a tie needs the same "
              + (DrumReader.areDrums(pitches) ? "drum" : "pitch")
              + " on both sides");
    }
    if (after.marks.openTieBefore != null) {
      throw tiedAlready(after.marks.openTieBefore, "from", "to the one before");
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
  private static int nextEvent(List<Item> items, int index) {
    int next = index + 1;
    while (next < items.size() && items.get(next).event == null) {
      next++;
    }
    return next;
  }

  /** A \glissando goes to the note or chord right after it, which may be a grace note */
  static void checkSlides(List<Item> written) {
    List<Item> items = withSmallNotes(written);
    for (int i = 0; i < items.size(); i++) {
      Token slide = items.get(i).marks.slide;
      if (slide == null) {
        continue;
      }
      int next = nextEvent(items, i);
      if (next == items.size()) {
        throw CompileError.at(slide, "this \\glissando slides to nothing: a note must follow");
      }
      checkNoVoicesEdge(items.subList(i, next), slide);
      if (!(items.get(next).event instanceof Note)) {
        throw CompileError.at(slide, "this \\glissando slides to a rest: a note must follow");
      }
    }
  }

  /** Grace notes belong to the note right after them */
  static void checkGraces(List<Item> items) {
    GraceMark open = null;
    for (Item item : items) {
      if (open != null && item.barCheck == null && !(item.event instanceof Note)) {
        throw noNoteAfter(open);
      }
      if (item.barCheck == null) {
        open = item.grace;
      }
    }
    if (open != null) {
      throw noNoteAfter(open);
    }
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
    SlurToken open = null;
    GraceMark before = null;
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : withSmallNotes(items)) {
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw acrossVoicesEdge(open.token);
        }
      }
      if (item.grace != null) {
        before = item.grace;
      }
      boolean isAfterGraces =
          before != null && item.event != null && !before.grace.notes.contains(item.event);
      // Whichever is written first: a note ends the slur before it, and then starts its own
      SlurToken end = item.marks.slur(false, false, label);
      if (end != null) {
        if (open == null) {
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
        boolean isInChord = open.point.note >= 0 || end.point.note >= 0;
        if (isAfterGraces && !isInChord && open.token == before.slurStart) {
          takeSlur(before.grace, open.point);
        }
        open = null;
      }
      SlurToken start = item.marks.slur(true, false, label);
      if (start != null) {
        if (open != null) {
          throw SpanCheck.slurInside(start, open);
        }
        open = start;
        isOpenInVoices = isInVoices;
      }
      if (isAfterGraces) {
        before = null;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open.token,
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
      if (item.smallNotes != null) {
        all.addAll(item.smallNotes);
      }
    }
    return all;
  }
}
