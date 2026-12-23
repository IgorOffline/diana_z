package diana;

import compiler.CompileError;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** The functions a file defines with def: what they take and give back, and who calls them */
final class DianaFunctions {

  /** number_i32 in the first line of a def; the name of found_i32? is found? */
  record Named(String name, String type, Token at) {}

  /**
   * @param at where its def starts
   */
  record Signature(String name, List<Named> params, List<Named> rets, Token at) {}

  private final Map<String, Signature> functions = new HashMap<>();

  /** What each def, program and shared val calls, and where it does so first */
  private final Map<ParserRuleContext, Map<String, Token>> calls = new LinkedHashMap<>();

  private final Map<String, ParserRuleContext> defs = new HashMap<>();

  DianaFunctions() {}

  /** For an expect_fail, which can use the functions of the file it is in */
  DianaFunctions(DianaFunctions around) {
    functions.putAll(around.functions);
    calls.putAll(around.calls);
    defs.putAll(around.defs);
  }

  /** The functions written before this token */
  List<Signature> above(Token at) {
    return functions.values().stream()
        .filter(function -> function.at.getTokenIndex() < at.getTokenIndex())
        .toList();
  }

  /** def divide_fn: dividend_i32, divisor_i32 ret quotient_i32, remainder_i32 */
  void define(DianaParser.DefContext ctx) {
    DianaNames.checkFn(ctx.title);
    if (ctx.RET() != null && ctx.rets == null) {
      throw CompileError.at(
          ctx.RET().getSymbol(),
          "ret needs what the function gives back, like doubled_i32;"
              + " leave ret out when that is nothing");
    }
    String name = ctx.title.getText();
    functions.put(name, new Signature(name, named(ctx.params), named(ctx.rets), ctx.start));
    defs.put(name, ctx);
  }

  Signature get(String name) {
    return functions.get(name);
  }

  /** The function a call is for, once the call is noted */
  Signature called(DianaParser.FnCallContext ctx, ParserRuleContext caller) {
    Token at = ctx.FN().getSymbol();
    Signature function = functions.get(at.getText());
    if (function == null) {
      throw CompileError.at(at, "unknown function '" + at.getText() + "'");
    }
    calls.computeIfAbsent(caller, c -> new LinkedHashMap<>()).putIfAbsent(function.name, at);
    return function;
  }

  /**
   * A file is read from top to bottom, and a program or a shared val runs where it is written: the
   * functions it uses, and the ones those use in turn, have to be above it. Functions themselves
   * can use each other in any order
   *
   * @param items the file, or the expect_fail in it, whose programs and vals are looked at
   */
  void checkOrder(DianaParser.ItemsContext items) {
    calls.forEach((caller, called) -> {
      if (caller instanceof DianaParser.DefContext || caller.getParent() != items) {
        return;
      }
      called.forEach((name, at) -> {
        String late = firstBelow(caller, name);
        if (late != null) {
          throw CompileError.at(
              at,
              (late.equals(name) ? name + " is" : name + " uses " + late + ", which is")
                  + " written further down, so it cannot be used yet");
        }
      });
    });
  }

  /** The first function that is below the caller, among this one and all it uses */
  private String firstBelow(ParserRuleContext caller, String name) {
    Set<String> seen = new HashSet<>(Set.of(name));
    var next = new ArrayDeque<>(seen);
    while (!next.isEmpty()) {
      String function = next.remove();
      if (functions.get(function).at.getTokenIndex() > caller.start.getTokenIndex()) {
        return function;
      }
      for (String used : calls.getOrDefault(defs.get(function), Map.of()).keySet()) {
        if (seen.add(used)) {
          next.add(used);
        }
      }
    }
    return null;
  }

  /** The call's values in the order of the function's parameters, however they were written */
  static List<DianaParser.ValueContext> arguments(
      Signature function, DianaParser.FnCallContext ctx) {
    List<Named> params = function.params;
    List<DianaParser.FnArgContext> args = ctx.fnArg();
    if (args.size() != params.size()) {
      throw CompileError.at(
          ctx, function.name + " takes " + count(params, "nothing") + ", got " + args.size());
    }
    var values = new DianaParser.ValueContext[params.size()];
    boolean byName = false;
    for (int i = 0; i < args.size(); i++) {
      DianaParser.FnArgContext arg = args.get(i);
      if (arg.title == null && byName) {
        throw CompileError.at(arg, "after a value with a name, the others need theirs too");
      }
      byName |= arg.title != null;
      int slot = byName ? indexOf(params, arg.title.getText()) : i;
      if (slot < 0) {
        throw CompileError.at(
            arg,
            function.name
                + " takes "
                + count(params, "nothing")
                + ", not '"
                + arg.title.getText()
                + "'");
      }
      if (values[slot] != null) {
        throw CompileError.at(arg, "'" + params.get(slot).name + "' already has a value");
      }
      values[slot] = arg.value();
    }
    // As many values as parameters, each for another one: none is left without
    return Arrays.asList(values);
  }

  /**
   * ret quotient, remainder: last -> the vals quotient and last, in the order the function gives
   * them back
   */
  static List<Named> returned(Signature function, DianaParser.RetStmtContext ctx) {
    var vals = new Named[function.rets.size()];
    for (var item : ctx.retValue()) {
      String name = item.slot.getText();
      int slot = indexOf(function.rets, name);
      if (slot < 0) {
        throw CompileError.at(
            item,
            function.name
                + " gives back "
                + count(function.rets, "nothing")
                + ", not '"
                + name
                + "'"
                + (function.rets.stream()
                        .anyMatch(r -> name.equals(DianaTypes.write(r.name, r.type)))
                    ? " (ret leaves the type out)"
                    : ""));
      }
      if (vals[slot] != null) {
        throw CompileError.at(item, "'" + name + "' is given back twice");
      }
      Token val = item.val == null ? item.slot : item.val;
      if (item.val != null && val.getText().equals(name)) {
        throw CompileError.at(item, "'" + name + ": " + name + "' is written " + name);
      }
      vals[slot] = new Named(val.getText(), function.rets.get(slot).type, val);
    }
    for (int i = 0; i < vals.length; i++) {
      if (vals[i] == null) {
        throw CompileError.at(ctx, "ret is missing '" + function.rets.get(i).name + "'");
      }
    }
    return List.of(vals);
  }

  /** Whether every way through these statements ends with a ret */
  static boolean alwaysReturns(List<DianaParser.StatementContext> statements) {
    if (statements.isEmpty()) {
      return false;
    }
    DianaParser.StatementContext last = statements.get(statements.size() - 1);
    DianaParser.IfStmtContext branches = last.ifStmt();
    return last.retStmt() != null
        || branches != null
            && branches.elseBlock() != null
            && alwaysReturns(branches.statement())
            && alwaysReturns(branches.elseBlock().statement());
  }

  /** 2 values (quotient, remainder) */
  static String count(List<Named> named, String none) {
    if (named.isEmpty()) {
      return none;
    }
    return named.size()
        + (named.size() == 1 ? " value (" : " values (")
        + named.stream().map(Named::name).collect(Collectors.joining(", "))
        + ")";
  }

  private static int indexOf(List<Named> named, String name) {
    return named.stream().map(Named::name).toList().indexOf(name);
  }

  /** dividend_i32, divisor_i32 */
  private static List<Named> named(DianaParser.TypedNamesContext ctx) {
    List<Named> all = new ArrayList<>();
    for (var typedName : ctx == null ? List.<DianaParser.TypedNameContext>of() : ctx.typedName()) {
      String text = typedName.getText();
      DianaTypes.Read read = DianaTypes.read(text);
      if (read == null) {
        throw CompileError.at(
            typedName,
            "'"
                + text
                + "' needs its type, like number_i32"
                + (text.matches(".*(_str\\?|_ara_str\\??)")
                    ? "; a str is never missing, or in an array"
                    : ""));
      }
      String name = read.name();
      DianaNames.checkVal(typedName.start, name);
      if (all.stream().anyMatch(n -> DianaTypes.base(n.name).equals(DianaTypes.base(name)))) {
        throw CompileError.at(typedName, "'" + name + "' is there twice");
      }
      all.add(new Named(name, read.type(), typedName.start));
    }
    return all;
  }
}
