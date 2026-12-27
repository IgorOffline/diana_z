package luna;

import compiler.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import luna.Music.Header;
import luna.Music.InstrumentName;

/** Reads the title and composer of a score, and the names of its staves */
final class HeaderReader {
  /** \header { title = "Little Waltz" composer = "Anna Example" }, in any order */
  static Header header(LunaParser.HeaderContext ctx) {
    Header header = new Header();
    if (ctx == null) {
      return header;
    }
    checkOnce(ctx.field(), "\\header");
    for (LunaParser.FieldContext field : ctx.field()) {
      switch (field.name.getText()) {
        case "title":
          header.title = words(field, "Little Waltz");
          break;
        case "composer":
          header.composer = words(field, "Anna Example");
          break;
        default:
          throw CompileError.at(
              field.name,
              "'"
                  + field.name.getText()
                  + "' is not supported in a \\header: only title and composer are");
      }
    }
    return header;
  }

  /** \with { instrumentName = "Violin" shortInstrumentName = "Vln." }, in any order */
  static InstrumentName instrumentName(LunaParser.WithContext ctx) {
    InstrumentName name = new InstrumentName();
    if (ctx == null) {
      return name;
    }
    checkOnce(ctx.field(), "\\with");
    for (LunaParser.FieldContext field : ctx.field()) {
      switch (field.name.getText()) {
        case "instrumentName":
          name.full = words(field, "Violin");
          break;
        case "shortInstrumentName":
          name.shortened = words(field, "Vln.");
          break;
        default:
          throw CompileError.at(
              field.name,
              "'"
                  + field.name.getText()
                  + "' is not supported in a \\with: only instrumentName and"
                  + " shortInstrumentName are");
      }
    }
    return name;
  }

  /** Refuses a second title in the same \header, for example */
  private static void checkOnce(List<LunaParser.FieldContext> fields, String where) {
    Map<String, Integer> given = new HashMap<String, Integer>();
    for (LunaParser.FieldContext field : fields) {
      String name = field.name.getText();
      if (given.containsKey(name)) {
        throw CompileError.at(
            field, name + " given twice in one " + where + ", first on line " + given.get(name));
      }
      given.put(name, field.start.getLine());
    }
  }

  /** title = "Little Waltz" -> what is between the quotes; the example is for the error */
  static String words(LunaParser.FieldContext field, String example) {
    if (field.value == null) {
      String name = field.name.getText();
      throw CompileError.at(
          field, name + " needs words between quotes, as in " + name + " = \"" + example + "\"");
    }
    return SymbolReader.words(field.value);
  }
}
