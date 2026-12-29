package luna;

import compiler.CompileError;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Music.Clef;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Checks each \change Staff, \key, \clef and \ottava, and what else is for a staff from there on
 */
final class StaffCheck {
  /** The \key, \clef or \ottava that this is, which is for a single staff; null for all else */
  static ParserRuleContext staffSign(Item item) {
    if (item.key != null) {
      return item.key.ctx;
    }
    if (item.accidentalStyle != null) {
      return item.accidentalStyle;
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
    if (settings.isForDrums || settings.drumStaves.contains(change.name.getText())) {
      throw CompileError.at(change, "a voice cannot go to or from a \\new DrumStaff");
    }
    return place;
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
      }
    }
    if (last != null) {
      throw nothingFollows(last);
    }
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
