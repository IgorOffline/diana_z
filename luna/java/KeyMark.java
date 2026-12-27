package luna;

import luna.Music.Key;

/** A \key and where it is written */
final class KeyMark {
  /** After any \transpose around it */
  final Key key;

  final LunaParser.KeySignatureContext ctx;

  KeyMark(Key key, LunaParser.KeySignatureContext ctx) {
    this.key = key;
    this.ctx = ctx;
  }
}
