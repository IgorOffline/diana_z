package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.TerminalNode;

/** Reads the names of drums, and refuses signs that need a pitch or a string */
final class DrumReader {
  /** The diana_music Drum of each name; all have a short name and a long one */
  private static final Map<String, String> DRUMS = new HashMap<String, String>();

  /** How many steps each Drum is over the middle line of the staff, as the diana_music one says */
  private static final Map<String, Integer> PLACES = new HashMap<String, Integer>();

  static {
    add("bda", "acousticbassdrum", "AcousticBassDrum", -3);
    add("bd", "bassdrum", "BassDrum", -3);
    add("ss", "sidestick", "SideStick", 1);
    add("sna", "acousticsnare", "AcousticSnare", 1);
    add("sn", "snare", "Snare", 1);
    add("sne", "electricsnare", "ElectricSnare", 1);
    add("hc", "handclap", "HandClap", 1);
    add("tomfl", "lowfloortom", "LowFloorTom", -4);
    add("tomfh", "highfloortom", "HighFloorTom", -2);
    add("toml", "lowtom", "LowTom", -1);
    add("tomml", "lowmidtom", "LowMidTom", 0);
    add("tommh", "himidtom", "HighMidTom", 2);
    add("tomh", "hightom", "HighTom", 4);
    add("hhc", "closedhihat", "ClosedHiHat", 3);
    add("hh", "hihat", "HiHat", 3);
    add("hho", "openhihat", "OpenHiHat", 3);
    add("hhho", "halfopenhihat", "HalfOpenHiHat", 3);
    add("hhp", "pedalhihat", "PedalHiHat", -5);
    add("hhs", "splashhihat", "SplashHiHat", -5);
    add("cymca", "crashcymbala", "CrashCymbalA", 5);
    add("cymc", "crashcymbal", "CrashCymbal", 5);
    add("cymcb", "crashcymbalb", "CrashCymbalB", 5);
    add("cymra", "ridecymbala", "RideCymbalA", 5);
    add("cymr", "ridecymbal", "RideCymbal", 5);
    add("cymrb", "ridecymbalb", "RideCymbalB", 5);
    add("rb", "ridebell", "RideBell", 5);
    add("cymch", "chinesecymbal", "ChineseCymbal", 5);
    add("cyms", "splashcymbal", "SplashCymbal", 5);
    add("cb", "cowbell", "Cowbell", 5);
    add("vibs", "vibraslap", "Vibraslap", 4);
  }

  private static void add(String name, String longName, String drum, int place) {
    DRUMS.put(name, drum);
    DRUMS.put(longName, drum);
    PLACES.put(drum, place);
  }

  /** Whether it is the name of a drum, such as sn, and not of a pitch */
  static boolean isDrum(LunaParser.PitchContext ctx) {
    return ctx.DRUM_NAME() != null;
  }

  /** Whether these are drums: the notes of one chord are all drums, or none of them is */
  static boolean areDrums(List<Pitch> pitches) {
    return !pitches.isEmpty() && pitches.get(0).drum != null;
  }

  /** sn -> the snare, a step over the middle line, where the percussion clef has a D4 */
  static Pitch drum(LunaParser.PitchContext ctx) {
    String name = ctx.DRUM_NAME().getText();
    if (!ctx.octave().isEmpty()) {
      throw CompileError.at(
          ctx.octave(0), "a drum has no octaves: leave out this " + ctx.octave(0).getText());
    }
    String drum = DRUMS.get(name);
    return Pitch.ofDrum(name, drum, PLACES.get(drum));
  }

  /**
   * Refuses two drums of a chord at the same place, such as hh and hho, which would be drawn one on
   * top of the other, and two that both have the sign of an open hi-hat
   */
  static void checkPlace(LunaParser.PitchContext ctx, List<Pitch> others, Pitch drum) {
    for (Pitch other : others) {
      if (other.steps() == drum.steps()) {
        throw CompileError.at(
            ctx,
            other
                + " and "
                + drum
                + " have the same place on the staff, so they cannot be in one chord");
      }
      if (sign(drum) != null && sign(drum).equals(sign(other))) {
        throw CompileError.at(
            ctx, other + " and " + drum + " both have the sign of an open hi-hat: use one of them");
      }
    }
  }

  /** The sign that this drum always has, as it is written at other notes; null for most */
  private static String sign(Pitch drum) {
    if (drum.drum.equals("ClosedHiHat")) {
      return "\\stopped";
    }
    boolean isOpen = drum.drum.equals("OpenHiHat") || drum.drum.equals("SplashHiHat");
    return isOpen ? "\\open" : null;
  }

  /** The signs after a drum, or after several that are struck together */
  static void checkMarks(List<Pitch> drums, List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      Token sign = mark.sided() == null ? mark.start : mark.sided().stop;
      switch (sign.getType()) {
        case LunaLexer.PLACED_REST:
          throw CompileError.at(sign, "a rest cannot be at the height of a drum: write r4");
        case LunaLexer.GLISSANDO:
        case LunaLexer.BEND:
        case LunaLexer.ARPEGGIO:
        case LunaLexer.HARMONIC:
        case LunaLexer.STRING_NUMBER:
        case LunaLexer.PLUCK:
          throw notForDrums(sign);
        case LunaLexer.TECHNIQUE:
          checkOwnSign(drums, sign);
          break;
        default:
          break;
      }
    }
  }

  /** The signs of one of several drums in a chord */
  static void checkChordNote(LunaParser.ChordNoteContext note, List<Pitch> drums) {
    checkShown(note.shown());
    List<TerminalNode> signs = new ArrayList<TerminalNode>();
    signs.addAll(note.HARMONIC());
    signs.addAll(note.STRING_NUMBER());
    signs.addAll(note.PLUCK());
    if (!signs.isEmpty()) {
      throw notForDrums(signs.get(0).getSymbol());
    }
    for (LunaParser.NoteSignContext sign : note.noteSign()) {
      if (sign.TECHNIQUE() != null) {
        checkOwnSign(drums, sign.stop);
      }
    }
  }

  /** A ! or ? is for an accidental, which a drum does not have */
  static void checkShown(List<LunaParser.ShownContext> shown) {
    if (!shown.isEmpty()) {
      throw CompileError.at(
          shown.get(0), "a drum has no accidental, so leave out this " + shown.get(0).getText());
    }
  }

  private static CompileError notForDrums(Token sign) {
    return CompileError.at(
        sign, "a drum has no pitch and no strings, so it cannot have a " + sign.getText());
  }

  /** Refuses the sign that one of these drums always has, such as the \open of an hho */
  private static void checkOwnSign(List<Pitch> drums, Token sign) {
    for (Pitch drum : drums) {
      if (sign.getText().equals(sign(drum))) {
        throw CompileError.at(
            sign, drum + " always has this sign: leave out the " + sign.getText());
      }
    }
  }

  /**
   * A tie between drums goes by their order: the first drum that is tied goes on as the first one
   * of the next chord, and so on, so they must be the same drums there
   */
  static void checkTies(Item item, Item after) {
    List<Pitch> drums = item.pitches();
    List<Integer> tied = new ArrayList<Integer>(item.event.marks.tiedNotes);
    if (item.marks.tie != null) {
      tied.clear();
      for (int i = 0; i < drums.size(); i++) {
        tied.add(i);
      }
    }
    Collections.sort(tied);
    for (int i = 0; i < tied.size(); i++) {
      Pitch drum = drums.get(tied.get(i));
      if (i >= after.pitches().size() || !after.pitches().get(i).isSame(drum)) {
        throw CompileError.at(
            item.marks.anyTie(),
            "a ~ holds a drum on in the same place of the next chord, where "
                + drum
                + " must be number "
                + (i + 1));
      }
    }
  }
}
