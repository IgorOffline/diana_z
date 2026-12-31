package luna;

import java.util.Optional;
import luna.Music.Interval;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * An \inversion, \modalTranspose or \modalInversion around some music: unlike a \transpose, it does
 * not move all notes equally far
 */
abstract class PitchTurn {
  /** The \inversion itself, for errors */
  final Token command;

  /** How far each \transpose between it and the turn around it moves what comes out of it */
  final Interval transposed;

  /** The next one around it, if any */
  final Optional<PitchTurn> around;

  private final ItemReader reader;

  /** How many octaves up the \fixed around it writes its music */
  private final int fixedOctaves;

  /** How many \relative and \fixed are around it */
  private final int octavesAround;

  /** One in the music that the reader has come to */
  PitchTurn(Token command, ItemReader reader) {
    this.command = command;
    this.transposed = reader.transposed;
    this.around = reader.turn;
    this.reader = reader;
    this.fixedOctaves = reader.octaveWithoutMarks - SymbolReader.OCTAVE_WITHOUT_MARKS;
    this.octavesAround = reader.octavesAround;
  }

  /** How far it moves a note of this pitch */
  abstract Interval interval(Pitch written, Token name);

  /** This pitch after it, and after each \transpose up to the next turn around it */
  Pitch turned(Pitch written, Token name) {
    Interval interval = interval(written, name);
    Pitch turned = PitchReader.moved(written, interval, name, command.getText());
    // What has a \relative or \fixed of its own in it does not go by the one around it
    if (reader.octavesAround == octavesAround) {
      turned = turned.movedBy(Interval.ofSemitones(7 * fixedOctaves, 12 * fixedOctaves));
    }
    return PitchReader.moved(turned, transposed, name, "\\transpose");
  }
}
