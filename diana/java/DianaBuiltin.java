package diana;

import compiler.CompileError;
import compiler.Tree;
import java.util.Arrays;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/** The functions, hooks and keys that Diana has itself, and what they need */
final class DianaBuiltin {
  /** The crate the gfx interface comes from */
  static final String SPI = "diana_program_spi::";

  /** Built-in functions and their named arguments, in the order they must be given */
  private static final Map<String, List<String>> BUILTINS = new HashMap<String, List<String>>();

  /** Each gfx_draw_<shape> and the Painter method it calls */
  static final Map<String, String> DRAWS = new HashMap<String, String>();

  /** What a function that draws gets to draw with */
  static final String PAINTER = "gfx_painter: &mut dyn " + SPI + "Painter";

  /** The functions a gfx_main runs while its window is open, and the parameter each one gets */
  static final Map<String, String> HOOKS = new HashMap<String, String>();

  /** key_w -> W, key_0 -> Digit0, key_space -> Space, key_up -> Up, ... */
  private static final Map<String, String> KEYS = new HashMap<String, String>();

  static {
    BUILTINS.put("print_line", Arrays.asList("s"));
    BUILTINS.put("gfx_close_after", Arrays.asList("ms"));
    BUILTINS.put("gfx_next_slide_after", Arrays.asList("ms"));

    addDraw("rectangle", "x", "y", "w", "h", "color");
    addDraw("rectangle_lines", "x", "y", "w", "h", "thickness", "color");
    addDraw("circle", "x", "y", "r", "color");
    addDraw("circle_lines", "x", "y", "r", "thickness", "color");
    addDraw("ellipse", "x", "y", "rx", "ry", "rotation", "color");
    addDraw("triangle", "x1", "y1", "x2", "y2", "x3", "y3", "color");
    addDraw("line", "x1", "y1", "x2", "y2", "thickness", "color");

    HOOKS.put("gfx_render", PAINTER);
    HOOKS.put("gfx_key_down", "gfx_keyboard: &dyn " + SPI + "Keyboard");

    for (char c = 'a'; c <= 'z'; c++) {
      KEYS.put("key_" + c, String.valueOf(Character.toUpperCase(c)));
    }
    for (char c = '0'; c <= '9'; c++) {
      KEYS.put("key_" + c, "Digit" + c);
    }
    String[] named = {"space", "enter", "escape", "tab", "up", "down", "left", "right"};
    for (String key : named) {
      KEYS.put("key_" + key, Character.toUpperCase(key.charAt(0)) + key.substring(1));
    }
  }

  private static void addDraw(String shape, String... params) {
    BUILTINS.put("gfx_draw_" + shape, Arrays.asList(params));
    DRAWS.put("gfx_draw_" + shape, shape);
  }

  /** The ms of a slideshow's gfx_next_slide_after, the statement before gfx_close_after */
  static DianaParser.ValueContext nextSlideAfter(DianaParser.FunctionContext gfxMain) {
    List<DianaParser.StatementContext> statements = gfxMain.statement();
    boolean isFound =
        statements.size() >= 2
            && Tree.has(statements.get(statements.size() - 2).call())
            && statements
                .get(statements.size() - 2)
                .call()
                .title
                .getText()
                .equals("gfx_next_slide_after");
    if (!isFound) {
      throw CompileError.at(
          statements.get(statements.size() - 1),
          "with more than one gfx_slide, gfx_main needs"
              + " call gfx_next_slide_after with ms: ..._u32 right before gfx_close_after");
    }
    DianaParser.CallContext call = statements.get(statements.size() - 2).call();
    requireNoBlock(call);
    return checkArgs(call).get(0).value();
  }

  static void requireNoBlock(DianaParser.CallContext ctx) {
    if (Tree.has(ctx.DI())) {
      throw CompileError.at(
          ctx.DI().getSymbol(), "only gfx_close_after takes a 'with di ... do' block");
    }
  }

  /** The call's arguments, once they are checked against the built-in's parameters */
  static List<DianaParser.ArgContext> checkArgs(DianaParser.CallContext ctx) {
    String name = ctx.title.getText();
    if (!BUILTINS.containsKey(name)) {
      throw CompileError.at(ctx.title, "unknown function '" + name + "'");
    }
    List<String> params = BUILTINS.get(name);
    List<DianaParser.ArgContext> args = Collections.emptyList();
    if (Tree.has(ctx.args())) {
      args = ctx.args().arg();
    }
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

  /** gfx_key is key_w -> gfx_keyboard.is_down(Key::W) */
  static String keyDown(DianaParser.KeyDownCondContext ctx) {
    if (!DianaHeader.insideHook(ctx, "gfx_key_down")) {
      throw CompileError.at(ctx, "gfx_key is only allowed in gfx_key_down");
    }
    if (!KEYS.containsKey(ctx.key.getText())) {
      throw CompileError.at(
          ctx.key,
          "unknown key '"
              + ctx.key.getText()
              + "', expected key_a to key_z, key_0 to key_9, key_space, key_enter,"
              + " key_escape, key_tab, key_up, key_down, key_left or key_right");
    }
    return "gfx_keyboard.is_down(" + SPI + "Key::" + KEYS.get(ctx.key.getText()) + ")";
  }

  /** A call's block is closed with `do <the function's name>` */
  static void expectCallEnd(DianaParser.CallContext ctx) {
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
}
