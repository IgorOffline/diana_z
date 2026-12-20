package diana;

import jantlr.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

/** Emits Rust source from a Diana parse tree */
public class DianaVisitor extends DianaParserBaseVisitor<Void> {

  private static final String INDENT = "    ";

  /** Built-in functions and their named arguments, in the order they must be given */
  private static final Map<String, List<String>> BUILTINS = Map.of("print_line", List.of("s"));

  /** Number types a value can be cast to with `as` (a value can also be cast to str) */
  private static final Set<String> NUMBER_TYPES =
      Set.of(
          "i8", "i16", "i32", "i64", "i128", "isize", "u8", "u16", "u32", "u64", "u128", "usize",
          "f32", "f64");

  /** --module: functions become `pub fn`, so diana can call them */
  private final boolean module;

  private final StringBuilder out = new StringBuilder();

  private int depth = 0;

  /** Type of every `val` declared so far in the current function: str, i32, f32, ... */
  private final Map<String, String> vals = new HashMap<>();

  public DianaVisitor() {
    this(false);
  }

  public DianaVisitor(boolean module) {
    this.module = module;
  }

  @Override
  public Void visitFile(DianaParser.FileContext ctx) {
    Map<String, Integer> defined = new HashMap<>();
    for (var fn : ctx.function()) {
      String name = fn.name.getText();
      Integer first = defined.putIfAbsent(name, fn.start.getLine());
      if (first != null) {
        throw CompileError.at(fn, "function '" + name + "' already defined on line " + first);
      }
    }

    for (var fn : ctx.function()) {
      visit(fn);
    }
    return null;
  }

  /** `name di ... do name` -> fn name() { ... } */
  @Override
  public Void visitFunction(DianaParser.FunctionContext ctx) {
    vals.clear();
    String name = ctx.name.getText();
    expectEnd(ctx, name);
    line((module ? "pub fn " : "fn ") + name + "() {");
    block(ctx.statement());
    line("}");
    return null;
  }

  /**
   * call <function> [with name: value, ...]:
   * checks the arguments against the function's parameters,
   * then emits the built-in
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

    switch (name) {
      case "print_line" -> printLine(args.get(0).value);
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

  /** `do <name>` must repeat the function's name */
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

  private String rust(DianaParser.ExprContext expr) {
    return switch (expr) {
      // "..."_str -> "..."
      case DianaParser.StrExprContext s -> s.STR().getText().replaceFirst("_str$", "");
      // 10_i32 -> 10i32, 1_250_u32 -> 1250u32
      case DianaParser.IntExprContext i -> i.INT().getText().replace("_", "");
      // 30d0_f32 -> 30.0f32, 1_062d5_f64 -> 1062.5f64
      case DianaParser.FloatExprContext f -> f.FLT().getText().replace("_", "").replace('d', '.');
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

  /** The type of a value: str, or a number type like i32 or f32 */
  private String type(DianaParser.ExprContext expr) {
    return switch (expr) {
      case DianaParser.StrExprContext s -> "str";
      case DianaParser.IntExprContext i -> suffix(i.INT().getText());
      case DianaParser.FloatExprContext f -> suffix(f.FLT().getText());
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
          expected.equals("str")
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
