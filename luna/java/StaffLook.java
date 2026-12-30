package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import luna.Marking.StaffSignChange;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** An \omit or \hide for a sign of a whole staff or score, such as Staff.Clef */
final class StaffLook {
  /** Each is a diana_music StaffSign too, as is BarNumber, which is for the whole score */
  private static final List<String> OF_STAFF =
      Arrays.asList("Clef", "KeySignature", "KeyCancellation", "TimeSignature", "BarLine");

  final StaffSignChange change;

  final ParserRuleContext ctx;

  private StaffLook(StaffSignChange change, ParserRuleContext ctx) {
    this.change = change;
    this.ctx = ctx;
  }

  /** \once \omit Staff.Clef in the music */
  static StaffLook read(LunaParser.StaffLookContext ctx) {
    String text = ctx.start.getText();
    String span = "FromHere";
    if (text.startsWith("\\once")) {
      span = "Here";
    } else if (text.startsWith("\\undo")) {
      span = "UntilHere";
    }
    return new StaffLook(change(ctx.start, span), ctx);
  }

  /** Those of \with { \omit TimeSignature }, which hold from the start of the staff on */
  static List<StaffLook> read(LunaParser.WithContext with) {
    List<StaffLook> looks = new ArrayList<StaffLook>();
    if (with == null) {
      return looks;
    }
    for (Token token : with.looks) {
      if (!OF_STAFF.contains(sign(token))) {
        throw CompileError.at(
            token,
            "'"
                + words(token)
                + "' is not supported in a \\with: only Clef, KeySignature, KeyCancellation,"
                + " TimeSignature and BarLine are, as in \\omit Clef; for other signs write it in"
                + " the music");
      }
      looks.add(new StaffLook(change(token, "FromHere"), with));
    }
    return looks;
  }

  /** Only a staff has these, and not a piano or a group */
  static void refuse(LunaParser.WithContext with) {
    if (with != null && !with.looks.isEmpty()) {
      Token token = with.looks.get(0);
      throw CompileError.at(
          token, words(token) + " is for a single staff: write it in the \\with of that one");
    }
  }

  /**
   * Small notes come before all of what these change, so one after them would be too late for the
   * signs at this place
   */
  void checkAfter(Music.Grace grace) {
    if (grace != null) {
      throw CompileError.at(
          ctx, "write this " + words(ctx.start) + " before the grace notes, not after them");
    }
  }

  /** Clef for a Staff.Clef that needs its Staff. here, or for a Score.Clef; null for others */
  static String ofStaff(String sign) {
    String name = sign.replaceFirst("^(Staff|Score)\\.", "");
    if (OF_STAFF.contains(name)) {
      return "Staff." + name;
    }
    return name.equals("BarNumber") ? "Score." + name : null;
  }

  private static StaffSignChange change(Token token, String span) {
    String look = token.getText().contains("\\hide") ? "Hidden" : "Omitted";
    return new StaffSignChange(sign(token), look, span);
  }

  private static String sign(Token token) {
    String[] words = token.getText().split("\\s+");
    return words[words.length - 1].replaceFirst("^(Staff|Score)\\.", "");
  }

  /** It may have several spaces or a new line between its words */
  private static String words(Token token) {
    return String.join(" ", token.getText().split("\\s+"));
  }
}
