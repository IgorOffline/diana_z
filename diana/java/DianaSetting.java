package diana;

import compiler.CompileError;
import compiler.Translator;
import compiler.Tree;
import diana.DianaOperation.Typed;
import java.io.IOException;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;

/**
 * The settings in a .dini file (Diana ini): gfx_close_after in [demo] becomes the val
 * demo_gfx_close_after, which every .diana module can read but not set, and a pub const in Rust. A
 * setting can also be an array of strings, which only Rust can read, as the arrays of a .diana file
 * have no strings
 */
final class DianaSetting {
  private static final String NOT_A_SETTING =
      "a setting is a number, like 10_i32, or true_bool or false_bool, or an array of strings,"
          + " like ara_new \"a\"_str \"b\"_str";

  /** The settings as vals, by their names with the section in front */
  final Map<String, DianaVal> vals = new HashMap<String, DianaVal>();

  /** The names of all settings so far, with those of the arrays */
  private final Set<String> names = new HashSet<String>();

  /** The Rust: a pub const for each setting */
  private final StringBuilder out = new StringBuilder();

  /** Only checks and writes the values: a setting is never calculated from anything */
  private final DianaCalculation calculation =
      new DianaCalculation(new DianaFunction(), new DianaScope());

  /** Reads a .dini file, whose Rust module is named after it: regina.dini is crate::regina */
  static DianaSetting read(String path) throws IOException {
    String file = Path.of(path).getFileName().toString();
    String rustModule = file.substring(0, file.length() - Main.SETTING_ENDING.length());
    return new DianaSetting(Main.parser(Translator.read(path)).settingFile(), rustModule);
  }

  /**
   * [demo] gfx_close_after: 4_750_u32 -> pub const DEMO_GFX_CLOSE_AFTER: u32 = 4750u32;
   *
   * @param rustModule the module of that Rust, for the modules that read the vals; empty when only
   *     the Rust itself is wanted
   */
  DianaSetting(DianaParser.SettingFileContext ctx, String rustModule) {
    for (DianaParser.SectionContext section : ctx.section()) {
      String header = section.SECTION().getText();
      String title = header.substring(1, header.length() - 1);
      for (DianaParser.SettingContext setting : section.setting()) {
        add(title + "_" + setting.title.getText(), setting, rustModule);
      }
    }
  }

  private void add(String name, DianaParser.SettingContext ctx, String rustModule) {
    DianaName.checkVal(ctx.title, name);
    if (!names.add(name)) {
      throw CompileError.at(ctx.title, "there already is a setting '" + name + "'");
    }
    if (Tree.has(ctx.operation())) {
      addArray(name, ctx);
      return;
    }
    boolean isPlain =
        ctx.value() instanceof DianaParser.NumValueContext
            || ctx.value() instanceof DianaParser.BoolValueContext;
    if (!isPlain) {
      throw CompileError.at(ctx.value(), NOT_A_SETTING);
    }
    Typed value = calculation.typed(ctx.value());
    DianaName.checkKind(ctx.title, name, value.type);
    String rust = name.toUpperCase(Locale.ROOT);
    out.append("pub const " + rust + ": " + value.type + " = " + value.rust + ";\n");
    String read = "crate::" + rustModule + "::" + rust;
    vals.put(
        name, new DianaVal.Builder().name(name).type(value.type).rust(read).isVar(false).build());
  }

  /** [demo] page_ara: ara_new "a"_str "b"_str -> pub const DEMO_PAGE_ARA: &[&str] = &["a", "b"]; */
  private void addArray(String name, DianaParser.SettingContext ctx) {
    DianaParser.OperationContext array = ctx.operation();
    if (!array.op.getText().equals("ara_new")) {
      throw CompileError.at(array, NOT_A_SETTING);
    }
    if (array.value().isEmpty()) {
      throw CompileError.at(array, "ara_new needs a value after it");
    }
    List<String> all = new ArrayList<String>();
    for (DianaParser.ValueContext value : array.value()) {
      if (!(value instanceof DianaParser.StrValueContext)) {
        throw CompileError.at(
            value,
            "an array in a .dini file holds strings, like \"a\"_str, not '"
                + value.getText()
                + "'");
      }
      all.add(DianaLiteral.str(value.start));
    }
    DianaName.checkKind(ctx.title, name, DianaType.ara("str"));
    String rust = name.toUpperCase(Locale.ROOT);
    out.append("pub const " + rust + ": &[&str] = &[" + String.join(", ", all) + "];\n");
  }

  String getOutput() {
    return out.toString();
  }
}
