package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import java.util.Optional;
import luna.Marking.TextPart;
import luna.Music.Event;
import luna.Sheet.ChordName;
import luna.Sheet.RaisedStep;
import org.antlr.v4.runtime.Token;

/**
 * How the names of all chords of a score are written, by an \override Score.ChordName.font-size =
 * #0 or a \set Score.majorSevenSymbol = "maj7" between its staves
 */
final class ChordLook {
  private static final String SIGN = "Score.ChordName";
  private static final String SIZE = "font-size";
  private static final String FAMILY = "font-family";

  /** The font-size of names without one of their own, in hundredths */
  private static final long USUAL_SIZE = 150;

  private static final double MOST_SIZE = 20;

  private long size = 0;

  /** What is written in place of a triangle, if anything */
  private Optional<String> majorSeventh = Optional.empty();

  static boolean has(String sign, String property) {
    return sign.equals(SIGN) && (property.equals(SIZE) || property.equals(FAMILY));
  }

  static CompileError misplaced(Token change) {
    return CompileError.at(
        change,
        "this is for the names of all chords: write it between the staves, as in score s << \\new"
            + " ChordNames \\chordmode { c1 } \\new Staff { c'1 } \\override"
            + " Score.ChordName.font-size = #0 >>");
  }

  void add(LunaParser.ChordLookContext ctx) {
    if (!Tree.has(ctx.CHORD_LOOK())) {
      addMajorSeventh(ctx);
      return;
    }
    Token change = ctx.start;
    if (!DirectionRule.name(change).equals("\\override")) {
      throw CompileError.at(
          change, "the names of chords look the same from start to end: write only an \\override");
    }
    String value = DirectionRule.value(change);
    if (SignLook.name(change).endsWith(FAMILY)) {
      if (!value.matches("#'(serif|roman)")) {
        throw CompileError.at(
            change,
            "the names of chords are in letters such as those of other words, which is #'serif:"
                + " leave this out");
      }
      return;
    }
    if (!SignLook.isNumberUpTo(value, MOST_SIZE)) {
      throw CompileError.at(
          change,
          "the font-size of chord names is 1.5 as usual, and six steps more make them twice as"
              + " large, as in \\override Score.ChordName.font-size = #0: write a number from -20"
              + " to 20");
    }
    size = SignLook.hundredths(change) - USUAL_SIZE;
  }

  private void addMajorSeventh(LunaParser.ChordLookContext ctx) {
    if (!ctx.start.getText().contains("Score")) {
      throw misplaced(ctx.start);
    }
    if (Tree.has(ctx.STRING())) {
      majorSeventh = Optional.of(SymbolReader.words(ctx.STRING().getSymbol()));
      return;
    }
    List<TextPart> parts = MarkupReader.parts(ctx.markup(), new TextStyle());
    TextPart first = parts.get(0);
    boolean isStyled = first.isBold || first.isItalic || first.isDynamic || first.isFinger;
    boolean isPlain = first.isWords() && first.size == 0 && !first.color.isPresent() && !isStyled;
    if (parts.size() > 1 || !isPlain) {
      throw CompileError.at(
          ctx.markup(),
          "only plain words are supported for a major seventh, as in \\set Score.majorSevenSymbol ="
              + " \"maj7\"");
    }
    majorSeventh = Optional.of(first.words);
  }

  void addTo(List<Event> chords) {
    for (Event chord : chords) {
      if (chord.marks.chordName.isPresent()) {
        addTo(chord.marks.chordName.get());
      }
    }
  }

  private void addTo(ChordName name) {
    name.size = size;
    for (int i = 0; i < name.raised.size(); i++) {
      String sign = name.raised.get(i).sign.orElse("");
      if (majorSeventh.isPresent() && sign.equals("MajorSeventh")) {
        name.raised.set(i, RaisedStep.words(majorSeventh.get()));
      }
    }
  }
}
