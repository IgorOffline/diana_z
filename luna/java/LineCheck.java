package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.MarkGroup;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.SlurPoint;
import org.antlr.v4.runtime.Token;

/** Checks what goes from one note to another: ties, slides, slurs, beams, hairpins and pedals */
final class LineCheck {
  private static final String MELISMA = ", like d4\\melisma e f\\melismaEnd";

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
      if (isTied && isIn(after.pitches(), item.pitches().get(i))) {
        tied.add(item.pitches().get(i));
      }
    }
    List<Integer> open = item.event.marks.openNotesAfter;
    for (int i = 0; i < open.size(); i++) {
      if (isIn(tied, item.pitches().get(open.get(i)))) {
        throw tiedAlready(item.marks.noteOpenTiesAfter.get(i), "to", "to the next one");
      }
    }
    open = after.event.marks.openNotesBefore;
    for (int i = 0; i < open.size(); i++) {
      if (isIn(tied, after.pitches().get(open.get(i)))) {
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
  private static void checkTies(Item item, Item after) {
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
    if (!haveOneTogether(pitches, after.pitches())) {
      throw CompileError.at(
          tie,
          "this ~ ties "
              + show(pitches)
              + " to "
              + show(after.pitches())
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

  private static CompileError acrossVoicesEdge(Token mark) {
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
  private static List<Integer> slurLabels(List<Item> items, boolean isPhrase) {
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

  private static void checkSlurs(List<Item> items, int label) {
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
          throw slurInside(start, open);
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
  private static List<Item> withSmallNotes(List<Item> items) {
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      all.add(item);
      if (item.smallNotes != null) {
        all.addAll(item.smallNotes);
      }
    }
    return all;
  }

  /** Every \( needs a \) on a later note of the same voice, before the next \(, and so on */
  static void checkLines(List<Item> items) {
    for (int label : slurLabels(items, true)) {
      checkLine(items, Line.PHRASE, label);
    }
    checkLine(items, Line.TRILL, -1);
    checkLine(items, Line.WORDS, -1);
  }

  /**
   * @param label of the phrasing slurs to check; below 0 for those without one, and other lines
   */
  private static void checkLine(List<Item> items, Line line, int label) {
    String startText = SlurToken.withLabel(line.start(), label);
    String endText = SlurToken.withLabel(line.end(), label);
    String example = ", like d4" + SlurToken.withLabel(exampleStart(line), label) + " e" + endText;
    Token open = null;
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : withSmallNotes(items)) {
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw acrossVoicesEdge(open);
        }
      }
      // Whichever is written first: a note ends the one before it, and then starts its own
      Token end = lineToken(item.marks, line, label, false);
      if (end != null) {
        if (open == null) {
          throw CompileError.at(
              end,
              "this " + endText + " ends nothing: an earlier note needs a " + startText + example);
        }
        if (isInVoices != isOpenInVoices) {
          throw acrossVoicesEdge(end);
        }
        open = null;
      }
      Token start = lineToken(item.marks, line, label, true);
      if (start != null) {
        if (open != null) {
          String hint = "";
          if (line == Line.PHRASE) {
            hint = MarkReader.labelHint(item.marks.slur(true, true, label));
          }
          throw CompileError.at(
              start,
              "this "
                  + startText
                  + " is inside the one from line "
                  + open.getLine()
                  + ": that one must end with a "
                  + endText
                  + " first"
                  + hint);
        }
        open = start;
        isOpenInVoices = isInVoices;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open, "this " + startText + " never ends: a later note needs a " + endText + example);
    }
  }

  private static Token lineToken(MarkTokenGroup marks, Line line, int label, boolean isStart) {
    if (line == Line.PHRASE) {
      SlurToken slur = marks.slur(isStart, true, label);
      return slur == null ? null : slur.token;
    }
    LineTokenPair tokens = marks.of(line);
    return isStart ? tokens.start : tokens.end;
  }

  private static String exampleStart(Line line) {
    return line == Line.WORDS ? MarkReader.WORDS_LINE_EXAMPLE : line.start();
  }

  private static Token firstOf(Token... tokens) {
    for (Token token : tokens) {
      if (token != null) {
        return token;
      }
    }
    return null;
  }

  private static CompileError slurInside(SlurToken start, SlurToken open) {
    int label = start.point.label;
    return CompileError.at(
        start.token,
        "this "
            + start.text()
            + " starts a slur inside the one from line "
            + open.token.getLine()
            + ": that one must end with a "
            + SlurToken.withLabel(")", label)
            + " first"
            + MarkReader.labelHint(start));
  }

  /**
   * Every [ needs a ] on a later note of the same bar, before the next [, and what is between them
   * must be short enough for a beam
   *
   * @param bars null for grace notes, which are in no bar
   * @param from where the first of the items starts
   */
  static void checkBeams(List<Item> items, BarCounter bars, int from) {
    Token open = null;
    int start = from;
    int position = from;
    for (Item item : items) {
      if (open != null && (item.isOuterEdge() || item.isSameVoice && !item.isCut)) {
        throw CompileError.at(open, "a beam cannot go into or out of the voices of a << >>");
      }
      if (open != null && item.lineBreak != null) {
        throw CompileError.at(
            item.lineBreak, "a " + item.lineBreak.getText() + " cannot be under a beam");
      }
      Token end = item.marks.beamEnd;
      Token next = item.marks.beamStart;
      if (end != null && open == null) {
        throw CompileError.at(end, "this ] ends no beam: an earlier note needs a [, like d8[ e]");
      }
      if (next != null && open != null) {
        throw CompileError.at(
            next,
            "this [ starts a beam inside the one from line "
                + open.getLine()
                + ": that one must end with a ] on an earlier note");
      }
      if (next != null) {
        open = next;
        start = position;
      }
      if (open != null && item.event != null && !isShort(item.event)) {
        throw CompileError.at(
            open,
            "a beam joins only eighths and shorter notes: something under this one is longer");
      }
      if (open != null && item.marks.noBeam != null) {
        throw CompileError.at(item.marks.noBeam, "a note under a beam cannot have a \\noBeam");
      }
      position += item.ticks();
      if (end != null) {
        int last = position - 1;
        if (bars != null && !bars.isSameBar(start, last)) {
          throw CompileError.at(
              open,
              "this beam crosses a barline: it must stay within one " + bars.time(start) + " bar");
        }
        open = null;
      }
    }
    if (open != null) {
      throw CompileError.at(open, "this beam never ends: a later note needs a ], like d8[ e]");
    }
  }

  /** Whether it has a flag or a beam, or as a rest a hook; a \repeat tremolo has its own beams */
  static boolean isShort(Event event) {
    boolean isTremolo = event.marks.tremoloPlace != null;
    return !isTremolo && Music.TICKS.get(event.length.duration) < SymbolReader.TICKS_PER_QUARTER;
  }

  /**
   * Every \< or \>, or \cresc and so on, needs an end on a later note: a \!, a dynamic, or the next
   * one of them; one that goes on over several voices is the only one that the first of them can
   * have
   */
  static void checkHairpins(List<Item> items) {
    checkHairpinsInOrder(withLaterMarks(withSmallNotes(items)));
  }

  /** Each item, and after it one for each \after that it has */
  private static List<Item> withLaterMarks(List<Item> items) {
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      all.add(item);
      for (MarkTokenGroup later : item.marks.laters) {
        all.add(Item.event(item.event, later));
      }
    }
    return all;
  }

  private static void checkHairpinsInOrder(List<Item> items) {
    Token open = null;
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : items) {
      MarkTokenGroup marks = item.marks;
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw acrossVoicesEdge(open);
        }
      }
      Token inside = firstOf(marks.hairpinEnd, marks.dynamic, marks.hairpin);
      if (open != null && isInVoices && !isOpenInVoices && inside != null) {
        throw CompileError.at(
            inside,
            "this "
                + inside.getText()
                + " is under the "
                + open.getText()
                + " that starts before the voices, on line "
                + open.getLine()
                + ": end that one before them");
      }
      if (marks.hairpinEnd != null && open == null) {
        throw CompileError.at(
            marks.hairpinEnd,
            "this "
                + marks.hairpinEnd.getText()
                + " ends no hairpin: an earlier note or rest needs a \\< or \\>, like d4\\<"
                + " e\\!");
      }
      if (marks.hairpinEnd != null || marks.dynamic != null) {
        open = null;
      }
      if (marks.hairpin != null) {
        open = marks.hairpin;
        isOpenInVoices = isInVoices;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open,
          "this "
              + open.getText()
              + " never ends: a later note or rest needs a \\! or a dynamic, like d4\\< e\\f");
    }
  }

  /**
   * Every {@code up} needs a {@code down} before it, in any voice, as a staff has only one of each
   * pedal; without an {@code up} after it, the pedal stays down
   */
  static void checkPedals(List<Item> items, String down, String up) {
    TreeMap<Integer, Token> lifted = new TreeMap<Integer, Token>();
    TreeSet<Integer> pressed = new TreeSet<Integer>();
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addPedals(voice, position, down, up, lifted, pressed);
      }
      position += item.ticks();
    }
    addPedals(items, 0, down, up, lifted, pressed);
    int last = 0;
    for (Map.Entry<Integer, Token> lift : lifted.entrySet()) {
      if (pressed.subSet(last, lift.getKey()).isEmpty()) {
        throw CompileError.at(
            lift.getValue(),
            "this pedal is not down here: an earlier note or rest needs a "
                + down
                + ", like d4"
                + down
                + " e"
                + up);
      }
      // One that goes up and down at once is down again
      last = lift.getKey();
    }
  }

  /** Every \melisma needs a \melismaEnd on a later note of the same voice, before the next one */
  static void checkMelismas(List<Item> items) {
    Token open = null;
    for (Item item : items) {
      Token start = item.marks.melismaStart;
      Token end = item.marks.melismaEnd;
      if (start != null && end != null) {
        throw CompileError.at(
            end,
            "a note has a \\melisma or a \\melismaEnd, not both: one syllable is sung to all"
                + " notes from the first to the last one"
                + MELISMA);
      }
      if (end != null && open == null) {
        throw CompileError.at(
            end, "this \\melismaEnd ends nothing: an earlier note needs a \\melisma" + MELISMA);
      }
      if (start != null && open != null) {
        throw CompileError.at(
            start,
            "a \\melisma from line "
                + open.getLine()
                + " is still open here: end it first with a \\melismaEnd"
                + MELISMA);
      }
      if (start != null) {
        open = start;
      } else if (end != null) {
        open = null;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open, "this \\melisma never ends: a later note needs a \\melismaEnd" + MELISMA);
    }
  }

  private static void addPedals(
      List<Item> items,
      int position,
      String down,
      String up,
      Map<Integer, Token> lifted,
      TreeSet<Integer> pressed) {
    for (Item item : items) {
      Token lift = withText(item.marks.pedalsUp, up);
      if (lift != null) {
        lifted.put(position, lift);
      }
      if (withText(item.marks.pedalsDown, down) != null) {
        pressed.add(position);
      }
      position += item.ticks();
    }
  }

  private static Token withText(List<Token> tokens, String text) {
    for (Token token : tokens) {
      if (token.getText().equals(text)) {
        return token;
      }
    }
    return null;
  }

  private static boolean haveOneTogether(List<Pitch> some, List<Pitch> others) {
    for (Pitch pitch : some) {
      if (isIn(others, pitch)) {
        return true;
      }
    }
    return false;
  }

  static boolean isIn(List<Pitch> pitches, Pitch wanted) {
    for (Pitch pitch : pitches) {
      if (pitch.isSame(wanted)) {
        return true;
      }
    }
    return false;
  }

  /** D3 for a note, <C3 E3> for a chord, and sn for a drum */
  private static String show(List<Pitch> pitches) {
    if (pitches.size() == 1) {
      return pitches.get(0).toString();
    }
    List<String> all = new ArrayList<String>();
    for (Pitch pitch : pitches) {
      all.add(pitch.toString());
    }
    return "<" + String.join(" ", all) + ">";
  }
}
