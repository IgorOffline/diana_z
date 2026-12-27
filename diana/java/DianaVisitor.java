package diana;

import compiler.CompileError;
import compiler.RustName;
import diana.DianaFunction.Named;
import diana.DianaFunction.Signature;
import diana.DianaOperation.Typed;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.TreeSet;
import org.antlr.v4.runtime.ParserRuleContext;

/** Emits Rust source from a Diana parse tree */
public class DianaVisitor extends DianaParserBaseVisitor<Void> {
  private static final String INDENT = "    ";

  /** --module: functions become `pub fn`, so the app can call them */
  private final boolean module;

  /** What can be read where the translation is */
  private final DianaScope scope = new DianaScope();

  private final DianaCalculation calculation;

  private final StringBuilder out = new StringBuilder();

  private int depth = 0;

  /** The gfx hooks this file defines, which its gfx_main runs */
  private final Set<String> hooks = new HashSet<String>();

  /** The gfx slides this file defines, in the order its gfx_main shows them */
  private final List<String> slides = new ArrayList<String>();

  /** Each expect_fail that has something to run */
  private final Set<ParserRuleContext> expectFails = new HashSet<ParserRuleContext>();

  public DianaVisitor() {
    this(false);
  }

  public DianaVisitor(boolean module) {
    this.module = module;
    this.calculation = new DianaCalculation(new DianaFunction(), scope);
  }

  /** For an expect_fail, which can use what is above it in the file it is in */
  private DianaVisitor(DianaVisitor around) {
    module = false;
    calculation = new DianaCalculation(new DianaFunction(around.calculation.functions), scope);
    scope.shared.putAll(around.scope.shared);
    scope.sharedNames.addAll(around.scope.sharedNames);
    depth = around.depth + 1;
  }

  @Override
  public Void visitItems(DianaParser.ItemsContext ctx) {
    checkPrograms(ctx);
    for (DianaParser.ValDeclContext val : ctx.valDecl()) {
      for (DianaParser.NameContext name : val.names().name()) {
        scope.sharedNames.add(DianaType.base(name.getText()));
      }
    }

    if (!ctx.valDecl().isEmpty()) {
      line("use std::sync::LazyLock;");
      blank();
    }
    ParserRuleContext before = null;
    for (ParserRuleContext item : ctx.getRuleContexts(ParserRuleContext.class)) {
      String test = null;
      if (item instanceof DianaParser.ExpectFailContext) {
        test = expectFail((DianaParser.ExpectFailContext) item);
        if (test.isEmpty()) {
          continue;
        }
      }
      boolean twoVals =
          before instanceof DianaParser.ValDeclContext
              && item instanceof DianaParser.ValDeclContext;
      if (before != null && !twoVals) {
        blank();
      }
      before = item;
      calculation.current = item;
      scope.vals.clear();
      scope.vals.putAll(scope.shared);
      if (item instanceof DianaParser.ValDeclContext) {
        sharedVal((DianaParser.ValDeclContext) item);
      } else if (test != null) {
        out.append(test);
      } else {
        visit(item);
      }
    }
    calculation.functions.checkOrder(ctx);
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
    DianaVisitor inside = new DianaVisitor(this);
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
    DianaVisitor test = new DianaVisitor(this);
    test.depth = depth;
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
        line("LazyLock::force(&" + sharedRust(val) + ");");
      }
    }
    for (ParserRuleContext item : ctx.getRuleContexts(ParserRuleContext.class)) {
      if (item instanceof DianaParser.FunctionContext) {
        line(RustName.of(DianaHeader.name((DianaParser.FunctionContext) item)) + "();");
      } else if (item instanceof DianaParser.ExpectFailContext && tests.contains(item)) {
        line(expectFailRust((DianaParser.ExpectFailContext) item) + "::expect_fail();");
      }
    }
  }

  /** Looks at which functions, hooks and slides there are, and whether they go together */
  private void checkPrograms(DianaParser.ItemsContext ctx) {
    Map<String, Integer> defined = new HashMap<String, Integer>();
    for (Signature function : calculation.functions.above(ctx.start)) {
      defined.put(function.name, function.at.getLine());
    }
    // The first hook or slide, which needs a gfx_main to run in
    DianaParser.FunctionContext firstHook = null;
    boolean hasGfxMain = false;
    for (DianaParser.DefContext def : ctx.def()) {
      calculation.functions.define(def);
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
        hooks.add(name);
        if (firstHook == null) {
          firstHook = fn;
        }
      }
      if (fn.header() instanceof DianaParser.SlideHeaderContext) {
        if (isGfxName) {
          throw CompileError.at(
              DianaHeader.title(fn.header()), "names starting with gfx_ are kept for gfx");
        }
        slides.add(name);
        if (firstHook == null) {
          firstHook = fn;
        }
      }
      if (fn.header() instanceof DianaParser.GfxHeaderContext) {
        hasGfxMain = true;
      }
    }
    if (firstHook != null && !hasGfxMain) {
      String name = DianaHeader.name(firstHook);
      String what = slides.contains(name) ? "gfx_slide '" + name + "'" : name;
      throw CompileError.at(firstHook, what + " needs a gfx_main in the same file to run in");
    }
    if (hooks.contains("gfx_render") && !slides.isEmpty()) {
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

  /**
   * val row to math_mul tile_i32 8_i32, outside of any function -> static ROW: LazyLock<i32> =
   * LazyLock::new(|| diana_math::mul(&*TILE, &[&8i32]).to_i32()); more than one val is one static,
   * named after the first
   */
  private void sharedVal(DianaParser.ValDeclContext ctx) {
    if (ctx.VAR() != null) {
      throw CompileError.at(
          ctx, "a var is only allowed in a function, what a file shares is a val");
    }
    List<String> names = scope.newNames(ctx.names());
    DianaAnswer answer = calculation.answer(ctx.calculation(), ctx.names());
    String rust = sharedRust(ctx);
    String type = DianaType.rust(answer.types);
    line("static " + rust + ": LazyLock<" + type + "> = LazyLock::new(|| " + answer.rust + ");");
    for (int i = 0; i < names.size(); i++) {
      String read = names.size() == 1 ? "*" + rust : rust + "." + i;
      String name = names.get(i);
      scope.shared.put(DianaType.base(name), new DianaVal(name, answer.types.get(i), read, false));
    }
  }

  private static String sharedRust(DianaParser.ValDeclContext ctx) {
    return DianaType.base(ctx.names().name(0).getText()).toUpperCase(Locale.ROOT);
  }

  /**
   * The Rust would only calculate a shared val once it is read; a program does it as the file says,
   * so a mistake is never missed: those above it first and those below it last
   */
  private void calculateShared(boolean above, boolean below) {
    DianaParser.ItemsContext items = (DianaParser.ItemsContext) calculation.current.getParent();
    for (DianaParser.ValDeclContext val : items.valDecl()) {
      boolean isAbove = val.start.getTokenIndex() < calculation.current.start.getTokenIndex();
      boolean isCalculated =
          val.calculation().value() == null
              || val.calculation().fallback() != null
              || !val.calculation().operation().isEmpty();
      boolean isWanted = isAbove ? above : below;
      if (isCalculated && isWanted) {
        line("LazyLock::force(&" + sharedRust(val) + ");");
      }
    }
  }

  /**
   * def double_fn: number_i32 ret doubled_i32 di ... do def -> fn double_fn(number: i32) -> i32 {
   * ... }
   */
  @Override
  public Void visitDef(DianaParser.DefContext ctx) {
    Signature function = calculation.functions.get(ctx.title.getText());
    List<String> params = new ArrayList<String>();
    for (Named param : function.params) {
      scope.checkFree(param.at, param.name);
      params.add(scope.put(param.name, param.type, false) + ": " + DianaType.rust(param.type));
    }
    List<String> rets = DianaFunction.types(function.rets);
    line(
        "fn "
            + function.name
            + "("
            + String.join(", ", params)
            + ")"
            + (rets.isEmpty() ? "" : " -> " + DianaType.rust(rets))
            + " {");
    block(ctx.statement());
    if (!rets.isEmpty() && !DianaFunction.alwaysReturns(ctx.statement())) {
      throw CompileError.at(
          ctx.end,
          function.name
              + " can get here without a ret, and it gives back "
              + DianaFunction.count(function.rets));
    }
    line("}");
    return null;
  }

  /** ret quotient, remainder: last -> return (quotient, last); */
  @Override
  public Void visitRetStmt(DianaParser.RetStmtContext ctx) {
    line(calculation.ret(ctx) + ";");
    return null;
  }

  /**
   * assert sum is 5_i32 -> diana_math::assert_is("sum", &sum, &5i32); an array is compared with all
   * the values it should have, and what may be missing with its value or with no_i32
   */
  @Override
  public Void visitAssertStmt(DianaParser.AssertStmtContext ctx) {
    String name = ctx.name().getText();
    DianaType.Read read = DianaType.read(name);
    if (read != null && !scope.vals.containsKey(DianaType.base(name))) {
      DianaVal meant = scope.vals.get(DianaType.base(read.name));
      if (meant != null) {
        throw CompileError.at(ctx.name(), "assert leaves the type out: assert " + meant.name);
      }
    }
    DianaVal val = scope.find(name, ctx.name().start, "val");
    String inner = DianaType.inner(val.type);
    if (inner.endsWith("hex")) {
      throw CompileError.at(ctx.name(), "a color cannot be compared, it is only for gfx_draw_*");
    }
    List<Typed> values = calculation.typed(ctx.value());
    boolean isMissing =
        DianaType.isOptional(val.type)
            && values.size() == 1
            && DianaType.missing(ctx.value(0).getText()) != null;
    boolean isAra = DianaType.isAra(inner) && !isMissing;
    if (!isAra && values.size() > 1) {
      throw CompileError.at(
          values.get(1).at,
          "'" + name + "' is one " + inner + ", got " + values.size() + " values");
    }
    String wanted = inner;
    if (isMissing) {
      wanted = val.type;
    } else if (isAra) {
      wanted = DianaType.element(inner);
    }
    List<String> all = new ArrayList<String>();
    for (Typed value : values) {
      if (!value.type.equals(wanted)) {
        throw CompileError.at(
            value.at,
            "'"
                + name
                + "' is "
                + val.type
                + ", so assert needs "
                + (isAra ? "values of type " : "")
                + wanted
                + ", got "
                + value.type);
      }
      all.add(value.rust);
    }
    String rust = String.join(", ", all);
    if (isAra) {
      rust = "vec![" + rust + "]";
    }
    if (!isMissing) {
      rust = DianaType.as(val.type, inner, rust);
    }
    line("diana_math::assert_is(\"" + name + "\", &" + val.rust + ", &" + rust + ");");
    return null;
  }

  /** check_even_fn: 4_u32, on its own -> check_even_fn(4u32); */
  @Override
  public Void visitFnCall(DianaParser.FnCallContext ctx) {
    Signature function = calculation.functions.called(ctx, calculation.current);
    if (!function.rets.isEmpty()) {
      throw CompileError.at(
          ctx,
          function.name
              + " gives back "
              + DianaFunction.count(function.rets)
              + ", which needs a val, like val "
              + String.join(", ", DianaFunction.names(function.rets))
              + " to "
              + function.name
              + ":");
    }
    line(calculation.callRust(function, ctx) + ";");
    return null;
  }

  /**
   * `name di ... do name` -> fn name() { ... }; a gfx hook or slide gets what it works with: fn
   * gfx_render(gfx_painter: &mut dyn Painter), fn gfx_key_down(gfx_keyboard: &dyn Keyboard)
   */
  @Override
  public Void visitFunction(DianaParser.FunctionContext ctx) {
    if (ctx.header() instanceof DianaParser.PlainHeaderContext) {
      if (DianaBuiltin.HOOKS.containsKey(DianaHeader.name(ctx))) {
        hook(ctx);
      } else {
        program(ctx);
      }
    } else if (ctx.header() instanceof DianaParser.SlideHeaderContext) {
      slide(ctx);
    } else {
      gfxMain(ctx, DianaHeader.title(ctx.header()).getText());
    }
    return null;
  }

  private void hook(DianaParser.FunctionContext ctx) {
    String name = DianaHeader.name(ctx);
    DianaHeader.expectEnd(ctx, "function '" + name + "'", name);
    line("fn " + name + "(" + DianaBuiltin.HOOKS.get(name) + ") {");
    block(ctx.statement());
    line("}");
  }

  private void program(DianaParser.FunctionContext ctx) {
    String name = DianaHeader.name(ctx);
    DianaHeader.expectEnd(ctx, "function '" + name + "'", name);
    line((module ? "pub fn " : "fn ") + RustName.of(name) + "() {");
    depth++;
    calculateShared(true, false);
    depth--;
    block(ctx.statement());
    depth++;
    calculateShared(false, true);
    depth--;
    line("}");
  }

  private void slide(DianaParser.FunctionContext ctx) {
    String name = DianaHeader.name(ctx);
    DianaHeader.expectEnd(ctx, "gfx_slide '" + name + "'", name);
    line("fn " + RustName.of(name) + "(" + DianaBuiltin.PAINTER + ") {");
    block(ctx.statement());
    line("}");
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
    DianaHeader.expectEnd(ctx, "gfx_main", "main");
    List<DianaParser.StatementContext> statements = ctx.statement();
    DianaParser.CallContext closeAfter =
        statements.isEmpty() ? null : statements.get(statements.size() - 1).call();
    if (closeAfter == null || !closeAfter.title.getText().equals("gfx_close_after")) {
      throw CompileError.at(
          statements.isEmpty() ? ctx.end : statements.get(statements.size() - 1).start,
          "gfx_main must end with call gfx_close_after with ms: ..._u32, which closes its window");
    }
    List<DianaParser.ArgContext> args = DianaBuiltin.checkArgs(closeAfter);
    DianaParser.ValueContext ms = args.get(0).value();
    DianaParser.ValueContext nextSlideMs =
        slides.size() > 1 ? DianaBuiltin.nextSlideAfter(ctx) : null;
    int own = statements.size() - (nextSlideMs == null ? 1 : 2);

    line((module ? "pub fn " : "fn ") + "gfx_main() -> " + DianaBuiltin.SPI + "Program {");
    depth++;
    calculateShared(true, true);
    for (DianaParser.StatementContext statement : statements.subList(0, own)) {
      visit(statement);
    }
    calculation.requireType(ms, "ms", "u32");
    if (nextSlideMs != null) {
      calculation.requireType(nextSlideMs, "ms", "u32");
    }
    List<String> shown = new ArrayList<String>();
    if (hooks.contains("gfx_render")) {
      shown.add("gfx_render");
    }
    for (String slide : slides) {
      shown.add(RustName.of(slide));
    }
    line(DianaBuiltin.SPI + "Program {");
    depth++;
    line("title: \"" + title + "\",");
    line("slides: &[" + String.join(", ", shown) + "],");
    line(
        "next_slide_after_ms: "
            + (nextSlideMs == null ? "0u32" : calculation.rust(nextSlideMs))
            + ",");
    line("close_after_ms: " + calculation.rust(ms) + ",");
    line("key_down: " + (hooks.contains("gfx_key_down") ? "Some(gfx_key_down)" : "None") + ",");
    if (closeAfter.DI() != null) {
      DianaBuiltin.expectCallEnd(closeAfter);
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
    List<DianaParser.ArgContext> args = DianaBuiltin.checkArgs(ctx);
    DianaBuiltin.requireNoBlock(ctx);

    if (name.equals("print_line")) {
      printLine(args.get(0).value());
    } else if (DianaBuiltin.DRAWS.containsKey(name)) {
      draw(ctx, args);
    } else {
      throw CompileError.at(ctx.title, "unknown function '" + name + "'");
    }
    return null;
  }

  /**
   * call gfx_draw_circle with x: 50_f32, y: 50_f32, r: 20_f32, color: "F38BA8"_hex ->
   * gfx_painter.circle(50.0f32, 50.0f32, 20.0f32, Color::from_hex(0xF38BA8)); every argument is an
   * f32 but the last, a hex
   */
  private void draw(DianaParser.CallContext ctx, List<DianaParser.ArgContext> args) {
    String name = ctx.title.getText();
    if (!DianaHeader.insideHook(ctx, "gfx_render") && !DianaHeader.insideSlide(ctx)) {
      throw CompileError.at(ctx, name + " is only allowed in gfx_render or a gfx_slide");
    }
    for (int i = 0; i < args.size(); i++) {
      DianaParser.ArgContext arg = args.get(i);
      boolean isLast = i == args.size() - 1;
      calculation.requireType(arg.value(), arg.title.getText(), isLast ? "hex" : "f32");
    }
    List<String> values = new ArrayList<String>();
    for (DianaParser.ArgContext arg : args) {
      values.add(calculation.rust(arg.value()));
    }
    line("gfx_painter." + DianaBuiltin.DRAWS.get(name) + "(" + String.join(", ", values) + ");");
  }

  /**
   * if less a_i32 b_i32 di ... do if -> if ... { ... }; then each else if ready_bool di ... do else
   * if -> else if ready { ... }; and an else di ... do else -> else { ... }, which may each be left
   * out
   */
  @Override
  public Void visitIfStmt(DianaParser.IfStmtContext ctx) {
    branch("if ", ctx.cond(), ctx.statement());
    for (DianaParser.ElseIfContext elseIf : ctx.elseIf()) {
      branch("} else if ", elseIf.cond(), elseIf.statement());
    }
    if (ctx.elseBlock() != null) {
      line("} else {");
      block(ctx.elseBlock().statement());
    }
    line("}");
    return null;
  }

  /** An if or else if and its block, but not the } after it, as an else may follow */
  private void branch(
      String start, DianaParser.CondContext ctx, List<DianaParser.StatementContext> statements) {
    DianaVal found = null;
    String condition;
    if (ctx instanceof DianaParser.QuestionCondContext) {
      DianaParser.QuestionContext question = ((DianaParser.QuestionCondContext) ctx).question();
      found = calculation.found(question);
      condition = calculation.question("if", question);
    } else if (ctx instanceof DianaParser.KeyDownCondContext) {
      condition = DianaBuiltin.keyDown((DianaParser.KeyDownCondContext) ctx);
    } else {
      throw CompileError.at(ctx, "unknown condition: " + ctx.getText());
    }
    line(start + condition + " {");
    block(statements, found);
  }

  /** while less count_i32 5_i32 di ... do while, asked again before every round */
  @Override
  public Void visitWhileStmt(DianaParser.WhileStmtContext ctx) {
    DianaVal found = calculation.found(ctx.question());
    line("while " + calculation.question("while", ctx.question()) + " {");
    block(ctx.statement(), found);
    line("}");
    return null;
  }

  /**
   * for index from 0_u32 to 3_u32 di ... do for -> for index in 0u32..3u32 { ... }; for prime from
   * primes_ara_i32 di ... do for -> for prime in primes_ara.clone() { ... }; the ends or the array
   * are read once, and index or prime is a val that is gone after the last round
   */
  @Override
  public Void visitForStmt(DianaParser.ForStmtContext ctx) {
    String name = scope.newName(ctx.name());
    Typed from = calculation.typed(ctx.from);
    String type;
    String rounds;
    if (ctx.to == null) {
      if (!DianaType.isAra(from.type)) {
        throw CompileError.at(
            from.at,
            "for goes through an array, or counts from one number to another, and this is only "
                + from.type
                + DianaOperation.hint(from.type));
      }
      type = DianaType.element(from.type);
      rounds = from.rust;
    } else {
      type = from.type;
      rounds = from.rust + ".." + calculation.end(ctx, from);
    }
    DianaName.checkKind(ctx.name().start, name, type);
    line("for " + RustName.of(name) + " in " + rounds + " {");
    block(ctx.statement(), new DianaVal(name, type, RustName.of(name), false));
    line("}");
    return null;
  }

  /**
   * call print_line with s: "Hello, Ana!"_str -> println!("Hello, Ana!"); with s: number_i32 ->
   * println!("{}", number); anything but a color can be printed
   */
  private void printLine(DianaParser.ValueContext s) {
    Typed value = calculation.typed(s);
    if (value.type.equals("hex")) {
      throw CompileError.at(s, "a color cannot be printed, it is only for gfx_draw_*");
    }
    if (!DianaOperation.isPrintable(value.type)) {
      throw CompileError.at(
          s,
          "print_line prints a str, a number, or true or false, not "
              + value.type
              + DianaOperation.hint(value.type));
    }
    if (s instanceof DianaParser.StrValueContext) {
      String text = value.place.replace("{", "{{").replace("}", "}}");
      line("println!(" + (text.equals("\"\"") ? "" : text) + ");");
    } else {
      line("println!(\"{}\", " + value.place + ");");
    }
  }

  /**
   * val x to 10_i32 -> let x = 10i32; var y to x_i32 -> let mut y = x; val a, b to swap_fn: ... ->
   * let (a, b) = swap_fn(...);
   */
  @Override
  public Void visitValDecl(DianaParser.ValDeclContext ctx) {
    List<String> names = scope.newNames(ctx.names());
    DianaAnswer answer = calculation.answer(ctx.calculation(), ctx.names());
    boolean isVar = ctx.VAR() != null;
    List<String> lets = new ArrayList<String>();
    for (int i = 0; i < names.size(); i++) {
      lets.add((isVar ? "mut " : "") + scope.put(names.get(i), answer.types.get(i), isVar));
    }
    line("let " + DianaType.tuple(lets) + " = " + answer.rust + ";");
    return null;
  }

  /**
   * set count to math_add count_i32 1_i32 -> count = diana_math::add(&count, &[&1i32]).to_i32();
   */
  @Override
  public Void visitSetStmt(DianaParser.SetStmtContext ctx) {
    Map<String, DianaVal> set = new LinkedHashMap<String, DianaVal>();
    for (DianaParser.NameContext name : ctx.names().name()) {
      DianaVal val = scope.find(name.getText(), name.start, "var");
      if (!val.isVar) {
        throw CompileError.at(
            name,
            "'" + name.getText() + "' always stays the same: only what starts as a var can be set");
      }
      if (set.put(name.getText(), val) != null) {
        throw CompileError.at(name, "'" + name.getText() + "' is there twice");
      }
    }
    DianaAnswer answer = calculation.answer(ctx.calculation(), ctx.names());
    List<String> rusts = new ArrayList<String>();
    for (String name : set.keySet()) {
      DianaVal val = set.get(name);
      String given = answer.types.get(rusts.size());
      if (!given.equals(val.type)) {
        throw CompileError.at(
            ctx.calculation(),
            "'" + name + "' is " + val.type + ", so it cannot be set to " + given);
      }
      rusts.add(val.rust);
    }
    line(DianaType.tuple(rusts) + " = " + answer.rust + ";");
    return null;
  }

  private void block(List<DianaParser.StatementContext> statements) {
    block(statements, null);
  }

  /**
   * The vals of a block are gone when it ends
   *
   * @param own a val the block starts with, or null
   */
  private void block(List<DianaParser.StatementContext> statements, DianaVal own) {
    Set<String> before = new HashSet<String>(scope.vals.keySet());
    if (own != null) {
      scope.vals.put(own.name, own);
    }
    depth++;
    for (int i = 0; i < statements.size(); i++) {
      DianaParser.StatementContext statement = statements.get(i);
      visit(statement);
      boolean isLast = i == statements.size() - 1;
      if (statement.retStmt() != null && !isLast) {
        throw CompileError.at(statements.get(i + 1), "nothing can come after a ret");
      }
    }
    depth--;
    scope.vals.keySet().retainAll(before);
  }

  private void line(String text) {
    for (int i = 0; i < depth; i++) {
      out.append(INDENT);
    }
    out.append(text).append('\n');
  }

  private void blank() {
    out.append('\n');
  }

  public String getOutput() {
    return out.toString();
  }
}
