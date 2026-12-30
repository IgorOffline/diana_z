package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/** The syllables of a verse in the order they are sung, with every \repeat unfold written out */
final class SyllableList {
  /** No music has more notes to sing */
  private static final int MOST = 20000;

  final List<LunaParser.SyllableContext> all = new ArrayList<LunaParser.SyllableContext>();

  SyllableList(List<LunaParser.SyllableContext> written) {
    for (LunaParser.SyllableContext syllable : written) {
      add(syllable);
    }
  }

  private void add(LunaParser.SyllableContext syllable) {
    if (syllable.LYRICS_REPEAT() != null) {
      Token repeat = syllable.LYRICS_REPEAT().getSymbol();
      String times = repeat.getText().replaceAll("[^0-9]", "");
      int count = times.length() > 5 ? Integer.MAX_VALUE : Integer.parseInt(times);
      if (count < 1) {
        throw CompileError.at(repeat, "a \\repeat unfold needs a count of 1 or more");
      }
      LunaParser.SyllableContext repeated = syllable.syllable(0);
      if (repeated.HYPHEN() != null || repeated.EXTENDER() != null) {
        throw notFirst(repeated);
      }
      int before = all.size();
      for (int i = 0; i < count; i++) {
        add(repeated);
        if (all.size() == before) {
          // Empty braces are nothing, however often they come
          return;
        }
        if (all.size() > MOST) {
          throw CompileError.at(
              repeat, "these are too many syllables: at most " + MOST + ", with all repeats");
        }
      }
    } else if (syllable.LYRICS_LBRACE() != null) {
      List<LunaParser.SyllableContext> inBraces = syllable.syllable();
      for (int i = 0; i < inBraces.size(); i++) {
        LunaParser.SyllableContext one = inBraces.get(i);
        if (i == 0 && (one.HYPHEN() != null || one.EXTENDER() != null)) {
          throw notFirst(one);
        }
        add(one);
      }
    } else {
      all.add(syllable);
    }
  }

  private static CompileError notFirst(LunaParser.SyllableContext line) {
    return CompileError.at(
        line,
        "a "
            + line.getText()
            + " comes right after its syllable, in the same braces"
            + LyricsReader.EXAMPLE);
  }

  /** Whether it is a _ or a \skip, which has a place but no letters */
  static boolean isSkip(LunaParser.SyllableContext syllable) {
    return syllable.LYRICS_SKIP() != null || syllable.SYLLABLE_SKIP() != null;
  }

  /** A \skip always has a length; it only counts where syllables have lengths too */
  static void checkSkip(LunaParser.SyllableContext syllable) {
    if (syllable.SYLLABLE_SKIP() == null) {
      return;
    }
    if (syllable.SYLLABLE_LENGTH() == null) {
      throw CompileError.at(syllable, "a \\skip needs a length, as in \\skip 1");
    }
    SymbolReader.ofSyllable(syllable.SYLLABLE_LENGTH().getSymbol());
  }

  /** Refuses a length where the notes have them */
  static void refuseLength(LunaParser.SyllableContext syllable) {
    if (syllable.SYLLABLE_LENGTH() != null && syllable.SYLLABLE_SKIP() == null) {
      throw CompileError.at(
          syllable.SYLLABLE_LENGTH().getSymbol(),
          "a syllable is as long as its note, and has a length only in \\new Lyrics \\lyricmode {"
              + " la4 lo }; a number that is sung needs quotes, as in \"3\"");
    }
  }

  /** The 4. of la4., or the length before it, which is null for the first one */
  static Length length(LunaParser.SyllableContext syllable, Length before) {
    if (syllable.SYLLABLE_LENGTH() != null) {
      return SymbolReader.ofSyllable(syllable.SYLLABLE_LENGTH().getSymbol());
    }
    if (before == null) {
      throw CompileError.at(syllable, "the first syllable needs a length, as in la4");
    }
    return before;
  }
}
