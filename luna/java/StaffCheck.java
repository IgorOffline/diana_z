package luna;

import compiler.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Sheet.Clef;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Checks each \change Staff, \key, \clef and \ottava, and what else is for a staff from there on
 */
final class StaffCheck {
  static final String NO_VOICES_IN_DYNAMICS =
      "a \\new Dynamics has no voices: write its skips right in its { }";

  /** The \key, \clef, \ottava and so on that this is, for a single staff; null for all else */
  static ParserRuleContext staffSign(Item item) {
    if (item.key != null) {
      return item.key.ctx;
    }
    if (item.accidentalStyle != null) {
      return item.accidentalStyle;
    }
    if (item.staffLook != null) {
      return item.staffLook.ctx;
    }
    if (item.instrument != null) {
      return item.instrument;
    }
    if (item.transposition != null) {
      return item.transposition;
    }
    if (item.nameChange != null) {
      return item.nameChange;
    }
    if (item.beamChange != null && BeamReader.isForStaff(item.beamChange)) {
      return item.beamChange;
    }
    return item.clef != null ? item.clef : item.ottava;
  }

  /** \change Staff = "left" -> the place of that staff in the score, from 0 */
  static int place(LunaParser.StaffChangeContext change, StaffSetup settings) {
    Integer place = settings.places.get(change.name.getText());
    if (place == null) {
      throw CompileError.at(
          change.name,
          "no staff is called "
              + change.name.getText()
              + ": name it in the same score, as in \\new Staff = "
              + change.name.getText()
              + " { }");
    }
    if (settings.isForDrums
        || settings.isRhythmic
        || settings.isDynamics
        || settings.stavesWithoutPitches.contains(change.name.getText())) {
      throw CompileError.at(
          change,
          "a voice cannot go to or from a \\new DrumStaff, \\new RhythmicStaff or \\new Dynamics");
    }
    return place;
  }

  /** A \key and a \clef are allowed where only the rhythm counts, and cannot be seen */
  static void checkRhythmicStaff(List<Item> items) {
    for (Item item : items) {
      Token sign = null;
      if (item.ottava != null) {
        sign = item.ottava.start;
      } else if (!item.marks.pedalsDown.isEmpty()) {
        sign = item.marks.pedalsDown.get(0);
      } else if (!item.marks.pedalsUp.isEmpty()) {
        sign = item.marks.pedalsUp.get(0);
      }
      if (sign != null) {
        throw CompileError.at(
            sign, "a \\new RhythmicStaff shows only the rhythm, so it has no " + sign.getText());
      }
      for (List<Item> voice : item.otherVoices) {
        checkRhythmicStaff(voice);
      }
    }
  }

  /**
   * A \new Dynamics has skips with dynamics, words and pedals; what is for all staves, such as a
   * \tempo or \break, may be between them
   */
  static void checkDynamics(List<Item> items) {
    for (Item item : items) {
      if (!item.otherVoices.isEmpty()) {
        Token start = firstStart(item.otherVoices.get(0));
        if (start != null) {
          throw CompileError.at(start, NO_VOICES_IN_DYNAMICS);
        }
      }
      if (item.event != null) {
        checkDynamics(item);
      }
      Token sign = notInDynamics(item);
      if (sign != null) {
        throw CompileError.at(
            sign,
            "a \\new Dynamics cannot have a "
                + sign.getText()
                + ": write it in the music of a staff");
      }
    }
  }

  private static void checkDynamics(Item item) {
    MarkTokenGroup marks = item.marks;
    if (!(item.event instanceof Music.Skip)) {
      Token start = marks.start == null ? marks.again : marks.start;
      String what = start == null ? "" : ", not " + start.getText();
      throw CompileError.at(
          start == null ? marks.barRest : start,
          "a \\new Dynamics has only skips, as in \\new Dynamics { s2\\p s2\\f }" + what);
    }
    Token[] others = {
      marks.fermata,
      marks.trill.start,
      marks.trill.end,
      marks.words.start,
      marks.words.end,
      marks.melismaStart,
      marks.melismaEnd
    };
    for (Token other : others) {
      if (other != null) {
        throw CompileError.at(
            other,
            "a \\new Dynamics has only dynamics, hairpins, words and pedals, not "
                + other.getText());
      }
    }
  }

  /** What only a staff with notes has, or null */
  private static Token notInDynamics(Item item) {
    ParserRuleContext[] all = {
      // A \set may be for the name of the piano around it
      item.nameChange == null ? staffSign(item) : null,
      item.time,
      item.timeStyle,
      item.pickup,
      item.barline,
      item.staffChange,
      item.jumpSign,
      item.jump,
    };
    for (ParserRuleContext each : all) {
      if (each != null) {
        return each.start;
      }
    }
    if (item.grace != null) {
      return item.grace.start;
    }
    if (item.smallNotes != null) {
      return firstStart(item.smallNotes);
    }
    for (Token each : new Token[] {item.cadenza, item.breath, item.fine, item.voiceNumber}) {
      if (each != null) {
        return each;
      }
    }
    boolean isScale = item.direction != null && item.direction.getType() == LunaLexer.SIZE;
    return isScale ? item.direction : null;
  }

  private static Token firstStart(List<Item> items) {
    for (Item item : items) {
      if (item.marks.start != null) {
        return item.marks.start;
      }
    }
    return null;
  }

  /** Drums have a clef of their own, and nothing that is only for pitches */
  static void checkDrumStaff(List<Item> items, StaffSetup settings) {
    if (settings.key != null) {
      throw onDrumStaff(settings.key.ctx);
    }
    if (settings.clef != null) {
      checkDrumClef(settings.clef);
    }
    checkDrumStaff(items);
  }

  private static void checkDrumStaff(List<Item> items) {
    for (Item item : items) {
      if (item.key != null) {
        throw onDrumStaff(item.key.ctx);
      }
      if (item.ottava != null) {
        throw onDrumStaff(item.ottava);
      }
      if (item.instrument != null) {
        throw CompileError.at(item.instrument, InstrumentReader.NOT_FOR_DRUMS);
      }
      if (item.transposition != null) {
        throw onDrumStaff(item.transposition);
      }
      if (item.clef != null) {
        checkDrumClef(item.clef);
      }
      for (List<Item> voice : item.otherVoices) {
        checkDrumStaff(voice);
      }
    }
  }

  private static CompileError onDrumStaff(ParserRuleContext sign) {
    return CompileError.at(
        sign, "a drum staff has no pitches, so it cannot have a " + sign.start.getText());
  }

  private static void checkDrumClef(LunaParser.ClefContext ctx) {
    Clef clef = SymbolReader.clef(ctx);
    if (!clef.name.startsWith("PERCUSSION") || clef.octaves != 0) {
      throw CompileError.at(ctx, "a drum staff has only a \\clef percussion or varpercussion");
    }
  }

  /**
   * A \change Staff needs a note or rest after it in the same voice; and what belongs to a staff,
   * and not to its notes, is in the music of that staff
   *
   * @param staff the staff that the items start on
   */
  static void checkStaffChanges(List<Item> items, int staff, StaffSetup settings) {
    int around = staff;
    int last = staff;
    LunaParser.StaffChangeContext change = null;
    Token tie = null;
    for (Item item : items) {
      if (item.staffChange != null) {
        change = item.staffChange;
        staff = place(change, settings);
      } else if (!item.otherVoices.isEmpty()) {
        for (List<Item> voice : item.otherVoices) {
          checkStaffChanges(voice, staff, settings);
        }
        around = staff;
      } else if (item.isVoicesEdge && !item.isSameVoice) {
        if (change != null) {
          throw nothingFollows(change);
        }
        staff = around;
      } else if (item.event != null) {
        if (tie != null && staff != last) {
          throw CompileError.at(tie, "a ~ cannot go to a note on another staff: use a slur ( )");
        }
        tie = item.marks.anyTie();
        last = staff;
        change = null;
      }
      if (staff != settings.index) {
        checkOnOtherStaff(item);
      }
    }
    if (change != null) {
      throw nothingFollows(change);
    }
  }

  /** The \key, \clef, \ottava and pedals of a staff are not in the music of another one */
  private static void checkOnOtherStaff(Item item) {
    Token sign = null;
    if (staffSign(item) != null) {
      sign = staffSign(item).start;
    } else if (!item.marks.pedalsDown.isEmpty()) {
      sign = item.marks.pedalsDown.get(0);
    } else if (!item.marks.pedalsUp.isEmpty()) {
      sign = item.marks.pedalsUp.get(0);
    }
    if (sign != null) {
      throw CompileError.at(
          sign,
          "write this "
              + sign.getText()
              + " in the music of the staff that it is for, not after a \\change Staff");
    }
  }

  /**
   * There is only one key and one clef at a time, and every \key and \clef needs a note or rest
   * after it
   */
  static void checkKeysAndClefs(List<Item> items, StaffSetup settings) {
    KeyMark key = settings.key;
    LunaParser.ClefContext clef = settings.clef;
    for (Item item : items) {
      if (item.event != null) {
        key = null;
        clef = null;
      } else if (item.key != null) {
        if (key != null && !key.key.isSame(item.key.key)) {
          throw anotherOne(key.ctx, item.key.ctx);
        }
        key = item.key;
      } else if (item.clef != null) {
        if (clef != null && !SymbolReader.clef(clef).isSame(SymbolReader.clef(item.clef))) {
          throw anotherOne(clef, item.clef);
        }
        clef = item.clef;
      }
    }
    // One before all of the music may also be before none at all
    if (key != null && key != settings.key) {
      throw nothingFollows(key.ctx);
    }
    if (clef != null && clef != settings.clef) {
      throw nothingFollows(clef);
    }
    checkKeysAndClefsOfVoices(items, settings);
  }

  /** A \key or \clef in one of several voices is for all, so another one at that time must agree */
  private static void checkKeysAndClefsOfVoices(List<Item> items, StaffSetup settings) {
    Map<Integer, KeyMark> keys = new HashMap<Integer, KeyMark>();
    Map<Integer, LunaParser.ClefContext> clefs = new HashMap<Integer, LunaParser.ClefContext>();
    if (settings.key != null) {
      keys.put(0, settings.key);
    }
    if (settings.clef != null) {
      clefs.put(0, settings.clef);
    }
    addKeysAndClefs(items, 0, keys, clefs);
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addKeysAndClefs(voice, position, keys, clefs);
      }
      position += item.ticks();
    }
  }

  private static void addKeysAndClefs(
      List<Item> items,
      int position,
      Map<Integer, KeyMark> keys,
      Map<Integer, LunaParser.ClefContext> clefs) {
    for (Item item : items) {
      if (item.key != null) {
        KeyMark before = keys.put(position, item.key);
        if (before != null && !before.key.isSame(item.key.key)) {
          throw anotherOne(before.ctx, item.key.ctx);
        }
      }
      if (item.clef != null) {
        LunaParser.ClefContext before = clefs.put(position, item.clef);
        if (before != null && !SymbolReader.clef(before).isSame(SymbolReader.clef(item.clef))) {
          throw anotherOne(before, item.clef);
        }
      }
      position += item.ticks();
    }
  }

  /** Notes must follow an \ottava, but not \ottava 0: it may be there only to end the one before */
  static void checkOttavas(List<Item> items) {
    LunaParser.OttavaContext last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.ottava != null) {
        last = item.ottava;
      }
    }
    if (last != null && SymbolReader.octaves(last) != 0) {
      throw nothingFollows(last);
    }
    Map<Integer, LunaParser.OttavaContext> ottavas = ottavas(items, 0);
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        Map<Integer, LunaParser.OttavaContext> others = ottavas(voice, position);
        checkSameOttavas(ottavas, others);
        ottavas.putAll(others);
      }
      position += item.ticks();
    }
  }

  /** The last \ottava at each place in these items, the first of which starts at this position */
  private static Map<Integer, LunaParser.OttavaContext> ottavas(List<Item> items, int position) {
    Map<Integer, LunaParser.OttavaContext> ottavas =
        new TreeMap<Integer, LunaParser.OttavaContext>();
    for (Item item : items) {
      if (item.ottava != null) {
        ottavas.put(position, item.ottava);
      }
      position += item.ticks();
    }
    return ottavas;
  }

  /** An \ottava in one of several voices is for all, so another one at that time must agree */
  private static void checkSameOttavas(
      Map<Integer, LunaParser.OttavaContext> first, Map<Integer, LunaParser.OttavaContext> second) {
    for (Map.Entry<Integer, LunaParser.OttavaContext> entry : second.entrySet()) {
      LunaParser.OttavaContext before = first.get(entry.getKey());
      if (before != null
          && SymbolReader.octaves(before) != SymbolReader.octaves(entry.getValue())) {
        throw anotherOne(before, entry.getValue());
      }
    }
  }

  /** A note or rest must follow a \numericTimeSignature, an \accidentalStyle and so on */
  static void checkStyles(List<Item> items) {
    ParserRuleContext last = null;
    for (Item item : items) {
      if (item.event != null) {
        last = null;
      } else if (item.timeStyle != null) {
        last = item.timeStyle;
      } else if (item.accidentalStyle != null) {
        last = item.accidentalStyle;
      } else if (item.staffLook != null) {
        last = item.staffLook.ctx;
      }
    }
    if (last != null) {
      throw nothingFollows(last);
    }
  }

  /**
   * There is one instrument at a time, for all voices of the staff, and one transposition; a note
   * or rest must follow each \set and \transposition
   */
  static void checkSounds(List<Item> items, boolean isTransposition) {
    Map<Integer, ParserRuleContext> sounds = new HashMap<Integer, ParserRuleContext>();
    addSounds(items, 0, isTransposition, sounds);
    int position = 0;
    ParserRuleContext last = null;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addSounds(voice, position, isTransposition, sounds);
      }
      position += item.ticks();
      if (item.event != null) {
        last = null;
      } else if (sound(item, isTransposition) != null) {
        last = sound(item, isTransposition);
      }
    }
    if (last != null) {
      throw nothingFollows(last);
    }
  }

  private static void addSounds(
      List<Item> items,
      int position,
      boolean isTransposition,
      Map<Integer, ParserRuleContext> sounds) {
    for (Item item : items) {
      ParserRuleContext sound = sound(item, isTransposition);
      if (sound != null) {
        ParserRuleContext before = sounds.put(position, sound);
        if (before != null && !soundName(before).equals(soundName(sound))) {
          throw anotherOne(before, sound);
        }
      }
      position += item.ticks();
    }
  }

  private static ParserRuleContext sound(Item item, boolean isTransposition) {
    return isTransposition ? item.transposition : item.instrument;
  }

  private static String soundName(ParserRuleContext sound) {
    if (sound instanceof LunaParser.InstrumentContext) {
      return InstrumentReader.instrument((LunaParser.InstrumentContext) sound);
    }
    return SymbolReader.absolute(((LunaParser.TranspositionContext) sound).pitch()).toString();
  }

  /** Two \key or two \clef at the same time that do not agree */
  static CompileError anotherOne(ParserRuleContext before, ParserRuleContext change) {
    return CompileError.at(
        change,
        "another "
            + change.start.getText()
            + " starts at the same time, on line "
            + before.start.getLine()
            + ": a staff has one at a time");
  }

  /** Such as a \key, \clef, \ottava or \time at the end of a staff */
  static CompileError nothingFollows(ParserRuleContext last) {
    return CompileError.at(
        last,
        "nothing is played after this " + last.start.getText() + ": a note or rest must follow");
  }
}
