package luna;

import luna.Music.JumpSign;
import org.antlr.v4.runtime.Token;

/** The segno or coda at one tick, for all staves */
final class SharedSign {
  final JumpSign sign;

  final Token start;

  int count = 1;

  boolean isBeforeGrace = false;

  SharedSign(JumpSign sign, Token start) {
    this.sign = sign;
    this.start = start;
  }
}
