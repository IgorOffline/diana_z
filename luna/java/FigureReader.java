package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.FigureLine.Figure;
import luna.FigureLine.FigureStack;
import luna.Marking.MarkGroup;
import luna.Music.Event;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.TerminalNode;
import org.antlr.v4.runtime.tree.Trees;

/** Reads the figured bass of a \figuremode { <6 4>4 <5+> } or \figures { } */
final class FigureReader {
  private static final String EXAMPLE = ", as in <6 4>4";

  /** The most digits that a figure has */
  private static final int MOST_DIGITS = 3;

  private final ItemReader reader;

  FigureReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * The figures one after another, which last as long as the music of the staves at most
   *
   * @param bars the bars of the staves, which the bar checks must agree with
   * @param staffTicks how long the staves are
   * @param repeats every \repeat volta or segno of the staves
   */
  List<FigureStack> stacks(
      LunaParser.FiguredBassContext ctx, BarCounter bars, int staffTicks, List<Volta> repeats) {
    checkEvents(ctx);
    reader.staff = Optional.empty();
    reader.tupletSpan = Optional.empty();
    reader.isInDrumMode = false;
    reader.forgetLast();
    List<Item> items = reader.items(ctx.event());
    checkRepeats(items, repeats);
    List<FigureStack> stacks = new ArrayList<FigureStack>();
    boolean hasLines = false;
    int position = bars.start;
    for (Item item : items) {
      if (item.barCheck.isPresent()) {
        BarCheck.checkBar(item.barCheck.get(), position, bars);
      }
      if (item.figures.isPresent() && !item.event.isPresent()) {
        hasLines = item.figures.get().start.getText().endsWith("On");
      }
      if (!item.event.isPresent()) {
        continue;
      }
      FigureStack stack = new FigureStack(item.event.get().length, hasLines);
      if (item.figures.isPresent()) {
        addFigures(item.figures.get(), stack);
      }
      stacks.add(stack);
      position += item.ticks();
      if (position - bars.start > staffTicks) {
        ParserRuleContext at = item.figures.isPresent() ? item.figures.get() : ctx;
        throw CompileError.at(at, "this figured bass lasts longer than the music of the staves");
      }
    }
    return stacks;
  }

  /** <6 4>4 as a skip of a quarter with its figures, or a \bassFigureExtendersOn */
  Item item(LunaParser.FigureEventContext ctx) {
    if (Tree.has(ctx.FIGURE_LINES())) {
      return Item.figures(ctx, Optional.<Event>empty());
    }
    Length length = reader.pitchReader.length(ctx.noteLength(), ctx, "<6>");
    return Item.figures(ctx, Optional.<Event>of(new Skip(length, new MarkGroup())));
  }

  private static void checkEvents(LunaParser.FiguredBassContext ctx) {
    for (ParseTree tree : Trees.findAllRuleNodes(ctx, LunaParser.RULE_sameNote)) {
      throw CompileError.at(
          (ParserRuleContext) tree, "figures are between < and >, as in <6>4 or <6 4>4");
    }
    for (ParseTree tree : Trees.findAllRuleNodes(ctx, LunaParser.RULE_repeat)) {
      LunaParser.RepeatContext repeat = (LunaParser.RepeatContext) tree;
      int kind = repeat.kind.getType();
      if (kind != LunaLexer.UNFOLD && kind != LunaLexer.VOLTA) {
        throw CompileError.at(
            repeat,
            "figured bass has no "
                + RepeatReader.name(repeat)
                + ": write its figures once, as they follow the repeats of the staves, or use"
                + " \\repeat unfold");
      }
    }
  }

  /** A \repeat volta would put its signs in the staves too, so they must have the same one */
  private static void checkRepeats(List<Item> items, List<Volta> repeats) {
    for (Volta volta : RepeatReader.voltas(items)) {
      boolean isInStaves = false;
      for (Volta other : repeats) {
        isInStaves |= !RepeatReader.isSegno(other.ctx) && volta.isSame(other);
      }
      if (!isInStaves) {
        throw CompileError.at(
            volta.ctx,
            "the staves have no \\repeat volta from here to the same place, with as many passes and"
                + " the same endings: write it there too, or these figures once without it");
      }
    }
  }

  private static void addFigures(LunaParser.FigureEventContext event, FigureStack stack) {
    if (event.figure().isEmpty()) {
      throw CompileError.at(
          event, "there are no figures between < and >: write s4 or r4 where nothing is");
    }
    Optional<Token> open = Optional.empty();
    for (LunaParser.FigureContext ctx : event.figure()) {
      Figure figure = figure(ctx);
      stack.figures.add(figure);
      List<TerminalNode> starts = ctx.FIGURE_LBRACKET();
      List<TerminalNode> ends = ctx.FIGURE_RBRACKET();
      if (starts.size() + (open.isPresent() ? 1 : 0) > 1) {
        throw CompileError.at(
            starts.get(0).getSymbol(), "a [ of figures cannot be inside another one");
      }
      if (!starts.isEmpty()) {
        open = Optional.of(starts.get(0).getSymbol());
        figure.startsBracket = true;
      }
      if (ends.size() > (open.isPresent() ? 1 : 0)) {
        throw CompileError.at(
            ends.get(ends.size() - 1).getSymbol(),
            "this ] has no [ before it: a bracket goes around figures, as in <[6 4]>4");
      }
      if (!ends.isEmpty()) {
        open = Optional.empty();
        figure.endsBracket = true;
      }
    }
    if (open.isPresent()) {
      throw CompileError.at(
          open.get(), "this [ needs a ] before the >: a bracket is around figures of one stack");
    }
  }

  private static Figure figure(LunaParser.FigureContext ctx) {
    Figure figure = new Figure();
    if (Tree.has(ctx.STRING())) {
      figure.words = Optional.of(SymbolReader.words(ctx.STRING().getSymbol()));
    } else if (Tree.has(ctx.NUMBER())) {
      Token number = ctx.NUMBER().getSymbol();
      if (number.getText().length() > MOST_DIGITS) {
        throw CompileError.at(
            number, "a figure is a small number: write a space between two of them" + EXAMPLE);
      }
      figure.number = Optional.of(Integer.valueOf(number.getText()));
    }
    Optional<Token> alteration = Optional.empty();
    for (LunaParser.FigureSignContext sign : ctx.figureSign()) {
      if (Tree.has(sign.FIGURE_ALTERATION())) {
        if (alteration.isPresent()) {
          throw CompileError.at(sign, "a figure has one accidental at most, as in 6+ or 6[+]");
        }
        alteration = Optional.of(sign.start);
      } else if (sign.start.getType() == LunaLexer.FIGURE_AGAIN) {
        figure.isWrittenAgain = true;
      } else {
        addSign(figure, sign);
      }
    }
    if (alteration.isPresent()) {
      addAlteration(figure, alteration.get());
    }
    checkSigns(figure, ctx);
    return figure;
  }

  private static void addSign(Figure figure, LunaParser.FigureSignContext ctx) {
    String sign = sign(ctx.start);
    if (figure.sign.isPresent() && !figure.sign.get().equals(sign)) {
      throw CompileError.at(
          ctx, "a figure has one of /, \\\\ and \\+ at most, as in 6\\\\ or 4\\+");
    }
    figure.sign = Optional.of(sign);
  }

  /** The diana_music FigureSign */
  private static String sign(Token token) {
    switch (token.getType()) {
      case LunaLexer.FIGURE_SLASH:
        return "Slash";
      case LunaLexer.FIGURE_BACKSLASH:
        return "Backslash";
      default:
        return "Plus";
    }
  }

  /** ++ is a double sharp, and a ! takes back what is before it, which leaves a natural */
  private static void addAlteration(Figure figure, Token token) {
    int steps = 0;
    for (char sign : token.getText().toCharArray()) {
      steps = steps(steps, sign);
    }
    if (steps < -2 || steps > 2) {
      throw CompileError.at(token, "a figure has two sharps or flats at most, as in 6++ or 6--");
    }
    figure.accidental = Optional.of(accidental(steps));
    figure.hasBracketedAccidental = token.getText().startsWith("[");
  }

  private static int steps(int before, char sign) {
    switch (sign) {
      case '+':
        return before + 1;
      case '-':
        return before - 1;
      case '!':
        return 0;
      default:
        return before;
    }
  }

  /** The diana_music Accidental */
  private static String accidental(int steps) {
    switch (steps) {
      case -2:
        return "DoubleFlat";
      case -1:
        return "Flat";
      case 1:
        return "Sharp";
      case 2:
        return "DoubleSharp";
      default:
        return "Natural";
    }
  }

  private static void checkSigns(Figure figure, ParserRuleContext ctx) {
    if (figure.words.isPresent() && (figure.sign.isPresent() || figure.accidental.isPresent())) {
      throw CompileError.at(ctx, "words among figures have no signs: only a number does, as in 6+");
    }
    if (!figure.number.isPresent() && figure.sign.isPresent()) {
      throw CompileError.at(
          ctx,
          "a _ is an empty row, which only has an accidental, as in <_+>4: write the other signs at"
              + " a number, as in 5/");
    }
  }
}
