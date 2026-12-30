package diana;

import compiler.CompileError;
import compiler.RustName;
import compiler.Tree;
import diana.DianaFunction.Named;
import diana.DianaFunction.Signature;
import diana.DianaOperation.Typed;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;

/**
 * Writes values, operations, questions and calls of functions in Rust, once their types are checked
 */
final class DianaCalculation {
  final DianaFunction functions;

  /** The def, program or shared val that is being translated */
  ParserRuleContext current;

  private final DianaScope scope;

  DianaCalculation(DianaFunction functions, DianaScope scope) {
    this.functions = functions;
    this.scope = scope;
  }

  String ret(DianaParser.RetStmtContext ctx) {
    if (!(current instanceof DianaParser.DefContext)) {
      throw CompileError.at(ctx, "ret is only allowed in a def");
    }
    DianaParser.DefContext def = (DianaParser.DefContext) current;
    List<String> values = new ArrayList<String>();
    for (Named ret : DianaFunction.returned(functions.get(def.title.getText()), ctx)) {
      DianaVal val = scope.find(ret.name, ret.at, "val");
      if (!DianaType.fits(val.type, ret.type)) {
        throw CompileError.at(
            ret.at, "'" + ret.name + "' is " + val.type + ", and ret needs " + ret.type + " here");
      }
      values.add(DianaType.as(ret.type, val.type, val.given()));
    }
    return values.isEmpty() ? "return" : "return " + DianaType.tuple(values);
  }

  String callRust(Signature function, DianaParser.FnCallContext ctx) {
    List<DianaParser.ValueContext> args = DianaFunction.arguments(function, ctx);
    List<String> values = new ArrayList<String>();
    for (int i = 0; i < args.size(); i++) {
      Named param = function.params.get(i);
      Typed arg = typed(args.get(i));
      if (!DianaType.fits(arg.type, param.type)) {
        requireType(args.get(i), param.name, param.type);
      }
      values.add(DianaType.as(param.type, arg.type, arg.rust));
    }
    return function.name + "(" + String.join(", ", values) + ")";
  }

  /** The end of a for that counts, once both of its ends are checked */
  String end(DianaParser.ForStmtContext ctx, Typed from) {
    Typed to = typed(ctx.to);
    if (DianaType.isAra(from.type)) {
      throw CompileError.at(ctx.to, "for goes through a whole array, so leave to out");
    }
    if (!DianaLiteral.isWhole(from.type)) {
      throw CompileError.at(from.at, "for counts in whole numbers, not in " + from.type);
    }
    requireType(ctx.to, "to", from.type);
    // Only when both are written out: a val can be past the end for a good reason
    boolean areWritten =
        ctx.from instanceof DianaParser.NumValueContext
            && ctx.to instanceof DianaParser.NumValueContext;
    if (areWritten
        && DianaLiteral.whole(ctx.from.start).compareTo(DianaLiteral.whole(ctx.to.start)) > 0) {
      throw CompileError.at(
          ctx.to,
          "for only counts up, so it never gets from "
              + ctx.from.getText()
              + " to "
              + ctx.to.getText()
              + " (count down with a var and a while)");
    }
    return to.rust;
  }

  /**
   * What an if or a while asks, which has to be true or false: less a_i32 b_i32; so found_i32? to
   * number -> let Some(number) = found; no found_i32? -> found.is_none()
   */
  String question(String asks, DianaParser.QuestionContext ctx) {
    if (ctx instanceof DianaParser.SoQuestionContext) {
      DianaParser.SoQuestionContext so = (DianaParser.SoQuestionContext) ctx;
      return "let Some(" + found(so).get().rust + ") = " + source(so.source()).rust;
    }
    Typed answer;
    if (ctx instanceof DianaParser.ValueQuestionContext) {
      answer = typed(((DianaParser.ValueQuestionContext) ctx).value());
    } else if (ctx instanceof DianaParser.OperationQuestionContext) {
      DianaParser.OperationContext asked = ((DianaParser.OperationQuestionContext) ctx).operation();
      if (Tree.has(asked.SO())) {
        throw CompileError.at(
            asked, "so needs a name for what is there, like so found_i32? to number");
      }
      answer = operation(asked, Optional.<Typed>empty());
    } else {
      throw CompileError.at(ctx, "unknown question: " + ctx.getText());
    }
    if (!answer.type.equals("bool")) {
      throw CompileError.at(
          ctx, asks + " needs true or false, and '" + ctx.start.getText() + "' is " + answer.type);
    }
    return answer.rust;
  }

  /** The val that so found_i32? to number has for its block, and empty for any other question */
  Optional<DianaVal> found(DianaParser.QuestionContext ctx) {
    if (!(ctx instanceof DianaParser.SoQuestionContext)) {
      return Optional.empty();
    }
    DianaParser.SoQuestionContext so = (DianaParser.SoQuestionContext) ctx;
    String type = DianaType.inner(DianaOperation.checkOptional(source(so.source())).type);
    String name = scope.newName(so.name());
    DianaName.checkKind(so.name().start, name, type);
    return Optional.of(
        new DianaVal.Builder().name(name).type(type).rust(RustName.of(name)).isVar(false).build());
  }

  private Typed source(DianaParser.SourceContext ctx) {
    if (Tree.has(ctx.value())) {
      return typed(ctx.value());
    }
    if (Tree.has(ctx.fnCall())) {
      return single(ctx.fnCall());
    }
    return operation(ctx.operation(), Optional.<Typed>empty());
  }

  private Typed single(DianaParser.FnCallContext ctx) {
    Signature function = functions.called(ctx, current);
    if (function.rets.size() != 1) {
      throw CompileError.at(
          ctx,
          function.name
              + " gives back "
              + DianaFunction.count(function.rets)
              + ", and one is needed here");
    }
    return Typed.answer(function.rets.get(0).type, callRust(function, ctx), ctx.start);
  }

  DianaAnswer answer(DianaParser.CalculationContext ctx, DianaParser.NamesContext names) {
    int wanted = names.name().size();
    if (!Tree.has(ctx.fnCall())) {
      if (wanted > 1) {
        throw CompileError.at(names.name(1), "only a function can give more than one value");
      }
    } else {
      Signature function = functions.called(ctx.fnCall(), current);
      List<Named> rets = function.rets;
      if (rets.size() != wanted) {
        throw CompileError.at(
            ctx,
            function.name
                + " gives back "
                + DianaFunction.count(rets)
                + ", and there "
                + (wanted == 1 ? "is 1 name" : "are " + wanted + " names")
                + " for that");
      }
      for (int i = 0; i < wanted; i++) {
        DianaName.checkKind(names.name(i).start, names.name(i).getText(), rets.get(i).type);
      }
      if (wanted > 1) {
        if (!ctx.operation().isEmpty()) {
          throw CompileError.at(
              ctx.THEN(0).getSymbol(),
              "then goes on with one value, and " + function.name + " gives back " + wanted);
        }
        return new DianaAnswer(DianaFunction.types(rets), callRust(function, ctx.fnCall()));
      }
    }
    Typed value = calculation(ctx);
    // A value that is there can go in a val that may miss it: val found? to 5_i32
    String name = names.name(0).getText();
    boolean isSo =
        name.endsWith("?") && !DianaType.isOptional(value.type) && !value.type.equals("str");
    String type = isSo ? value.type + "?" : value.type;
    DianaName.checkKind(names.name(0).start, name, type);
    return new DianaAnswer(Arrays.asList(type), DianaType.as(type, value.type, value.rust));
  }

  /** math_add 1_i32 2_i32 then math_mul 3_i32 -> mul(&add(&1i32, &[&2i32]).to_i32(), &[&3i32]) */
  private Typed calculation(DianaParser.CalculationContext ctx) {
    List<DianaParser.OperationContext> steps = ctx.operation();
    Optional<Typed> soFar = Optional.empty();
    if (Tree.has(ctx.value())) {
      soFar = Optional.of(typed(ctx.value()));
      if (Tree.has(ctx.fallback())) {
        soFar = Optional.of(orElse(DianaOperation.checkOptional(soFar.get()), ctx.fallback()));
      }
    } else if (Tree.has(ctx.fnCall())) {
      soFar = Optional.of(single(ctx.fnCall()));
    }
    for (DianaParser.OperationContext step : steps) {
      if (soFar.isPresent()
          && !DianaType.isSingle(soFar.get().type)
          && !soFar.get().type.equals("str")) {
        throw CompileError.at(
            step.op,
            "then goes on with one value, and what comes before it is " + soFar.get().type);
      }
      soFar = Optional.of(operation(step, soFar));
    }
    return soFar.get();
  }

  /**
   * found_i32? else 0_i32 -> found.unwrap_or(0i32); a function is only used when the value is
   * missing, and with a ret that is when this function ends
   */
  private Typed orElse(Typed value, DianaParser.FallbackContext ctx) {
    String type = DianaType.inner(value.type);
    if (Tree.has(ctx.retStmt())) {
      String rust =
          "match " + value.rust + " { Some(value) => value, None => " + ret(ctx.retStmt()) + " }";
      return Typed.answer(type, rust, ctx.start);
    }
    Typed other;
    String method;
    if (Tree.has(ctx.value())) {
      other = typed(ctx.value());
      method = ".unwrap_or(";
    } else {
      other = single(ctx.fnCall());
      method = ".unwrap_or_else(|| ";
    }
    if (!other.type.equals(type)) {
      throw CompileError.at(
          ctx, "else needs " + type + " like the value before it, got " + other.type);
    }
    return Typed.answer(type, value.receiver() + method + other.rust + ")", ctx.start);
  }

  private Typed operation(DianaParser.OperationContext ctx, Optional<Typed> soFar) {
    return DianaOperation.apply(ctx.op, soFar, typed(ctx.value()));
  }

  List<Typed> typed(List<DianaParser.ValueContext> values) {
    List<Typed> all = new ArrayList<Typed>();
    for (DianaParser.ValueContext value : values) {
      all.add(typed(value));
    }
    return all;
  }

  Typed typed(DianaParser.ValueContext value) {
    String type = type(value);
    if (value instanceof DianaParser.ReadValueContext) {
      return typedRead((DianaParser.ReadValueContext) value, type);
    }
    if (value instanceof DianaParser.StrValueContext) {
      String text = DianaLiteral.str(value.start);
      String rust = text.equals("\"\"") ? "String::new()" : "String::from(" + text + ")";
      return new Typed.Builder()
          .type(type)
          .rust(rust)
          .place(text)
          .at(value.start)
          .isWritten(true)
          .build();
    }
    String rust;
    if (value instanceof DianaParser.NumValueContext) {
      rust = DianaLiteral.number(value.start);
    } else if (value instanceof DianaParser.BoolValueContext) {
      rust = Tree.has(((DianaParser.BoolValueContext) value).TRUE()) ? "true" : "false";
    } else if (value instanceof DianaParser.HexValueContext) {
      // "CBA6F7"_hex -> Color::from_hex(0xCBA6F7)
      String digits = value.getText().substring(1, 7);
      rust = DianaBuiltin.SPI + "Color::from_hex(0x" + digits + ")";
    } else {
      throw CompileError.at(value, "unknown value: " + value.getText());
    }
    return new Typed.Builder()
        .type(type)
        .rust(rust)
        .place(rust)
        .at(value.start)
        .isWritten(true)
        .build();
  }

  /**
   * number_i32 -> number, *NUMBER when the file shares it, or crate::regina::NUMBER for a setting;
   * no_i32 -> None::<i32>
   */
  private Typed typedRead(DianaParser.ReadValueContext value, String type) {
    if (DianaType.missing(value.getText()).isPresent()) {
      String none = "None::<" + DianaType.rust(DianaType.inner(type)) + ">";
      return new Typed.Builder()
          .type(type)
          .rust(none)
          .place(none)
          .at(value.start)
          .isWritten(true)
          .build();
    }
    DianaVal val = scope.read(value);
    return new Typed.Builder()
        .type(type)
        .rust(val.given())
        .place(val.rust)
        .at(value.start)
        .isWritten(true)
        .build();
  }

  String rust(DianaParser.ValueContext value) {
    return typed(value).rust;
  }

  /** The type of a value, one of DianaType; hex is a color */
  private String type(DianaParser.ValueContext value) {
    if (value instanceof DianaParser.StrValueContext) {
      return "str";
    }
    if (value instanceof DianaParser.NumValueContext) {
      return DianaLiteral.numberType(value.start);
    }
    if (value instanceof DianaParser.BoolValueContext) {
      return "bool";
    }
    if (value instanceof DianaParser.HexValueContext) {
      return "hex";
    }
    if (value instanceof DianaParser.ReadValueContext) {
      Optional<String> missing = DianaType.missing(value.getText());
      return missing.isPresent()
          ? missing.get()
          : scope.read((DianaParser.ReadValueContext) value).type;
    }
    throw CompileError.at(value, "unknown value: " + value.getText());
  }

  /** Fails unless the value has the expected type, suggesting a cast when that would fix it */
  void requireType(DianaParser.ValueContext value, String arg, String expected) {
    String actual = type(value);
    if (!actual.equals(expected)) {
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
              + DianaOperation.wrongTypeHint(actual, expected));
    }
  }
}
