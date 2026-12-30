package luna;

import luna.Timing.Tempo;
import org.antlr.v4.runtime.Token;

/** A \tempo and where it is written */
final class TempoMark {
  final Tempo tempo;
  final Token start;

  TempoMark(Tempo tempo, Token start) {
    this.tempo = tempo;
    this.start = start;
  }
}
