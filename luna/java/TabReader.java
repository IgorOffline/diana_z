package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.TreeMap;
import luna.Marking.MarkGroup;
import luna.Marking.NoteFinger;
import luna.Marking.NoteFret;
import luna.Marking.NoteString;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * Finds the string and the fret of each note on a \new TabStaff: the string that is written at it,
 * as in c4\5, or else the highest one that is free and where the hand can reach it
 */
final class TabReader {
  /** How many frets the hand reaches, from the first finger to the last one */
  private static final int REACH = 4;

  private static final String ONLY_CLEF =
      "a \\new TabStaff has only a \\clef tab, which it has by itself: leave this one out";

  private final Tuning tuning;

  /** What holds from each position on, for all voices of the staff */
  private final TreeMap<Integer, Integer> lowestFrets = new TreeMap<Integer, Integer>();

  private final TreeMap<Integer, Boolean> noOpenStrings = new TreeMap<Integer, Boolean>();

  /** Whether there is a \tabFullNotation */
  private boolean isFull;

  private TabReader(Tuning tuning) {
    this.tuning = tuning;
  }

  /** Adds the frets to all notes of the staff, those of its other voices and its small ones too */
  static void addFrets(List<Item> items, StaffSetup settings) {
    if (settings.clef.isPresent()) {
      checkClef(settings.clef.get());
    }
    TabReader reader = new TabReader(settings.tuning.get());
    reader.lowestFrets.put(0, settings.lowestFret);
    reader.noOpenStrings.put(0, settings.hasNoOpenStrings);
    reader.readChanges(items, 0);
    settings.isFullTab = reader.isFull;
    reader.addTo(items, 0);
  }

  /** Refuses what only a \new TabStaff has on all other staves */
  static void checkOtherStaff(List<Item> items, StaffSetup settings) {
    if (settings.clef.isPresent()) {
      refuseTabClef(settings.clef.get());
    }
    for (Item item : items) {
      if (item.clef.isPresent()) {
        refuseTabClef(item.clef.get());
      }
      if (item.tabChange.isPresent()) {
        refuseShapes(item.tabChange.get());
        throw CompileError.at(
            item.tabChange.get(), "this is only for a \\new TabStaff, which shows the frets");
      }
      for (List<Item> voice : item.otherVoices) {
        checkOtherStaff(voice, new StaffSetup());
      }
    }
  }

  private static void refuseTabClef(LunaParser.ClefContext clef) {
    if (isTabClef(clef)) {
      throw CompileError.at(clef, "a \\clef tab is only for a \\new TabStaff");
    }
  }

  private static void refuseShapes(LunaParser.TabChangeContext change) {
    if (Tree.has(change.SHAPES())) {
      throw ChordShape.onlyInFretBoards(change.start);
    }
  }

  private void readChanges(List<Item> items, int position) {
    for (Item item : items) {
      if (item.clef.isPresent()) {
        checkClef(item.clef.get());
      }
      if (item.tabChange.isPresent()) {
        LunaParser.TabChangeContext change = item.tabChange.get();
        refuseShapes(change);
        if (Tree.has(change.FULL_TAB())) {
          if (position > 0) {
            throw CompileError.at(
                change,
                "a \\tabFullNotation is for the whole staff here: write it before the first note");
          }
          isFull = true;
        } else if (Tree.has(change.SET_LOWEST_FRET())) {
          lowestFrets.put(position, Integer.valueOf(change.value.getText().replace("#", "")));
        } else {
          noOpenStrings.put(position, change.value.getText().equals("##t"));
        }
      }
      for (List<Item> voice : item.otherVoices) {
        readChanges(voice, position);
      }
      position += item.ticks();
    }
  }

  private static void checkClef(LunaParser.ClefContext clef) {
    if (!isTabClef(clef)) {
      throw CompileError.at(clef, ONLY_CLEF);
    }
  }

  /** \clef tab or \clef "tab" */
  static boolean isTabClef(LunaParser.ClefContext clef) {
    String name = Tree.has(clef.name) ? clef.name.getText() : clef.CLEF_NAME().getText();
    return name.replace("\"", "").equals("tab");
  }

  private void addTo(List<Item> items, int position) {
    for (Item item : items) {
      if (item.grace.isPresent()) {
        addToAll(item.grace.get().grace.notes, position, item.grace.get().start);
      }
      if (item.afterGrace.isPresent()) {
        Optional<Token> start = item.smallNotes.get().get(0).marks.start;
        // They are played at the end of the note before them
        addToAll(item.afterGrace.get().notes, Math.max(0, position - 1), start.get());
      }
      if (item.event.isPresent() && item.event.get() instanceof Note) {
        addTo((Note) item.event.get(), position, item.marks.start.get());
      }
      for (List<Item> voice : item.otherVoices) {
        addTo(voice, position);
      }
      position += item.ticks();
    }
  }

  private void addToAll(List<Event> events, int position, Token start) {
    for (Event event : events) {
      if (event instanceof Note) {
        addTo((Note) event, position, start);
      }
    }
  }

  private void addTo(Note note, int position, Token start) {
    int lowestFret = lowestFrets.floorEntry(position).getValue();
    boolean hasOpen = !noOpenStrings.floorEntry(position).getValue();
    MarkGroup marks = note.marks;
    // The same notes may be on several staves
    marks.noteFrets.clear();
    Set<Integer> free = new HashSet<Integer>();
    for (int string = 1; string <= tuning.stringCount(); string++) {
      free.add(string);
    }
    List<Integer> waiting = new ArrayList<Integer>();
    for (int i = 0; i < note.pitches.size(); i++) {
      Pitch pitch = note.pitches.get(i);
      if (pitch.isBetweenKeys()) {
        throw CompileError.at(start, "there is no fret for the quarter tone " + pitch);
      }
      Optional<Integer> string = writtenString(marks, i);
      if (string.isPresent()) {
        checkString(string.get(), pitch, free, start);
      } else if (isOpen(note, i)) {
        string = openString(pitch, free);
      }
      if (string.isPresent()) {
        add(marks, i, string.get(), pitch, free);
      } else {
        waiting.add(i);
      }
    }
    sortFromHighest(waiting, note.pitches);
    for (int i : waiting) {
      Pitch pitch = note.pitches.get(i);
      Optional<Integer> found = Optional.empty();
      for (int string = 1; string <= tuning.stringCount() && !found.isPresent(); string++) {
        int fret = tuning.fret(string, pitch);
        boolean isAllowed = fret >= lowestFret || fret == 0 && hasOpen;
        if (free.contains(string) && fret >= 0 && isAllowed && isInReach(fret, marks.noteFrets)) {
          found = Optional.of(string);
        }
      }
      if (!found.isPresent()) {
        throw noString(note, pitch, start);
      }
      add(marks, i, found.get(), pitch, free);
    }
  }

  /**
   * Where ties can be seen, each needs one string: the same note without a string may be on another
   * one, as in e'4\2~ e'
   */
  static void checkTies(List<Item> written) {
    List<Item> items = LineCheck.withSmallNotes(written);
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      for (List<Item> voice : item.otherVoices) {
        checkTies(voice);
      }
      int next = LineCheck.nextEvent(items, i);
      // What else is wrong with a tie is found later
      boolean isTie = item.marks.anyTie().isPresent() && next < items.size();
      if (!isTie || !items.get(next).isNote()) {
        continue;
      }
      Note note = (Note) item.event.get();
      Note after = (Note) items.get(next).event.get();
      for (int j = 0; j < note.pitches.size(); j++) {
        if (!item.marks.tie.isPresent() && !note.marks.tiedNotes.contains(j)) {
          continue;
        }
        Pitch pitch = note.pitches.get(j);
        for (int k = 0; k < after.pitches.size(); k++) {
          int string = string(note, j);
          if (SpanCheck.isIn(after.pitches.subList(k, k + 1), pitch)
              && string != string(after, k)) {
            throw CompileError.at(
                item.marks.anyTie().get(),
                "this ~ goes from string "
                    + string
                    + " to string "
                    + string(after, k)
                    + ": write the same one at both notes, as in e'4\\2~ e'\\2");
          }
        }
      }
    }
  }

  private static int string(Note note, int place) {
    for (NoteFret one : note.marks.noteFrets) {
      if (one.note == place) {
        return one.string;
      }
    }
    return 0;
  }

  private void add(MarkGroup marks, int note, int string, Pitch pitch, Set<Integer> free) {
    free.remove(string);
    int fret = tuning.fret(string, pitch);
    marks.noteFrets.add(new NoteFret.Builder().note(note).string(string).fret(fret).build());
  }

  private static Optional<Integer> writtenString(MarkGroup marks, int note) {
    for (NoteString one : marks.noteStrings) {
      if (one.note == note) {
        return Optional.of(one.string);
      }
    }
    return Optional.empty();
  }

  /** Whether no finger is on its string, as in e'4-0 */
  private static boolean isOpen(Note note, int place) {
    MarkGroup marks = note.marks;
    for (NoteFinger one : marks.noteFingers) {
      if (one.note == place) {
        return one.finger == 0;
      }
    }
    boolean isOne = note.pitches.size() == 1 && !marks.fingers.isEmpty();
    return isOne && marks.fingers.get(marks.fingers.size() - 1) == 0;
  }

  private Optional<Integer> openString(Pitch pitch, Set<Integer> free) {
    for (int string = 1; string <= tuning.stringCount(); string++) {
      if (free.contains(string) && tuning.fret(string, pitch) == 0) {
        return Optional.of(string);
      }
    }
    return Optional.empty();
  }

  private void checkString(int string, Pitch pitch, Set<Integer> free, Token start) {
    if (string > tuning.stringCount()) {
      throw CompileError.at(
          start, "there is no string " + string + ": this staff has " + tuning.stringCount());
    }
    if (!free.contains(string)) {
      throw CompileError.at(start, "two notes of this chord are on string " + string);
    }
    if (tuning.fret(string, pitch) < 0) {
      throw CompileError.at(
          start, pitch + " is too low for string " + string + ", which is " + tuning.open(string));
    }
  }

  private static boolean isInReach(int fret, List<NoteFret> others) {
    for (NoteFret other : others) {
      if (fret > 0 && other.fret > 0 && Math.abs(fret - other.fret) > REACH) {
        return false;
      }
    }
    return true;
  }

  private CompileError noString(Note note, Pitch pitch, Token start) {
    int lowest = 1;
    for (int string = 2; string <= tuning.stringCount(); string++) {
      if (tuning.open(string).quarterTones() < tuning.open(lowest).quarterTones()) {
        lowest = string;
      }
    }
    if (tuning.fret(lowest, pitch) < 0) {
      return CompileError.at(
          start,
          pitch
              + " is too low for this staff, whose lowest string is "
              + tuning.open(lowest)
              + ": \\with { stringTunings = #bass-tuning } has lower ones");
    }
    if (note.pitches.size() == 1) {
      return CompileError.at(
          start,
          "no string has " + pitch + " at a fret that is allowed here: write one, as in c4\\5");
    }
    return CompileError.at(
        start,
        "no free string has "
            + pitch
            + " near the other notes of this chord: write the strings yourself, as in <c\\5"
            + " e\\4>4");
  }

  /** Of two that sound the same, that with the higher letter comes first: des before cis */
  private static void sortFromHighest(List<Integer> notes, final List<Pitch> pitches) {
    Collections.sort(
        notes,
        new Comparator<Integer>() {
          @Override
          public int compare(Integer one, Integer other) {
            Pitch first = pitches.get(one);
            Pitch second = pitches.get(other);
            if (first.steps() != second.steps()) {
              return second.steps() - first.steps();
            }
            return second.quarterTones() - first.quarterTones();
          }
        });
  }
}
