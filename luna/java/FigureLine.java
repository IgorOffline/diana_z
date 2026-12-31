package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Timing.Length;

/** Figured bass at a staff, whose numbers tell a player which chords go with the bass notes */
public final class FigureLine {
  /** The place of the staff in the score, from 0 */
  public final int staff;

  /** Whether it is under that staff; only the first one can have it over it */
  public final boolean isUnder;

  public final List<FigureStack> stacks;

  FigureLine(int staff, boolean isUnder, List<FigureStack> stacks) {
    this.staff = staff;
    this.isUnder = isUnder;
    this.stacks = stacks;
  }

  /** <6 4>4: the figures that come together, from the top down; none for r and s */
  public static final class FigureStack {
    public final Length length;
    public final List<Figure> figures = new ArrayList<Figure>();

    /** Whether a figure that the stack before has too is a line, after \bassFigureExtendersOn */
    public final boolean hasLines;

    FigureStack(Length length, boolean hasLines) {
      this.length = length;
      this.hasLines = hasLines;
    }
  }

  /** 6+ or "t.s." or _-, or only _ for an empty row */
  public static final class Figure {
    public Optional<Integer> number = Optional.empty();

    public Optional<String> words = Optional.empty();

    /** A diana_music Accidental such as Flat */
    public Optional<String> accidental = Optional.empty();

    /** 6[+]: whether there are brackets around only the accidental */
    public boolean hasBracketedAccidental;

    /** A diana_music FigureSign such as Slash */
    public Optional<String> sign = Optional.empty();

    public boolean startsBracket;
    public boolean endsBracket;

    /** 6\! is never a line */
    public boolean isWrittenAgain;
  }
}
