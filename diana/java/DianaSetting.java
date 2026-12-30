package diana;

import compiler.CompileError;
import compiler.Translator;
import diana.DianaOperation.Typed;
import java.io.IOException;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;

/**
 * The settings in a .dini file (Diana ini): gfx_close_after in [demo] becomes the val
 * demo_gfx_close_after, which every .diana module can read but not set, and a pub const in Rust
 */
final class DianaSetting {
  /** The settings as vals, by their names with the section in front */
  final Map<String, DianaVal> vals = new HashMap<String, DianaVal>();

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
    if (vals.containsKey(name)) {
      throw CompileError.at(ctx.title, "there already is a setting '" + name + "'");
    }
    boolean isPlain =
        ctx.value() instanceof DianaParser.NumValueContext
            || ctx.value() instanceof DianaParser.BoolValueContext;
    if (!isPlain) {
      throw CompileError.at(
          ctx.value(), "a setting is a number, like 10_i32, or true_bool or false_bool");
    }
    Typed value = calculation.typed(ctx.value());
    DianaName.checkKind(ctx.title, name, value.type);
    String rust = name.toUpperCase(Locale.ROOT);
    out.append("pub const " + rust + ": " + value.type + " = " + value.rust + ";\n");
    String read = "crate::" + rustModule + "::" + rust;
    vals.put(
        name, new DianaVal.Builder().name(name).type(value.type).rust(read).isVar(false).build());
  }

  String getOutput() {
    return out.toString();
  }
}
