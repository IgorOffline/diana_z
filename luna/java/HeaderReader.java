package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Sheet.Header;
import luna.Sheet.InstrumentName;

/** Reads the title of a score and the other words around it, and the names of its staves */
final class HeaderReader {
  /** \header { title = "Little Waltz" composer = "Anna Example" }, in any order */
  static Header header(LunaParser.HeaderContext ctx) {
    Header header = new Header();
    if (!Tree.has(ctx)) {
      return header;
    }
    if (!ctx.looks.isEmpty()) {
      throw CompileError.at(
          ctx.looks.get(0), "an \\omit or \\hide is only for the \\with of a staff, or for music");
    }
    checkOnce(ctx.field(), "\\header");
    for (LunaParser.FieldContext field : ctx.field()) {
      String name = field.name.getText();
      if (Tree.has(field.FIELD_OVERRIDE())) {
        throw CompileError.at(field, "an \\override is only for the \\with of a staff");
      }
      if (!Header.FIELDS.contains(name)) {
        throw CompileError.at(
            field.name, "'" + name + "' is not supported in a \\header: use " + allFields());
      }
      header.words.put(name, words(field, example(name)));
    }
    return header;
  }

  /** "dedication, title, ... or tagline" */
  private static String allFields() {
    int last = Header.FIELDS.size() - 1;
    String others = String.join(", ", Header.FIELDS.subList(0, last));
    return others + " or " + Header.FIELDS.get(last);
  }

  private static String example(String field) {
    switch (field) {
      case "dedication":
        return "To Clara";
      case "subtitle":
        return "In the old style";
      case "subsubtitle":
        return "For beginners";
      case "poet":
        return "Words by Ben Example";
      case "instrument":
        return "Piano";
      case "composer":
        return "Anna Example";
      case "meter":
        return "Slowly";
      case "arranger":
        return "arr. Carl Example";
      case "piece":
        return "I. Allegro";
      case "opus":
        return "Op. 1";
      case "copyright":
        return "© 2026 Anna Example";
      case "tagline":
        return "The end";
      default:
        return "Little Waltz";
    }
  }

  /**
   * \with { instrumentName = "Violin" shortInstrumentName = "Vln." }, in any order; StaffOption,
   * InstrumentReader and StaffLook read the rest
   */
  static InstrumentName instrumentName(Optional<LunaParser.WithContext> with) {
    InstrumentName name = new InstrumentName();
    if (!with.isPresent()) {
      return name;
    }
    LunaParser.WithContext ctx = with.get();
    checkOnce(ctx.field(), "\\with");
    for (LunaParser.FieldContext field : ctx.field()) {
      boolean isOption = StaffOption.isOption(field) || StaffOption.isWhenEmpty(field);
      isOption |= GroupSign.isField(field);
      isOption |= TabOption.isName(field.name.getText());
      Optional<LunaParser.FieldContext> instrument = InstrumentReader.field(with);
      if (isOption || instrument.isPresent() && field == instrument.get()) {
        continue;
      }
      addName(name, field);
    }
    return name;
  }

  private static void addName(InstrumentName name, LunaParser.FieldContext field) {
    switch (field.name.getText()) {
      case "instrumentName":
        name.full = NameReader.words(field, "Violin");
        return;
      case "shortInstrumentName":
        name.shortened = NameReader.words(field, "Vln.");
        return;
      default:
        throw CompileError.at(
            field.name,
            "'"
                + field.name.getText()
                + "' is not supported in a \\with: only instrumentName,"
                + " shortInstrumentName, midiInstrument, drumStyleTable, stringTunings,"
                + " minimumFret, restrainOpenStrings, fingeringOrientations,"
                + " stringNumberOrientations, strokeFingerOrientations, doubleSlurs,"
                + " suggestAccidentals,"
                + " connectArpeggios, \\consists Span_arpeggio_engraver,"
                + " systemStartDelimiter, \\remove System_start_delimiter_engraver,"
                + " \\override StaffSymbol.line-count, \\RemoveEmptyStaves,"
                + " \\RemoveAllEmptyStaves and \\omit or \\hide are");
    }
  }

  static void checkOnce(List<LunaParser.FieldContext> fields, String where) {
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
    if (!Tree.has(field.value)) {
      String name = field.name.getText();
      throw CompileError.at(
          field, name + " needs words between quotes, as in " + name + " = \"" + example + "\"");
    }
    return SymbolReader.words(field.value);
  }
}
