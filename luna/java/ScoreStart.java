package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * The settings between the staves of a score or after them, as in score s << \new Staff { c'1 }
 * \set Score.skipBars = ##t >>: these are at the same time as the staves, and so at the start of
 * the music
 */
final class ScoreStart {
  /** For the first staff, whose own music has them for all of the score */
  private final List<Item> items = new ArrayList<Item>();

  /** Each \override Score.TextSpanner.dash-period = #1 or the like, for the voices of all staves */
  private final List<Token> looks = new ArrayList<Token>();

  final ChordLook chords = new ChordLook();

  /** Whether an \compressEmptyMeasures or its opposite is there, and which one is the last */
  private Optional<Boolean> isCompressed = Optional.empty();

  /**
   * @param before the part of the score right at the start of the << >> that it is in, if it is
   *     after one
   */
  void add(LunaParser.ScoreSettingContext ctx, Optional<LunaParser.ScorePartContext> before) {
    if (Tree.has(ctx.emptyBars())) {
      isCompressed = Optional.of(ctx.emptyBars().getText().startsWith("\\compress"));
    } else if (Tree.has(ctx.chordLook())) {
      chords.add(ctx.chordLook());
    } else if (Tree.has(ctx.accidentalStyle())) {
      addAccidentals(ctx.accidentalStyle(), before);
    } else if (Tree.has(ctx.lineText())) {
      checkIsForScore(ctx.start);
      looks.add(once(TextLine.read(ctx.lineText())));
    } else if (Tree.has(ctx.SIGN_LOOK())) {
      checkIsForScore(ctx.start);
      if (TextLine.isForScore(SignLook.name(ctx.start))) {
        looks.add(once(ctx.start));
      } else {
        items.add(Item.direction(ctx.start));
      }
    } else if (Tree.has(ctx.timeStyle())) {
      if (ctx.start.getType() == LunaLexer.STAFF_TIMES) {
        throw notForScore(ctx.start);
      }
      items.add(Item.timeStyle(ctx.timeStyle()));
    } else if (Tree.has(ctx.staffLook())) {
      checkIsForScore(ctx.start);
      items.add(Item.staffLook(StaffLook.read(ctx.staffLook())));
    } else {
      checkIsForScore(ctx.start);
      items.add(Item.markLook(ctx.markLook().start));
    }
  }

  private void addAccidentals(
      LunaParser.AccidentalStyleContext style, Optional<LunaParser.ScorePartContext> before) {
    boolean isAfterStaff =
        before.isPresent()
            && Tree.has(before.get().staff())
            && !StaffReader.isDynamics(before.get().staff());
    if (!isAfterStaff) {
      throw CompileError.at(
          style,
          "an \\accidentalStyle here is only for the first staff, and that has to be before it, not"
              + " in a group: write one at the start of each staff that it is for");
    }
    items.add(Item.accidentalStyle(style));
  }

  private static void checkIsForScore(Token change) {
    if (!change.getText().contains(TextLine.SCORE)) {
      throw notForScore(change);
    }
  }

  private static CompileError notForScore(Token change) {
    return CompileError.at(
        change,
        "between the staves there can only be settings for all of them, as in \\override"
            + " Score.TextSpanner.dash-period = #1: write this one in the music of its staff");
  }

  /** Refuses a \once, which would be for none of the staves */
  private static Token once(Token change) {
    if (DirectionRule.isOnce(change)) {
      throw CompileError.at(
          change,
          "a \\once between the staves is only for what starts with the music: write it in front of"
              + " its note, without the Score., or leave out the \\once for all of the score");
    }
    return change;
  }

  /** Before the music of the staves is read */
  void addTo(List<StaffSetup> staves, ItemReader reader) {
    for (StaffSetup staff : staves) {
      for (Token look : looks) {
        staff.looks.put(look);
      }
    }
    if (isCompressed.isPresent()) {
      reader.isCompressed = isCompressed.get();
    }
  }

  /** Gives them to the first staff with notes that is there from the start */
  void addTo(List<LunaParser.StaffContext> written, List<List<Item>> music) {
    for (int i = 0; i < written.size(); i++) {
      LunaParser.StaffContext staff = written.get(i);
      if (!PassingStaff.isOne(staff) && !StaffReader.isDynamics(staff)) {
        music.get(i).addAll(0, items);
        return;
      }
    }
  }
}
