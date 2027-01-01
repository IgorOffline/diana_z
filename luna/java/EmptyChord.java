package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * The signs of a <>, a chord without notes that lasts no time: they come when the next note, chord
 * or rest starts, so that one gets them before its own
 */
final class EmptyChord {
  private static final String EXAMPLE = ", as in <>\\p c4 d";

  /** Those that have not found their note yet */
  private List<LunaParser.MarkContext> waiting = new ArrayList<LunaParser.MarkContext>();

  /** What the last of them are written at: a <>, or an s1*0 */
  private String name = "<>";

  /**
   * @param isTurned whether a \retrograde is around it, and would move it to another note
   */
  void read(LunaParser.EmptyChordContext ctx, boolean isTurned) {
    if (isTurned && !ctx.mark().isEmpty()) {
      throw CompileError.at(
          ctx, "a <> cannot be in a \\retrograde: write its signs right after a note");
    }
    if (Tree.has(ctx.noteLength())) {
      throw CompileError.at(
          ctx.noteLength(), "a <> lasts no time, so leave out this length" + EXAMPLE);
    }
    read("<>", ctx.mark());
  }

  /** Those of an s1*0, which lasts no time either */
  void readSkip(LunaParser.SkipRestContext ctx, boolean isTurned) {
    if (isTurned && !ctx.mark().isEmpty()) {
      throw CompileError.at(
          ctx,
          "an s that lasts no time cannot be in a \\retrograde: write its signs right after a"
              + " note");
    }
    read("s" + ctx.length().getText() + "*0", ctx.mark());
  }

  private void read(String written, List<LunaParser.MarkContext> marks) {
    if (!marks.isEmpty()) {
      name = written;
    }
    for (LunaParser.MarkContext mark : marks) {
      boolean isForNotes =
          Tree.has(mark.HARMONIC())
              || Tree.has(mark.tremolo())
              || Tree.has(mark.PLACED_REST())
              || Tree.has(mark.STRING_NUMBER())
              || Tree.has(mark.PLUCK());
      if (isForNotes) {
        throw CompileError.at(
            mark,
            "a "
                + mark.getText()
                + " is for a note, and "
                + name()
                + " has none: write it right after the note");
      }
      waiting.add(mark);
    }
  }

  /** The signs that wait, if any, and then these of the note, chord or rest that gets them */
  List<LunaParser.MarkContext> with(List<LunaParser.MarkContext> marks) {
    List<LunaParser.MarkContext> all = waiting;
    all.addAll(marks);
    waiting = new ArrayList<LunaParser.MarkContext>();
    return all;
  }

  private String name() {
    return (name.startsWith("s") ? "an " : "a ") + name;
  }

  Optional<LunaParser.MarkContext> first() {
    return waiting.isEmpty()
        ? Optional.<LunaParser.MarkContext>empty()
        : Optional.of(waiting.get(0));
  }

  /** What waits now, for after some music that is read but left out */
  List<LunaParser.MarkContext> copy() {
    return new ArrayList<LunaParser.MarkContext>(waiting);
  }

  void restore(List<LunaParser.MarkContext> before) {
    waiting = before;
  }

  /** Refuses signs that wait at the end of a staff or voice */
  void checkEnd() {
    if (first().isPresent()) {
      throw CompileError.at(
          first().get(),
          "the signs of "
              + name()
              + " are for the note, chord or rest after it, but nothing comes after this"
              + " one");
    }
  }

  /**
   * Refuses signs that wait at the end of a pass of a repeat
   *
   * @param isHard whether they would be at another note after each pass
   */
  void checkPassEnd(boolean isHard) {
    if (isHard && first().isPresent()) {
      throw CompileError.at(
          first().get(),
          name()
              + " cannot be the last thing in this repeat: write its signs at the notes after it");
    }
  }

  /** Refuses signs that wait before several voices, as it is not clear which one gets them */
  void checkBeforeVoices() {
    if (first().isPresent()) {
      throw CompileError.at(
          first().get(),
          "several voices start after this "
              + name
              + ": write it inside one of them, as in << { <>\\p c''4 }"
              + " \\\\ { e'4 } >>");
    }
  }

  /** Refuses signs that were there before this music, and that nothing in it took */
  void checkTaken(Optional<LunaParser.MarkContext> before, List<Item> music) {
    boolean isLate = before.isPresent() && first().equals(before) && Item.ticks(music) > 0;
    if (isLate) {
      throw CompileError.at(
          before.get(),
          "what is after this " + name + " cannot have signs: write a note, chord or rest");
    }
  }
}
