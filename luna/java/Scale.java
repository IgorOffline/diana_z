package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Interval;
import luna.Music.Pitch;
import org.antlr.v4.runtime.ParserRuleContext;

/** The notes of a \modalTranspose, such as c d e f g a b, which are in every octave */
final class Scale {
  private static final Interval OCTAVE = Interval.ofSemitones(7, 12);

  /** From the lowest one up, all within an octave */
  private final List<Pitch> pitches = new ArrayList<Pitch>();

  Scale(List<LunaParser.ScaleNoteContext> notes) {
    for (LunaParser.ScaleNoteContext note : notes) {
      if (note.getChildCount() > 1) {
        throw CompileError.at(
            note.noteLength(), "the notes of a scale have no lengths, as in { c d e f g a b }");
      }
      Pitch pitch = SymbolReader.absolute(note.pitch());
      boolean isTooLow =
          !pitches.isEmpty()
              && pitch.quarterTones() <= pitches.get(pitches.size() - 1).quarterTones();
      boolean isTooHigh =
          !pitches.isEmpty()
              && pitch.quarterTones() >= pitches.get(0).movedBy(OCTAVE).quarterTones();
      if (isTooLow || isTooHigh) {
        throw CompileError.at(
            note,
            "the notes of a scale go up, and all are within one octave, as in { c d e f g a b }: "
                + pitch
                + (isTooLow ? " is not over the one before it" : " is too high"));
      }
      pitches.add(pitch);
    }
  }

  /**
   * How many places it is above the first note, in any octave; an error when it is not one of it
   */
  int place(Pitch pitch, ParserRuleContext where, String what) {
    Optional<Integer> place = place(pitch);
    if (!place.isPresent()) {
      throw CompileError.at(where, notInScale(pitch, what));
    }
    return place.get();
  }

  Optional<Integer> place(Pitch pitch) {
    for (int i = 0; i < pitches.size(); i++) {
      Pitch one = pitches.get(i);
      if (one.letter.equals(pitch.letter) && one.accidental.equals(pitch.accidental)) {
        return Optional.of(i + pitches.size() * (pitch.octave - one.octave));
      }
    }
    return Optional.empty();
  }

  String notInScale(Pitch pitch, String what) {
    return what + " " + pitch + " is not in the scale " + this;
  }

  Pitch at(int place) {
    Pitch one = pitches.get(Math.floorMod(place, pitches.size()));
    return new Pitch.Builder()
        .letter(one.letter)
        .accidental(one.accidental)
        .octave(one.octave + Math.floorDiv(place, pitches.size()))
        .build();
  }

  /** { C3 D3 E3 } */
  @Override
  public String toString() {
    StringBuilder text = new StringBuilder("{ ");
    for (Pitch pitch : pitches) {
      text.append(pitch).append(' ');
    }
    return text.append('}').toString();
  }
}
