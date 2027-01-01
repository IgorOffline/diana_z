package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/** The syllables of a verse in the order they are sung, with every \repeat unfold written out */
final class SyllableList {
  /** No music has more notes to sing */
  private static final int MOST = 20000;

  final List<LunaParser.SyllableContext> all = new ArrayList<LunaParser.SyllableContext>();

  /**
   * Those whose length cannot be that of the one before them: the first ones in \words and after
   * it, as the lengths in it are apart
   */
  private final Set<LunaParser.SyllableContext> apart = new HashSet<LunaParser.SyllableContext>();

  /** Whether the next syllable is one of them */
  private boolean isApart = false;

  SyllableList(List<LunaParser.SyllableContext> written) {
    for (LunaParser.SyllableContext syllable : written) {
      add(syllable);
    }
  }

  private void add(LunaParser.SyllableContext syllable) {
    if (Tree.has(syllable.LYRICS_REPEAT())) {
      Token repeat = syllable.LYRICS_REPEAT().getSymbol();
      String times = repeat.getText().replaceAll("[^0-9]", "");
      int count = times.length() > 5 ? Integer.MAX_VALUE : Integer.parseInt(times);
      if (count < 1) {
        throw CompileError.at(repeat, "a \\repeat unfold needs a count of 1 or more");
      }
      LunaParser.SyllableContext repeated = syllable.syllable(0);
      if (Tree.has(repeated.HYPHEN()) || Tree.has(repeated.EXTENDER())) {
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
    } else if (Tree.has(syllable.LYRICS_LBRACE())) {
      // VariableTable.java gives braces the text \words where they are those of a variable
      boolean isNamed = !syllable.LYRICS_LBRACE().getText().endsWith("{");
      isApart = isApart || isNamed;
      List<LunaParser.SyllableContext> inBraces = syllable.syllable();
      for (int i = 0; i < inBraces.size(); i++) {
        LunaParser.SyllableContext one = inBraces.get(i);
        if (i == 0 && (Tree.has(one.HYPHEN()) || Tree.has(one.EXTENDER()))) {
          throw notFirst(one);
        }
        add(one);
      }
      isApart = isApart || isNamed;
    } else {
      if (isApart && !hasNoLength(syllable)) {
        apart.add(syllable);
        isApart = false;
      }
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
    return Tree.has(syllable.LYRICS_SKIP()) || Tree.has(syllable.SYLLABLE_SKIP());
  }

  /** A \skip always has a length; it only counts where syllables have lengths too */
  static void checkSkip(LunaParser.SyllableContext syllable) {
    if (!Tree.has(syllable.SYLLABLE_SKIP())) {
      return;
    }
    if (!Tree.has(syllable.SYLLABLE_LENGTH())) {
      throw CompileError.at(syllable, "a \\skip needs a length, as in \\skip 1");
    }
    SymbolReader.ofSyllable(syllable.SYLLABLE_LENGTH().getSymbol());
  }

  static void refuseLength(LunaParser.SyllableContext syllable) {
    if (Tree.has(syllable.SYLLABLE_LENGTH()) && !Tree.has(syllable.SYLLABLE_SKIP())) {
      throw CompileError.at(
          syllable.SYLLABLE_LENGTH().getSymbol(),
          "a syllable is as long as its note, and has a length only in \\new Lyrics \\lyricmode {"
              + " la4 lo }; a number that is sung needs quotes, as in \"3\"");
    }
  }

  /** Refuses one without a length where it is not clear which one it would have */
  void checkLength(LunaParser.SyllableContext syllable) {
    if (apart.contains(syllable) && !Tree.has(syllable.SYLLABLE_LENGTH())) {
      throw CompileError.at(
          syllable,
          "the first syllable in the lyrics of a variable, and the first one after them, need a"
              + " length of their own, as in la4");
    }
  }

  /** Whether it says nothing about the lengths of others */
  private static boolean hasNoLength(LunaParser.SyllableContext syllable) {
    return Tree.has(syllable.HYPHEN())
        || Tree.has(syllable.EXTENDER())
        || Tree.has(syllable.verseNumber())
        || Tree.has(syllable.SYLLABLE_PLACE())
        || Tree.has(syllable.LYRICS_BAR_CHECK())
        || Tree.has(syllable.SYLLABLE_SKIP());
  }

  /** The 4. of la4., or the length before it, which the first one has not */
  static Length length(LunaParser.SyllableContext syllable, Optional<Length> before) {
    if (Tree.has(syllable.SYLLABLE_LENGTH())) {
      return SymbolReader.ofSyllable(syllable.SYLLABLE_LENGTH().getSymbol());
    }
    if (!before.isPresent()) {
      throw CompileError.at(syllable, "the first syllable needs a length, as in la4");
    }
    return before.get();
  }
}
