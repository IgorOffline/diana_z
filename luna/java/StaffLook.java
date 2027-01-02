package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.List;
import java.util.Optional;
import luna.Marking.StaffSignChange;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * An \omit or \hide for a sign of a whole staff or score, such as Staff.Clef; or a \stopStaff or
 * \startStaff, for its lines; or which rests keep a staff in its system
 */
final class StaffLook {
  /** Each is a diana_music StaffSign too, as is BarNumber, which is for the whole score */
  private static final List<String> OF_STAFF =
      Arrays.asList("Clef", "KeySignature", "KeyCancellation", "TimeSignature", "BarLine");

  private static final String NOTES_AND_RESTS = "rhythmic-grob-interface";

  final List<StaffSignChange> changes;

  final ParserRuleContext ctx;

  private StaffLook(List<StaffSignChange> changes, ParserRuleContext ctx) {
    this.changes = changes;
    this.ctx = ctx;
  }

  boolean isOfWith() {
    return ctx instanceof LunaParser.WithContext;
  }

  /** \once \omit Staff.Clef or \stopStaff in the music */
  static StaffLook read(LunaParser.StaffLookContext ctx) {
    String text = ctx.start.getText();
    if (Tree.has(ctx.STAFF_LINES())) {
      String span = text.equals("\\stopStaff") ? "FromHere" : "UntilHere";
      return new StaffLook(
          Collections.singletonList(
              new StaffSignChange.Builder().sign("Lines").look("Omitted").span(span).build()),
          ctx);
    }
    if (Tree.has(ctx.KEEP_ALIVE())) {
      return new StaffLook(keepAlive(ctx.start), ctx);
    }
    if (text.contains(NumberPlace.PROPERTY)) {
      return new StaffLook(NumberPlace.changes(ctx.start), ctx);
    }
    String span = "FromHere";
    if (text.startsWith("\\once")) {
      span = "Here";
    } else if (text.startsWith("\\undo")) {
      span = "UntilHere";
    }
    return new StaffLook(Collections.singletonList(change(ctx.start, span)), ctx);
  }

  /**
   * \set Staff.keepAliveInterfaces = #'(rest-interface note-head-interface): which rests keep a
   * staff that is left out where it is empty; usually, and after they are unset, none do
   */
  private static List<StaffSignChange> keepAlive(Token token) {
    List<String> names = Arrays.asList(token.getText().split("[\\s()]+"));
    boolean isSet = token.getText().startsWith("\\set");
    if (isSet && !names.contains(NOTES_AND_RESTS) && !names.contains("note-head-interface")) {
      throw CompileError.at(
          token,
          "a staff always stays where it has notes: write note-head-interface or "
              + NOTES_AND_RESTS
              + " too in these keepAliveInterfaces");
    }
    boolean hasRests = names.contains("rest-interface");
    boolean hasShort = hasRests || names.contains(NOTES_AND_RESTS);
    boolean hasBars = hasRests || names.contains("multi-measure-rest-interface");
    return Arrays.asList(
        emptyRest("EmptyRest", isSet && hasShort), emptyRest("EmptyBarRest", isSet && hasBars));
  }

  private static StaffSignChange emptyRest(String sign, boolean keepsStaff) {
    String span = keepsStaff ? "FromHere" : "UntilHere";
    return new StaffSignChange.Builder().sign(sign).look("Omitted").span(span).build();
  }

  /** Those of \with { \omit TimeSignature }, which hold from the start of the staff on */
  static List<StaffLook> read(Optional<LunaParser.WithContext> optional) {
    List<StaffLook> looks = new ArrayList<StaffLook>();
    if (!optional.isPresent()) {
      return looks;
    }
    LunaParser.WithContext with = optional.get();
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
      looks.add(new StaffLook(Collections.singletonList(change(token, "FromHere")), with));
    }
    return looks;
  }

  /**
   * That of \with { firstClef = ##f }: no clef where the staff comes, unless a line starts there
   */
  static StaffLook withoutFirstClef(LunaParser.WithContext with) {
    StaffSignChange change =
        new StaffSignChange.Builder().sign("FirstClef").look("Omitted").span("Here").build();
    return new StaffLook(Collections.singletonList(change), with);
  }

  /** Only a staff has these, and not a piano or a group */
  static void refuse(Optional<LunaParser.WithContext> with) {
    if (with.isPresent() && !with.get().looks.isEmpty()) {
      Token token = with.get().looks.get(0);
      throw CompileError.at(
          token, words(token) + " is for a single staff: write it in the \\with of that one");
    }
  }

  /**
   * Small notes come before all of what these change, so one after them would be too late for the
   * signs at this place
   */
  void checkAfter(Optional<Music.Grace> grace) {
    if (grace.isPresent()) {
      throw CompileError.at(
          ctx, "write this " + words(ctx.start) + " before the grace notes, not after them");
    }
  }

  /** Clef for a Staff.Clef that needs its Staff. here, or for a Score.Clef; empty for others */
  static Optional<String> ofStaff(String sign) {
    String name = sign.replaceFirst("^(Staff|Score)\\.", "");
    if (OF_STAFF.contains(name)) {
      return Optional.of("Staff." + name);
    }
    return name.equals("BarNumber") ? Optional.of("Score." + name) : Optional.<String>empty();
  }

  private static StaffSignChange change(Token token, String span) {
    String look = token.getText().contains("\\hide") ? "Hidden" : "Omitted";
    return new StaffSignChange.Builder().sign(sign(token)).look(look).span(span).build();
  }

  private static String sign(Token token) {
    if (token.getText().startsWith("\\remove")) {
      return "TimeSignature";
    }
    String[] words = token.getText().split("\\s+");
    return words[words.length - 1].replaceFirst("^(Staff|Score)\\.", "");
  }

  /** It may have several spaces or a new line between its words */
  private static String words(Token token) {
    return String.join(" ", token.getText().split("\\s+"));
  }
}
