package diana;

import compiler.CompileError;
import compiler.RustNames;
import diana.DianaFunctions.Named;
import diana.DianaFunctions.Signature;
import diana.DianaOperations.Typed;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** Emits Rust source from a Diana parse tree */
public class DianaVisitor extends DianaParserBaseVisitor<Void> {

  private static final String INDENT = "    ";

  /** The crate the gfx interface comes from */
  private static final String SPI = "diana_ui_spi::";

  /** Built-in functions and their named arguments, in the order they must be given */
  private static final Map<String, List<String>> BUILTINS =
      Map.ofEntries(
          Map.entry("print_line", List.of("s")),
          Map.entry("gfx_close_after", List.of("ms")),
          Map.entry("gfx_next_slide_after", List.of("ms")),
          Map.entry("gfx_draw_rectangle", List.of("x", "y", "w", "h", "color")),
          Map.entry("gfx_draw_rectangle_lines", List.of("x", "y", "w", "h", "thickness", "color")),
          Map.entry("gfx_draw_circle", List.of("x", "y", "r", "color")),
          Map.entry("gfx_draw_circle_lines", List.of("x", "y", "r", "thickness", "color")),
          Map.entry("gfx_draw_ellipse", List.of("x", "y", "rx", "ry", "rotation", "color")),
          Map.entry("gfx_draw_triangle", List.of("x1", "y1", "x2", "y2", "x3", "y3", "color")),
          Map.entry("gfx_draw_line", List.of("x1", "y1", "x2", "y2", "thickness", "color")));

  /** Each gfx_draw_<shape> and the Painter method it calls */
  private static final Map<String, String> DRAWS =
      Map.of(
          "gfx_draw_rectangle", "rectangle",
          "gfx_draw_rectangle_lines", "rectangle_lines",
          "gfx_draw_circle", "circle",
          "gfx_draw_circle_lines", "circle_lines",
          "gfx_draw_ellipse", "ellipse",
          "gfx_draw_triangle", "triangle",
          "gfx_draw_line", "line");

  /** What a function that draws gets to draw with */
  private static final String PAINTER = "gfx_painter: &mut dyn " + SPI + "Painter";

  /** The functions a gfx_main runs while its window is open, and the parameter each one gets */
  private static final Map<String, String> HOOKS =
      Map.of("gfx_render", PAINTER, "gfx_key_down", "gfx_keyboard: &dyn " + SPI + "Keyboard");

  /** key_w -> W, key_0 -> Digit0, key_space -> Space, key_up -> Up, ... */
  private static final Map<String, String> KEYS = keys();

  /** --module: functions become `pub fn`, so diana can call them */
  private final boolean module;

  private final StringBuilder out = new StringBuilder();

  private int depth = 0;

  /**
   * @param name with the ? of what may be missing
   * @param type one of DianaTypes: str, i32, ara_i32, i32?, ...
   * @param rust how the Rust reads it
   * @param isVar so it can be set again
   */
  private record Val(String name, String type, String rust, boolean isVar) {

    /** The Rust copies a number by itself; a str or an array stays, and a clone goes on */
    String given() {
      return DianaTypes.isCopy(type) ? rust : rust.replaceFirst("^\\*", "") + ".clone()";
    }
  }

  /** Every val and var that can be read here, by its name without a ? */
  private final Map<String, Val> vals = new HashMap<>();

  /** The vals outside of any function so far, which all that is below them can read */
  private final Map<String, Val> shared = new HashMap<>();

  /** The names of all the shared vals in the file, without a ? */
  private final Set<String> sharedNames = new HashSet<>();

  private final DianaFunctions functions;

  /** The def, program or shared val that is being translated */
  private ParserRuleContext current;

  /** The gfx hooks this file defines, which its gfx_main runs */
  private final Set<String> hooks = new HashSet<>();

  /** The gfx slides this file defines, in the order its gfx_main shows them */
  private final List<String> slides = new ArrayList<>();

  /** Each expect_fail that has something to run */
  private final Set<ParserRuleContext> expectFails = new HashSet<>();

  public DianaVisitor() {
    this(false);
  }

  public DianaVisitor(boolean module) {
    this.module = module;
    this.functions = new DianaFunctions();
  }

  /** For an expect_fail, which can use what is above it in the file it is in */
  private DianaVisitor(DianaVisitor around) {
    module = false;
    functions = new DianaFunctions(around.functions);
    shared.putAll(around.shared);
    sharedNames.addAll(around.sharedNames);
    depth = around.depth + 1;
  }

  @Override
  public Void visitItems(DianaParser.ItemsContext ctx) {
    checkPrograms(ctx);
    ctx.valDecl()
        .forEach(v -> v.names().name().forEach(n -> sharedNames.add(DianaTypes.base(n.getText()))));

    if (!ctx.valDecl().isEmpty()) {
      line("use std::sync::LazyLock;");
      blank();
    }
    ParserRuleContext before = null;
    for (var item : ctx.getRuleContexts(ParserRuleContext.class)) {
      String expected =
          item instanceof DianaParser.ExpectFailContext fail ? expectFail(fail) : null;
      if (expected != null && expected.isEmpty()) {
        continue;
      }
      boolean twoVals =
          before instanceof DianaParser.ValDeclContext
              && item instanceof DianaParser.ValDeclContext;
      if (before != null && !twoVals) {
        blank();
      }
      before = item;
      current = item;
      vals.clear();
      vals.putAll(shared);
      if (item instanceof DianaParser.ValDeclContext val) {
        sharedVal(val);
      } else if (expected != null) {
        out.append(expected);
      } else {
        visit(item);
      }
    }
    functions.checkOrder(ctx);
    return null;
  }

  /**
   * expect_fail "..."_str di ... do expect_fail: when the translator finds that very mistake in the
   * block, it is done; otherwise the mistake has to come up when the block runs, which cargo test
   * finds out
   *
   * @return the Rust of the test, or "" when there is nothing to run
   */
  private String expectFail(DianaParser.ExpectFailContext ctx) {
    String expected = expectedMistake(ctx);
    var inside = new DianaVisitor(this);
    try {
      inside.visit(ctx.items());
    } catch (CompileError mistake) {
      if (mistake.text().equals(expected)) {
        return "";
      }
      throw mistake.withText("expected \"" + expected + "\", got \"" + mistake.text() + "\"");
    }
    for (var program : ctx.items().function()) {
      if (program.header() instanceof DianaParser.GfxHeaderContext) {
        throw CompileError.at(
            program,
            "expect_fail does not open windows: here it only finds mistakes the translator sees");
      }
    }

    // One inside another is run by that one, as it can be meant to fail
    boolean isInside = ctx.getParent().getParent() instanceof DianaParser.ExpectFailContext;
    var test = new DianaVisitor(this);
    test.depth = depth;
    test.line("#[cfg(test)]");
    test.line("mod " + expectFailRust(ctx) + " {");
    test.depth++;
    test.line("use super::*;");
    test.blank();
    if (!inside.out.isEmpty()) {
      test.out.append(inside.out);
      test.blank();
    }
    if (!isInside) {
      test.line("#[test]");
    }
    test.line("pub fn expect_fail() {");
    test.depth++;
    test.line("diana_math::expect_fail(" + DianaLiterals.quote(expected) + ", || {");
    test.depth++;
    test.runAll(ctx.items(), inside.expectFails);
    test.depth--;
    test.line("});");
    test.depth--;
    test.line("}");
    test.depth--;
    test.line("}");
    expectFails.add(ctx);
    return test.out.toString();
  }

  /** What is between the first and the last quote */
  private static String expectedMistake(DianaParser.ExpectFailContext ctx) {
    String text = ctx.EXPECTED().getText();
    return text.substring(text.indexOf('"') + 1, text.length() - "\"_str".length());
  }

  /** Two are never on one line, so cargo test shows which one it is */
  private static String expectFailRust(DianaParser.ExpectFailContext ctx) {
    return "expect_fail_on_line_" + ctx.start.getLine();
  }

  /** Runs what is in an expect_fail from top to bottom; its programs calculate its shared vals */
  private void runAll(DianaParser.ItemsContext ctx, Set<ParserRuleContext> tests) {
    if (ctx.function().isEmpty()) {
      ctx.valDecl().forEach(val -> line("LazyLock::force(&" + sharedRust(val) + ");"));
    }
    for (var item : ctx.getRuleContexts(ParserRuleContext.class)) {
      if (item instanceof DianaParser.FunctionContext program) {
        line(RustNames.of(name(program)) + "();");
      } else if (item instanceof DianaParser.ExpectFailContext fail && tests.contains(fail)) {
        line(expectFailRust(fail) + "::expect_fail();");
      }
    }
  }

  /** Looks at which functions, hooks and slides there are, and whether they go together */
  private void checkPrograms(DianaParser.ItemsContext ctx) {
    Map<String, Integer> defined = new HashMap<>();
    functions.above(ctx.start).forEach(f -> defined.put(f.name(), f.at().getLine()));
    DianaParser.FunctionContext firstHook = null; // or slide
    boolean hasGfxMain = false;
    for (var def : ctx.def()) {
      functions.define(def);
      checkFirst(defined, def, def.title.getText());
    }
    for (var fn : ctx.function()) {
      checkTitle(fn.header());
      String name = name(fn);
      checkFirst(defined, fn, name);
      if (fn.header() instanceof DianaParser.PlainHeaderContext h && name.startsWith("gfx_")) {
        if (!HOOKS.containsKey(name)) {
          throw CompileError.at(
              h.title,
              "unknown gfx hook '"
                  + name
                  + "', expected "
                  + String.join(" or ", HOOKS.keySet().stream().sorted().toList()));
        }
        hooks.add(name);
        firstHook = firstHook == null ? fn : firstHook;
      }
      if (fn.header() instanceof DianaParser.SlideHeaderContext h) {
        if (name.startsWith("gfx_")) {
          throw CompileError.at(h.title, "names starting with gfx_ are kept for gfx");
        }
        slides.add(name);
        firstHook = firstHook == null ? fn : firstHook;
      }
      hasGfxMain |= fn.header() instanceof DianaParser.GfxHeaderContext;
    }
    if (firstHook != null && !hasGfxMain) {
      String name = name(firstHook);
      String what = slides.contains(name) ? "gfx_slide '" + name + "'" : name;
      throw CompileError.at(firstHook, what + " needs a gfx_main in the same file to run in");
    }
    if (hooks.contains("gfx_render") && !slides.isEmpty()) {
      throw CompileError.at(ctx, "a file draws with either gfx_render or gfx_slide, not both");
    }
  }

  private static void checkTitle(DianaParser.HeaderContext header) {
    DianaNames.checkTitle(
        switch (header) {
          case DianaParser.PlainHeaderContext h -> h.title;
          case DianaParser.SlideHeaderContext h -> h.title;
          case DianaParser.GfxHeaderContext h -> h.title;
          default -> throw CompileError.at(header, "unknown header: " + header.getText());
        });
  }

  private static void checkFirst(Map<String, Integer> defined, ParserRuleContext fn, String name) {
    Integer first = defined.putIfAbsent(name, fn.start.getLine());
    if (first != null) {
      throw CompileError.at(fn, "function '" + name + "' already defined on line " + first);
    }
  }

  /**
   * val row to math_mul tile_i32 8_i32, outside of any function -> static ROW: LazyLock<i32> =
   * LazyLock::new(|| diana_math::mul(*TILE, &[8i32])); more than one val is one static, named after
   * the first
   */
  private void sharedVal(DianaParser.ValDeclContext ctx) {
    if (ctx.VAR() != null) {
      throw CompileError.at(
          ctx, "a var is only allowed in a function, what a file shares is a val");
    }
    List<String> names = newNames(ctx.names());
    Answer answer = answer(ctx.calculation(), ctx.names());
    String rust = sharedRust(ctx);
    String type = DianaTypes.rust(answer.types);
    line("static " + rust + ": LazyLock<" + type + "> = LazyLock::new(|| " + answer.rust + ");");
    for (int i = 0; i < names.size(); i++) {
      String read = names.size() == 1 ? "*" + rust : rust + "." + i;
      String name = names.get(i);
      shared.put(DianaTypes.base(name), new Val(name, answer.types.get(i), read, false));
    }
  }

  private static String sharedRust(DianaParser.ValDeclContext ctx) {
    return DianaTypes.base(ctx.names().name(0).getText()).toUpperCase(Locale.ROOT);
  }

  /**
   * The Rust would only calculate a shared val once it is read; a program does it as the file says,
   * so a mistake is never missed: those above it first and those below it last
   */
  private void calculateShared(boolean above, boolean below) {
    for (var val : ((DianaParser.ItemsContext) current.getParent()).valDecl()) {
      boolean isAbove = val.start.getTokenIndex() < current.start.getTokenIndex();
      boolean isCalculated =
          val.calculation().value() == null
              || val.calculation().fallback() != null
              || !val.calculation().operation().isEmpty();
      if (isCalculated) {
        if (isAbove ? above : below) {
          line("LazyLock::force(&" + sharedRust(val) + ");");
        }
      }
    }
  }

  /**
   * def double_fn: number_i32 ret doubled_i32 di ... do def -> fn double_fn(number: i32) -> i32 {
   * ... }
   */
  @Override
  public Void visitDef(DianaParser.DefContext ctx) {
    Signature function = functions.get(ctx.title.getText());
    List<String> params = new ArrayList<>();
    for (Named param : function.params()) {
      checkFree(param.at(), param.name());
      params.add(put(param.name(), param.type(), false) + ": " + DianaTypes.rust(param.type()));
    }
    List<String> rets = function.rets().stream().map(Named::type).toList();
    line(
        "fn "
            + function.name()
            + "("
            + String.join(", ", params)
            + ")"
            + (rets.isEmpty() ? "" : " -> " + DianaTypes.rust(rets))
            + " {");
    block(ctx.statement());
    if (!rets.isEmpty() && !DianaFunctions.alwaysReturns(ctx.statement())) {
      throw CompileError.at(
          ctx.end,
          function.name()
              + " can get here without a ret, and it gives back "
              + DianaFunctions.count(function.rets(), "nothing"));
    }
    line("}");
    return null;
  }

  /** ret quotient, remainder: last -> return (quotient, last); */
  @Override
  public Void visitRetStmt(DianaParser.RetStmtContext ctx) {
    line(ret(ctx) + ";");
    return null;
  }

  private String ret(DianaParser.RetStmtContext ctx) {
    if (!(current instanceof DianaParser.DefContext def)) {
      throw CompileError.at(ctx, "ret is only allowed in a def");
    }
    List<String> values = new ArrayList<>();
    for (Named ret : DianaFunctions.returned(functions.get(def.title.getText()), ctx)) {
      Val val = find(ret.name(), ret.at(), "val");
      if (!DianaTypes.fits(val.type, ret.type())) {
        throw CompileError.at(
            ret.at(),
            "'" + ret.name() + "' is " + val.type + ", and ret needs " + ret.type() + " here");
      }
      values.add(DianaTypes.as(ret.type(), val.type, val.given()));
    }
    return values.isEmpty() ? "return" : "return " + tuple(values);
  }

  /**
   * assert sum is 5_i32 -> diana_math::assert_is("sum", &sum, &5i32); an array is compared with all
   * the values it should have, and what may be missing with its value or with no_i32
   */
  @Override
  public Void visitAssertStmt(DianaParser.AssertStmtContext ctx) {
    String name = ctx.name().getText();
    DianaTypes.Read read = DianaTypes.read(name);
    if (read != null && !vals.containsKey(DianaTypes.base(name))) {
      Val meant = vals.get(DianaTypes.base(read.name()));
      if (meant != null) {
        throw CompileError.at(ctx.name(), "assert leaves the type out: assert " + meant.name);
      }
    }
    Val val = find(name, ctx.name().start, "val");
    String inner = DianaTypes.inner(val.type);
    if (inner.endsWith("hex")) {
      throw CompileError.at(ctx.name(), "a color cannot be compared, it is only for gfx_draw_*");
    }
    List<Typed> values = ctx.value().stream().map(this::typed).toList();
    boolean isMissing =
        DianaTypes.isOptional(val.type)
            && values.size() == 1
            && DianaTypes.missing(ctx.value(0).getText()) != null;
    boolean isAra = DianaTypes.isAra(inner) && !isMissing;
    if (!isAra && values.size() > 1) {
      throw CompileError.at(
          values.get(1).at(),
          "'" + name + "' is one " + inner + ", got " + values.size() + " values");
    }
    String wanted = isMissing ? val.type : isAra ? DianaTypes.element(inner) : inner;
    for (Typed value : values) {
      if (!value.type().equals(wanted)) {
        throw CompileError.at(
            value.at(),
            "'"
                + name
                + "' is "
                + val.type
                + ", so assert needs "
                + (isAra ? "values of type " : "")
                + wanted
                + ", got "
                + value.type());
      }
    }
    String rust = values.stream().map(Typed::rust).collect(Collectors.joining(", "));
    rust = isAra ? "vec![" + rust + "]" : rust;
    if (!isMissing) {
      rust = DianaTypes.as(val.type, inner, rust);
    }
    line("diana_math::assert_is(\"" + name + "\", &" + val.rust + ", &" + rust + ");");
    return null;
  }

  /** check_even_fn: 4_u32, on its own -> check_even_fn(4u32); */
  @Override
  public Void visitFnCall(DianaParser.FnCallContext ctx) {
    Signature function = functions.called(ctx, current);
    if (!function.rets().isEmpty()) {
      throw CompileError.at(
          ctx,
          function.name()
              + " gives back "
              + DianaFunctions.count(function.rets(), "nothing")
              + ", which needs a val, like val "
              + function.rets().stream().map(Named::name).collect(Collectors.joining(", "))
              + " to "
              + function.name()
              + ":");
    }
    line(callRust(function, ctx) + ";");
    return null;
  }

  private String callRust(Signature function, DianaParser.FnCallContext ctx) {
    List<DianaParser.ValueContext> args = DianaFunctions.arguments(function, ctx);
    List<String> values = new ArrayList<>();
    for (int i = 0; i < args.size(); i++) {
      Named param = function.params().get(i);
      Typed arg = typed(args.get(i));
      if (!DianaTypes.fits(arg.type(), param.type())) {
        requireType(args.get(i), param.name(), param.type());
      }
      values.add(DianaTypes.as(param.type(), arg.type(), arg.rust()));
    }
    return function.name() + "(" + String.join(", ", values) + ")";
  }

  private static String tuple(List<String> parts) {
    return parts.size() == 1 ? parts.get(0) : "(" + String.join(", ", parts) + ")";
  }

  /**
   * `name di ... do name` -> fn name() { ... }; a gfx hook or slide gets what it works with: fn
   * gfx_render(gfx_painter: &mut dyn Painter), fn gfx_key_down(gfx_keyboard: &dyn Keyboard)
   */
  @Override
  public Void visitFunction(DianaParser.FunctionContext ctx) {
    switch (ctx.header()) {
      case DianaParser.PlainHeaderContext h -> {
        String name = h.title.getText();
        expectEnd(ctx, "function '" + name + "'", name);
        if (HOOKS.containsKey(name)) {
          line("fn " + name + "(" + HOOKS.get(name) + ") {");
        } else {
          line((module ? "pub fn " : "fn ") + RustNames.of(name) + "() {");
          depth++;
          calculateShared(true, false);
          depth--;
        }
        block(ctx.statement());
        if (!HOOKS.containsKey(name)) {
          depth++;
          calculateShared(false, true);
          depth--;
        }
        line("}");
      }
      case DianaParser.SlideHeaderContext h -> {
        String title = h.title.getText();
        expectEnd(ctx, "gfx_slide '" + title + "'", title);
        line("fn " + RustNames.of(title) + "(" + PAINTER + ") {");
        block(ctx.statement());
        line("}");
      }
      case DianaParser.GfxHeaderContext h -> gfxMain(ctx, h.title.getText());
      default -> throw CompileError.at(ctx, "unknown header: " + ctx.header().getText());
    }
    return null;
  }

  /**
   * gfx_main as gfx di ... call gfx_close_after with ms: 1_250_u32 [with di ... do gfx_close_after]
   * do main -> fn gfx_main() -> Program { ...; Program { title: "gfx", slides, next_slide_after_ms,
   * close_after_ms: 1250u32, key_down, on_close } }
   *
   * <p>The window draws with gfx_render, or shows each gfx_slide in turn, and runs gfx_key_down
   * every frame, when the file has them; once the last slide has been there for ms, the
   * gfx_close_after block runs and the window closes
   */
  private void gfxMain(DianaParser.FunctionContext ctx, String title) {
    expectEnd(ctx, "gfx_main", "main");
    List<DianaParser.StatementContext> statements = ctx.statement();
    DianaParser.CallContext closeAfter =
        statements.isEmpty() ? null : statements.get(statements.size() - 1).call();
    if (closeAfter == null || !closeAfter.title.getText().equals("gfx_close_after")) {
      throw CompileError.at(
          statements.isEmpty() ? ctx.end : statements.get(statements.size() - 1).start,
          "gfx_main must end with call gfx_close_after with ms: ..._u32, which closes its window");
    }
    List<DianaParser.ArgContext> args = checkArgs(closeAfter);
    DianaParser.ValueContext ms = args.get(0).value();
    DianaParser.ValueContext nextSlideMs = slides.size() > 1 ? nextSlideAfter(ctx) : null;
    int own = statements.size() - (nextSlideMs == null ? 1 : 2);

    line((module ? "pub fn " : "fn ") + "gfx_main() -> " + SPI + "Program {");
    depth++;
    calculateShared(true, true);
    statements.subList(0, own).forEach(this::visit);
    requireType(ms, "ms", "u32");
    if (nextSlideMs != null) {
      requireType(nextSlideMs, "ms", "u32");
    }
    String shown =
        hooks.contains("gfx_render")
            ? "gfx_render"
            : slides.stream().map(RustNames::of).collect(Collectors.joining(", "));
    line(SPI + "Program {");
    depth++;
    line("title: \"" + title + "\",");
    line("slides: &[" + shown + "],");
    line("next_slide_after_ms: " + (nextSlideMs == null ? "0u32" : rust(nextSlideMs)) + ",");
    line("close_after_ms: " + rust(ms) + ",");
    line("key_down: " + (hooks.contains("gfx_key_down") ? "Some(gfx_key_down)" : "None") + ",");
    if (closeAfter.DI() != null) {
      expectCallEnd(closeAfter);
      line("on_close: Box::new(move || {");
      block(closeAfter.statement());
      line("}),");
    } else {
      line("on_close: Box::new(|| {}),");
    }
    depth--;
    line("}");
    depth--;
    line("}");
  }

  /** The ms of a slideshow's gfx_next_slide_after, the statement before gfx_close_after */
  private static DianaParser.ValueContext nextSlideAfter(DianaParser.FunctionContext gfxMain) {
    List<DianaParser.StatementContext> statements = gfxMain.statement();
    DianaParser.CallContext call =
        statements.size() < 2 ? null : statements.get(statements.size() - 2).call();
    if (call == null || !call.title.getText().equals("gfx_next_slide_after")) {
      throw CompileError.at(
          statements.get(statements.size() - 1),
          "with more than one gfx_slide, gfx_main needs"
              + " call gfx_next_slide_after with ms: ..._u32 right before gfx_close_after");
    }
    requireNoBlock(call);
    return checkArgs(call).get(0).value();
  }

  /**
   * call <function> [with name: value, ...]: checks the arguments against the function's
   * parameters, then emits the built-in
   */
  @Override
  public Void visitCall(DianaParser.CallContext ctx) {
    String name = ctx.title.getText();
    if (ctx.FN() != null) {
      throw CompileError.at(ctx, "a function of your own is called without call: " + name + ":");
    }
    // gfxMain handles the one in its place, so any gfx_close_after that gets here is misplaced
    if (name.equals("gfx_close_after")) {
      throw CompileError.at(ctx, "gfx_close_after must be the last statement of gfx_main");
    }
    if (name.equals("gfx_next_slide_after")) {
      throw CompileError.at(
          ctx,
          slides.size() > 1
              ? "gfx_next_slide_after must come right before gfx_close_after in gfx_main"
              : "gfx_next_slide_after needs more than one gfx_slide in the same file");
    }
    List<DianaParser.ArgContext> args = checkArgs(ctx);
    requireNoBlock(ctx);

    if (name.equals("print_line")) {
      printLine(args.get(0).value());
    } else if (DRAWS.containsKey(name)) {
      draw(ctx, args);
    } else {
      throw CompileError.at(ctx.title, "unknown function '" + name + "'");
    }
    return null;
  }

  private static void requireNoBlock(DianaParser.CallContext ctx) {
    if (ctx.DI() != null) {
      throw CompileError.at(
          ctx.DI().getSymbol(), "only gfx_close_after takes a 'with di ... do' block");
    }
  }

  /** The call's arguments, once they are checked against the built-in's parameters */
  private static List<DianaParser.ArgContext> checkArgs(DianaParser.CallContext ctx) {
    String name = ctx.title.getText();
    List<String> params = BUILTINS.get(name);
    if (params == null) {
      throw CompileError.at(ctx.title, "unknown function '" + name + "'");
    }
    List<DianaParser.ArgContext> args = ctx.args() == null ? List.of() : ctx.args().arg();
    for (int i = 0; i < Math.max(args.size(), params.size()); i++) {
      if (i >= args.size()) {
        throw CompileError.at(ctx, name + " is missing argument '" + params.get(i) + "'");
      }
      String given = args.get(i).title.getText();
      if (i >= params.size() || !given.equals(params.get(i))) {
        throw CompileError.at(
            args.get(i), name + " expects " + String.join(", ", params) + ", got '" + given + "'");
      }
    }
    return args;
  }

  /**
   * call gfx_draw_circle with x: 50_f32, y: 50_f32, r: 20_f32, color: "F38BA8"_hex ->
   * gfx_painter.circle(50.0f32, 50.0f32, 20.0f32, Color::from_hex(0xF38BA8)); every argument is an
   * f32 but the last, a hex
   */
  private void draw(DianaParser.CallContext ctx, List<DianaParser.ArgContext> args) {
    String name = ctx.title.getText();
    if (!insideHook(ctx, "gfx_render") && !insideSlide(ctx)) {
      throw CompileError.at(ctx, name + " is only allowed in gfx_render or a gfx_slide");
    }
    for (int i = 0; i < args.size(); i++) {
      requireType(
          args.get(i).value(), args.get(i).title.getText(), i < args.size() - 1 ? "f32" : "hex");
    }
    String values = args.stream().map(arg -> rust(arg.value())).collect(Collectors.joining(", "));
    line("gfx_painter." + DRAWS.get(name) + "(" + values + ");");
  }

  /** if less a_i32 b_i32 di ... do if else di ... do else -> if ... { ... } else { ... } */
  @Override
  public Void visitIfStmt(DianaParser.IfStmtContext ctx) {
    Val found =
        ctx.cond() instanceof DianaParser.QuestionCondContext q ? found(q.question()) : null;
    String condition =
        switch (ctx.cond()) {
          case DianaParser.KeyDownCondContext k -> keyDown(k);
          case DianaParser.QuestionCondContext q -> question("if", q.question());
          default ->
              throw CompileError.at(ctx.cond(), "unknown condition: " + ctx.cond().getText());
        };
    line("if " + condition + " {");
    block(ctx.statement(), found);
    if (ctx.elseBlock() != null) {
      line("} else {");
      block(ctx.elseBlock().statement());
    }
    line("}");
    return null;
  }

  /** gfx_key eq key_w -> gfx_keyboard.is_down(Key::W) */
  private static String keyDown(DianaParser.KeyDownCondContext ctx) {
    if (!insideHook(ctx, "gfx_key_down")) {
      throw CompileError.at(ctx, "gfx_key is only allowed in gfx_key_down");
    }
    String key = KEYS.get(ctx.key.getText());
    if (key == null) {
      throw CompileError.at(
          ctx.key,
          "unknown key '"
              + ctx.key.getText()
              + "', expected key_a to key_z, key_0 to key_9, key_space, key_enter,"
              + " key_escape, key_tab, key_up, key_down, key_left or key_right");
    }
    return "gfx_keyboard.is_down(" + SPI + "Key::" + key + ")";
  }

  /** while less count_i32 5_i32 di ... do while, asked again before every round */
  @Override
  public Void visitWhileStmt(DianaParser.WhileStmtContext ctx) {
    Val found = found(ctx.question());
    line("while " + question("while", ctx.question()) + " {");
    block(ctx.statement(), found);
    line("}");
    return null;
  }

  /**
   * for index from 0_u32 to 3_u32 di ... do for -> for index in 0u32..3u32 { ... }; the ends are
   * read once, and index is a val that is gone after the last round
   */
  @Override
  public Void visitForStmt(DianaParser.ForStmtContext ctx) {
    String name = newName(ctx.name());
    Typed from = typed(ctx.from);
    Typed to = typed(ctx.to);
    if (!DianaLiterals.isWhole(from.type())) {
      throw CompileError.at(from.at(), "for counts in whole numbers, not in " + from.type());
    }
    requireType(ctx.to, "to", from.type());
    DianaNames.checkKind(ctx.name().start, name, from.type());
    line("for " + RustNames.of(name) + " in " + from.rust() + ".." + to.rust() + " {");
    block(ctx.statement(), new Val(name, from.type(), RustNames.of(name), false));
    line("}");
    return null;
  }

  /**
   * What an if or a while asks, which has to be true or false: less a_i32 b_i32; so found_i32? to
   * number -> let Some(number) = found; no found_i32? -> found.is_none()
   */
  private String question(String asks, DianaParser.QuestionContext ctx) {
    Typed answer;
    switch (ctx) {
      case DianaParser.SoQuestionContext so -> {
        return "let Some(" + found(so).rust + ") = " + source(so.source()).rust();
      }
      case DianaParser.ValueQuestionContext value -> answer = typed(value.value());
      case DianaParser.OperationQuestionContext operation -> {
        DianaParser.OperationContext asked = operation.operation();
        if (asked.SO() != null) {
          throw CompileError.at(
              asked, "so needs a name for what is there, like so found_i32? to number");
        }
        if (asked.NO() != null) {
          if (asked.value().size() != 1) {
            throw CompileError.at(asked, "no needs one value, got " + asked.value().size());
          }
          return DianaOperations.checkOptional(typed(asked.value(0))).asked("is_none");
        }
        answer = operation(asked, null);
      }
      default -> throw CompileError.at(ctx, "unknown question: " + ctx.getText());
    }
    if (!answer.type().equals("bool")) {
      throw CompileError.at(
          ctx,
          asks + " needs true or false, and '" + ctx.start.getText() + "' is " + answer.type());
    }
    return answer.rust();
  }

  /** The val that so found_i32? to number has for its block, and null for any other question */
  private Val found(DianaParser.QuestionContext ctx) {
    if (!(ctx instanceof DianaParser.SoQuestionContext so)) {
      return null;
    }
    String type = DianaTypes.inner(DianaOperations.checkOptional(source(so.source())).type());
    String name = newName(so.name());
    DianaNames.checkKind(so.name().start, name, type);
    return new Val(name, type, RustNames.of(name), false);
  }

  private Typed source(DianaParser.SourceContext ctx) {
    if (ctx.value() != null) {
      return typed(ctx.value());
    }
    return ctx.fnCall() != null ? single(ctx.fnCall()) : operation(ctx.operation(), null);
  }

  /** A call of a function that gives back one value */
  private Typed single(DianaParser.FnCallContext ctx) {
    Signature function = functions.called(ctx, current);
    if (function.rets().size() != 1) {
      throw CompileError.at(
          ctx,
          function.name()
              + " gives back "
              + DianaFunctions.count(function.rets(), "nothing")
              + ", and one is needed here");
    }
    return Typed.answer(function.rets().get(0).type(), callRust(function, ctx), ctx.start);
  }

  /**
   * call print_line with s: "Hello, Ana!"_str -> println!("Hello, Ana!"); with s: number_i32 ->
   * println!("{}", number); anything but a color can be printed
   */
  private void printLine(DianaParser.ValueContext s) {
    Typed value = typed(s);
    if (value.type().equals("hex")) {
      throw CompileError.at(s, "a color cannot be printed, it is only for gfx_draw_*");
    }
    if (!DianaOperations.isPrintable(value.type())) {
      throw CompileError.at(
          s,
          "print_line prints a str, a number, or true or false, not "
              + value.type()
              + DianaOperations.hint(value.type()));
    }
    if (s instanceof DianaParser.StrValueContext) {
      String text = value.place().replace("{", "{{").replace("}", "}}");
      line("println!(" + (text.equals("\"\"") ? "" : text) + ");");
    } else {
      line("println!(\"{}\", " + value.place() + ");");
    }
  }

  /**
   * val x to 10_i32 -> let x = 10i32; var y to x_i32 -> let mut y = x; val a, b to swap_fn: ... ->
   * let (a, b) = swap_fn(...);
   */
  @Override
  public Void visitValDecl(DianaParser.ValDeclContext ctx) {
    List<String> names = newNames(ctx.names());
    Answer answer = answer(ctx.calculation(), ctx.names());
    boolean isVar = ctx.VAR() != null;
    List<String> lets = new ArrayList<>();
    for (int i = 0; i < names.size(); i++) {
      lets.add((isVar ? "mut " : "") + put(names.get(i), answer.types.get(i), isVar));
    }
    line("let " + tuple(lets) + " = " + answer.rust + ";");
    return null;
  }

  /** set count to math_add count_i32 1_i32 -> count = diana_math::add(count, &[1i32]); */
  @Override
  public Void visitSetStmt(DianaParser.SetStmtContext ctx) {
    Map<String, Val> set = new LinkedHashMap<>();
    for (var name : ctx.names().name()) {
      Val val = find(name.getText(), name.start, "var");
      if (!val.isVar) {
        throw CompileError.at(
            name,
            "'" + name.getText() + "' always stays the same: only what starts as a var can be set");
      }
      if (set.put(name.getText(), val) != null) {
        throw CompileError.at(name, "'" + name.getText() + "' is there twice");
      }
    }
    Answer answer = answer(ctx.calculation(), ctx.names());
    int i = 0;
    for (var entry : set.entrySet()) {
      String type = entry.getValue().type;
      String given = answer.types.get(i++);
      if (!given.equals(type)) {
        throw CompileError.at(
            ctx.calculation(),
            "'" + entry.getKey() + "' is " + type + ", so it cannot be set to " + given);
      }
    }
    line(tuple(set.values().stream().map(Val::rust).toList()) + " = " + answer.rust + ";");
    return null;
  }

  private List<String> newNames(DianaParser.NamesContext ctx) {
    List<String> names = new ArrayList<>();
    for (var name : ctx.name()) {
      String base = DianaTypes.base(newName(name));
      if (names.stream().anyMatch(other -> DianaTypes.base(other).equals(base))) {
        throw CompileError.at(name, "'" + name.getText() + "' is there twice");
      }
      names.add(name.getText());
    }
    return names;
  }

  /** A name for a val, var or the index of a for, once it is checked to be free */
  private String newName(DianaParser.NameContext name) {
    DianaNames.checkVal(name.start, name.getText());
    checkFree(name.start, name.getText());
    return name.getText();
  }

  private void checkFree(Token at, String name) {
    Val val = vals.get(DianaTypes.base(name));
    if (val != null) {
      String kind = val.isVar ? "var" : "val";
      throw CompileError.at(at, "there already is a " + kind + " '" + val.name + "'");
    }
  }

  /** The val with exactly this name, which is not read with its type here */
  private Val find(String name, Token at, String kind) {
    Val val = vals.get(DianaTypes.base(name));
    if (val == null || !val.name.equals(name)) {
      throw CompileError.at(
          at,
          "unknown "
              + kind
              + " '"
              + name
              + "'"
              + (val == null ? "" : ", there only is '" + val.name + "'"));
    }
    return val;
  }

  /** Notes a new val or var, and gives its name in the Rust */
  private String put(String name, String type, boolean isVar) {
    String rust = RustNames.of(DianaTypes.base(name));
    vals.put(DianaTypes.base(name), new Val(name, type, rust, isVar));
    return rust;
  }

  /** What a val or var gets, or more than one of them */
  private record Answer(List<String> types, String rust) {}

  private Answer answer(DianaParser.CalculationContext ctx, DianaParser.NamesContext names) {
    int wanted = names.name().size();
    if (ctx.fnCall() == null) {
      if (wanted > 1) {
        throw CompileError.at(names.name(1), "only a function can give more than one value");
      }
    } else {
      Signature function = functions.called(ctx.fnCall(), current);
      List<Named> rets = function.rets();
      if (rets.size() != wanted) {
        throw CompileError.at(
            ctx,
            function.name()
                + " gives back "
                + DianaFunctions.count(rets, "nothing")
                + ", and there "
                + (wanted == 1 ? "is 1 name" : "are " + wanted + " names")
                + " for that");
      }
      for (int i = 0; i < wanted; i++) {
        DianaNames.checkKind(names.name(i).start, names.name(i).getText(), rets.get(i).type());
      }
      if (wanted > 1) {
        if (!ctx.operation().isEmpty()) {
          throw CompileError.at(
              ctx.THEN(0).getSymbol(),
              "then goes on with one value, and " + function.name() + " gives back " + wanted);
        }
        return new Answer(
            rets.stream().map(Named::type).toList(), callRust(function, ctx.fnCall()));
      }
    }
    Typed value = calculation(ctx);
    // A value that is there can go in a val that may miss it: val found? to 5_i32
    String name = names.name(0).getText();
    boolean isSo =
        name.endsWith("?") && !DianaTypes.isOptional(value.type()) && !value.type().equals("str");
    String type = isSo ? value.type() + "?" : value.type();
    DianaNames.checkKind(names.name(0).start, name, type);
    return new Answer(List.of(type), DianaTypes.as(type, value.type(), value.rust()));
  }

  /** math_add 1_i32 2_i32 then math_mul 3_i32 -> mul(add(1i32, &[2i32]), &[3i32]) */
  private Typed calculation(DianaParser.CalculationContext ctx) {
    List<DianaParser.OperationContext> steps = ctx.operation();
    Typed soFar = null;
    if (ctx.value() != null) {
      soFar = typed(ctx.value());
      if (ctx.fallback() != null) {
        soFar = orElse(DianaOperations.checkOptional(soFar), ctx.fallback());
      }
    } else if (ctx.fnCall() != null) {
      soFar = single(ctx.fnCall());
    }
    for (var step : steps) {
      if (soFar != null && !DianaTypes.isSingle(soFar.type()) && !soFar.type().equals("str")) {
        throw CompileError.at(
            step.op, "then goes on with one value, and what comes before it is " + soFar.type());
      }
      soFar = operation(step, soFar);
    }
    return soFar;
  }

  /**
   * found_i32? else 0_i32 -> found.unwrap_or(0i32); a function is only used when the value is
   * missing, and with a ret that is when this function ends
   */
  private Typed orElse(Typed value, DianaParser.FallbackContext ctx) {
    String type = DianaTypes.inner(value.type());
    if (ctx.retStmt() != null) {
      String rust =
          "match " + value.rust() + " { Some(value) => value, None => " + ret(ctx.retStmt()) + " }";
      return Typed.answer(type, rust, ctx.start);
    }
    Typed other = ctx.value() != null ? typed(ctx.value()) : single(ctx.fnCall());
    if (!other.type().equals(type)) {
      throw CompileError.at(
          ctx, "else needs " + type + " like the value before it, got " + other.type());
    }
    return Typed.answer(
        type,
        value.receiver()
            + (ctx.value() != null ? ".unwrap_or(" : ".unwrap_or_else(|| ")
            + other.rust()
            + ")",
        ctx.start);
  }

  private Typed operation(DianaParser.OperationContext ctx, Typed soFar) {
    return DianaOperations.apply(ctx.op, soFar, ctx.value().stream().map(this::typed).toList());
  }

  private Typed typed(DianaParser.ValueContext value) {
    String type = type(value);
    String place =
        switch (value) {
          case DianaParser.StrValueContext s -> DianaLiterals.str(s.start);
          case DianaParser.NumValueContext n -> DianaLiterals.number(n.start);
          case DianaParser.BoolValueContext b -> String.valueOf(b.TRUE() != null);
          // "CBA6F7"_hex -> Color::from_hex(0xCBA6F7)
          case DianaParser.HexValueContext h ->
              SPI + "Color::from_hex(0x" + h.HEX().getText().substring(1, 7) + ")";
          // number_i32 -> number, or *NUMBER when the file shares it; no_i32 -> None::<i32>
          case DianaParser.ReadValueContext r ->
              DianaTypes.missing(r.getText()) == null
                  ? read(r).rust
                  : "None::<" + DianaTypes.rust(DianaTypes.inner(type)) + ">";
          default -> throw CompileError.at(value, "unknown value: " + value.getText());
        };
    String rust =
        switch (value) {
          case DianaParser.StrValueContext s ->
              place.equals("\"\"") ? "String::new()" : "String::from(" + place + ")";
          case DianaParser.ReadValueContext r ->
              DianaTypes.missing(r.getText()) == null ? read(r).given() : place;
          default -> place;
        };
    return new Typed(type, rust, place, value.start, true);
  }

  private void block(List<DianaParser.StatementContext> statements) {
    block(statements, null);
  }

  /**
   * The vals of a block are gone when it ends
   *
   * @param own a val the block starts with, or null
   */
  private void block(List<DianaParser.StatementContext> statements, Val own) {
    Set<String> before = Set.copyOf(vals.keySet());
    if (own != null) {
      vals.put(own.name, own);
    }
    depth++;
    for (var statement : statements) {
      visit(statement);
      if (statement.retStmt() != null && statement != statements.get(statements.size() - 1)) {
        throw CompileError.at(
            statements.get(statements.indexOf(statement) + 1), "nothing can come after a ret");
      }
    }
    depth--;
    vals.keySet().retainAll(before);
  }

  private void line(String text) {
    out.append(INDENT.repeat(depth)).append(text).append('\n');
  }

  private void blank() {
    out.append('\n');
  }

  /** `do <name>` must repeat the function's name; gfx_main is closed with `do main` */
  private static void expectEnd(DianaParser.FunctionContext ctx, String what, String end) {
    if (!end.equals(ctx.end.getText())) {
      throw CompileError.at(
          ctx.end,
          what + " must be closed with 'do " + end + "', not 'do " + ctx.end.getText() + "'");
    }
  }

  /** A call's block is closed with `do <the function's name>` */
  private static void expectCallEnd(DianaParser.CallContext ctx) {
    String name = ctx.title.getText();
    if (!name.equals(ctx.end.getText())) {
      throw CompileError.at(
          ctx.end,
          "the block of "
              + name
              + " must be closed with 'do "
              + name
              + "', not 'do "
              + ctx.end.getText()
              + "'");
    }
  }

  /** gfx_main's own name is a keyword, so no plain function or slide can take it */
  private static String name(DianaParser.FunctionContext fn) {
    return switch (fn.header()) {
      case DianaParser.PlainHeaderContext h -> h.title.getText();
      case DianaParser.SlideHeaderContext h -> h.title.getText();
      default -> "gfx_main";
    };
  }

  /** True when ctx sits, at any depth, in the body of the gfx hook with this name */
  private static boolean insideHook(ParserRuleContext ctx, String hook) {
    var fn = function(ctx);
    return fn != null
        && name(fn).equals(hook)
        && fn.header() instanceof DianaParser.PlainHeaderContext;
  }

  private static boolean insideSlide(ParserRuleContext ctx) {
    var fn = function(ctx);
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

  private static Map<String, String> keys() {
    Map<String, String> keys = new LinkedHashMap<>();
    for (char c = 'a'; c <= 'z'; c++) {
      keys.put("key_" + c, String.valueOf(Character.toUpperCase(c)));
    }
    for (char c = '0'; c <= '9'; c++) {
      keys.put("key_" + c, "Digit" + c);
    }
    for (String named : List.of("space", "enter", "escape", "tab", "up", "down", "left", "right")) {
      keys.put("key_" + named, Character.toUpperCase(named.charAt(0)) + named.substring(1));
    }
    return Map.copyOf(keys);
  }

  private String rust(DianaParser.ValueContext value) {
    return typed(value).rust();
  }

  /** The type of a value, one of DianaTypes; hex is a color */
  private String type(DianaParser.ValueContext value) {
    return switch (value) {
      case DianaParser.StrValueContext s -> "str";
      case DianaParser.NumValueContext n -> DianaLiterals.numberType(n.start);
      case DianaParser.BoolValueContext b -> "bool";
      case DianaParser.HexValueContext h -> "hex";
      case DianaParser.ReadValueContext r -> {
        String missing = DianaTypes.missing(r.getText());
        yield missing == null ? read(r).type : missing;
      }
      default -> throw CompileError.at(value, "unknown value: " + value.getText());
    };
  }

  /**
   * number_i32 reads the val number, which has to be an i32; primes_ara_i32 reads primes_ara, and
   * found_i32? reads found?
   */
  private Val read(DianaParser.ReadValueContext read) {
    String text = read.getText();
    Val whole = vals.get(DianaTypes.base(text));
    if (whole != null) {
      throw CompileError.at(
          read,
          "'" + text + "' is read with its type: " + DianaTypes.write(whole.name, whole.type));
    }
    if (DianaOperations.exists(text)) {
      throw CompileError.at(read, text + " needs a value after it");
    }
    if (text.startsWith("no_")) {
      throw CompileError.at(
          read, "'" + text + "' has no type that can be missing, like no_i32 or no_ara_i32");
    }
    String plain = DianaTypes.base(text);
    String name = plain.substring(0, Math.max(0, plain.lastIndexOf('_')));
    Val val = vals.get(name);
    if (val == null) {
      throw CompileError.at(
          read,
          sharedNames.contains(name)
              ? "'" + name + "' is written further down, so it cannot be read yet"
              : "unknown value '" + text + "'");
    }
    if (!DianaTypes.write(val.name, val.type).equals(text)) {
      throw CompileError.at(
          read, "'" + val.name + "' is " + val.type + ", so it is not read as " + text);
    }
    return val;
  }

  /** Fails unless the value has the expected type, suggesting a cast when that would fix it */
  private void requireType(DianaParser.ValueContext value, String arg, String expected) {
    String actual = type(value);
    if (!actual.equals(expected)) {
      boolean castable = DianaLiterals.isNumber(actual) && DianaLiterals.isNumber(expected);
      throw CompileError.at(
          value,
          arg
              + " must be "
              + expected
              + ", got "
              + actual
              + " '"
              + value.getText()
              + "'"
              + (castable
                  ? " (cast it in a val first, with as_" + expected + ")"
                  : DianaOperations.hint(actual)));
    }
  }

  public String getOutput() {
    return out.toString();
  }
}
