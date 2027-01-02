package luna;

import compiler.CompileError;
import compiler.Tree;
import java.math.BigInteger;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.tree.ParseTree;

/** A staff that is only there for a part of the music: << { d'1 e' } \new Staff { g'1 a' } >> */
final class PassingStaff {
  /** The name in \with { alignAboveContext = "melody" } */
  private static final String ABOVE = "alignAboveContext";

  /** In firstClef = ##f, which leaves out the clef that it starts with inside a line */
  private static final String FIRST_CLEF = "firstClef";

  private static final String ONLY_THESE =
      "a staff in the middle of the music has only "
          + ABOVE
          + ", "
          + FIRST_CLEF
          + ", fontSize, \\override StaffSymbol.staff-space and \\omit or \\hide in its \\with";

  final LunaParser.StaffContext ctx;

  final List<Item> items;

  /** In ticks after the start of the music; 0 until that is known */
  final int startsAt;

  PassingStaff(LunaParser.StaffContext ctx, List<Item> items) {
    this(ctx, items, 0);
  }

  private PassingStaff(LunaParser.StaffContext ctx, List<Item> items, int startsAt) {
    this.ctx = ctx;
    this.items = items;
    this.startsAt = startsAt;
  }

  static boolean isOne(LunaParser.StaffContext ctx) {
    return ctx.getParent() instanceof LunaParser.VoicesContext;
  }

  /** Those in the music of this staff, in order */
  static List<LunaParser.StaffContext> in(LunaParser.StaffContext staff) {
    List<LunaParser.StaffContext> found = new ArrayList<LunaParser.StaffContext>();
    addAll(staff, found);
    return found;
  }

  private static void addAll(ParseTree tree, List<LunaParser.StaffContext> found) {
    for (int i = 0; i < tree.getChildCount(); i++) {
      ParseTree child = tree.getChild(i);
      if (child instanceof LunaParser.StaffContext) {
        check((LunaParser.StaffContext) child);
        found.add((LunaParser.StaffContext) child);
      }
      addAll(child, found);
    }
  }

  private static void check(LunaParser.StaffContext ctx) {
    if (Tree.has(ctx.DRUMS()) || ctx.kind.getType() != LunaLexer.STAFF) {
      throw CompileError.at(ctx, "only a \\new Staff can start in the middle of the music");
    }
    if (Tree.has(ctx.name)) {
      throw CompileError.at(
          ctx.name, "a staff in the middle of the music has no name here: leave this one out");
    }
    if (!ctx.lyrics().isEmpty()) {
      throw CompileError.at(
          ctx.lyrics(0), "lyrics at a staff in the middle of the music are not supported yet");
    }
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      boolean isShared =
          Tree.has(start.setting())
              && (Tree.has(start.setting().timeSignature()) || Tree.has(start.setting().pickup()));
      if (isShared) {
        throw CompileError.at(
            start,
            "a "
                + start.start.getText()
                + " is for all staves: leave it out here, as this staff has that of the others");
      }
    }
    if (!Tree.has(ctx.with())) {
      return;
    }
    HeaderReader.checkOnce(ctx.with().field(), "\\with");
    for (LunaParser.FieldContext field : ctx.with().field()) {
      if (StaffSize.isField(field)) {
        continue;
      }
      if (isNamed(field, FIRST_CLEF)) {
        hasFirstClef(field);
        continue;
      }
      if (!isNamed(field, ABOVE)) {
        throw CompileError.at(field, ONLY_THESE);
      }
      if (!Tree.has(field.value)) {
        throw CompileError.at(
            field, ABOVE + " needs the name of a staff, as in " + ABOVE + " = \"melody\"");
      }
    }
  }

  private static boolean isNamed(LunaParser.FieldContext field, String name) {
    return !Tree.has(field.FIELD_OVERRIDE()) && field.name.getText().equals(name);
  }

  private static Optional<LunaParser.FieldContext> find(LunaParser.StaffContext ctx, String name) {
    if (Tree.has(ctx.with())) {
      for (LunaParser.FieldContext field : ctx.with().field()) {
        if (isNamed(field, name)) {
          return Optional.of(field);
        }
      }
    }
    return Optional.empty();
  }

  private static boolean hasFirstClef(LunaParser.FieldContext field) {
    String value = Tree.has(field.code) ? field.code.getText() : "";
    if (!value.matches("##?[tf]")) {
      throw CompileError.at(field, FIRST_CLEF + " is ##t or ##f, as in " + FIRST_CLEF + " = ##f");
    }
    return value.endsWith("t");
  }

  static boolean hasFirstClef(LunaParser.StaffContext ctx) {
    Optional<LunaParser.FieldContext> field = find(ctx, FIRST_CLEF);
    return !field.isPresent() || hasFirstClef(field.get());
  }

  /** Whether it is over the staff that it starts in, and not under all staves */
  static boolean isAbove(LunaParser.StaffContext ctx, LunaParser.StaffContext around) {
    Optional<LunaParser.FieldContext> found = find(ctx, ABOVE);
    if (!found.isPresent()) {
      return false;
    }
    LunaParser.FieldContext field = found.get();
    if (!Tree.has(around.name) || !around.name.getText().equals(field.value.getText())) {
      throw CompileError.at(
          field.value,
          "this must be the name of the staff around it, as in \\new Staff = "
              + field.value.getText()
              + " { ... }");
    }
    return true;
  }

  /**
   * These << >> are in the music of a staff, or in one of its voices, and not in anything that
   * would play them another time by itself; a \repeat volta only has its signs
   */
  static void checkPlace(LunaParser.VoicesContext ctx) {
    ParserRuleContext around = ctx.getParent();
    while (around instanceof LunaParser.EventContext
        || around instanceof LunaParser.BlockContext
        || around instanceof LunaParser.BodyContext
        || around instanceof LunaParser.WrappedContext
        || around instanceof LunaParser.RelativeContext
        || around instanceof LunaParser.FixedContext
        || around instanceof LunaParser.VoiceContext
        || around instanceof LunaParser.VoicesContext
        || around instanceof LunaParser.VoicePartContext
        || isVolta(around)) {
      around = around.getParent();
    }
    if (around instanceof LunaParser.StaffContext && !isOne((LunaParser.StaffContext) around)) {
      return;
    }
    throw CompileError.at(
        ctx.staff(0),
        "a staff can only start in the music of a \\new Staff of the score, or in a \\relative,"
            + " \\fixed, \\repeat volta or voice there, but not inside of anything else, such as a"
            + " \\repeat unfold or a music block");
  }

  private static boolean isVolta(ParserRuleContext ctx) {
    return ctx instanceof LunaParser.RepeatContext
        && ((LunaParser.RepeatContext) ctx).kind.getType() == LunaLexer.VOLTA;
  }

  /** Adds those among the items of a staff, each with silence up to where it starts */
  static void addAll(List<Item> items, Map<LunaParser.StaffContext, PassingStaff> all) {
    addAll(items, 0, all);
  }

  /** The same in one voice, or a part of it, which starts at this position */
  private static void addAll(
      List<Item> items, int position, Map<LunaParser.StaffContext, PassingStaff> all) {
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addAll(voice, position, all);
      }
      if (item.passingStaff.isPresent()) {
        PassingStaff staff = item.passingStaff.get();
        List<Item> whole = silence(position);
        whole.addAll(staff.items);
        all.put(staff.ctx, new PassingStaff(staff.ctx, whole, position));
      }
      position += item.ticks();
    }
  }

  private static List<Item> silence(int ticks) {
    List<Length> lengths = new ArrayList<Length>();
    if (ticks % SymbolReader.TICKS_PER_256TH == 0) {
      lengths.addAll(SymbolReader.lengths(ticks));
    } else {
      // After a triplet, for example
      int whole = SymbolReader.TICKS_PER_WHOLE;
      int shared = BigInteger.valueOf(ticks).gcd(BigInteger.valueOf(whole)).intValue();
      lengths.add(new Length("Whole", 0).multiplied(ticks / shared, whole / shared));
    }
    List<Item> silence = new ArrayList<Item>();
    for (Length length : lengths) {
      silence.add(Item.event(new Skip(length, new MarkGroup()), new MarkTokenGroup()));
    }
    return silence;
  }
}
