package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Marking.NoteFinger;
import luna.Marking.ShownAccidental;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Skip;
import org.antlr.v4.runtime.Token;

/**
 * What a voice plays when two notes, chords, rests or skips are in it at the same time: notes are
 * one chord, rests are one rest, and a skip only adds its signs
 */
final class VoiceChord {
  private final Item one;
  private final Item other;
  private final String reason;

  private VoiceChord(Item one, Item other, Token name) {
    this.one = one;
    this.other = other;
    this.reason = "this is at the same time as something else in the voice " + name.getText();
  }

  static Item of(Item one, Item other, Token name) {
    return new VoiceChord(one, other, name).item();
  }

  private Item item() {
    if (other.isSkip() && other.marks.isEmpty()) {
      return one;
    }
    if (one.isSkip() && one.marks.isEmpty() && !one.tuplet.isPresent()) {
      other.takeVoice(one);
      return other;
    }
    boolean areRests = !one.isNote() && !other.isNote();
    boolean isMixed = !one.isNote() && !one.isSkip() || !other.isNote() && !other.isSkip();
    boolean areSame = one.event.get().getClass().equals(other.event.get().getClass());
    if (areRests && areSame && !one.isSkip() && other.marks.isEmpty() && !hasPitch()) {
      return one;
    }
    if (isMixed) {
      throw CompileError.at(
          start(other),
          reason + ", where a rest or its signs cannot be added: write it in that voice");
    }
    MarkTokenGroup tokens = PartChord.marks(one, other, reason);
    checkMarks(one);
    checkMarks(other);
    addOthers(tokens, one.marks);
    addOthers(tokens, other.marks);
    MarkGroup marks = MarkReader.marks(tokens);
    marks.tremolo = tremolo();
    List<Pitch> pitches = new ArrayList<Pitch>();
    addNotes(one, pitches, marks);
    addNotes(other, pitches, marks);
    Event event =
        pitches.isEmpty()
            ? new Skip(one.event.get().length, marks)
            : new Note(pitches, one.event.get().length, marks);
    return one.withEvent(event, tokens);
  }

  private boolean hasPitch() {
    return hasPitch(one) || hasPitch(other);
  }

  private static boolean hasPitch(Item item) {
    return item.isRest() && ((Music.Rest) item.event.get()).pitch.isPresent();
  }

  private static Token start(Item item) {
    return item.marks.start.get();
  }

  /** Those that would be for one note of the chord, or that only one of two notes can have */
  private void checkMarks(Item item) {
    MarkTokenGroup tokens = item.marks;
    MarkGroup marks = item.event.get().marks;
    boolean isForNote =
        tokens.slide.isPresent()
            || tokens.bend.isPresent()
            || tokens.harmonic.isPresent()
            || tokens.stringNumber.isPresent()
            || tokens.pluck.isPresent()
            || tokens.words.start.isPresent()
            || tokens.melismaStart.isPresent()
            || tokens.melismaEnd.isPresent()
            || tokens.again.isPresent()
            || tokens.tremoloRepeat.isPresent()
            || !tokens.laters.isEmpty();
    boolean hasOwnSigns =
        !marks.noteStrings.isEmpty()
            || !marks.noteFrets.isEmpty()
            || !marks.notePlucks.isEmpty()
            || !marks.noteTechniques.isEmpty()
            || !marks.noteArticulations.isEmpty()
            || !marks.harmonics.isEmpty()
            || marks.trillNote.isPresent()
            || marks.tremoloPlace.isPresent()
            || marks.namedNotes.isPresent()
            || marks.isInParentheses && item.isChord;
    for (SlurToken slur : tokens.slurs) {
      hasOwnSigns |= slur.point.note >= 0;
    }
    if (isForNote || hasOwnSigns) {
      throw CompileError.at(
          start(item),
          reason + ", and has a sign for only one of them: write both as one chord, like <c' e'>4");
    }
  }

  /** Those that two parts of a \partCombine cannot have */
  private void addOthers(MarkTokenGroup tokens, MarkTokenGroup marks) {
    tokens.fingers.addAll(marks.fingers);
    tokens.pedalsDown.addAll(marks.pedalsDown);
    tokens.pedalsUp.addAll(marks.pedalsUp);
    if (marks.arpeggio.isPresent()) {
      tokens.arpeggio = marks.arpeggio;
    }
    if (marks.trill.start.isPresent()) {
      tokens.trill.start = marks.trill.start;
    }
    if (marks.trill.end.isPresent()) {
      tokens.trill.end = marks.trill.end;
    }
    if (marks.words.end.isPresent()) {
      tokens.words.end = marks.words.end;
    }
    if (marks.openTieAfter.isPresent()) {
      tokens.openTieAfter = marks.openTieAfter;
    }
    if (marks.openTieBefore.isPresent()) {
      tokens.openTieBefore = marks.openTieBefore;
    }
  }

  private Optional<String> tremolo() {
    Optional<String> first = one.event.get().marks.tremolo;
    Optional<String> second = other.event.get().marks.tremolo;
    if (first.isPresent() && second.isPresent() && !first.equals(second)) {
      throw CompileError.at(start(other), reason + ", so both need the same tremolo");
    }
    return first.isPresent() ? first : second;
  }

  /** Adds the notes of an event to those of the chord, with what each of them has for itself */
  private void addNotes(Item item, List<Pitch> pitches, MarkGroup marks) {
    int before = pitches.size();
    MarkGroup own = item.event.get().marks;
    for (Pitch pitch : item.pitches()) {
      for (Pitch there : pitches) {
        boolean isSame = there.letter.equals(pitch.letter) && there.octave == pitch.octave;
        if (isSame && there.accidental.equals(pitch.accidental)) {
          throw CompileError.at(
              start(item), reason + ", which has the same note: write it only once");
        }
      }
      pitches.add(pitch);
    }
    addAll(marks.tiedNotes, own.tiedNotes, before);
    addAll(marks.openNotesAfter, own.openNotesAfter, before);
    addAll(marks.openNotesBefore, own.openNotesBefore, before);
    addAll(marks.crosses, own.crosses, before);
    addAll(marks.hiddenHeads, own.hiddenHeads, before);
    addAll(marks.notesInParentheses, own.notesInParentheses, before);
    for (NoteFinger finger : own.noteFingers) {
      marks.noteFingers.add(
          new NoteFinger.Builder().note(before + finger.note).finger(finger.finger).build());
    }
    for (ShownAccidental shown : own.shownAccidentals) {
      marks.shownAccidentals.add(new ShownAccidental(before + shown.note, shown.hasParentheses));
    }
    for (Map.Entry<Integer, String> color : own.headColors.entrySet()) {
      marks.headColors.put(before + color.getKey(), color.getValue());
    }
    for (int i = before; i < pitches.size(); i++) {
      if (own.hasCross) {
        marks.crosses.add(i);
      }
      if (own.isInParentheses) {
        marks.notesInParentheses.add(i);
      }
    }
  }

  private static void addAll(List<Integer> places, List<Integer> own, int before) {
    for (int place : own) {
      places.add(before + place);
    }
  }
}
