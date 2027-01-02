package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Marking.TextPart;
import luna.Music.Pitch;
import luna.Sheet.Clef;
import luna.Sheet.Key;
import luna.Sheet.Time;
import luna.Timing.Length;
import luna.Timing.Tempo;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.TerminalNode;

/** Reads what is written with one sign or word: a pitch, length, key, clef, time or tempo */
final class SymbolReader {
  static final int OCTAVE_WITHOUT_MARKS = 3;

  private static final int MAX_FACTOR = 9999;

  /** How many whole notes long one with a * may be: as long as the longest bar */
  private static final int MAX_MULTIPLIED = 64;

  private static final int MAX_BEATS = 64;

  /** How the notes of these are beamed is a fixed custom */
  private static final List<String> OWN_BEAMS = Arrays.asList("4/4", "3/4", "3/8", "2/8");

  private static final int MAX_DOTS = 2;

  /** The fewest beats a minute that any \tempo may have */
  private static final int MIN_PER_MINUTE = 20;

  /**
   * A short beat needs more of them, so that the music still fits in a MIDI file, which holds no
   * tempo slower than about 3.6 quarters a minute
   */
  private static final int MIN_QUARTERS_PER_MINUTE = 4;

  private static final int MAX_PER_MINUTE = 999;

  /** The shortest note there is, which has no dots */
  static final int TICKS_PER_256TH = 315;

  private static final int TICKS_PER_32ND = 2520;
  static final int TICKS_PER_QUARTER = 20160;
  static final int TICKS_PER_WHOLE = 80640;

  /** What a time signature may count */
  private static final List<String> BEATS = Arrays.asList("1", "2", "4", "8", "16", "32", "64");

  /** What words may have besides letters, all of it in the fonts they are drawn with */
  private static final String PUNCTUATION =
      "\u2013\u2014\u2018\u2019\u201a\u201c\u201d\u201e\u2026";

  /** What \clef may have after it, and the constants of the diana_music Clef */
  private static final Map<String, String> CLEFS = new HashMap<String, String>();

  /** What may be after such a name, all of it between quotes: _8, ^15, _(8) or ^[8] */
  private static final Pattern CLEF_NUMBER =
      Pattern.compile("([_^])(8|15|\\(8\\)|\\(15\\)|\\[8\\]|\\[15\\])$");

  /** What \key may have after its tonic, and the diana_music Mode; two modes have two names */
  private static final Map<String, String> MODES = new HashMap<String, String>();

  static {
    CLEFS.put("treble", "TREBLE");
    CLEFS.put("violin", "TREBLE");
    CLEFS.put("G", "TREBLE");
    CLEFS.put("G2", "TREBLE");
    CLEFS.put("GG", "DOUBLE_G");
    CLEFS.put("tenorG", "TENOR_G");
    CLEFS.put("french", "FRENCH");
    CLEFS.put("soprano", "SOPRANO");
    CLEFS.put("mezzosoprano", "MEZZO_SOPRANO");
    CLEFS.put("alto", "ALTO");
    CLEFS.put("C", "ALTO");
    CLEFS.put("tenor", "TENOR");
    CLEFS.put("baritone", "BARITONE");
    CLEFS.put("varbaritone", "F_BARITONE");
    CLEFS.put("bass", "BASS");
    CLEFS.put("F", "BASS");
    CLEFS.put("subbass", "SUBBASS");
    CLEFS.put("percussion", "PERCUSSION");
    CLEFS.put("varpercussion", "PERCUSSION_BOX");
    // Only on a \new TabStaff, which has no other one
    CLEFS.put("tab", "TAB");

    MODES.put("\\major", "Major");
    MODES.put("\\ionian", "Major");
    MODES.put("\\minor", "Minor");
    MODES.put("\\aeolian", "Minor");
    MODES.put("\\dorian", "Dorian");
    MODES.put("\\phrygian", "Phrygian");
    MODES.put("\\lydian", "Lydian");
    MODES.put("\\mixolydian", "Mixolydian");
    MODES.put("\\locrian", "Locrian");
  }

  /** d'' -> 2, d, -> -1; d,' is an error */
  static int marks(List<LunaParser.OctaveContext> octave) {
    int marks = 0;
    for (LunaParser.OctaveContext mark : octave) {
      if (mark.start.getType() != octave.get(0).start.getType()) {
        throw CompileError.at(mark, "a note goes up with ' or down with , but not both");
      }
      marks += Tree.has(mark.OCTAVE_UP()) ? 1 : -1;
    }
    return marks;
  }

  /** Lengths without dots that are as long together: some number of 256ths, the longest first */
  static List<Length> lengths(int ticks) {
    List<Length> lengths = new ArrayList<Length>();
    int left = ticks;
    for (int number = 1; number <= 256; number *= 2) {
      Length length = new Length(Music.DURATIONS.get(String.valueOf(number)), 0);
      while (left >= length.ticks()) {
        lengths.add(length);
        left -= length.ticks();
      }
    }
    return lengths;
  }

  /** 80640 * 5/4 -> 100800; what does not divide evenly gives -1, which is no length at all */
  static int multiplied(int ticks, Token factor) {
    String[] parts = factor.getText().split("/");
    long times = factor(parts[0]);
    long part = parts.length == 1 ? 1 : factor(parts[1]);
    if (times < 1 || times > MAX_FACTOR || part < 1 || part > MAX_FACTOR) {
      throw CompileError.at(
          factor, "a length can be multiplied by 1 to " + MAX_FACTOR + ", not " + factor.getText());
    }
    long multiplied = ticks * times / part;
    return ticks * times % part == 0 && multiplied <= Integer.MAX_VALUE ? (int) multiplied : -1;
  }

  /** c4*2/3 -> written as a quarter, and two thirds as long */
  static Length multiplied(Length length, Token factor) {
    int ticks = multiplied(length.ticks(), factor);
    String[] parts = factor.getText().split("/");
    int times = factor(parts[0]);
    int part = parts.length == 1 ? 1 : factor(parts[1]);
    if ((long) length.ticks() * times > (long) MAX_MULTIPLIED * TICKS_PER_WHOLE * part) {
      throw CompileError.at(
          factor, "with this * it is too long: at most " + MAX_MULTIPLIED + " whole notes");
    }
    if (ticks < TICKS_PER_256TH) {
      throw CompileError.at(
          factor,
          ticks < 0
              ? "with this * its length does not come out even: use a fraction such as 2/3 or 4/5"
              : "with this * it is too short: it lasts at least as long as a 256th");
    }
    // 4/6 is the same as 2/3, and 3/3 is nothing
    int common = commonDivisor(times, part);
    return length.multiplied(times / common, part / common);
  }

  static int commonDivisor(int one, int other) {
    int common = one;
    int rest = other;
    while (rest > 0) {
      int next = common % rest;
      common = rest;
      rest = next;
    }
    return common;
  }

  static int factor(String digits) {
    return digits.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(digits);
  }

  /** fis' -> F#4, whatever is around it */
  static Pitch absolute(LunaParser.PitchContext ctx) {
    return pitch(ctx, OCTAVE_WITHOUT_MARKS + marks(ctx.octave()));
  }

  /** The same, but the octave is given; a \transpose, for example, cannot go to a drum */
  static Pitch pitch(LunaParser.PitchContext ctx, int octave) {
    if (DrumReader.isDrum(ctx)) {
      throw CompileError.at(ctx, "this must be a pitch like c', not a drum like " + ctx.getText());
    }
    Token name = ctx.NOTE_NAME().getSymbol();
    return new Pitch.Builder()
        .letter(NoteName.letter(name))
        .accidental(NoteName.accidental(name))
        .octave(octave)
        .build();
  }

  /** 4. -> a dotted quarter */
  static Length written(LunaParser.LengthContext ctx) {
    List<Token> dots = new ArrayList<Token>();
    for (TerminalNode dot : ctx.DOT()) {
      dots.add(dot.getSymbol());
    }
    return written(ctx.duration, ctx.duration.getText(), dots);
  }

  /** The same for 4.*2/3 after a syllable, which is only one token */
  static Length ofSyllable(Token token) {
    String[] parts = token.getText().split("\\*");
    String number = parts[0].trim().replace(".", "");
    List<Token> dots = Collections.nCopies(parts[0].trim().length() - number.length(), token);
    Length length = written(token, number, dots);
    if (parts.length == 1) {
      return length;
    }
    CommonToken factor = new CommonToken(token);
    factor.setText(parts[1].trim());
    return multiplied(length, factor);
  }

  /** The length of a number such as 4, or \breve, with these dots */
  static Length written(Token written, String number, List<Token> dots) {
    if (!Music.DURATIONS.containsKey(number)) {
      throw CompileError.at(
          written,
          "duration "
              + number
              + " is not supported: use \\longa, \\breve, 1, 2, 4, 8, 16, 32, 64, 128 or 256");
    }
    String duration = Music.DURATIONS.get(number);
    if (dots.size() > MAX_DOTS) {
      throw CompileError.at(dots.get(MAX_DOTS), "at most " + MAX_DOTS + " dots, like d4..");
    }
    if (duration.equals("HundredTwentyEighth") && dots.size() > 1) {
      throw CompileError.at(dots.get(1), "a 128th has at most one dot, like d128.");
    }
    if (duration.equals("TwoHundredFiftySixth") && !dots.isEmpty()) {
      throw CompileError.at(dots.get(0), "a 256th has no dots, like d256");
    }
    return new Length(duration, dots.size());
  }

  /** "Allegro" -> what is between the quotes */
  static String words(Token string) {
    String words = string.getText().substring(1, string.getText().length() - 1);
    if (words.trim().isEmpty()) {
      throw CompileError.at(string, "there are no words between these quotes, as in \"Allegro\"");
    }
    return drawable(words, string);
  }

  /** The same words, which are in this token, when the font has all of their letters */
  static String drawable(String words, Token token) {
    for (int character : words.codePoints().toArray()) {
      if (!isDrawable(character)) {
        throw CompileError.at(
            token,
            "words cannot have a "
                + CompileError.show(new String(Character.toChars(character)))
                + ": only letters, digits and punctuation can be drawn");
      }
    }
    return words;
  }

  /** Whether it is in the font; a backslash and a tab are refused as well */
  private static boolean isDrawable(int character) {
    boolean isPlain = character >= ' ' && character <= '~' && character != '\\';
    // From an inverted exclamation mark to a long s, but not the hyphen that is not seen
    boolean isAccented = character >= 0xA1 && character <= 0x17F && character != 0xAD;
    boolean isCyrillic = character >= 0x400 && character <= 0x45F;
    return isPlain || isAccented || isCyrillic || PUNCTUATION.indexOf(character) >= 0;
  }

  /** 4. = 60; its beat is not a length for the notes after it */
  static Tempo tempo(Optional<List<TextPart>> words, LunaParser.SpeedContext ctx) {
    Length beat = written(ctx.beat);
    if (beat.duration.equals("Longa") || Music.TICKS.get(beat.duration) < TICKS_PER_32ND) {
      throw CompileError.at(
          ctx.beat,
          "a tempo cannot count "
              + (!Tree.has(ctx.beat.LONGA()) ? ctx.beat.duration.getText() + "ths" : "a \\longa")
              + ": use a beat of \\breve, 1, 2, 4, 8, 16 or 32");
    }
    // How many of these beats a minute are as fast as those quarters, rounded up
    int slowest = (MIN_QUARTERS_PER_MINUTE * TICKS_PER_QUARTER + beat.ticks() - 1) / beat.ticks();
    int least = Math.max(MIN_PER_MINUTE, slowest);
    int perMinute = perMinute(ctx.perMinute, ctx.perMinute.getText(), least);
    if (!Tree.has(ctx.fastest)) {
      return new Tempo.Builder()
          .words(words)
          .beat(Optional.of(beat))
          .perMinute(perMinute)
          .fastest(perMinute)
          .build();
    }
    String text = ctx.fastest.getText();
    if (ctx.fastest.getType() == LunaLexer.FINGER) {
      if (!text.startsWith("-")) {
        throw CompileError.at(
            ctx.fastest,
            "a range of tempos has a - between its numbers, as in \\tempo 4 = 72 - 80");
      }
      text = text.substring(1);
    }
    int fastest = perMinute(ctx.fastest, text, least);
    if (fastest <= perMinute) {
      throw CompileError.at(
          ctx.fastest,
          "a range of tempos goes from the slowest to the fastest, as in \\tempo 4 = 72 - 80, but "
              + text
              + " is not faster than "
              + perMinute);
    }
    return new Tempo.Builder()
        .words(words)
        .beat(Optional.of(beat))
        .perMinute(perMinute)
        .fastest(fastest)
        .build();
  }

  private static int perMinute(Token token, String text, int least) {
    int perMinute = text.length() > 4 ? Integer.MAX_VALUE : Integer.parseInt(text);
    if (perMinute < least || perMinute > MAX_PER_MINUTE) {
      throw CompileError.at(
          token,
          "a tempo needs " + least + " to " + MAX_PER_MINUTE + " beats a minute, not " + text);
    }
    return perMinute;
  }

  static int octaves(LunaParser.OttavaContext ctx) {
    switch (ctx.octaves.getText()) {
      case "0":
        return 0;
      case "1":
        return 1;
      case "2":
        return 2;
      case "3":
        return 3;
      case "-1":
        return -1;
      case "-2":
        return -2;
      case "-3":
        return -3;
      default:
        throw CompileError.at(
            ctx.octaves,
            "an \\ottava is 1, 2 or 3 for octaves up, -1, -2 or -3 for octaves down, or 0 to end"
                + " it, not "
                + ctx.octaves.getText());
    }
  }

  /** \bar "||" -> Double, and \bar "" -> Hidden: no line, but a line of music may end there */
  static String barline(LunaParser.BarlineContext ctx) {
    if (Tree.has(ctx.SECTION())) {
      return "Double";
    }
    return barline(ctx.kind);
  }

  private static String barline(Token kind) {
    switch (kind.getText().substring(1, kind.getText().length() - 1)) {
      case "|":
        return "Single";
      case "||":
        return "Double";
      case "|.":
        return "Final";
      case "..":
        return "ThickThick";
      case "!":
        return "Dashed";
      case ";":
        return "Dotted";
      case "'":
        return "Tick";
      case "":
        return "Hidden";
      case ".|-|":
        return "ThickThin";
      case ".|:":
      case ".|:-|":
        return "RepeatStart";
      case ":|.":
        return "RepeatEnd";
      case ":..:":
        return "RepeatBoth";
      default:
        throw CompileError.at(
            kind,
            "\\bar "
                + kind.getText()
                + " is not supported: use \"|\", \"||\", \"|.\", \"..\", \"!\" for dashes, \";\""
                + " for dots, \"'\" for a tick, \"\" for none, or \".|:\", \":|.\" or \":..:\" for"
                + " repeat signs that are only drawn, as \\repeat volta 2 { } plays them, or"
                + " \".|-|\" for the lines of one without its dots");
    }
  }

  /** \clef bass -> BASS, and \clef "treble_8" -> TREBLE an octave lower */
  static Clef clef(LunaParser.ClefContext ctx) {
    if (Tree.has(ctx.CLEF_NAME())) {
      if (Tree.has(ctx.FINGER())) {
        String name = ctx.CLEF_NAME().getText() + ctx.FINGER().getText();
        throw CompileError.at(
            ctx.CLEF_NAME().getSymbol(),
            "a clef with a number needs quotes, like \\clef \"" + name + "\"");
      }
      return new Clef.Builder()
          .name(CLEFS.get(ctx.CLEF_NAME().getText()))
          .octaves(0)
          .number("Plain")
          .build();
    }
    String written = ctx.name.getText();
    String name = written.substring(1, written.length() - 1);
    int octaves = 0;
    String look = "Plain";
    Matcher number = CLEF_NUMBER.matcher(name);
    if (number.find()) {
      name = name.substring(0, number.start());
      octaves = number.group(2).contains("8") ? 1 : 2;
      if (number.group(1).equals("_")) {
        octaves = -octaves;
      }
      if (number.group(2).startsWith("(")) {
        look = "InParentheses";
      } else if (number.group(2).startsWith("[")) {
        look = "InBrackets";
      }
    }
    if (!CLEFS.containsKey(name)) {
      throw CompileError.at(ctx.name, "clef " + written + LunaError.UNKNOWN_CLEF);
    }
    return new Clef.Builder().name(CLEFS.get(name)).octaves(octaves).number(look).build();
  }

  /** \key d \major -> D major */
  static Key key(LunaParser.KeySignatureContext ctx) {
    Token tonic = ctx.NOTE_NAME().getSymbol();
    Pitch pitch =
        new Pitch.Builder()
            .letter(NoteName.letter(tonic))
            .accidental(NoteName.accidental(tonic))
            .octave(0)
            .build();
    if (pitch.isBetweenKeys()) {
      throw CompileError.at(
          tonic,
          "a key cannot start on " + tonic.getText() + ": no key signature has quarter tones");
    }
    return new Key.Builder()
        .letter(pitch.letter)
        .accidental(pitch.accidental)
        .mode(MODES.get(ctx.SCALE().getText()))
        .build();
  }

  static Time time(LunaParser.TimeSignatureContext ctx) {
    if (!Tree.has(ctx.FRACTION())) {
      throw CompileError.at(
          ctx, "a \\time with groups of beats needs a fraction after them, as in \\time 2,2,3 7/8");
    }
    Token fraction = ctx.FRACTION().getSymbol();
    String[] parts = fraction.getText().split("/");
    int beats = parts[0].length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(parts[0]);
    if (beats < 1 || beats > MAX_BEATS) {
      throw CompileError.at(
          fraction, "a time signature needs 1 to " + MAX_BEATS + " beats, not " + parts[0]);
    }
    if (!BEATS.contains(parts[1])) {
      throw CompileError.at(
          fraction, "\\time " + fraction.getText() + ": the beat must be 1, 2, 4, 8, 16, 32 or 64");
    }
    List<Integer> groups = new ArrayList<Integer>();
    int sum = 0;
    for (Token group : ctx.groups) {
      String text = group.getText();
      int size = text.length() > 2 ? Integer.MAX_VALUE : Integer.parseInt(text);
      if (size < 1 || size > MAX_BEATS) {
        throw CompileError.at(group, "a group has 1 to " + MAX_BEATS + " beats, not " + text);
      }
      groups.add(size);
      sum += size;
    }
    Time time = new Time(beats, parts[1], groups);
    if (!groups.isEmpty()) {
      checkGroups(ctx, time, sum);
    }
    return time;
  }

  private static void checkGroups(LunaParser.TimeSignatureContext ctx, Time time, int sum) {
    if (OWN_BEAMS.contains(time.toString())) {
      throw CompileError.at(
          ctx.groups.get(0),
          time
              + " always has the same beams, so it has no groups: write \\time "
              + time
              + (time.toString().equals("4/4") ? ", or 8/8 as in \\time 3,3,2 8/8" : ""));
    }
    if (sum != time.beats) {
      throw CompileError.at(
          ctx.groups.get(0),
          "\\time "
              + time.written()
              + ": the groups must have "
              + time.beats
              + (time.beats == 1 ? " beat" : " beats")
              + " in all, not "
              + sum);
    }
  }

  /** The same right inside the << >> of a piano, or of another group, which cannot have one */
  static String pianoStyle(LunaParser.AccidentalStyleContext ctx, boolean isPiano) {
    String name = ctx.getText().replace("\"", "").replaceFirst("\\\\accidentalStyle\\s+", "");
    if (isPiano && name.equals("piano")) {
      return "Piano";
    }
    if (isPiano && name.equals("piano-cautionary")) {
      return "PianoCautionary";
    }
    throw CompileError.at(
        ctx,
        "before the staves of a \\new PianoStaff there can only be the style piano or"
            + " piano-cautionary, and none before those of another group: write this in each"
            + " staff");
  }

  /**
   * \accidentalStyle modern-cautionary -> ModernCautionary
   *
   * @param staff the one that it is in, which a piano style needs to be in a piano
   */
  static String accidentalStyle(LunaParser.AccidentalStyleContext ctx, StaffSetup staff) {
    String text = ctx.getText().replace("\"", "");
    if (text.contains("Staff.piano")) {
      throw CompileError.at(
          ctx, "a piano style is for all staves of its piano: write it without the Staff.");
    }
    if (text.contains("piano") && !staff.isInPiano) {
      throw CompileError.at(ctx, "a piano style is only for the staves of a \\new PianoStaff");
    }
    String name = text.replaceFirst("\\\\accidentalStyle\\s+", "").replaceFirst("^Staff\\.", "");
    if (name.startsWith("Score.")) {
      name = name.substring("Score.".length());
      // Without other staves it is the same as the style of the piano
      if (!name.startsWith("piano") || !staff.isInOnlyPiano) {
        throw CompileError.at(
            ctx,
            "a style for the whole Score is only supported for a piano without other staves, as in"
                + " \\accidentalStyle Score.piano: write one without the Score. in each staff");
      }
    }
    if (name.equals("default")) {
      return "Default";
    } else if (name.equals("modern")) {
      return "Modern";
    } else if (name.equals("modern-cautionary")) {
      return "ModernCautionary";
    } else if (name.equals("neo-modern")) {
      return "NeoModern";
    } else if (name.equals("neo-modern-cautionary")) {
      return "NeoModernCautionary";
    } else if (name.equals("teaching")) {
      return "Teaching";
    } else if (name.equals("piano")) {
      return "Piano";
    } else if (name.equals("piano-cautionary")) {
      return "PianoCautionary";
    } else if (name.equals("forget")) {
      return "Forget";
    } else if (name.equals("dodecaphonic")) {
      return "Dodecaphonic";
    }
    throw CompileError.at(
        ctx, "there is no accidental style " + name + ": " + LunaError.ACCIDENTAL_STYLES);
  }
}
