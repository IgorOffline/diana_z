package luna;

import luna.Music.JumpSign;
import org.antlr.v4.runtime.Token;

/** The segno or coda at one tick, for all staves */
final class SharedSign {
  final JumpSign sign;

  /** Where it is written first */
  final Token start;

  /** How many times it is written */
  int count = 1;

  /** Whether grace notes come after it, in any staff */
  boolean isBeforeGrace = false;

  SharedSign(JumpSign sign, Token start) {
    this.sign = sign;
    this.start = start;
  }
}
