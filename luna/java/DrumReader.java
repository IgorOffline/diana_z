package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.TerminalNode;

/** Reads the names of drums, and refuses signs that need a pitch or a string */
final class DrumReader {
  /** The diana_music Drum of each name; all have a short name and a long one */
  private static final Map<String, String> DRUMS = new HashMap<String, String>();

  /**
   * By the diana_music DrumStyle of a staff, how many steps each Drum that the style knows is over
   * the middle line, as diana_music says it too
   */
  private static final Map<String, Map<String, Integer>> PLACES =
      new TreeMap<String, Map<String, Integer>>();

  /** The DrumStyle of each name after drumStyleTable = */
  private static final Map<String, String> STYLES = new TreeMap<String, String>();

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
    add("ssh", "hisidestick", "HighSideStick");
    add("ssl", "losidestick", "LowSideStick");
    add("tamb", "tambourine", "Tambourine");
    add("bohm", "mutehibongo", "MuteHighBongo");
    add("boh", "hibongo", "HighBongo");
    add("boho", "openhibongo", "OpenHighBongo");
    add("bolm", "mutelobongo", "MuteLowBongo");
    add("bol", "lobongo", "LowBongo");
    add("bolo", "openlobongo", "OpenLowBongo");
    add("cghm", "mutehiconga", "MuteHighConga");
    add("cglm", "muteloconga", "MuteLowConga");
    add("cgho", "openhiconga", "OpenHighConga");
    add("cgh", "hiconga", "HighConga");
    add("cglo", "openloconga", "OpenLowConga");
    add("cgl", "loconga", "LowConga");
    add("timh", "hitimbale", "HighTimbale");
    add("timl", "lotimbale", "LowTimbale");
    add("agh", "hiagogo", "HighAgogo");
    add("agl", "loagogo", "LowAgogo");
    add("cab", "cabasa", "Cabasa");
    add("mar", "maracas", "Maracas");
    add("whs", "shortwhistle", "ShortWhistle");
    add("whl", "longwhistle", "LongWhistle");
    add("guis", "shortguiro", "ShortGuiro");
    add("guil", "longguiro", "LongGuiro");
    add("gui", "guiro", "Guiro");
    add("cl", "claves", "Claves");
    add("wbh", "hiwoodblock", "HighWoodblock");
    add("wbl", "lowoodblock", "LowWoodblock");
    add("cuim", "mutecuica", "MuteCuica");
    add("cuio", "opencuica", "OpenCuica");
    add("trim", "mutetriangle", "MuteTriangle");
    add("tri", "triangle", "Triangle");
    add("trio", "opentriangle", "OpenTriangle");

    place("Timbales", -1, "LowSideStick", "LowTimbale");
    place("Timbales", 1, "HighSideStick", "HighTimbale");
    place("Timbales", 2, "Cowbell");
    place("Congas", -1, "LowSideStick", "LowConga", "OpenLowConga", "MuteLowConga");
    place("Congas", 1, "HighSideStick", "HighConga", "OpenHighConga", "MuteHighConga");
    place("Bongos", -1, "LowSideStick", "LowBongo", "OpenLowBongo", "MuteLowBongo");
    place("Bongos", 1, "HighSideStick", "HighBongo", "OpenHighBongo", "MuteHighBongo");
    place("Percussion", 0, "OpenTriangle", "MuteTriangle", "Triangle", "ShortGuiro", "LongGuiro");
    place("Percussion", 0, "Guiro", "Cowbell", "Claves", "Tambourine", "Cabasa", "Maracas");
    place("Percussion", 0, "HandClap");

    STYLES.put("#drums-style", "Set");
    STYLES.put("#timbales-style", "Timbales");
    STYLES.put("#congas-style", "Congas");
    STYLES.put("#bongos-style", "Bongos");
    STYLES.put("#percussion-style", "Percussion");
  }

  /** One of a drum set */
  private static void add(String name, String longName, String drum, int place) {
    add(name, longName, drum);
    place("Set", place, drum);
  }

  private static void add(String name, String longName, String drum) {
    DRUMS.put(name, drum);
    DRUMS.put(longName, drum);
  }

  private static void place(String style, int place, String... drums) {
    if (!PLACES.containsKey(style)) {
      PLACES.put(style, new HashMap<String, Integer>());
    }
    for (String drum : drums) {
      PLACES.get(style).put(drum, place);
    }
  }

  /** #timbales-style -> Timbales; empty for a name that is not that of a style */
  static Optional<String> style(String name) {
    return Optional.ofNullable(STYLES.get(name));
  }

  /** Whether it is the name of a drum, such as sn, and not of a pitch */
  static boolean isDrum(LunaParser.PitchContext ctx) {
    return Tree.has(ctx.DRUM_NAME());
  }

  /** Whether these are drums: the notes of one chord are all drums, or none of them is */
  static boolean areDrums(List<Pitch> pitches) {
    return !pitches.isEmpty() && pitches.get(0).drum.isPresent();
  }

  /**
   * sn -> the snare, a step over the middle line, where the percussion clef has a D4
   *
   * @param staff what the drum is on, or empty in a music block, which can be for any drums
   */
  static Pitch drum(LunaParser.PitchContext ctx, Optional<LunaParser.StaffContext> staff) {
    String name = ctx.DRUM_NAME().getText();
    if (!ctx.octave().isEmpty()) {
      throw CompileError.at(
          ctx.octave(0), "a drum has no octaves: leave out this " + ctx.octave(0).getText());
    }
    String drum = DRUMS.get(name);
    String style = staff.isPresent() ? StaffOption.drumStyle(staff.get()) : "Set";
    boolean hasPlace = PLACES.get(style).containsKey(drum);
    String others = stylesWith(drum);
    if (!hasPlace && staff.isPresent() && !others.isEmpty()) {
      throw CompileError.at(
          ctx,
          "this staff has no place for a "
              + name
              + ", which needs a \\new DrumStaff \\with { drumStyleTable = "
              + others
              + " }");
    }
    // Those that no style knows, such as whistles, are in the middle of any staff
    return Pitch.ofDrum(name, drum, style, hasPlace ? PLACES.get(style).get(drum) : 0);
  }

  /** "#bongos-style, #congas-style or #timbales-style": those that know this drum */
  private static String stylesWith(String drum) {
    List<String> names = new ArrayList<String>();
    for (Map.Entry<String, String> style : STYLES.entrySet()) {
      if (PLACES.get(style.getValue()).containsKey(drum)) {
        names.add(style.getKey());
      }
    }
    if (names.size() < 2) {
      return String.join("", names);
    }
    int last = names.size() - 1;
    return String.join(", ", names.subList(0, last)) + " or " + names.get(last);
  }

  /** Whether the staff that it is on is not known, as in a music block, and so not its place */
  private static boolean isWithoutPlace(Pitch drum) {
    return !PLACES.get(drum.drumStyle.get()).containsKey(drum.drum.get());
  }

  /**
   * Refuses two drums of a chord at the same place, such as hh and hho, which would be drawn one on
   * top of the other, and two that both have the sign of an open hi-hat
   */
  static void checkPlace(
      LunaParser.PitchContext ctx,
      List<Pitch> others,
      Pitch drum,
      Optional<LunaParser.StaffContext> staff) {
    for (Pitch other : others) {
      boolean isInAnyPlace = isWithoutPlace(other) || isWithoutPlace(drum);
      if (other.steps() == drum.steps() && !(!staff.isPresent() && isInAnyPlace)) {
        throw CompileError.at(
            ctx,
            other
                + " and "
                + drum
                + " have the same place on the staff, so they cannot be in one chord");
      }
      boolean isInSet = drum.drumStyle.get().equals("Set");
      if (isInSet && sign(drum).isPresent() && sign(drum).equals(sign(other))) {
        throw CompileError.at(
            ctx, other + " and " + drum + " both have the sign of an open hi-hat: use one of them");
      }
    }
  }

  /** The sign that this drum always has, as it is written at other notes; empty for most */
  private static Optional<String> sign(Pitch drum) {
    if (isWithoutPlace(drum)) {
      return Optional.empty();
    }
    return sign(drum.drum.get());
  }

  private static Optional<String> sign(String name) {
    switch (name) {
      case "ShortGuiro":
        return Optional.of("\\staccato");
      case "LongGuiro":
        return Optional.of("\\tenuto");
      case "ClosedHiHat":
        return Optional.of("\\stopped");
      case "SplashHiHat":
        return Optional.of("\\open");
      default:
        return signByStart(name);
    }
  }

  // MuteCuica and the like are stopped, OpenTriangle and the like open
  private static Optional<String> signByStart(String name) {
    if (name.startsWith("Mute")) {
      return Optional.of("\\stopped");
    }
    return name.startsWith("Open") ? Optional.of("\\open") : Optional.<String>empty();
  }

  /** The signs after a drum, or after several that are struck together */
  static void checkMarks(List<Pitch> drums, List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      checkMark(drums, !Tree.has(mark.sided()) ? mark.start : mark.sided().stop);
    }
  }

  private static void checkMark(List<Pitch> drums, Token sign) {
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
      case LunaLexer.STACCATO:
      case LunaLexer.TENUTO:
        checkOwnSign(drums, sign);
        return;
      default:
        return;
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
      if (Tree.has(sign.TECHNIQUE()) || Tree.has(sign.articulation())) {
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
    String name = sign.getText();
    if (sign.getType() == LunaLexer.STACCATO) {
      name = "\\staccato";
    } else if (sign.getType() == LunaLexer.TENUTO) {
      name = "\\tenuto";
    }
    for (Pitch drum : drums) {
      if (sign(drum).isPresent() && name.equals(sign(drum).get())) {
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
    List<Integer> tied = new ArrayList<Integer>(item.event.get().marks.tiedNotes);
    if (item.marks.tie.isPresent()) {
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
            item.marks.anyTie().get(),
            "a ~ holds a drum on in the same place of the next chord, where "
                + drum
                + " must be number "
                + (i + 1));
      }
    }
  }
}
