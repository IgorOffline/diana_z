package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Marking.NoteFinger;
import luna.Marking.ShownAccidental;
import luna.Marking.SignSide;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Timing.Length;
import luna.Timing.Tuplet;
import org.antlr.v4.runtime.Token;

/**
 * One chord for a note of each part of a \partCombine: signs that both notes have are drawn once,
 * and all others are for the chord too
 */
final class PartChord {
  private static final String IN_PARTS =
      "this note has one stem with the note of the other part in its \\partCombine";

  private final Item upper;
  private final Item lower;
  private final MarkTokenGroup tokens = new MarkTokenGroup();

  /** The start of each message about two signs that do not go together */
  private final String reason;

  private PartChord(Item upper, Item lower, String reason) {
    this.upper = upper;
    this.lower = lower;
    this.reason = reason;
  }

  /** The signs of both, where those that both have are there once; fingers are left out */
  static MarkTokenGroup marks(Item one, Item other, String reason) {
    PartChord chord = new PartChord(one, other, reason);
    chord.checkTuplets();
    chord.addTokens(one.marks);
    chord.addTokens(other.marks);
    return chord.tokens;
  }

  /** The first part has the upper note, or they are on the same line or space */
  static Item of(Item first, Item second, Optional<String> words) {
    return new PartChord(first, second, IN_PARTS).chord(words);
  }

  private Item chord(Optional<String> words) {
    checkMarks(upper.marks);
    checkMarks(lower.marks);
    checkTuplets();
    addTokens(upper.marks);
    addTokens(lower.marks);
    MarkGroup marks = MarkReader.marks(tokens);
    marks.tremolo = tremolo();
    // The lower note is written first, as in most chords
    addOfNote(marks, lower, 0);
    addOfNote(marks, upper, 1);
    List<Pitch> pitches = new ArrayList<Pitch>(lower.pitches());
    pitches.addAll(upper.pitches());
    Note note = new Note(pitches, upper.event.get().length, marks);
    return upper.inPart(note, tokens, PartVoice.SHARED, words);
  }

  /** Those that are for one note, and would not be clear about which one */
  private static void checkMarks(MarkTokenGroup marks) {
    List<Optional<Token>> refused = new ArrayList<Optional<Token>>();
    refused.add(marks.slide);
    refused.add(marks.bend);
    refused.add(marks.arpeggio);
    refused.add(marks.harmonic);
    refused.add(marks.stringNumber);
    refused.add(marks.pluck);
    refused.add(marks.trill.start);
    refused.add(marks.words.start);
    refused.add(marks.melismaStart);
    for (Optional<Token> mark : refused) {
      if (mark.isPresent()) {
        throw CompileError.at(
            mark.get(),
            IN_PARTS
                + ", and cannot have a "
                + mark.get().getText()
                + " there: write the two parts as << { } \\\\ { } >>");
      }
    }
  }

  private void checkTuplets() {
    Length one = upper.event.get().length;
    Length other = lower.event.get().length;
    if (!isSame(one.tuplet, other.tuplet) || !isSame(one.innerTuplet, other.innerTuplet)) {
      throw CompileError.at(lower.marks.start.get(), reason + ", so both need the same tuplets");
    }
  }

  private static boolean isSame(Optional<Tuplet> one, Optional<Tuplet> other) {
    if (!one.isPresent() || !other.isPresent()) {
      return one.isPresent() == other.isPresent();
    }
    return one.get().notes == other.get().notes
        && one.get().normal == other.get().normal
        && one.get().isLast == other.get().isLast;
  }

  private void addTokens(MarkTokenGroup marks) {
    if (!tokens.start.isPresent()) {
      tokens.start = marks.start;
    }
    tokens.tie = tokens.tie.isPresent() ? tokens.tie : marks.tie;
    tokens.tweaks.addAll(marks.tweaks);
    tokens.dynamic = one(tokens.dynamic, marks.dynamic);
    tokens.dynamicStart = one(tokens.dynamicStart, marks.dynamicStart);
    tokens.hairpin = one(tokens.hairpin, marks.hairpin);
    tokens.hairpinEnd = one(tokens.hairpinEnd, marks.hairpinEnd);
    tokens.fermata = one(tokens.fermata, marks.fermata);
    tokens.bow = one(tokens.bow, marks.bow);
    tokens.tremolo = tokens.tremolo.isPresent() ? tokens.tremolo : marks.tremolo;
    tokens.beamStart = one(tokens.beamStart, marks.beamStart);
    tokens.beamEnd = one(tokens.beamEnd, marks.beamEnd);
    tokens.noBeam = one(tokens.noBeam, marks.noBeam);
    for (SlurToken slur : marks.slurs) {
      if (!tokens.slur(slur.point.isStart, slur.point.isPhrase, slur.point.label).isPresent()) {
        tokens.slurs.add(slur);
      }
    }
    tokens.textsOver.addAll(marks.textsOver);
    tokens.textsUnder.addAll(marks.textsUnder);
    addNew(tokens.articulations, marks.articulations);
    addNew(tokens.techniques, marks.techniques);
    Map<Token, Boolean> sides = new HashMap<Token, Boolean>(marks.sides);
    sides.putAll(tokens.sides);
    tokens.sides.putAll(sides);
  }

  /** The one that either note has, or that both have */
  private Optional<Token> one(Optional<Token> upper, Optional<Token> lower) {
    if (!upper.isPresent() || !lower.isPresent()) {
      return upper.isPresent() ? upper : lower;
    }
    if (!upper.get().getText().equals(lower.get().getText())) {
      throw notBoth(lower.get(), upper.get().getText());
    }
    return upper;
  }

  private CompileError notBoth(Token lower, String upper) {
    return CompileError.at(
        lower,
        reason + ", which has a " + upper + ": write that one here too, not a " + lower.getText());
  }

  private static void addNew(List<Token> all, List<Token> signs) {
    for (Token sign : signs) {
      boolean isNew = true;
      for (Token before : all) {
        isNew &= !before.getText().equals(sign.getText());
      }
      if (isNew) {
        all.add(sign);
      }
    }
  }

  private Optional<String> tremolo() {
    Optional<String> one = upper.event.get().marks.tremolo;
    Optional<String> other = lower.event.get().marks.tremolo;
    if (one.isPresent() && other.isPresent() && !one.equals(other)) {
      throw CompileError.at(
          lower.marks.tremolo.orElse(lower.marks.start.get()),
          IN_PARTS + ", so both need the same tremolo");
    }
    return one.isPresent() ? one : other;
  }

  /** What only one of the two notes has, at this place in the chord */
  private static void addOfNote(MarkGroup marks, Item item, int place) {
    MarkGroup own = item.event.get().marks;
    for (Token finger : item.marks.fingers) {
      int number = MarkReader.finger(finger);
      marks.noteFingers.add(new NoteFinger.Builder().note(place).finger(number).build());
      Optional<Boolean> side = item.marks.side(finger);
      if (side.isPresent()) {
        marks.sides.add(new SignSide("NoteFinger(" + place + ")", side.get()));
      }
    }
    for (ShownAccidental shown : own.shownAccidentals) {
      marks.shownAccidentals.add(new ShownAccidental(place, shown.hasParentheses));
    }
    if (own.hasOpenTieAfter) {
      marks.openNotesAfter.add(place);
    }
    if (own.hasOpenTieBefore) {
      marks.openNotesBefore.add(place);
    }
    if (own.isInParentheses || !own.notesInParentheses.isEmpty()) {
      marks.notesInParentheses.add(place);
    }
    if (own.hasCross || !own.crosses.isEmpty()) {
      marks.crosses.add(place);
    }
    if (!own.hiddenHeads.isEmpty()) {
      marks.hiddenHeads.add(place);
    }
    if (own.headColors.containsKey(0)) {
      marks.headColors.put(place, own.headColors.get(0));
    }
  }
}
