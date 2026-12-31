package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import luna.Music.Note;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * The shapes that a file has for chords of its own, each from a \storePredefinedDiagram. They take
 * the place of the common ones in every \new FretBoards with the same strings
 */
final class StoredShape {
  static final String COMMAND = "\\storePredefinedDiagram #default-fret-table ";

  private static final String EXAMPLE =
      "write it as " + COMMAND + "\\chordmode { c:7 } #guitar-tuning \"x;3-3;2-2;3-4;1-1;o;\"";

  /**
   * By their strings and notes. All that looks up shapes is static, so this is set again at the
   * start of each file
   */
  private static final Map<String, FretDiagram> SHAPES = new HashMap<String, FretDiagram>();

  private StoredShape() {}

  /** Before each file: it has none yet */
  static void reset() {
    SHAPES.clear();
  }

  /** Refuses any that is not complete, or not outside of all music */
  static void check(List<Token> tokens) {
    for (int i = 0; i < tokens.size(); i++) {
      check(tokens, i);
    }
  }

  private static void check(List<Token> tokens, int index) {
    Token token = tokens.get(index);
    if (token.getType() == LunaLexer.MISPLACED_SHAPE) {
      throw CompileError.at(
          token,
          "a \\storePredefinedDiagram is for the whole file: write it before the first score, and"
              + " not inside music");
    }
    if (token.getType() != LunaLexer.STORE_SHAPE) {
      return;
    }
    int next = index + 1;
    int first = tokens.get(next).getType();
    boolean isChord =
        first == LunaLexer.CHORD_MODE
            || first == LunaLexer.CHORD_START
                && tokens.get(next + 1).getType() == LunaLexer.NOTE_NAME;
    int end = first == LunaLexer.CHORD_MODE ? LunaLexer.RBRACE : LunaLexer.CHORD_END;
    while (next < tokens.size() - 1 && tokens.get(next).getType() != end) {
      if (tokens.get(next).getType() == LunaLexer.STORED_OTHER) {
        isChord = false;
      }
      next++;
    }
    boolean isComplete =
        next < tokens.size() - 1 && tokens.get(next + 1).getType() == LunaLexer.STORED_SHAPE;
    if (!token.getText().endsWith("table") || !isChord || !isComplete) {
      throw CompileError.at(
          token,
          "a \\storePredefinedDiagram needs its table, one chord, the strings of an instrument and"
              + " a shape in quotes: "
              + EXAMPLE);
    }
  }

  static void add(LunaParser.StoredShapeContext ctx, ItemReader reader) {
    Token shape = ctx.STORED_SHAPE().getSymbol();
    String text = shape.getText();
    int quote = text.indexOf('"');
    // A # may also be right before the shape
    String name = text.substring(0, quote).replaceAll("\\s*#?$", "");
    String places = text.substring(quote + 1, text.length() - 1);
    Tuning tuning = tuning(name, shape);
    if (places.matches(".*\\s.*") || !places.endsWith(";")) {
      throw CompileError.at(
          shape,
          "a shape has a ; after each string, also the last one, and no spaces, as in"
              + " \"x;3-3;2-2;3-4;1-1;o;\"");
    }
    FretDiagram diagram = DiagramReader.readTerse(places, shape);
    int count = tuning.stringCount();
    if (diagram.strings != count) {
      throw CompileError.at(
          shape, name + " has " + count + " strings, but this shape " + diagram.strings);
    }
    diagram.fingers = "UnderString";
    String key = key(tuning, pitches(ctx, reader), 0);
    if (SHAPES.containsKey(key)) {
      throw CompileError.at(
          ctx, "this chord has a \\storePredefinedDiagram already: leave one out");
    }
    SHAPES.put(key, diagram);
  }

  /** The strings of #guitar-tuning or \stringTuning <c g d' a'> */
  private static Tuning tuning(String name, Token shape) {
    if (!name.startsWith("#")) {
      return Tuning.own(name, shape);
    }
    Optional<Tuning> tuning = Tuning.of(name.substring(1));
    if (!tuning.isPresent()) {
      throw CompileError.at(
          shape,
          name
              + " is not the name of any strings: write their notes, as in "
              + Tuning.EXAMPLE
              + ", or use "
              + Tuning.names());
    }
    return tuning.get();
  }

  private static List<Pitch> pitches(LunaParser.StoredShapeContext ctx, ItemReader reader) {
    if (Tree.has(ctx.chordMode())) {
      // It lasts no time, so it needs no length
      reader.duration = Optional.of("4");
      List<Item> items = reader.chordModeReader.chordMode(ctx.chordMode());
      if (items.size() != 1 || !items.get(0).isNote()) {
        throw CompileError.at(
            ctx.chordMode(),
            "a \\storePredefinedDiagram is for one chord, as in \\chordmode { c:7 }");
      }
      return ((Note) items.get(0).event.get()).pitches;
    }
    List<Pitch> pitches = new ArrayList<Pitch>();
    for (LunaParser.PitchContext pitch : ctx.pitch()) {
      Pitch next = reader.pitchReader.pitch(pitch);
      if (SpanCheck.isIn(pitches, next)) {
        throw CompileError.at(pitch, next + " is already in this chord");
      }
      pitches.add(next);
    }
    return pitches;
  }

  /** The shape of the chord that is this many octaves over these notes, if it has one */
  static Optional<FretDiagram> find(Tuning tuning, List<Pitch> pitches, int octaves) {
    return Optional.ofNullable(SHAPES.get(key(tuning, pitches, octaves)));
  }

  private static String key(Tuning tuning, List<Pitch> pitches, int octaves) {
    String key = tuning.strings.toString();
    for (Pitch pitch : pitches) {
      key += " " + pitch.letter + pitch.accidental + (pitch.octave + octaves);
    }
    return key;
  }
}
