package diana;

import compiler.CompileError;
import compiler.RustName;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/** The vals and vars that can be read at one place, and those that the whole file shares */
final class DianaScope {
  /** Every val and var that can be read here, by its name without a ? */
  final Map<String, DianaVal> vals = new HashMap<String, DianaVal>();

  /** The vals outside of any function so far, which all that is below them can read */
  final Map<String, DianaVal> shared = new HashMap<String, DianaVal>();

  /** The names of all the shared vals in the file, without a ? */
  final Set<String> sharedNames = new HashSet<String>();

  List<String> newNames(DianaParser.NamesContext ctx) {
    List<String> names = new ArrayList<String>();
    for (DianaParser.NameContext name : ctx.name()) {
      String base = DianaType.base(newName(name));
      for (String other : names) {
        if (DianaType.base(other).equals(base)) {
          throw CompileError.at(name, "'" + name.getText() + "' is there twice");
        }
      }
      names.add(name.getText());
    }
    return names;
  }

  /** A name for a val, var or the index of a for, once it is checked to be free */
  String newName(DianaParser.NameContext name) {
    DianaName.checkVal(name.start, name.getText());
    checkFree(name.start, name.getText());
    return name.getText();
  }

  void checkFree(Token at, String name) {
    if (vals.containsKey(DianaType.base(name))) {
      DianaVal val = vals.get(DianaType.base(name));
      String kind = val.isVar ? "var" : "val";
      throw CompileError.at(at, "there already is a " + kind + " '" + val.name + "'");
    }
  }

  /** The val with exactly this name, which is not read with its type here */
  DianaVal find(String name, Token at, String kind) {
    Optional<DianaVal> val = Optional.ofNullable(vals.get(DianaType.base(name)));
    if (!val.isPresent() || !val.get().name.equals(name)) {
      throw CompileError.at(
          at,
          "unknown "
              + kind
              + " '"
              + name
              + "'"
              + (val.isPresent() ? ", there only is '" + val.get().name + "'" : ""));
    }
    return val.get();
  }

  /** Notes a new val or var, and gives its name in the Rust */
  String put(String name, String type, boolean isVar) {
    String rust = RustName.of(DianaType.base(name));
    vals.put(
        DianaType.base(name),
        new DianaVal.Builder().name(name).type(type).rust(rust).isVar(isVar).build());
    return rust;
  }

  /**
   * number_i32 reads the val number, which has to be an i32; primes_ara_i32 reads primes_ara, and
   * found_i32? reads found?
   */
  DianaVal read(DianaParser.ReadValueContext read) {
    String text = read.getText();
    if (vals.containsKey(DianaType.base(text))) {
      DianaVal whole = vals.get(DianaType.base(text));
      throw CompileError.at(
          read, "'" + text + "' is read with its type: " + DianaType.write(whole.name, whole.type));
    }
    if (DianaOperation.exists(text)) {
      throw CompileError.at(read, text + " needs a value after it");
    }
    if (text.startsWith("no_")) {
      throw CompileError.at(
          read, "'" + text + "' has no type that can be missing, like no_i32 or no_ara_i32");
    }
    String plain = DianaType.base(text);
    String name = plain.substring(0, Math.max(0, plain.lastIndexOf('_')));
    if (!vals.containsKey(name)) {
      throw CompileError.at(
          read,
          sharedNames.contains(name)
              ? "'" + name + "' is written further down, so it cannot be read yet"
              : "unknown value '" + text + "'");
    }
    DianaVal val = vals.get(name);
    if (!DianaType.write(val.name, val.type).equals(text)) {
      throw CompileError.at(
          read, "'" + val.name + "' is " + val.type + ", so it is not read as " + text);
    }
    return val;
  }
}
