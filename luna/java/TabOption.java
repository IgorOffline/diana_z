package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * Reads what the \with of a \new TabStaff says about its strings, as in \with { stringTunings =
 * #bass-tuning minimumFret = #5 restrainOpenStrings = ##t }
 */
final class TabOption {
  private static final String TUNINGS = "stringTunings";
  private static final String LOWEST_FRET = "minimumFret";
  private static final String NO_OPEN = "restrainOpenStrings";
  private static final List<String> ALL = Arrays.asList(TUNINGS, LOWEST_FRET, NO_OPEN);

  /** Refuses the strings of a staff inside its music, and own ones that are not only notes */
  static void check(List<Token> tokens) {
    for (int i = 0; i < tokens.size(); i++) {
      Token token = tokens.get(i);
      boolean isOwn = token.getType() == LunaLexer.OWN_TUNING;
      if (isOwn
          && (!token.getText().endsWith(">")
              || tokens.get(i + 1).getType() == LunaLexer.FIELD_CODE)) {
        throw Tuning.onlyNotes(token);
      }
      if (token.getType() == LunaLexer.MISPLACED_TUNING) {
        throw CompileError.at(
            token,
            "the strings are the same for all of a staff: write them in its \\with, as in \\new"
                + " TabStaff \\with { stringTunings = #bass-tuning } { e,,4 }");
      }
    }
  }

  static boolean isName(String name) {
    return ALL.contains(name);
  }

  /** Reads those of a \new TabStaff, and refuses them on all others */
  static void addTo(StaffSetup settings, LunaParser.StaffContext staff) {
    Optional<LunaParser.WithContext> with = Optional.ofNullable(staff.with());
    if (StaffReader.isTab(staff)) {
      addTo(settings, with);
      return;
    }
    if (!with.isPresent()) {
      return;
    }
    for (LunaParser.FieldContext field : with.get().field()) {
      String name = field.name.getText();
      if (isName(name)) {
        throw CompileError.at(field, "only a \\new TabStaff or a \\new FretBoards has a " + name);
      }
    }
  }

  /** The strings of a \new FretBoards, whose \with has nothing else */
  static StaffSetup ofFretBoards(Optional<LunaParser.WithContext> with) {
    StaffSetup settings = new StaffSetup();
    if (with.isPresent()) {
      HeaderReader.checkOnce(with.get().field(), "\\with");
      for (LunaParser.FieldContext field : with.get().field()) {
        if (!isName(field.name.getText())) {
          throw onlyStrings(field.start);
        }
      }
      if (!with.get().looks.isEmpty()) {
        throw onlyStrings(with.get().looks.get(0));
      }
    }
    addTo(settings, with);
    return settings;
  }

  private static CompileError onlyStrings(Token token) {
    return CompileError.at(
        token,
        "the \\with of a \\new FretBoards has only its "
            + TUNINGS
            + ", "
            + LOWEST_FRET
            + " and "
            + NO_OPEN);
  }

  private static void addTo(StaffSetup settings, Optional<LunaParser.WithContext> with) {
    settings.tuning = Optional.of(tuning(with));
    if (!with.isPresent()) {
      return;
    }
    for (LunaParser.FieldContext field : with.get().field()) {
      String name = field.name.getText();
      if (name.equals(LOWEST_FRET)) {
        settings.lowestFret = lowestFret(field);
      } else if (name.equals(NO_OPEN)) {
        settings.hasNoOpenStrings = hasNoOpenStrings(field);
      }
    }
  }

  /**
   * The strings of a \new TabStaff or \new FretBoards: those of a guitar when its \with does not
   * say
   */
  static Tuning tuning(Optional<LunaParser.WithContext> with) {
    Tuning tuning = Tuning.of(Tuning.DEFAULT).get();
    if (with.isPresent()) {
      for (LunaParser.FieldContext field : with.get().field()) {
        if (field.name.getText().equals(TUNINGS)) {
          tuning = tuning(field);
        }
      }
    }
    return tuning;
  }

  private static Tuning tuning(LunaParser.FieldContext field) {
    if (Tree.has(field.code) && field.code.getType() == LunaLexer.OWN_TUNING) {
      return Tuning.own(field.code.getText(), field.code);
    }
    String name = Tree.has(field.code) ? field.code.getText().replaceFirst("^#'?", "") : "";
    Optional<Tuning> tuning = Tuning.of(name);
    if (!tuning.isPresent()) {
      throw CompileError.at(
          field,
          TUNINGS
              + " needs the name of a tuning, as in "
              + TUNINGS
              + " = #bass-tuning, or its notes, as in "
              + TUNINGS
              + " = "
              + Tuning.EXAMPLE
              + ": there are also "
              + Tuning.names());
    }
    return tuning.get();
  }

  private static int lowestFret(LunaParser.FieldContext field) {
    String fret = Tree.has(field.code) ? field.code.getText().replace("#", "") : "";
    if (!fret.matches("[0-9]{1,2}")) {
      throw CompileError.at(
          field, LOWEST_FRET + " needs the number of a fret, as in " + LOWEST_FRET + " = #5");
    }
    return Integer.parseInt(fret);
  }

  private static boolean hasNoOpenStrings(LunaParser.FieldContext field) {
    String value = Tree.has(field.code) ? field.code.getText() : "";
    if (!value.equals("##t") && !value.equals("##f")) {
      throw CompileError.at(field, NO_OPEN + " needs ##t or ##f, as in " + NO_OPEN + " = ##t");
    }
    return value.equals("##t");
  }
}
