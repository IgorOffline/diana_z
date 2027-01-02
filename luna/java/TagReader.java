package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.Marking.MarkGroup;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.TerminalNode;
import org.antlr.v4.runtime.tree.Trees;

/**
 * Reads music that is only for some of its readers, for ItemReader: \tag, and the \keepWithTag and
 * \removeWithTag that leave some of it out
 */
final class TagReader {

  private final ItemReader reader;

  TagReader(ItemReader reader) {
    this.reader = reader;
  }

  /** Stops at a \keepWithTag or \removeWithTag for a tag that no music in the file has */
  static void checkNames(LunaParser.FileContext file) {
    Set<String> known = new HashSet<String>();
    for (ParseTree tagged : Trees.findAllRuleNodes(file, LunaParser.RULE_tagged)) {
      known.addAll(names(((LunaParser.TaggedContext) tagged).tagNames()));
    }
    List<Token> lyricsFilters = new ArrayList<Token>();
    for (ParseTree each : Trees.findAllRuleNodes(file, LunaParser.RULE_syllable)) {
      LunaParser.SyllableContext syllable = (LunaParser.SyllableContext) each;
      if (!Tree.has(syllable.LYRICS_TAG())) {
        continue;
      }
      Token tag = syllable.LYRICS_TAG().getSymbol();
      if (LyricsTag.isFilter(tag)) {
        lyricsFilters.add(tag);
      } else {
        known.addAll(LyricsTag.names(tag));
      }
    }
    for (Token filter : lyricsFilters) {
      for (String name : LyricsTag.names(filter)) {
        checkName(name, filter, known);
      }
    }
    for (ParseTree each : Trees.findAllRuleNodes(file, LunaParser.RULE_filtered)) {
      LunaParser.FilteredContext filtered = (LunaParser.FilteredContext) each;
      if (Tree.has(filtered.tagNames().TAG_LIST())) {
        Token list = filtered.tagNames().TAG_LIST().getSymbol();
        for (String name : HashValue.names(list)) {
          checkName(name, list, known);
        }
      }
      for (TerminalNode name : filtered.tagNames().STRING()) {
        checkName(SymbolReader.words(name.getSymbol()), name.getSymbol(), known);
      }
    }
  }

  private static void checkName(String name, Token place, Set<String> known) {
    if (!known.contains(name)) {
      throw CompileError.at(
          place,
          "no music in this file has this tag: write \\tag \""
              + name
              + "\" in front of what it is for, as in \\tag \""
              + name
              + "\" c4");
    }
  }

  private static List<String> names(LunaParser.TagNamesContext ctx) {
    List<String> names = new ArrayList<String>();
    if (Tree.has(ctx.TAG_LIST())) {
      names.addAll(Arrays.asList(HashValue.names(ctx.TAG_LIST().getSymbol())));
    }
    for (TerminalNode name : ctx.STRING()) {
      names.add(SymbolReader.words(name.getSymbol()));
    }
    return names;
  }

  /** \keepWithTag "part" { ... } */
  List<Item> filtered(LunaParser.FilteredContext ctx) {
    boolean isKeeping = Tree.has(ctx.KEEP_TAG());
    reader.filters.add(new TagFilter(names(ctx.tagNames()), isKeeping, reader));
    List<Item> items = reader.items(ctx.body());
    reader.filters.remove(reader.filters.size() - 1);
    return items;
  }

  /**
   * \tag "part" c4 -> the c, or nothing when it is left out. Then it is still read, as a note after
   * it without a length still repeats its length
   */
  List<Item> tagged(LunaParser.TaggedContext ctx) {
    // In \tag "a" \tag "b" c4 the note has both
    List<String> names = names(ctx.tagNames());
    LunaParser.TaggedContext last = ctx;
    while (!Tree.has(last.MUSIC_LBRACE())
        && !last.event().isEmpty()
        && Tree.has(last.event(0).tagged())) {
      last = last.event(0).tagged();
      names.addAll(names(last.tagNames()));
    }
    if (Tree.has(last.mark())) {
      throw CompileError.at(
          last,
          "a \\tag is for whole notes, chords, rests and { }, not for a sign: write the note twice,"
              + " as in \\tag \"part\" c4\\p \\tag \"score\" c4");
    }
    boolean isLeftOut = false;
    boolean isBeforeRelative = false;
    boolean isBeforeRetrograde = false;
    for (TagFilter filter : reader.filters) {
      if (filter.leavesOut(names)) {
        isLeftOut = true;
        isBeforeRelative = isBeforeRelative || filter.isBeforeRelative(reader);
        isBeforeRetrograde = isBeforeRetrograde || filter.isBeforeRetrograde(reader);
      }
    }
    if (!isLeftOut) {
      return reader.items(last.event());
    }
    Optional<Integer> previous = reader.previous;
    Optional<List<Pitch>> lastChord = reader.lastChord;
    Optional<List<Pitch>> lastNotes = reader.lastNotes;
    MarkGroup lastChordMarks = reader.lastChordMarks;
    MarkGroup lastNotesMarks = reader.lastNotesMarks;
    Optional<LunaParser.LengthContext> tupletSpan = reader.tupletSpan;
    boolean isCompressed = reader.isCompressed;
    List<LunaParser.MarkContext> waiting = reader.emptyChord.copy();
    reader.items(last.event());
    reader.emptyChord.restore(waiting);
    reader.tupletSpan = tupletSpan;
    reader.isCompressed = isCompressed;
    if (isBeforeRelative) {
      reader.previous = previous;
    }
    if (isBeforeRetrograde) {
      reader.lastChord = lastChord;
      reader.lastNotes = lastNotes;
      reader.lastChordMarks = lastChordMarks;
      reader.lastNotesMarks = lastNotesMarks;
    }
    return new ArrayList<Item>();
  }
}
