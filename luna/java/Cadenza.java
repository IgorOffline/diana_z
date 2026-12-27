package luna;

import org.antlr.v4.runtime.Token;

/** From a \cadenzaOn to its \cadenzaOff, in ticks after the start of the music */
final class Cadenza {
  final Token token;
  final int start;

  /** BarCounter.OPEN_END when it goes on until the music ends */
  int end = BarCounter.OPEN_END;

  Cadenza(Token token, int start) {
    this.token = token;
    this.start = start;
  }
}
