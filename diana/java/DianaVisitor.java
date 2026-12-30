package diana;

import compiler.CompileError;
import compiler.RustName;
import compiler.Tree;
import diana.DianaFunction.Named;
import diana.DianaFunction.Signature;
import diana.DianaOperation.Typed;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.antlr.v4.runtime.ParserRuleContext;

/** Emits Rust source from a Diana parse tree; DianaProgram writes its programs, hooks and slides */
public class DianaVisitor extends DianaParserBaseVisitor<Void> {
  private static final String INDENT = "    ";

  /** --module: functions become `pub fn`, so the app can call them */
  final boolean module;

  /** What can be read where the translation is */
  private final DianaScope scope = new DianaScope();

  final DianaCalculation calculation;
  final DianaProgram dianaProgram = new DianaProgram(this);

  final StringBuilder out = new StringBuilder();

  int depth = 0;

  /** The gfx hooks this file defines, which its gfx_main runs */
  final Set<String> hooks = new HashSet<String>();

  /** The gfx slides this file defines, in the order its gfx_main shows them */
  final List<String> slides = new ArrayList<String>();

  /** Each expect_fail that has something to run */
  final Set<ParserRuleContext> expectFails = new HashSet<ParserRuleContext>();

  /**
   * @param module whether the functions become pub fn
   * @param settings the vals of a .dini file, by name: the file reads them as if it shared them
   */
  DianaVisitor(boolean module, Map<String, DianaVal> settings) {
    this.module = module;
    scope.shared.putAll(settings);
    this.calculation = new DianaCalculation(new DianaFunction(), scope);
  }

  /** For an expect_fail, which can use what is above it in the file it is in */
  DianaVisitor(DianaVisitor around) {
    module = false;
    calculation = new DianaCalculation(new DianaFunction(around.calculation.functions), scope);
    scope.shared.putAll(around.scope.shared);
    scope.sharedNames.addAll(around.scope.sharedNames);
    depth = around.depth + 1;
  }

  @Override
  public Void visitItems(DianaParser.ItemsContext ctx) {
    dianaProgram.checkPrograms(ctx);
    for (DianaParser.ValDeclContext val : ctx.valDecl()) {
      for (DianaParser.NameContext name : val.names().name()) {
        scope.sharedNames.add(DianaType.base(name.getText()));
      }
    }

    if (!ctx.valDecl().isEmpty()) {
      line("use std::sync::LazyLock;");
      blank();
    }
    Optional<ParserRuleContext> before = Optional.empty();
    for (ParserRuleContext item : ctx.getRuleContexts(ParserRuleContext.class)) {
      Optional<String> test = Optional.empty();
      if (item instanceof DianaParser.ExpectFailContext) {
        test = Optional.of(dianaProgram.expectFail((DianaParser.ExpectFailContext) item));
        if (test.get().isEmpty()) {
          continue;
        }
      }
      boolean twoVals =
          before.isPresent()
              && before.get() instanceof DianaParser.ValDeclContext
              && item instanceof DianaParser.ValDeclContext;
      if (before.isPresent() && !twoVals) {
        blank();
      }
      before = Optional.of(item);
      calculation.current = item;
      scope.vals.clear();
      scope.vals.putAll(scope.shared);
      if (item instanceof DianaParser.ValDeclContext) {
        sharedVal((DianaParser.ValDeclContext) item);
      } else if (test.isPresent()) {
        out.append(test.get());
      } else {
        visit(item);
      }
    }
    calculation.functions.checkOrder(ctx);
    return defaultResult();
  }

  /**
   * val row to math_mul tile_i32 8_i32, outside of any function -> static ROW: LazyLock<i32> =
   * LazyLock::new(|| diana_math::mul(&*TILE, &[&8i32]).to_i32()); more than one val is one static,
   * named after the first
   */
  private void sharedVal(DianaParser.ValDeclContext ctx) {
    if (Tree.has(ctx.VAR())) {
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
      scope.shared.put(
          DianaType.base(name),
          new DianaVal.Builder()
              .name(name)
              .type(answer.types.get(i))
              .rust(read)
              .isVar(false)
              .build());
    }
  }

  static String sharedRust(DianaParser.ValDeclContext ctx) {
    return DianaType.base(ctx.names().name(0).getText()).toUpperCase(Locale.ROOT);
  }

  /**
   * The Rust would only calculate a shared val once it is read; a program does it as the file says,
   * so a mistake is never missed: those above it first and those below it last
   */
  void calculateShared(boolean above, boolean below) {
    DianaParser.ItemsContext items = (DianaParser.ItemsContext) calculation.current.getParent();
    for (DianaParser.ValDeclContext val : items.valDecl()) {
      boolean isAbove = val.start.getTokenIndex() < calculation.current.start.getTokenIndex();
      boolean isCalculated =
          !Tree.has(val.calculation().value())
              || Tree.has(val.calculation().fallback())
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
    return defaultResult();
  }

  /** ret quotient, remainder: last -> return (quotient, last); */
  @Override
  public Void visitRetStmt(DianaParser.RetStmtContext ctx) {
    line(calculation.ret(ctx) + ";");
    return defaultResult();
  }

  /**
   * assert sum is 5_i32 -> diana_math::assert_is("sum", &sum, &5i32); an array is compared with all
   * the values it should have, and what may be missing with its value or with no_i32
   */
  @Override
  public Void visitAssertStmt(DianaParser.AssertStmtContext ctx) {
    String name = ctx.name().getText();
    Optional<DianaType.Read> read = DianaType.read(name);
    if (read.isPresent() && !scope.vals.containsKey(DianaType.base(name))) {
      String meant = DianaType.base(read.get().name);
      if (scope.vals.containsKey(meant)) {
        throw CompileError.at(
            ctx.name(), "assert leaves the type out: assert " + scope.vals.get(meant).name);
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
            && DianaType.missing(ctx.value(0).getText()).isPresent();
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
    return defaultResult();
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
    return defaultResult();
  }

  /**
   * `name di ... do name` -> fn name() { ... }; a gfx hook or slide gets what it works with: fn
   * gfx_render(gfx_painter: &mut dyn Painter), fn gfx_key_down(gfx_keyboard: &dyn Keyboard)
   */
  @Override
  public Void visitFunction(DianaParser.FunctionContext ctx) {
    if (ctx.header() instanceof DianaParser.PlainHeaderContext) {
      if (DianaBuiltin.HOOKS.containsKey(DianaHeader.name(ctx))) {
        dianaProgram.hook(ctx);
      } else {
        dianaProgram.program(ctx);
      }
    } else if (ctx.header() instanceof DianaParser.SlideHeaderContext) {
      dianaProgram.slide(ctx);
    } else {
      dianaProgram.gfxMain(ctx, DianaHeader.title(ctx.header()).getText());
    }
    return defaultResult();
  }

  /**
   * call <function> [with name: value, ...]: checks the arguments against the function's
   * parameters, then emits the built-in
   */
  @Override
  public Void visitCall(DianaParser.CallContext ctx) {
    String name = ctx.title.getText();
    if (Tree.has(ctx.FN())) {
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
    return defaultResult();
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
    if (Tree.has(ctx.elseBlock())) {
      line("} else {");
      block(ctx.elseBlock().statement());
    }
    line("}");
    return defaultResult();
  }

  /** An if or else if and its block, but not the } after it, as an else may follow */
  private void branch(
      String start, DianaParser.CondContext ctx, List<DianaParser.StatementContext> statements) {
    Optional<DianaVal> found = Optional.empty();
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
    Optional<DianaVal> found = calculation.found(ctx.question());
    line("while " + calculation.question("while", ctx.question()) + " {");
    block(ctx.statement(), found);
    line("}");
    return defaultResult();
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
    if (!Tree.has(ctx.to)) {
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
    block(
        ctx.statement(),
        Optional.of(
            new DianaVal.Builder()
                .name(name)
                .type(type)
                .rust(RustName.of(name))
                .isVar(false)
                .build()));
    line("}");
    return defaultResult();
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
    boolean isVar = Tree.has(ctx.VAR());
    List<String> lets = new ArrayList<String>();
    for (int i = 0; i < names.size(); i++) {
      lets.add((isVar ? "mut " : "") + scope.put(names.get(i), answer.types.get(i), isVar));
    }
    line("let " + DianaType.tuple(lets) + " = " + answer.rust + ";");
    return defaultResult();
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
      if (set.containsKey(name.getText())) {
        throw CompileError.at(name, "'" + name.getText() + "' is there twice");
      }
      set.put(name.getText(), val);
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
    return defaultResult();
  }

  void block(List<DianaParser.StatementContext> statements) {
    block(statements, Optional.<DianaVal>empty());
  }

  /**
   * The vals of a block are gone when it ends
   *
   * @param own a val the block starts with, if any
   */
  void block(List<DianaParser.StatementContext> statements, Optional<DianaVal> own) {
    Set<String> before = new HashSet<String>(scope.vals.keySet());
    if (own.isPresent()) {
      scope.vals.put(own.get().name, own.get());
    }
    depth++;
    for (int i = 0; i < statements.size(); i++) {
      DianaParser.StatementContext statement = statements.get(i);
      visit(statement);
      boolean isLast = i == statements.size() - 1;
      if (Tree.has(statement.retStmt()) && !isLast) {
        throw CompileError.at(statements.get(i + 1), "nothing can come after a ret");
      }
    }
    depth--;
    scope.vals.keySet().retainAll(before);
  }

  void line(String text) {
    for (int i = 0; i < depth; i++) {
      out.append(INDENT);
    }
    out.append(text).append('\n');
  }

  void blank() {
    out.append('\n');
  }

  public String getOutput() {
    return out.toString();
  }
}
