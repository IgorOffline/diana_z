package diana;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import org.antlr.v4.runtime.ParserRuleContext;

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

  /** Number types a value can be cast to with `as` (a value can also be cast to str) */
  private static final Set<String> NUMBER_TYPES =
      Set.of(
          "i8", "i16", "i32", "i64", "i128", "isize", "u8", "u16", "u32", "u64", "u128", "usize",
          "f32", "f64");

  /** --module: functions become `pub fn`, so diana can call them */
  private final boolean module;

  private final StringBuilder out = new StringBuilder();

  private int depth = 0;

  /** Type of every `val` declared so far in the current function: str, i32, f32, color, ... */
  private final Map<String, String> vals = new HashMap<>();

  /** The gfx hooks this file defines, which its gfx_main runs */
  private final Set<String> hooks = new HashSet<>();

  /** The gfx slides this file defines, in the order its gfx_main shows them */
  private final List<String> slides = new ArrayList<>();

  public DianaVisitor() {
    this(false);
  }

  public DianaVisitor(boolean module) {
    this.module = module;
  }

  @Override
  public Void visitFile(DianaParser.FileContext ctx) {
    Map<String, Integer> defined = new HashMap<>();
    DianaParser.FunctionContext firstHook = null; // or slide
    boolean hasGfxMain = false;
    for (var fn : ctx.function()) {
      String name = name(fn);
      Integer first = defined.putIfAbsent(name, fn.start.getLine());
      if (first != null) {
        throw CompileError.at(fn, "function '" + name + "' already defined on line " + first);
      }
      if (fn.header() instanceof DianaParser.PlainHeaderContext h && name.startsWith("gfx_")) {
        if (!HOOKS.containsKey(name)) {
          throw CompileError.at(
              h.name,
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

    boolean first = true;
    for (var fn : ctx.function()) {
      if (!first) {
        blank();
      }
      first = false;
      visit(fn);
    }
    return null;
  }

  /**
   * `name di ... do name` -> fn name() { ... }; a gfx hook or slide gets what it works with:
   * fn gfx_render(gfx_painter: &mut dyn Painter),
   * fn gfx_key_down(gfx_keyboard: &dyn Keyboard)
   */
  @Override
  public Void visitFunction(DianaParser.FunctionContext ctx) {
    vals.clear();
    switch (ctx.header()) {
      case DianaParser.PlainHeaderContext h -> {
        String name = h.name.getText();
        expectEnd(ctx, "function '" + name + "'", name);
        if (HOOKS.containsKey(name)) {
          line("fn " + name + "(" + HOOKS.get(name) + ") {");
        } else {
          line((module ? "pub fn " : "fn ") + name + "() {");
        }
        block(ctx.statement());
        line("}");
      }
      case DianaParser.SlideHeaderContext h -> {
        String title = h.title.getText();
        expectEnd(ctx, "gfx_slide '" + title + "'", title);
        line("fn " + title + "(" + PAINTER + ") {");
        block(ctx.statement());
        line("}");
      }
      case DianaParser.GfxHeaderContext h -> gfxMain(ctx, h.title.getText());
      default -> throw CompileError.at(ctx, "unknown header: " + ctx.header().getText());
    }
    return null;
  }

  /**
   * gfx_main as gfx di ... call gfx_close_after with ms: 1_250_u32 [with di ... do
   * gfx_close_after] do main -> fn gfx_main() -> Program { ...; Program { title: "gfx",
   * slides, next_slide_after_ms, close_after_ms: 1250u32, key_down, on_close } }
   *
   * <p>The window draws with gfx_render, or shows each gfx_slide in turn, and runs gfx_key_down
   * every frame, when the file has them;
   * once the last slide has been there for ms, the gfx_close_after block runs and the window closes
   */
  private void gfxMain(DianaParser.FunctionContext ctx, String title) {
    expectEnd(ctx, "gfx_main", "main");
    List<DianaParser.StatementContext> statements = ctx.statement();
    DianaParser.CallContext closeAfter =
        statements.isEmpty() ? null : statements.get(statements.size() - 1).call();
    if (closeAfter == null || !closeAfter.name.getText().equals("gfx_close_after")) {
      throw CompileError.at(
          statements.isEmpty() ? ctx.end : statements.get(statements.size() - 1).start,
          "gfx_main must end with call gfx_close_after with ms: ..._u32, which closes its window");
    }
    List<DianaParser.ArgContext> args = checkArgs(closeAfter);
    DianaParser.ExprContext ms = args.get(0).value;
    DianaParser.ExprContext nextSlideMs = slides.size() > 1 ? nextSlideAfter(ctx) : null;
    int own = statements.size() - (nextSlideMs == null ? 1 : 2);

    line((module ? "pub fn " : "fn ") + "gfx_main() -> " + SPI + "Program {");
    depth++;
    statements.subList(0, own).forEach(this::visit);
    requireType(ms, "ms", "u32");
    if (nextSlideMs != null) {
      requireType(nextSlideMs, "ms", "u32");
    }
    String shown = hooks.contains("gfx_render") ? "gfx_render" : String.join(", ", slides);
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
  private static DianaParser.ExprContext nextSlideAfter(DianaParser.FunctionContext gfxMain) {
    List<DianaParser.StatementContext> statements = gfxMain.statement();
    DianaParser.CallContext call =
        statements.size() < 2 ? null : statements.get(statements.size() - 2).call();
    if (call == null || !call.name.getText().equals("gfx_next_slide_after")) {
      throw CompileError.at(
          statements.get(statements.size() - 1),
          "with more than one gfx_slide, gfx_main needs"
              + " call gfx_next_slide_after with ms: ..._u32 right before gfx_close_after");
    }
    requireNoBlock(call);
    return checkArgs(call).get(0).value;
  }

  /**
   * call <function> [with name: value, ...]: checks the arguments against the function's
   * parameters, then emits the built-in
   */
  @Override
  public Void visitCall(DianaParser.CallContext ctx) {
    String name = ctx.name.getText();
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
      printLine(args.get(0).value);
    } else if (DRAWS.containsKey(name)) {
      draw(ctx, args);
    } else {
      throw CompileError.at(ctx.name, "unknown function '" + name + "'");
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
    String name = ctx.name.getText();
    List<String> params = BUILTINS.get(name);
    if (params == null) {
      throw CompileError.at(ctx.name, "unknown function '" + name + "'");
    }
    List<DianaParser.ArgContext> args = ctx.args() == null ? List.of() : ctx.args().arg();
    for (int i = 0; i < Math.max(args.size(), params.size()); i++) {
      if (i >= args.size()) {
        throw CompileError.at(ctx, name + " is missing argument '" + params.get(i) + "'");
      }
      String given = args.get(i).name.getText();
      if (i >= params.size() || !given.equals(params.get(i))) {
        throw CompileError.at(
            args.get(i), name + " expects " + String.join(", ", params) + ", got '" + given + "'");
      }
    }
    return args;
  }

  /**
   * call gfx_draw_circle with x: 50d0_f32, y: 50d0_f32, r: 20d0_f32, color: "F38BA8"_hex ->
   * gfx_painter.circle(50.0f32, 50.0f32, 20.0f32, Color::from_hex(0xF38BA8));
   * every argument is an f32 but the last, a color
   */
  private void draw(DianaParser.CallContext ctx, List<DianaParser.ArgContext> args) {
    String name = ctx.name.getText();
    if (!insideHook(ctx, "gfx_render") && !insideSlide(ctx)) {
      throw CompileError.at(ctx, name + " is only allowed in gfx_render or a gfx_slide");
    }
    for (int i = 0; i < args.size(); i++) {
      requireType(
          args.get(i).value, args.get(i).name.getText(), i < args.size() - 1 ? "f32" : "color");
    }
    String values = args.stream().map(arg -> rust(arg.value)).collect(Collectors.joining(", "));
    line("gfx_painter." + DRAWS.get(name) + "(" + values + ");");
  }

  /** if gfx_key eq key_w di ... do if -> if gfx_keyboard.is_down(Key::W) { ... } */
  @Override
  public Void visitIfStmt(DianaParser.IfStmtContext ctx) {
    String condition =
        switch (ctx.cond()) {
          case DianaParser.KeyDownCondContext k -> {
            if (!insideHook(ctx, "gfx_key_down")) {
              throw CompileError.at(k, "gfx_key is only allowed in gfx_key_down");
            }
            String key = KEYS.get(k.key.getText());
            if (key == null) {
              throw CompileError.at(
                  k.key,
                  "unknown key '"
                      + k.key.getText()
                      + "', expected key_a to key_z, key_0 to key_9, key_space, key_enter,"
                      + " key_escape, key_tab, key_up, key_down, key_left or key_right");
            }
            yield "gfx_keyboard.is_down(" + SPI + "Key::" + key + ")";
          }
          default ->
              throw CompileError.at(ctx.cond(), "unknown condition: " + ctx.cond().getText());
        };
    line("if " + condition + " {");
    block(ctx.statement());
    line("}");
    return null;
  }

  /**
   * call print_line with s: "..."_str -> println!("..."); with s: x as str -> println!("{}", x)
   * (the cast to str is folded into the format string); with s: x -> println!("{}", x)
   */
  private void printLine(DianaParser.ExprContext s) {
    requireType(s, "s", "str");
    if (s instanceof DianaParser.StrExprContext) {
      line("println!(" + rust(s) + ");");
    } else if (s instanceof DianaParser.CastExprContext c) {
      line("println!(\"{}\", " + rust(c.expr()) + ");");
    } else {
      line("println!(\"{}\", " + rust(s) + ");");
    }
  }

  /** val x to 10_i32 -> let x = 10i32; */
  @Override
  public Void visitValDecl(DianaParser.ValDeclContext ctx) {
    if (ctx.ID().getText().startsWith("gfx_")) {
      throw CompileError.at(ctx.ID().getSymbol(), "names starting with gfx_ are kept for gfx");
    }
    vals.put(ctx.ID().getText(), type(ctx.expr()));
    line("let " + ctx.ID().getText() + " = " + rust(ctx.expr()) + ";");
    return null;
  }

  private void block(List<DianaParser.StatementContext> statements) {
    depth++;
    statements.forEach(this::visit);
    depth--;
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
    String name = ctx.name.getText();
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
      case DianaParser.PlainHeaderContext h -> h.name.getText();
      case DianaParser.SlideHeaderContext h -> h.title.getText();
      default -> "gfx_main";
    };
  }

  /** True when ctx sits, at any depth, in the body of the gfx hook with this name */
  private static boolean insideHook(ParserRuleContext ctx, String hook) {
    var fn = function(ctx);
    return name(fn).equals(hook) && fn.header() instanceof DianaParser.PlainHeaderContext;
  }

  private static boolean insideSlide(ParserRuleContext ctx) {
    return function(ctx).header() instanceof DianaParser.SlideHeaderContext;
  }

  /** The function ctx sits in, at any depth */
  private static DianaParser.FunctionContext function(ParserRuleContext ctx) {
    ParserRuleContext p = ctx;
    while (!(p instanceof DianaParser.FunctionContext)) {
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

  private String rust(DianaParser.ExprContext expr) {
    return switch (expr) {
      // "..."_str -> "..."
      case DianaParser.StrExprContext s -> s.STR().getText().replaceFirst("_str$", "");
      // 10_i32 -> 10i32, 1_250_u32 -> 1250u32
      case DianaParser.IntExprContext i -> i.INT().getText().replace("_", "");
      // 30d0_f32 -> 30.0f32, 1_062d5_f64 -> 1062.5f64
      case DianaParser.FloatExprContext f -> f.FLT().getText().replace("_", "").replace('d', '.');
      // "CBA6F7"_hex -> Color::from_hex(0xCBA6F7)
      case DianaParser.HexExprContext h ->
          SPI + "Color::from_hex(0x" + h.HEX().getText().substring(1, 7) + ")";
      case DianaParser.IdExprContext id -> id.ID().getText();
      // x as str -> x.to_string(); x as f32 -> x as f32
      case DianaParser.CastExprContext c -> {
        String target = type(c);
        String inner = rust(c.expr());
        if (!(c.expr() instanceof DianaParser.IdExprContext)) {
          inner = "(" + inner + ")";
        }
        yield target.equals("str") ? inner + ".to_string()" : inner + " as " + target;
      }
      default -> throw CompileError.at(expr, "unknown expression: " + expr.getText());
    };
  }

  /** The type of a value: str, color, or a number type like i32 or f32 */
  private String type(DianaParser.ExprContext expr) {
    return switch (expr) {
      case DianaParser.StrExprContext s -> "str";
      case DianaParser.IntExprContext i -> suffix(i.INT().getText());
      case DianaParser.FloatExprContext f -> suffix(f.FLT().getText());
      case DianaParser.HexExprContext h -> "color";
      case DianaParser.IdExprContext id -> {
        String t = vals.get(id.ID().getText());
        if (t == null) {
          throw CompileError.at(id, "unknown value '" + id.ID().getText() + "'");
        }
        yield t;
      }
      case DianaParser.CastExprContext c -> {
        String from = type(c.expr());
        String to = c.type.getText();
        boolean toNumber = NUMBER_TYPES.contains(to);
        if (from.equals("color")) {
          throw CompileError.at(c, "a color cannot be cast, it is only for gfx_draw_*");
        }
        if (!to.equals("str") && !toNumber) {
          throw CompileError.at(
              c.type, "cannot cast to '" + to + "', expected str or a number type like i32");
        }
        if (toNumber && !NUMBER_TYPES.contains(from)) {
          throw CompileError.at(c, "cannot cast " + from + " to " + to);
        }
        yield to;
      }
      default -> throw CompileError.at(expr, "unknown expression: " + expr.getText());
    };
  }

  /** 10_i32 -> i32, 30d0_f32 -> f32 */
  private static String suffix(String literal) {
    return literal.substring(literal.lastIndexOf('_') + 1);
  }

  /** Fails unless the value has the expected type, suggesting `as` when a cast would fix it */
  private void requireType(DianaParser.ExprContext value, String arg, String expected) {
    String actual = type(value);
    if (!actual.equals(expected)) {
      boolean castable =
          (expected.equals("str") && !actual.equals("color"))
              || (NUMBER_TYPES.contains(actual) && NUMBER_TYPES.contains(expected));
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
              + (castable ? " (cast it with 'as " + expected + "')" : ""));
    }
  }

  public String getOutput() {
    return out.toString();
  }
}
