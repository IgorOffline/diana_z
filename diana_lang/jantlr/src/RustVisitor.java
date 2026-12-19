import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

/** Emits Rust source from a Diana parse tree */
public class RustVisitor extends DianaBaseVisitor<Void> {

  private static final String INDENT = "    ";

  // gfx_main window settings (macroquad)
  private static final int GFX_WIDTH = 1152;
  private static final int GFX_HEIGHT = 648;
  private static final String GFX_BACKGROUND = "macroquad::color::DARKBLUE";

  /** Functions with these names are not emitted: their bodies run every frame of gfx_main */
  private static final Set<String> GFX_HOOKS = Set.of("gfx_key_down", "gfx_render");

  /** Built-in functions and their named arguments, in the order they must be given */
  private static final Map<String, List<String>> BUILTINS =
      Map.ofEntries(
          Map.entry("print_line", List.of("s")),
          Map.entry("gfx_close_after", List.of("ms")),
          Map.entry("gfx_draw_rectangle", List.of("x", "y", "w", "h", "color")),
          Map.entry("gfx_draw_circle", List.of("x", "y", "r", "color")),
          Map.entry("gfx_draw_ellipse", List.of("x", "y", "rx", "ry", "rotation", "color")),
          Map.entry("gfx_draw_rectangle_lines", List.of("x", "y", "w", "h", "thickness", "color")),
          Map.entry("gfx_draw_circle_lines", List.of("x", "y", "r", "thickness", "color")),
          Map.entry("gfx_draw_triangle", List.of("x1", "y1", "x2", "y2", "x3", "y3", "color")),
          Map.entry("gfx_draw_line", List.of("x1", "y1", "x2", "y2", "thickness", "color")));

  /** Number types a value can be cast to with `as` (a value can also be cast to str) */
  private static final Set<String> NUMBER_TYPES =
      Set.of(
          "i8", "i16", "i32", "i64", "i128", "isize", "u8", "u16", "u32", "u64", "u128", "usize",
          "f32", "f64");

  private final StringBuilder out = new StringBuilder();
  private final Map<String, DianaParser.FunctionContext> hooks = new LinkedHashMap<>();
  private int depth = 0;
  private boolean inGfx = false;
  private boolean hooksEmitted = false;
  private boolean closeAfterSeen = false;

  /** Type of every `val` declared so far in the current function: str, i32, f32, color, ... */
  private final Map<String, String> vals = new HashMap<>();

  @Override
  public Void visitFile(DianaParser.FileContext ctx) {
    // gfx_main is Rust's `main`, so it clashes with a plain `main`
    Map<String, Integer> defined = new HashMap<>();
    for (var fn : ctx.function()) {
      String name = rustName(fn);
      Integer first = defined.putIfAbsent(name, fn.start.getLine());
      if (first != null) {
        throw CompileError.at(fn, "function '" + name + "' already defined on line " + first);
      }
    }

    for (var fn : ctx.function()) {
      if (fn.header() instanceof DianaParser.PlainHeaderContext h
          && GFX_HOOKS.contains(h.name.getText())) {
        expectEnd(fn, h.name.getText());
        hooks.put(h.name.getText(), fn);
      }
    }
    for (var fn : ctx.function()) {
      if (!hooks.containsValue(fn)) {
        visit(fn);
      }
    }
    if (!hooks.isEmpty() && !hooksEmitted) {
      throw CompileError.at(
          hooks.values().iterator().next(),
          String.join(", ", hooks.keySet()) + " needs a gfx_main with gfx_close_after to run in");
    }
    return null;
  }

  /** `name di ... do name` -> fn name() { ... } */
  @Override
  public Void visitFunction(DianaParser.FunctionContext ctx) {
    vals.clear();
    switch (ctx.header()) {
      case DianaParser.PlainHeaderContext h -> {
        String name = h.name.getText();
        expectEnd(ctx, name);
        line("fn " + name + "() {");
      }
      // `gfx_main as title di ... do main` -> macroquad window + async main
      case DianaParser.GfxHeaderContext h -> {
        expectEnd(ctx, "main");
        inGfx = true;
        closeAfterSeen = false;
        windowConf(h.title.getText());
        line("#[macroquad::main(window_conf)]");
        line("async fn main() {");
      }
      default -> throw CompileError.at(ctx, "unknown header: " + ctx.header().getText());
    }

    block(ctx.statement());
    line("}");
    inGfx = false;
    return null;
  }

  /**
   * call <function> [with name: value, ...] [with di ... do <function>]: checks the arguments
   * against the function's parameters, then emits the built-in
   */
  @Override
  public Void visitCall(DianaParser.CallContext ctx) {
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

    boolean hasBody = ctx.DI() != null;
    if (hasBody && !name.equals("gfx_close_after")) {
      throw CompileError.at(ctx.DI().getSymbol(), name + " does not take a 'with di' body");
    }
    if (hasBody && !name.equals(ctx.end.getText())) {
      throw CompileError.at(
          ctx.end,
          "body of "
              + name
              + " must be closed with 'do "
              + name
              + "', not 'do "
              + ctx.end.getText()
              + "'");
    }

    switch (name) {
      case "print_line" -> printLine(args.get(0).value);
      case "gfx_close_after" -> closeAfter(ctx, args.get(0).value);
      case "gfx_draw_rectangle" -> drawShape(ctx, args, "draw_rectangle");
      case "gfx_draw_circle" -> drawShape(ctx, args, "draw_circle");
      case "gfx_draw_ellipse" -> drawShape(ctx, args, "draw_ellipse");
      case "gfx_draw_rectangle_lines" -> drawShape(ctx, args, "draw_rectangle_lines");
      case "gfx_draw_circle_lines" -> drawShape(ctx, args, "draw_circle_lines");
      case "gfx_draw_triangle" -> drawShape(ctx, args, "draw_triangle");
      case "gfx_draw_line" -> drawShape(ctx, args, "draw_line");
      default -> throw CompileError.at(ctx.name, "unknown function '" + name + "'");
    }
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
    vals.put(ctx.ID().getText(), type(ctx.expr()));
    line("let " + ctx.ID().getText() + " = " + rust(ctx.expr()) + ";");
    return null;
  }

  /** if <cond> di ... do if -> if <cond> { ... } */
  @Override
  public Void visitIfStmt(DianaParser.IfStmtContext ctx) {
    line("if " + rust(ctx.cond()) + " {");
    block(ctx.statement());
    line("}");
    return null;
  }

  /**
   * call gfx_close_after with ms: 1_250_u32 [with di ... do gfx_close_after] -> frame loop that
   * runs the gfx hooks every frame, then the body once the time is up, and exits
   */
  private void closeAfter(DianaParser.CallContext ctx, DianaParser.ExprContext ms) {
    // It opens the frame loop, so it must sit directly in gfx_main, and only once
    boolean topLevelOfGfxMain =
        ctx.getParent().getParent() instanceof DianaParser.FunctionContext fn
            && fn.header() instanceof DianaParser.GfxHeaderContext;
    if (!topLevelOfGfxMain) {
      throw CompileError.at(ctx, "gfx_close_after must be a top-level statement of gfx_main");
    }
    if (closeAfterSeen) {
      throw CompileError.at(ctx, "gfx_main can only have one gfx_close_after");
    }
    closeAfterSeen = true;
    if (!(ms instanceof DianaParser.IntExprContext i) || !i.INT().getText().endsWith("_u32")) {
      throw CompileError.at(
          ms, "ms must be a u32 literal like 1_250_u32, got '" + ms.getText() + "'");
    }
    long millis = intValue(i.INT().getText());

    line("let gfx_start_time = macroquad::time::get_time();");
    blank();
    line("loop {");
    depth++;
    line("macroquad::window::clear_background(" + GFX_BACKGROUND + ");");
    blank();
    for (var hook : hooks.values()) {
      hook.statement().forEach(this::visit);
      blank();
    }
    hooksEmitted = true;
    line("if macroquad::time::get_time() - gfx_start_time >= " + seconds(millis) + " {");
    block(ctx.statement());
    depth++;
    line("break;");
    depth--;
    line("}");
    blank();
    line("macroquad::window::next_frame().await;");
    depth--;
    line("}");
  }

  /**
   * A filled shape: f32 arguments, then a color, passed in order to macroquad::shapes::<shape>
   *
   * <p>call gfx_draw_rectangle with x: 30d0_f32, y: 30d0_f32, w: 60d0_f32, h: 40d0_f32, color:
   * "CBA6F7"_hex -> macroquad::shapes::draw_rectangle(30.0f32, ...,
   * macroquad::color::Color::from_hex(0xCBA6F7));
   *
   * <p>call gfx_draw_circle with x: 50d0_f32, y: 50d0_f32, r: 20d0_f32, color: "CBA6F7"_hex ->
   * macroquad::shapes::draw_circle(50.0f32, 50.0f32, 20.0f32, ...); x and y are the centre
   *
   * <p>call gfx_draw_ellipse with x: 576d0_f32, y: 324d0_f32, rx: 6d98_f32, ry: 4d39_f32, rotation:
   * 332d0_f32, color: "CDD6F4"_hex -> macroquad::shapes::draw_ellipse(...); x and y are the centre,
   * rx and ry the half-widths, rotation is clockwise in degrees (332 = 28 anticlockwise, as the
   * language has no minus sign)
   *
   * <p>gfx_draw_rectangle_lines and gfx_draw_circle_lines draw the outline only: the same arguments
   * as gfx_draw_rectangle and gfx_draw_circle, plus a line thickness before the color
   *
   * <p>call gfx_draw_triangle with x1: ..., y1: ..., x2: ..., y2: ..., x3: ..., y3: ..., color: ...
   * -> macroquad::shapes::draw_triangle(Vec2::new(x1, y1), ...); macroquad takes the corners as
   * points, so each x/y pair becomes one macroquad::math::Vec2
   *
   * <p>call gfx_draw_line with x1: ..., y1: ..., x2: ..., y2: ..., thickness: ..., color: ... ->
   * macroquad::shapes::draw_line(...), a straight line between two points
   */
  private void drawShape(
      DianaParser.CallContext ctx, List<DianaParser.ArgContext> args, String shape) {
    // Drawing outside gfx_render would happen once, before the frame loop clears the screen
    if (!insideHook(ctx, "gfx_render")) {
      throw CompileError.at(ctx, ctx.name.getText() + " is only allowed in gfx_render");
    }
    line("macroquad::shapes::" + shape + "(");
    depth++;
    boolean points = shape.equals("draw_triangle");
    for (int i = 0; i < args.size() - 1; i++) {
      var value = args.get(i).value;
      requireType(value, args.get(i).name.getText(), "f32");
      if (!points) {
        line(rust(value) + ",");
      } else if (i % 2 == 1) {
        var x = args.get(i - 1).value;
        line("macroquad::math::Vec2::new(" + rust(x) + ", " + rust(value) + "),");
      }
    }
    var color = args.get(args.size() - 1).value;
    if (!(color instanceof DianaParser.HexExprContext h)) {
      throw CompileError.at(
          color, "color must be a hex colour like \"CBA6F7\"_hex, got '" + color.getText() + "'");
    }
    line("macroquad::color::Color::from_hex(" + hexValue(h) + "),");
    depth--;
    line(");");
  }

  /** True when ctx sits (at any depth) in the body of the gfx hook with this name */
  private static boolean insideHook(org.antlr.v4.runtime.ParserRuleContext ctx, String hook) {
    for (var p = ctx.getParent(); p != null; p = p.getParent()) {
      if (p instanceof DianaParser.FunctionContext fn) {
        return fn.header() instanceof DianaParser.PlainHeaderContext h
            && h.name.getText().equals(hook);
      }
    }
    return false;
  }

  /** "CBA6F7"_hex -> 0xCBA6F7 */
  private static String hexValue(DianaParser.HexExprContext h) {
    String text = h.HEX().getText();
    return "0x" + text.substring(1, text.indexOf('"', 1));
  }

  private void windowConf(String title) {
    line("fn window_conf() -> macroquad::window::Conf {");
    depth++;
    line("macroquad::window::Conf {");
    depth++;
    line("window_title: \"" + title + "\".to_owned(),");
    line("window_width: " + GFX_WIDTH + ",");
    line("window_height: " + GFX_HEIGHT + ",");
    line("window_resizable: false,");
    line("fullscreen: false,");
    line("..Default::default()");
    depth--;
    line("}");
    depth--;
    line("}");
    blank();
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

  private void requireGfx(org.antlr.v4.runtime.ParserRuleContext ctx, String what) {
    if (!inGfx) {
      throw CompileError.at(ctx, what + " is only allowed in gfx_main or a gfx hook");
    }
  }

  /** `do <name>` must repeat the function's name (`main` for gfx_main) */
  private static void expectEnd(DianaParser.FunctionContext ctx, String name) {
    if (!name.equals(ctx.end.getText())) {
      throw CompileError.at(
          ctx.end,
          "function '"
              + name
              + "' must be closed with 'do "
              + name
              + "', not 'do "
              + ctx.end.getText()
              + "'");
    }
  }

  private static String rustName(DianaParser.FunctionContext fn) {
    return fn.header() instanceof DianaParser.PlainHeaderContext h ? h.name.getText() : "main";
  }

  private String rust(DianaParser.CondContext cond) {
    return switch (cond) {
      // gfx_key eq key_w -> macroquad::input::is_key_down(macroquad::input::KeyCode::W)
      case DianaParser.KeyDownCondContext k -> {
        requireGfx(k, "gfx_key");
        yield "macroquad::input::is_key_down(macroquad::input::KeyCode::" + keyCode(k.key) + ")";
      }
      default -> throw CompileError.at(cond, "unknown condition: " + cond.getText());
    };
  }

  /** key_w -> W, key_space -> Space */
  private static String keyCode(org.antlr.v4.runtime.Token key) {
    String text = key.getText();
    if (!text.startsWith("key_") || text.length() == "key_".length()) {
      throw CompileError.at(key, "expected a key like key_w, got '" + text + "'");
    }
    String name = text.substring("key_".length());
    return name.length() == 1
        ? name.toUpperCase()
        : Character.toUpperCase(name.charAt(0)) + name.substring(1);
  }

  private String rust(DianaParser.ExprContext expr) {
    return switch (expr) {
      // "..."_str -> "..."
      case DianaParser.StrExprContext s -> s.STR().getText().replaceFirst("_str$", "");
      // 10_i32 -> 10i32, 1_250_u32 -> 1250u32
      case DianaParser.IntExprContext i -> i.INT().getText().replace("_", "");
      // 30d0_f32 -> 30.0f32, 1_062d5_f64 -> 1062.5f64
      case DianaParser.FloatExprContext f -> f.FLT().getText().replace("_", "").replace('d', '.');
      case DianaParser.HexExprContext h ->
          throw CompileError.at(h, "a hex colour can only be a color argument");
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
        if (!to.equals("str") && !toNumber) {
          throw CompileError.at(
              c.type, "cannot cast to '" + to + "', expected str or a number type like i32");
        }
        if (toNumber && !NUMBER_TYPES.contains(from)) {
          throw CompileError.at(c, "cannot cast " + from + " to " + to);
        }
        if (from.equals("color")) {
          throw CompileError.at(c, "cannot cast color to " + to);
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
          !actual.equals("color")
              && (expected.equals("str")
                  || (NUMBER_TYPES.contains(actual) && NUMBER_TYPES.contains(expected)));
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

  /** 1_250_u32 -> 1250 (drops the suffix and digit separators) */
  private static long intValue(String literal) {
    return Long.parseLong(literal.substring(0, literal.lastIndexOf('_')).replace("_", ""));
  }

  /** 1250 ms -> "1.250" (seconds, as an f64 literal) */
  private static String seconds(long millis) {
    return String.format("%d.%03d", millis / 1000, millis % 1000);
  }

  public String getOutput() {
    return out.toString();
  }
}
