package diana;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.LinkedList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Queue;
import java.util.Set;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** The functions a file defines with def: what they take and give back, and who calls them */
final class DianaFunction {

  /** A value a def takes or gives back, such as number_i32; the name of found_i32? is found? */
  static class Named {
    final String name;
    final String type;
    final Token at;

    private Named(String name, String type, Token at) {
      this.name = name;
      this.type = type;
      this.at = at;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<String> name = Optional.empty();
      private Optional<String> type = Optional.empty();
      private Optional<Token> at = Optional.empty();

      Builder name(String name) {
        this.name = Optional.of(name);
        return this;
      }

      Builder type(String type) {
        this.type = Optional.of(type);
        return this;
      }

      Builder at(Token at) {
        this.at = Optional.of(at);
        return this;
      }

      Named build() {
        if (!name.isPresent() || !type.isPresent() || !at.isPresent()) {
          throw new IllegalStateException("a Named needs its name, type and at");
        }
        return new Named(name.get(), type.get(), at.get());
      }
    }
  }

  /** The first line of a def */
  static class Signature {
    final String name;
    final List<Named> params;
    final List<Named> rets;

    final Token at;

    private Signature(String name, List<Named> params, List<Named> rets, Token at) {
      this.name = name;
      this.params = params;
      this.rets = rets;
      this.at = at;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<String> name = Optional.empty();
      private Optional<List<Named>> params = Optional.empty();
      private Optional<List<Named>> rets = Optional.empty();
      private Optional<Token> at = Optional.empty();

      Builder name(String name) {
        this.name = Optional.of(name);
        return this;
      }

      Builder params(List<Named> params) {
        this.params = Optional.of(params);
        return this;
      }

      Builder rets(List<Named> rets) {
        this.rets = Optional.of(rets);
        return this;
      }

      Builder at(Token at) {
        this.at = Optional.of(at);
        return this;
      }

      Signature build() {
        if (!name.isPresent() || !params.isPresent() || !rets.isPresent() || !at.isPresent()) {
          throw new IllegalStateException("a Signature needs its name, params, rets and at");
        }
        return new Signature(name.get(), params.get(), rets.get(), at.get());
      }
    }
  }

  private final Map<String, Signature> functions = new HashMap<String, Signature>();

  /** What each def, program and shared val calls, and where it does so first */
  private final Map<ParserRuleContext, Map<String, Token>> calls =
      new LinkedHashMap<ParserRuleContext, Map<String, Token>>();

  private final Map<String, ParserRuleContext> defs = new HashMap<String, ParserRuleContext>();

  DianaFunction() {}

  /** For an expect_fail, which can use the functions of the file it is in */
  DianaFunction(DianaFunction around) {
    functions.putAll(around.functions);
    calls.putAll(around.calls);
    defs.putAll(around.defs);
  }

  List<Signature> above(Token at) {
    List<Signature> above = new ArrayList<Signature>();
    for (Signature function : functions.values()) {
      if (isBefore(function.at, at)) {
        above.add(function);
      }
    }
    return above;
  }

  private static boolean isBefore(Token first, Token second) {
    return first.getTokenIndex() < second.getTokenIndex();
  }

  /** def divide_fn: dividend_i32, divisor_i32 ret quotient_i32, remainder_i32 */
  void define(DianaParser.DefContext ctx) {
    DianaName.checkFn(ctx.title);
    if (Tree.has(ctx.RET()) && !Tree.has(ctx.rets)) {
      throw CompileError.at(
          ctx.RET().getSymbol(),
          "ret needs what the function gives back, like doubled_i32;"
              + " leave ret out when that is nothing");
    }
    String name = ctx.title.getText();
    functions.put(
        name,
        new Signature.Builder()
            .name(name)
            .params(named(Optional.ofNullable(ctx.params)))
            .rets(named(Optional.ofNullable(ctx.rets)))
            .at(ctx.start)
            .build());
    defs.put(name, ctx);
  }

  Signature get(String name) {
    return functions.get(name);
  }

  Signature called(DianaParser.FnCallContext ctx, ParserRuleContext caller) {
    Token at = ctx.FN().getSymbol();
    if (!functions.containsKey(at.getText())) {
      throw CompileError.at(at, "unknown function '" + at.getText() + "'");
    }
    Signature function = functions.get(at.getText());
    if (!calls.containsKey(caller)) {
      calls.put(caller, new LinkedHashMap<String, Token>());
    }
    Map<String, Token> called = calls.get(caller);
    if (!called.containsKey(function.name)) {
      called.put(function.name, at);
    }
    return function;
  }

  /**
   * A file is read from top to bottom, and a program or a shared val runs where it is written: the
   * functions it uses, and the ones those use in turn, have to be above it; functions themselves
   * can use each other in any order
   *
   * @param items the file, or the expect_fail in it, whose programs and vals are looked at
   */
  void checkOrder(DianaParser.ItemsContext items) {
    for (ParserRuleContext caller : calls.keySet()) {
      if (caller instanceof DianaParser.DefContext || caller.getParent() != items) {
        continue;
      }
      Map<String, Token> called = calls.get(caller);
      for (String name : called.keySet()) {
        Optional<String> below = firstBelow(caller, name);
        if (below.isPresent()) {
          String late = below.get();
          String what = late.equals(name) ? name + " is" : name + " uses " + late + ", which is";
          throw CompileError.at(
              called.get(name), what + " written further down, so it cannot be used yet");
        }
      }
    }
  }

  /** The first function that is below the caller, among this one and all it uses */
  private Optional<String> firstBelow(ParserRuleContext caller, String name) {
    Set<String> seen = new HashSet<String>();
    Queue<String> next = new LinkedList<String>();
    seen.add(name);
    next.add(name);
    while (!next.isEmpty()) {
      String function = next.remove();
      if (isBefore(caller.start, functions.get(function).at)) {
        return Optional.of(function);
      }
      if (!calls.containsKey(defs.get(function))) {
        continue;
      }
      for (String used : calls.get(defs.get(function)).keySet()) {
        if (seen.add(used)) {
          next.add(used);
        }
      }
    }
    return Optional.empty();
  }

  /** The call's values in the order of the function's parameters, however they were written */
  static List<DianaParser.ValueContext> arguments(
      Signature function, DianaParser.FnCallContext ctx) {
    List<Named> params = function.params;
    List<DianaParser.FnArgContext> args = ctx.fnArg();
    if (args.size() != params.size()) {
      throw CompileError.at(
          ctx, function.name + " takes " + count(params) + ", got " + args.size());
    }
    DianaParser.ValueContext[] values = new DianaParser.ValueContext[params.size()];
    boolean[] isGiven = new boolean[params.size()];
    boolean byName = false;
    for (int i = 0; i < args.size(); i++) {
      DianaParser.FnArgContext arg = args.get(i);
      if (!Tree.has(arg.title) && byName) {
        throw CompileError.at(arg, "after a value with a name, the others need theirs too");
      }
      if (Tree.has(arg.title)) {
        byName = true;
      }
      int slot = byName ? indexOf(params, arg.title.getText()) : i;
      if (slot < 0) {
        throw CompileError.at(
            arg, function.name + " takes " + count(params) + ", not '" + arg.title.getText() + "'");
      }
      if (isGiven[slot]) {
        throw CompileError.at(arg, "'" + params.get(slot).name + "' already has a value");
      }
      values[slot] = arg.value();
      isGiven[slot] = true;
    }
    // There are as many values as parameters, and no parameter got two, so none is left without
    return Arrays.asList(values);
  }

  /**
   * ret quotient, remainder: last -> the vals quotient and last, in the order the function gives
   * them back
   */
  static List<Named> returned(Signature function, DianaParser.RetStmtContext ctx) {
    Named[] vals = new Named[function.rets.size()];
    boolean[] isGiven = new boolean[vals.length];
    for (DianaParser.RetValueContext item : ctx.retValue()) {
      String name = item.slot.getText();
      int slot = indexOf(function.rets, name);
      if (slot < 0) {
        String hint = isWithType(function.rets, name) ? " (ret leaves the type out)" : "";
        throw CompileError.at(
            item,
            function.name + " gives back " + count(function.rets) + ", not '" + name + "'" + hint);
      }
      if (isGiven[slot]) {
        throw CompileError.at(item, "'" + name + "' is given back twice");
      }
      Token val = Tree.has(item.val) ? item.val : item.slot;
      if (Tree.has(item.val) && val.getText().equals(name)) {
        throw CompileError.at(item, "'" + name + ": " + name + "' is written " + name);
      }
      vals[slot] =
          new Named.Builder()
              .name(val.getText())
              .type(function.rets.get(slot).type)
              .at(val)
              .build();
      isGiven[slot] = true;
    }
    for (int i = 0; i < vals.length; i++) {
      if (!isGiven[i]) {
        throw CompileError.at(ctx, "ret is missing '" + function.rets.get(i).name + "'");
      }
    }
    return Arrays.asList(vals);
  }

  private static boolean isWithType(List<Named> named, String text) {
    for (Named one : named) {
      if (text.equals(DianaType.write(one.name, one.type))) {
        return true;
      }
    }
    return false;
  }

  static boolean alwaysReturns(List<DianaParser.StatementContext> statements) {
    if (statements.isEmpty()) {
      return false;
    }
    DianaParser.StatementContext last = statements.get(statements.size() - 1);
    if (Tree.has(last.retStmt())) {
      return true;
    }
    if (!Tree.has(last.ifStmt()) || !Tree.has(last.ifStmt().elseBlock())) {
      return false;
    }
    DianaParser.IfStmtContext branches = last.ifStmt();
    for (DianaParser.ElseIfContext elseIf : branches.elseIf()) {
      if (!alwaysReturns(elseIf.statement())) {
        return false;
      }
    }
    return alwaysReturns(branches.statement()) && alwaysReturns(branches.elseBlock().statement());
  }

  /** 2 values (quotient, remainder), 1 value (sum), or nothing */
  static String count(List<Named> named) {
    if (named.isEmpty()) {
      return "nothing";
    }
    String values = named.size() == 1 ? " value (" : " values (";
    return named.size() + values + String.join(", ", names(named)) + ")";
  }

  static List<String> names(List<Named> named) {
    List<String> names = new ArrayList<String>();
    for (Named one : named) {
      names.add(one.name);
    }
    return names;
  }

  static List<String> types(List<Named> named) {
    List<String> types = new ArrayList<String>();
    for (Named one : named) {
      types.add(one.type);
    }
    return types;
  }

  private static int indexOf(List<Named> named, String name) {
    return names(named).indexOf(name);
  }

  /** dividend_i32, divisor_i32 -> dividend and divisor, both i32, once their names are checked */
  private static List<Named> named(Optional<DianaParser.TypedNamesContext> names) {
    List<Named> all = new ArrayList<Named>();
    if (!names.isPresent()) {
      return all;
    }
    for (DianaParser.TypedNameContext typedName : names.get().typedName()) {
      String text = typedName.getText();
      Optional<DianaType.Read> found = DianaType.read(text);
      if (!found.isPresent()) {
        boolean isStr = text.matches(".*(_str\\?|_ara_str\\??)");
        throw CompileError.at(
            typedName,
            "'"
                + text
                + "' needs its type, like number_i32"
                + (isStr ? "; a str is never missing, or in an array" : ""));
      }
      DianaType.Read read = found.get();
      DianaName.checkVal(typedName.start, read.name);
      for (Named other : all) {
        if (DianaType.base(other.name).equals(DianaType.base(read.name))) {
          throw CompileError.at(typedName, "'" + read.name + "' is there twice");
        }
      }
      all.add(new Named.Builder().name(read.name).type(read.type).at(typedName.start).build());
    }
    return all;
  }
}
