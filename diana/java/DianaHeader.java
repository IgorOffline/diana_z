package diana;

import compiler.CompileError;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** Finds the names of programs, hooks, slides and windows, and which of them something is in */
final class DianaHeader {
  /** The name in the first line of a program, hook, slide or window */
  static Token title(DianaParser.HeaderContext header) {
    if (header instanceof DianaParser.PlainHeaderContext) {
      return ((DianaParser.PlainHeaderContext) header).title;
    }
    if (header instanceof DianaParser.SlideHeaderContext) {
      return ((DianaParser.SlideHeaderContext) header).title;
    }
    if (header instanceof DianaParser.GfxHeaderContext) {
      return ((DianaParser.GfxHeaderContext) header).title;
    }
    throw CompileError.at(header, "unknown header: " + header.getText());
  }

  /** `do <name>` must repeat the function's name; gfx_main is closed with `do main` */
  static void expectEnd(DianaParser.FunctionContext ctx, String what, String end) {
    if (!end.equals(ctx.end.getText())) {
      throw CompileError.at(
          ctx.end,
          what + " must be closed with 'do " + end + "', not 'do " + ctx.end.getText() + "'");
    }
  }

  /**
   * The name of a program, hook or slide, and gfx_main for a window; gfx_main is a keyword, so no
   * other function can have that name
   */
  static String name(DianaParser.FunctionContext fn) {
    if (fn.header() instanceof DianaParser.GfxHeaderContext) {
      return "gfx_main";
    }
    return title(fn.header()).getText();
  }

  /** Whether ctx sits, at any depth, in the body of the gfx hook with this name */
  static boolean insideHook(ParserRuleContext ctx, String hook) {
    DianaParser.FunctionContext fn = function(ctx);
    return fn != null
        && name(fn).equals(hook)
        && fn.header() instanceof DianaParser.PlainHeaderContext;
  }

  static boolean insideSlide(ParserRuleContext ctx) {
    DianaParser.FunctionContext fn = function(ctx);
    return fn != null && fn.header() instanceof DianaParser.SlideHeaderContext;
  }

  /** The program, hook or slide ctx sits in, at any depth; null in a def */
  private static DianaParser.FunctionContext function(ParserRuleContext ctx) {
    ParserRuleContext p = ctx;
    while (p != null && !(p instanceof DianaParser.FunctionContext)) {
      p = p.getParent();
    }
    return (DianaParser.FunctionContext) p;
  }
}
