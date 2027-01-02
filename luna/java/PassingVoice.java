package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * A voice that is only there for a part of the music of another one: the \new Voice { } of { c'2
 * \new Voice { d' } } or of { << { c'2 } \new Voice { d' } >> }
 */
final class PassingVoice {
  /** A part of its music, and when that starts, in ticks */
  static final class Part {
    final PassingVoice voice;
    final int start;
    final List<Item> items;

    Part(PassingVoice voice, int start, List<Item> items) {
      this.voice = voice;
      this.start = start;
      this.items = items;
    }

    int end() {
      return start + Item.ticks(items);
    }
  }

  /** All parts of one voice, which has the same name in all of them */
  static final class Line {
    final List<Part> parts = new ArrayList<Part>();

    int end() {
      return parts.get(parts.size() - 1).end();
    }

    boolean overlaps(Line other) {
      for (Part one : parts) {
        for (Part two : other.parts) {
          if (one.start < two.end() && two.start < one.end()) {
            return true;
          }
        }
      }
      return false;
    }
  }

  final ParserRuleContext written;

  /** Empty without a name */
  final Optional<Token> name;

  /** Whether the voice around it goes on at the same time, and is not silent */
  final boolean isBeside;

  final List<Item> items;

  PassingVoice(
      ParserRuleContext written, Optional<Token> name, boolean isBeside, List<Item> items) {
    this.written = written;
    this.name = name;
    this.isBeside = isBeside;
    this.items = items;
  }

  boolean hasName(Optional<Token> other) {
    return name.isPresent()
        && other.isPresent()
        && JoinedNotes.plain(name.get()).equals(JoinedNotes.plain(other.get()));
  }
}
