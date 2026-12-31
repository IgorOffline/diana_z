package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * Reads an \autoChange for ItemReader: each of its notes goes to the staff called up when it is
 * over middle C, and to the one called down when it is under it. A middle C stays where the note
 * before it is, and a rest is on the staff of the note after it
 */
final class AutoChangeReader {
  /** Middle C, as {@link Pitch#steps} */
  private static final int MIDDLE = 28;

  private final ItemReader reader;

  /** What is read so far, with the changes of staff between */
  private List<Item> read = new ArrayList<Item>();

  private int middle = MIDDLE;

  /** 1 on the upper staff, -1 on the lower one, and 0 as long as only middle Cs came */
  private int side;

  /** Where a change goes that is for the next note: after all that belongs to the one before */
  private int next;

  /** Where the rests right before the next note start, if there are any */
  private Optional<Integer> rests = Optional.empty();

  AutoChangeReader(ItemReader reader) {
    this.reader = reader;
  }

  /** \autoChange { d'4 b } -> the d, a change to the staff called down, and the b */
  List<Item> autoChange(LunaParser.AutoChangeContext ctx) {
    Token start = ctx.start;
    checkAround(start);
    if (!ctx.with().isEmpty()) {
      throw CompileError.at(
          ctx.with(0),
          "an \\autoChange has no \\with here: write the \\clef in \\new Staff = \"up\" { } and"
              + " \\new Staff = \"down\" { }");
    }
    read = new ArrayList<Item>();
    middle = Tree.has(ctx.pitch()) ? SymbolReader.absolute(ctx.pitch()).steps() : MIDDLE;
    side = 0;
    next = 0;
    rests = Optional.empty();
    for (Item item : reader.items(ctx.body())) {
      add(item, start);
    }
    if (!read.isEmpty()) {
      read.get(0).startsAutoChange = Optional.of(start);
      read.get(read.size() - 1).endsAutoChange = Optional.of(start);
    }
    return read;
  }

  /** What is around it would be done after it, and move the notes away from their staves */
  private void checkAround(Token start) {
    boolean isMoved = reader.transposed.steps != 0 || reader.transposed.quarterTones != 0;
    isMoved |= reader.turn.isPresent();
    boolean isTurned = reader.octavesAround > 0 || reader.retrogradesAround > 0;
    boolean isTimed = reader.tupletsAround > 0 || reader.scaling.isPresent();
    if (isMoved || isTurned || isTimed || reader.repeatsAround > 0) {
      throw CompileError.at(
          start,
          "write this \\autoChange around the \\relative, \\transpose, \\tuplet, \\repeat or the"
              + " like that it is in, as in \\autoChange \\relative { d'4 b }");
    }
    if (reader.isInGrace) {
      throw CompileError.at(
          start, "grace notes cannot have an \\autoChange: write it around their main note too");
    }
  }

  private void add(Item item, Token start) {
    if (item.staffChange.isPresent()) {
      throw CompileError.at(
          item.staffChange.get().start,
          "an \\autoChange chooses the staff of each note in it: leave out this "
              + item.staffChange.get().start.getText());
    }
    if (item.isVoicesEdge || !item.otherVoices.isEmpty()) {
      throw CompileError.at(
          start,
          "an \\autoChange is for one voice: write one in each voice, as in << { \\autoChange { d'4"
              + " b } } \\\\ { c'2 } >>");
    }
    if (item.isAgain()) {
      throw CompileError.at(
          start, "an \\autoChange cannot have a \\repeat percent in it: write its music out");
    }
    if (item.grace.isPresent()) {
      addNotes(item.grace.get().grace.notes, start);
      rests = Optional.empty();
    } else if (item.afterGrace.isPresent()) {
      for (Event note : item.afterGrace.get().notes) {
        if (sideOf(note) != 0 && sideOf(note) != side) {
          throw onTwoStaves(start);
        }
      }
    } else if (item.isNote()) {
      addNotes(Arrays.asList(item.event.get()), start);
      rests = Optional.empty();
    } else if (item.event.isPresent() && !rests.isPresent()) {
      rests = Optional.of(next);
    }
    read.add(item);
    if (item.event.isPresent() || item.isAfterNote() || item.isRepeat()) {
      next = read.size();
    }
  }

  /** Goes to the staff of these grace notes, or of this note, if it is another one */
  private void addNotes(List<Event> notes, Token start) {
    for (int i = 0; i < notes.size(); i++) {
      int its = sideOf(notes.get(i));
      if (its != 0 && its != side) {
        int place = rests.orElse(next);
        if (i > 0 || hasGraceFrom(place)) {
          throw onTwoStaves(start);
        }
        read.add(place, Item.staffChange(StaffMove.auto(start, its > 0)));
        side = its;
      }
    }
  }

  private boolean hasGraceFrom(int place) {
    for (int i = place; i < read.size(); i++) {
      if (read.get(i).grace.isPresent()) {
        return true;
      }
    }
    return false;
  }

  /** 1 when it is over the middle, -1 when it is under it, and 0 otherwise; as its first note */
  private int sideOf(Event event) {
    Pitch pitch = ((Note) event).pitches.get(0);
    return Integer.signum(pitch.steps() - middle);
  }

  private static CompileError onTwoStaves(Token start) {
    return CompileError.at(
        start,
        "this \\autoChange would have grace notes on another staff than their main note: write"
            + " \\change Staff = \"down\" and \\change Staff = \"up\" yourself");
  }
}
