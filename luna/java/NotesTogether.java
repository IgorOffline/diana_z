package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Pitch;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads single notes of one voice at the same time, as in << e'4 g' >>, which are the chord <e'
 * g'>4 there
 */
final class NotesTogether {
  private static final String ONE_CHORD =
      "write notes of one voice at the same time as a chord, like <c' e'>4, or \\\\ between two"
          + " voices, as in << { c'4 } \\\\ { e4 } >>";

  private final ItemReader reader;

  NotesTogether(ItemReader reader) {
    this.reader = reader;
  }

  /** Whether this is a note, a chord or a rest on its own, without braces */
  static boolean isAlone(LunaParser.EventContext event) {
    return Tree.has(event.note())
        || Tree.has(event.chord())
        || Tree.has(event.sameNote())
        || Tree.has(event.sameChord())
        || Tree.has(event.rest())
        || Tree.has(event.skipRest())
        || Tree.has(event.barRest());
  }

  /** e'4( and g' -> <e' g'>4(, where a skip such as s4\f only adds its marks */
  Item chord(List<LunaParser.EventContext> parts) {
    LunaParser.ChordContext chord = new LunaParser.ChordContext(parts.get(0), -1);
    chord.start = parts.get(0).start;
    chord.stop = parts.get(parts.size() - 1).stop;
    List<LunaParser.MarkContext> marks = new ArrayList<LunaParser.MarkContext>();
    boolean areAllTied = true;
    for (LunaParser.EventContext part : parts) {
      check(part);
      areAllTied &= Tree.has(part.skipRest()) || hasTie(marks(part));
    }
    boolean hasTie = false;
    for (LunaParser.EventContext part : parts) {
      List<LunaParser.ChordNoteContext> notes = notes(part, chord);
      for (LunaParser.MarkContext mark : marks(part)) {
        boolean isTie = Tree.has(mark.TIE());
        if (isTie && !areAllTied) {
          for (LunaParser.ChordNoteContext note : notes) {
            note.addChild(mark.TIE());
          }
        } else if (!isTie || !hasTie) {
          marks.add(mark);
        }
        hasTie |= isTie;
      }
      for (LunaParser.ChordNoteContext note : notes) {
        chord.addChild(note);
      }
    }
    if (chord.chordNote().isEmpty()) {
      throw CompileError.at(parts.get(1), ONE_CHORD);
    }
    checkLengths(parts);
    for (LunaParser.MarkContext mark : marks) {
      chord.addChild(mark);
    }
    return read(chord, parts);
  }

  /** What comes after it goes by the last one of these, and a q by the last real chord */
  private Item read(LunaParser.ChordContext chord, List<LunaParser.EventContext> parts) {
    Optional<List<Pitch>> chordBefore = reader.lastChord;
    MarkGroup marksBefore = reader.lastChordMarks;
    Item item = reader.noteReader.chord(chord);
    List<Pitch> pitches = reader.lastChord.get();
    reader.previous = reader.lastInChord;
    reader.lastInChord = Optional.empty();
    reader.lastChord = chordBefore;
    reader.lastChordMarks = marksBefore;
    reader.lastNotesMarks = new MarkGroup();
    int end = 0;
    for (LunaParser.EventContext part : parts) {
      if (Tree.has(part.note())) {
        reader.lastNotes = Optional.of(new ArrayList<Pitch>(pitches.subList(end, end + 1)));
        end++;
      } else if (Tree.has(part.chord())) {
        int size = part.chord().chordNote().size();
        reader.lastChord = Optional.of(new ArrayList<Pitch>(pitches.subList(end, end + size)));
        reader.lastChordMarks = new MarkGroup();
        reader.lastNotes = reader.lastChord;
        end += size;
      }
    }
    return item;
  }

  private void check(LunaParser.EventContext part) {
    boolean isRest =
        Tree.has(part.note())
            && !part.note().mark().isEmpty()
            && Tree.has(part.note().mark(0).PLACED_REST());
    boolean isSkip = Tree.has(part.skipRest()) && !Tree.has(part.skipRest().factor);
    if (isRest || !Tree.has(part.note()) && !Tree.has(part.chord()) && !isSkip) {
      throw CompileError.at(part, ONE_CHORD);
    }
    if (!Tree.has(part.chord())) {
      return;
    }
    // In a \relative the note after a chord goes by its first note
    boolean isPlain = !reader.previous.isPresent();
    for (LunaParser.ChordNoteContext note : part.chord().chordNote()) {
      isPlain &= note.getChildCount() == 1 + note.shown().size();
    }
    if (!isPlain) {
      throw CompileError.at(part, "write all notes of this chord in one < >, like <c' e' g'>4");
    }
  }

  private void checkLengths(List<LunaParser.EventContext> parts) {
    Optional<Length> first = Optional.empty();
    for (LunaParser.EventContext part : parts) {
      Length length = length(part);
      if (first.isPresent() && first.get().ticks() != length.ticks()) {
        throw CompileError.at(
            part,
            "notes of one voice at the same time are equally long: write \\\\ between two voices,"
                + " as in << { c'4 } \\\\ { e8 f } >>");
      }
      first = Optional.of(length);
    }
  }

  private Length length(LunaParser.EventContext part) {
    if (Tree.has(part.note())) {
      return reader.pitchReader.length(part.note().noteLength(), part, part.getText());
    }
    if (Tree.has(part.chord())) {
      return reader.pitchReader.length(part.chord().noteLength(), part, part.getText());
    }
    return reader.pitchReader.length(part.skipRest().length(), part, part.getText());
  }

  private static List<LunaParser.MarkContext> marks(LunaParser.EventContext part) {
    if (Tree.has(part.note())) {
      return part.note().mark();
    }
    return Tree.has(part.chord()) ? part.chord().mark() : part.skipRest().mark();
  }

  private static boolean hasTie(List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      if (Tree.has(mark.TIE())) {
        return true;
      }
    }
    return false;
  }

  /** The notes of one part as those of the whole chord */
  private static List<LunaParser.ChordNoteContext> notes(
      LunaParser.EventContext part, LunaParser.ChordContext chord) {
    List<LunaParser.ChordNoteContext> notes = new ArrayList<LunaParser.ChordNoteContext>();
    if (Tree.has(part.note())) {
      notes.add(note(part.note().pitch(), part.note().shown(), chord));
    } else if (Tree.has(part.chord())) {
      for (LunaParser.ChordNoteContext one : part.chord().chordNote()) {
        notes.add(note(one.pitch(), one.shown(), chord));
      }
    }
    return notes;
  }

  private static LunaParser.ChordNoteContext note(
      LunaParser.PitchContext pitch,
      List<LunaParser.ShownContext> shown,
      LunaParser.ChordContext chord) {
    LunaParser.ChordNoteContext note = new LunaParser.ChordNoteContext(chord, -1);
    note.start = pitch.start;
    note.stop = pitch.stop;
    note.addChild(pitch);
    for (LunaParser.ShownContext one : shown) {
      note.addChild(one);
    }
    return note;
  }

  /**
   * Whether a voice is there already, so that these are in it. At the very start of a staff each of
   * them would have a voice of its own
   */
  boolean isInVoice(ParserRuleContext ctx) {
    int uses = reader.uses.size();
    ParserRuleContext last = ctx;
    ParserRuleContext around = ctx.getParent();
    while (!(around instanceof LunaParser.StaffContext)) {
      boolean isNumbered =
          around instanceof LunaParser.VoicesContext
              && !((LunaParser.VoicesContext) around).NEXT_VOICE().isEmpty();
      if (around instanceof LunaParser.VoiceContext || isNumbered) {
        return true;
      }
      if (hasVoiceBefore(around, last)) {
        return true;
      }
      if (around instanceof LunaParser.MusicContext
          || around instanceof LunaParser.VariableContext) {
        if (uses == 0) {
          return false;
        }
        uses--;
        last = reader.uses.get(uses);
      } else {
        last = around;
      }
      around = last.getParent();
    }
    return hasVoiceBefore(around, last);
  }

  private boolean hasVoiceBefore(ParserRuleContext around, ParserRuleContext last) {
    if (around instanceof LunaParser.VoicesContext) {
      // These are at the same time, not before
      return false;
    }
    List<ParseTree> all = around.children;
    for (ParseTree before : all.subList(0, all.indexOf(last))) {
      if (before instanceof LunaParser.EventContext && startsVoice(before)) {
        return true;
      }
    }
    return false;
  }

  /** Whether there are notes or rests in it that are not in voices of their own */
  private boolean startsVoice(ParseTree tree) {
    if (tree instanceof LunaParser.EventContext) {
      LunaParser.EventContext event = (LunaParser.EventContext) tree;
      if (isAlone(event)) {
        return true;
      }
      if (Tree.has(event.voices()) && !VoiceReader.isSameVoice(event)) {
        return false;
      }
      if (Tree.has(event.named())) {
        for (LunaParser.EventContext inside : reader.eventsOf(event.named())) {
          if (startsVoice(inside)) {
            return true;
          }
        }
        return false;
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      if (startsVoice(tree.getChild(i))) {
        return true;
      }
    }
    return false;
  }
}
