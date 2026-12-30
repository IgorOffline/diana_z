package diana;

import compiler.CompileError;
import compiler.RustName;
import compiler.Tree;
import diana.DianaFunction.Signature;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.TreeSet;
import org.antlr.v4.runtime.ParserRuleContext;

/**
 * The programs of a Diana file for DianaVisitor: whether its functions, hooks and slides go
 * together, the Rust of each program, slide and hook, and what each expect_fail runs
 */
final class DianaProgram {

  private final DianaVisitor visitor;

  DianaProgram(DianaVisitor visitor) {
    this.visitor = visitor;
  }

  /**
   * expect_fail "..."_str di ... do expect_fail: when the translator finds that very mistake in the
   * block, it is done; otherwise the mistake has to come up when the block runs, which cargo test
   * finds out
   *
   * @return the Rust of the test, or "" when there is nothing to run
   */
  String expectFail(DianaParser.ExpectFailContext ctx) {
    String expected = expectedMistake(ctx);
    DianaVisitor inside = new DianaVisitor(visitor);
    try {
      inside.visit(ctx.items());
    } catch (CompileError mistake) {
      if (mistake.text().equals(expected)) {
        return "";
      }
      throw mistake.withText("expected \"" + expected + "\", got \"" + mistake.text() + "\"");
    }
    for (DianaParser.FunctionContext program : ctx.items().function()) {
      if (program.header() instanceof DianaParser.GfxHeaderContext) {
        throw CompileError.at(
            program,
            "expect_fail does not open windows: here it only finds mistakes the translator sees");
      }
    }

    // One inside another is run by that one, as it can be meant to fail
    boolean isInside = ctx.getParent().getParent() instanceof DianaParser.ExpectFailContext;
    DianaVisitor test = new DianaVisitor(visitor);
    test.depth = visitor.depth;
    test.line("#[cfg(test)]");
    test.line("mod " + expectFailRust(ctx) + " {");
    test.depth++;
    test.line("use super::*;");
    test.blank();
    if (inside.out.length() > 0) {
      test.out.append(inside.out);
      test.blank();
    }
    if (!isInside) {
      test.line("#[test]");
    }
    test.line("pub fn expect_fail() {");
    test.depth++;
    test.line("diana_math::expect_fail(" + DianaLiteral.quote(expected) + ", || {");
    test.depth++;
    test.dianaProgram.runAll(ctx.items(), inside.expectFails);
    test.depth--;
    test.line("});");
    test.depth--;
    test.line("}");
    test.depth--;
    test.line("}");
    visitor.expectFails.add(ctx);
    return test.out.toString();
  }

  /** The mistake an expect_fail expects: what is between the first and the last quote */
  private static String expectedMistake(DianaParser.ExpectFailContext ctx) {
    String text = ctx.EXPECTED().getText();
    return text.substring(text.indexOf('"') + 1, text.length() - "\"_str".length());
  }

  /** expect_fail_on_line_3: no other expect_fail is on that line, so cargo test shows which one */
  private static String expectFailRust(DianaParser.ExpectFailContext ctx) {
    return "expect_fail_on_line_" + ctx.start.getLine();
  }

  /** Runs what is in an expect_fail from top to bottom; its programs calculate its shared vals */
  private void runAll(DianaParser.ItemsContext ctx, Set<ParserRuleContext> tests) {
    if (ctx.function().isEmpty()) {
      for (DianaParser.ValDeclContext val : ctx.valDecl()) {
        visitor.line("LazyLock::force(&" + DianaVisitor.sharedRust(val) + ");");
      }
    }
    for (ParserRuleContext item : ctx.getRuleContexts(ParserRuleContext.class)) {
      if (item instanceof DianaParser.FunctionContext) {
        visitor.line(RustName.of(DianaHeader.name((DianaParser.FunctionContext) item)) + "();");
      } else if (item instanceof DianaParser.ExpectFailContext && tests.contains(item)) {
        visitor.line(expectFailRust((DianaParser.ExpectFailContext) item) + "::expect_fail();");
      }
    }
  }

  /** Looks at which functions, hooks and slides there are, and whether they go together */
  void checkPrograms(DianaParser.ItemsContext ctx) {
    Map<String, Integer> defined = new HashMap<String, Integer>();
    for (Signature function : visitor.calculation.functions.above(ctx.start)) {
      defined.put(function.name, function.at.getLine());
    }
    // The first hook or slide, which needs a gfx_main to run in
    Optional<DianaParser.FunctionContext> firstHook = Optional.empty();
    boolean hasGfxMain = false;
    for (DianaParser.DefContext def : ctx.def()) {
      visitor.calculation.functions.define(def);
      checkFirst(defined, def, def.title.getText());
    }
    for (DianaParser.FunctionContext fn : ctx.function()) {
      DianaName.checkTitle(DianaHeader.title(fn.header()));
      String name = DianaHeader.name(fn);
      checkFirst(defined, fn, name);
      boolean isGfxName = name.startsWith("gfx_");
      if (fn.header() instanceof DianaParser.PlainHeaderContext && isGfxName) {
        if (!DianaBuiltin.HOOKS.containsKey(name)) {
          String known = String.join(" or ", new TreeSet<String>(DianaBuiltin.HOOKS.keySet()));
          throw CompileError.at(
              DianaHeader.title(fn.header()), "unknown gfx hook '" + name + "', expected " + known);
        }
        visitor.hooks.add(name);
        if (!firstHook.isPresent()) {
          firstHook = Optional.of(fn);
        }
      }
      if (fn.header() instanceof DianaParser.SlideHeaderContext) {
        if (isGfxName) {
          throw CompileError.at(
              DianaHeader.title(fn.header()), "names starting with gfx_ are kept for gfx");
        }
        visitor.slides.add(name);
        if (!firstHook.isPresent()) {
          firstHook = Optional.of(fn);
        }
      }
      if (fn.header() instanceof DianaParser.GfxHeaderContext) {
        hasGfxMain = true;
      }
    }
    if (firstHook.isPresent() && !hasGfxMain) {
      String name = DianaHeader.name(firstHook.get());
      String what = visitor.slides.contains(name) ? "gfx_slide '" + name + "'" : name;
      throw CompileError.at(firstHook.get(), what + " needs a gfx_main in the same file to run in");
    }
    if (visitor.hooks.contains("gfx_render") && !visitor.slides.isEmpty()) {
      throw CompileError.at(ctx, "a file draws with either gfx_render or gfx_slide, not both");
    }
  }

  private static void checkFirst(Map<String, Integer> defined, ParserRuleContext fn, String name) {
    if (defined.containsKey(name)) {
      throw CompileError.at(
          fn, "function '" + name + "' already defined on line " + defined.get(name));
    }
    defined.put(name, fn.start.getLine());
  }

  void hook(DianaParser.FunctionContext ctx) {
    String name = DianaHeader.name(ctx);
    DianaHeader.expectEnd(ctx, "function '" + name + "'", name);
    visitor.line("fn " + name + "(" + DianaBuiltin.HOOKS.get(name) + ") {");
    visitor.block(ctx.statement());
    visitor.line("}");
  }

  void program(DianaParser.FunctionContext ctx) {
    String name = DianaHeader.name(ctx);
    DianaHeader.expectEnd(ctx, "function '" + name + "'", name);
    visitor.line((visitor.module ? "pub fn " : "fn ") + RustName.of(name) + "() {");
    visitor.depth++;
    visitor.calculateShared(true, false);
    visitor.depth--;
    visitor.block(ctx.statement());
    visitor.depth++;
    visitor.calculateShared(false, true);
    visitor.depth--;
    visitor.line("}");
  }

  void slide(DianaParser.FunctionContext ctx) {
    String name = DianaHeader.name(ctx);
    DianaHeader.expectEnd(ctx, "gfx_slide '" + name + "'", name);
    visitor.line("fn " + RustName.of(name) + "(" + DianaBuiltin.PAINTER + ") {");
    visitor.block(ctx.statement());
    visitor.line("}");
  }

  /**
   * gfx_main as gfx di ... call gfx_close_after with ms: 1_250_u32 [with di ... do gfx_close_after]
   * do main -> fn gfx_main() -> Program { ...; Program { title: "gfx", slides, next_slide_after_ms,
   * close_after_ms: 1250u32, key_down, on_close } }
   */
  void gfxMain(DianaParser.FunctionContext ctx, String title) {
    DianaHeader.expectEnd(ctx, "gfx_main", "main");
    List<DianaParser.StatementContext> statements = ctx.statement();
    boolean isClosed =
        !statements.isEmpty()
            && Tree.has(statements.get(statements.size() - 1).call())
            && statements
                .get(statements.size() - 1)
                .call()
                .title
                .getText()
                .equals("gfx_close_after");
    if (!isClosed) {
      throw CompileError.at(
          statements.isEmpty() ? ctx.end : statements.get(statements.size() - 1).start,
          "gfx_main must end with call gfx_close_after with ms: ..._u32, which closes its window");
    }
    DianaParser.CallContext closeAfter = statements.get(statements.size() - 1).call();
    List<DianaParser.ArgContext> args = DianaBuiltin.checkArgs(closeAfter);
    DianaParser.ValueContext ms = args.get(0).value();
    Optional<DianaParser.ValueContext> nextSlideMs =
        visitor.slides.size() > 1
            ? Optional.of(DianaBuiltin.nextSlideAfter(ctx))
            : Optional.<DianaParser.ValueContext>empty();
    int own = statements.size() - (nextSlideMs.isPresent() ? 2 : 1);

    visitor.line(
        (visitor.module ? "pub fn " : "fn ") + "gfx_main() -> " + DianaBuiltin.SPI + "Program {");
    visitor.depth++;
    visitor.calculateShared(true, true);
    for (DianaParser.StatementContext statement : statements.subList(0, own)) {
      visitor.visit(statement);
    }
    visitor.calculation.requireType(ms, "ms", "u32");
    if (nextSlideMs.isPresent()) {
      visitor.calculation.requireType(nextSlideMs.get(), "ms", "u32");
    }
    List<String> shown = new ArrayList<String>();
    if (visitor.hooks.contains("gfx_render")) {
      shown.add("gfx_render");
    }
    for (String slide : visitor.slides) {
      shown.add(RustName.of(slide));
    }
    visitor.line(DianaBuiltin.SPI + "Program {");
    visitor.depth++;
    visitor.line("title: \"" + title + "\",");
    visitor.line("slides: &[" + String.join(", ", shown) + "],");
    visitor.line(
        "next_slide_after_ms: "
            + (nextSlideMs.isPresent() ? visitor.calculation.rust(nextSlideMs.get()) : "0u32")
            + ",");
    visitor.line("close_after_ms: " + visitor.calculation.rust(ms) + ",");
    visitor.line(
        "key_down: "
            + (visitor.hooks.contains("gfx_key_down") ? "Some(gfx_key_down)" : "None")
            + ",");
    if (Tree.has(closeAfter.DI())) {
      DianaBuiltin.expectCallEnd(closeAfter);
      visitor.line("on_close: Box::new(move || {");
      visitor.block(closeAfter.statement());
      visitor.line("}),");
    } else {
      visitor.line("on_close: Box::new(|| {}),");
    }
    visitor.depth--;
    visitor.line("}");
    visitor.depth--;
    visitor.line("}");
  }
}
