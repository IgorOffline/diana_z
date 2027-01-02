package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.Event;
import luna.Music.Skip;
import luna.Sheet.Clef;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Checks each \change Staff, \key, \clef and \ottava, and what else is for a staff from there on
 */
final class StaffCheck {
  static final String NO_VOICES_IN_DYNAMICS =
      "a \\new Dynamics has no voices: write its skips right in its { }";

  /** The \key, \clef, \ottava and so on that this is, for a single staff; empty for all else */
  static Optional<ParserRuleContext> staffSign(Item item) {
    if (item.key.isPresent()) {
      return Optional.<ParserRuleContext>of(item.key.get().ctx);
    }
    if (item.accidentalStyle.isPresent()) {
      return Optional.<ParserRuleContext>of(item.accidentalStyle.get());
    }
    if (item.staffLook.isPresent()) {
      return Optional.<ParserRuleContext>of(item.staffLook.get().ctx);
    }
    if (item.headMerge.isPresent()) {
      return Optional.<ParserRuleContext>of(item.headMerge.get());
    }
    if (item.instrument.isPresent()) {
      return Optional.<ParserRuleContext>of(item.instrument.get());
    }
    if (item.transposition.isPresent()) {
      return Optional.<ParserRuleContext>of(item.transposition.get());
    }
    if (item.nameChange.isPresent()) {
      return Optional.<ParserRuleContext>of(item.nameChange.get());
    }
    if (item.beamChange.isPresent() && BeamReader.isForStaff(item.beamChange.get())) {
      return Optional.<ParserRuleContext>of(item.beamChange.get());
    }
    if (item.arpeggioChange.isPresent()) {
      return Optional.<ParserRuleContext>of(item.arpeggioChange.get());
    }
    if (item.tabChange.isPresent()) {
      return Optional.<ParserRuleContext>of(item.tabChange.get());
    }
    if (item.clef.isPresent()) {
      return Optional.<ParserRuleContext>of(item.clef.get());
    }
    if (item.ottava.isPresent()) {
      return Optional.<ParserRuleContext>of(item.ottava.get());
    }
    return Optional.empty();
  }

  /** \change Staff = "left" -> the place of that staff in the score, from 0 */
  static int place(StaffMove change, StaffSetup settings) {
    if (!settings.places.containsKey(change.name())) {
      throw CompileError.at(
          change.place(),
          (change.isAuto() ? "this \\autoChange needs two staves, but " : "")
              + "no staff is called "
              + change.name()
              + ": name it in the same score, as in \\new Staff = "
              + change.name()
              + " { }");
    }
    if (settings.isForDrums
        || settings.isRhythmic
        || settings.isDynamics
        || settings.tuning.isPresent()
        || settings.stavesWithoutPitches.contains(change.name())) {
      throw CompileError.at(
          change.start,
          "a voice cannot go to or from a \\new DrumStaff, \\new RhythmicStaff, \\new TabStaff or"
              + " \\new Dynamics");
    }
    return settings.places.get(change.name());
  }

  /** A \key and a \clef are allowed where only the rhythm counts, and cannot be seen */
  static void checkRhythmicStaff(List<Item> items) {
    for (Item item : items) {
      Optional<Token> sign = Optional.empty();
      if (item.ottava.isPresent()) {
        sign = Optional.of(item.ottava.get().start);
      } else if (!item.marks.pedalsDown.isEmpty()) {
        sign = Optional.of(item.marks.pedalsDown.get(0));
      } else if (!item.marks.pedalsUp.isEmpty()) {
        sign = Optional.of(item.marks.pedalsUp.get(0));
      }
      if (sign.isPresent()) {
        throw CompileError.at(
            sign.get(),
            "a \\new RhythmicStaff shows only the rhythm, so it has no " + sign.get().getText());
      }
      for (List<Item> voice : item.otherVoices) {
        checkRhythmicStaff(voice);
      }
    }
  }

  /**
   * A \new Dynamics has skips with dynamics, words and pedals; what is for all staves, such as a
   * \time, \tempo or \break, may be between them
   */
  static void checkDynamics(List<Item> items) {
    for (Item item : items) {
      if (!item.otherVoices.isEmpty()) {
        Optional<Token> start = firstStart(item.otherVoices.get(0));
        if (start.isPresent()) {
          throw CompileError.at(start.get(), NO_VOICES_IN_DYNAMICS);
        }
      }
      if (item.event.isPresent()) {
        checkDynamics(item);
      }
      Optional<Token> sign = notInDynamics(item);
      if (sign.isPresent()) {
        throw CompileError.at(
            sign.get(),
            "a \\new Dynamics cannot have a "
                + sign.get().getText()
                + ": write it in the music of a staff");
      }
    }
  }

  /** A \key is for a staff with notes, and nothing in a \new Dynamics, which has no lines */
  static void removeKeys(List<Item> items) {
    for (int i = items.size() - 1; i >= 0; i--) {
      if (items.get(i).key.isPresent()) {
        items.remove(i);
      }
    }
  }

  /** A rest in a \new Dynamics is not drawn, so an r4\p there is the same as an s4\p */
  static void hideRests(List<Item> items) {
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (item.isRest()) {
        Event rest = item.event.get();
        items.set(i, Item.event(new Skip(rest.length, rest.marks), item.marks));
      }
    }
  }

  private static void checkDynamics(Item item) {
    MarkTokenGroup marks = item.marks;
    if (!(item.isSkip())) {
      Optional<Token> start = marks.start.isPresent() ? marks.start : marks.again;
      String what = start.isPresent() ? ", not " + start.get().getText() : "";
      throw CompileError.at(
          start.isPresent() ? start.get() : marks.barRest.get(),
          "a \\new Dynamics has only skips, as in \\new Dynamics { s2\\p s2\\f }" + what);
    }
    List<Optional<Token>> others = new ArrayList<Optional<Token>>();
    others.add(marks.fermata);
    others.add(marks.trill.start);
    others.add(marks.trill.end);
    others.add(marks.words.start);
    others.add(marks.words.end);
    others.add(marks.melismaStart);
    others.add(marks.melismaEnd);
    for (Optional<Token> other : others) {
      if (other.isPresent()) {
        throw CompileError.at(
            other.get(),
            "a \\new Dynamics has only dynamics, hairpins, words and pedals, not "
                + other.get().getText());
      }
    }
  }

  /** What only a staff with notes has, if anything */
  private static Optional<Token> notInDynamics(Item item) {
    List<ParserRuleContext> all = new ArrayList<ParserRuleContext>();
    // A \set may be for the name of the piano around it
    if (!item.nameChange.isPresent() && staffSign(item).isPresent()) {
      all.add(staffSign(item).get());
    }
    if (item.timeStyle.isPresent()) {
      all.add(item.timeStyle.get());
    }
    if (item.jumpSign.isPresent()) {
      all.add(item.jumpSign.get());
    }
    if (item.jump.isPresent()) {
      all.add(item.jump.get());
    }
    if (!all.isEmpty()) {
      return Optional.of(all.get(0).start);
    }
    if (item.grace.isPresent()) {
      return Optional.of(item.grace.get().start);
    }
    if (item.smallNotes.isPresent()) {
      return firstStart(item.smallNotes.get());
    }
    List<Optional<Token>> tokens = new ArrayList<Optional<Token>>();
    if (item.staffChange.isPresent()) {
      tokens.add(Optional.of(item.staffChange.get().start));
    }
    tokens.add(item.cadenza);
    tokens.add(item.breath);
    tokens.add(item.fine);
    tokens.add(item.voiceNumber);
    for (Optional<Token> each : tokens) {
      if (each.isPresent()) {
        return each;
      }
    }
    boolean isScale =
        item.direction.isPresent() && item.direction.get().getType() == LunaLexer.SIZE;
    return isScale ? item.direction : Optional.<Token>empty();
  }

  private static Optional<Token> firstStart(List<Item> items) {
    for (Item item : items) {
      if (item.marks.start.isPresent()) {
        return item.marks.start;
      }
    }
    return Optional.empty();
  }

  /** Drums have a clef of their own, and nothing that is only for pitches */
  static void checkDrumStaff(List<Item> items, StaffSetup settings) {
    if (settings.key.isPresent()) {
      throw onDrumStaff(settings.key.get().ctx);
    }
    if (settings.clef.isPresent()) {
      checkDrumClef(settings.clef.get());
    }
    checkDrumStaff(items);
  }

  private static void checkDrumStaff(List<Item> items) {
    for (Item item : items) {
      if (item.key.isPresent()) {
        throw onDrumStaff(item.key.get().ctx);
      }
      if (item.ottava.isPresent()) {
        throw onDrumStaff(item.ottava.get());
      }
      if (item.instrument.isPresent()) {
        throw CompileError.at(item.instrument.get(), InstrumentReader.NOT_FOR_DRUMS);
      }
      if (item.transposition.isPresent()) {
        throw onDrumStaff(item.transposition.get());
      }
      if (item.clef.isPresent()) {
        checkDrumClef(item.clef.get());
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
   * Nothing is played after an \autoChange in its voice, as it would not be clear on which staff;
   * and where one is the first thing in its staff, the staves that it goes to must be there already
   */
  static void checkAutoChanges(List<Item> items, StaffSetup settings) {
    Optional<Token> ended = Optional.empty();
    for (Item item : items) {
      if (item.startsAutoChange.isPresent() && item.isFirstOfStaff) {
        checkHasStaves(item.startsAutoChange.get(), settings);
      }
      if (item.isVoicesEdge && !item.isSameVoice) {
        ended = Optional.empty();
      }
      for (List<Item> voice : item.wholeVoices) {
        checkAutoChanges(voice, settings);
      }
      if (item.event.isPresent() && ended.isPresent()) {
        throw CompileError.at(
            ended.get(),
            "this \\autoChange must be the last thing in its voice: write the notes after it in its"
                + " { } too");
      }
      if (item.endsAutoChange.isPresent()) {
        ended = item.endsAutoChange;
      }
    }
  }

  private static void checkHasStaves(Token start, StaffSetup settings) {
    for (String name : Arrays.asList("\"up\"", "\"down\"")) {
      Optional<Integer> place = Optional.ofNullable(settings.places.get(name));
      if (place.isPresent() && place.get() > settings.index) {
        throw CompileError.at(
            start,
            "something must come before this \\autoChange in its staff, as the staff called "
                + name
                + " is not there yet: write a \\clef or \\key first, as in { \\clef treble"
                + " \\autoChange { d'4 b } }");
      }
    }
  }

  /**
   * A \change Staff needs a note or rest after it in the same voice; and what belongs to a staff,
   * and not to its notes, is in the music of that staff
   */
  static void checkStaffChanges(List<Item> items, int staff, StaffSetup settings) {
    int around = staff;
    int last = staff;
    Optional<StaffMove> change = Optional.empty();
    Optional<Token> tie = Optional.empty();
    for (Item item : items) {
      if (item.staffChange.isPresent()) {
        change = item.staffChange;
        staff = place(item.staffChange.get(), settings);
      } else if (!item.otherVoices.isEmpty()) {
        for (List<Item> voice : item.otherVoices) {
          checkStaffChanges(voice, staff, settings);
        }
        around = staff;
      } else if (item.isVoicesEdge && !item.isSameVoice) {
        if (change.isPresent()) {
          throw nothingFollows(change.get().start);
        }
        staff = around;
      } else if (item.event.isPresent()) {
        if (tie.isPresent() && staff != last) {
          throw CompileError.at(
              tie.get(), "a ~ cannot go to a note on another staff: use a slur ( )");
        }
        tie = item.marks.anyTie();
        last = staff;
        change = Optional.empty();
      }
      if (staff != settings.index) {
        checkOnOtherStaff(item);
      }
    }
    if (change.isPresent()) {
      throw nothingFollows(change.get().start);
    }
  }

  /** The \key, \clef, \ottava and pedals of a staff are not in the music of another one */
  private static void checkOnOtherStaff(Item item) {
    Optional<Token> sign = Optional.empty();
    if (staffSign(item).isPresent()) {
      sign = Optional.of(staffSign(item).get().start);
    } else if (!item.marks.pedalsDown.isEmpty()) {
      sign = Optional.of(item.marks.pedalsDown.get(0));
    } else if (!item.marks.pedalsUp.isEmpty()) {
      sign = Optional.of(item.marks.pedalsUp.get(0));
    }
    if (sign.isPresent()) {
      throw CompileError.at(
          sign.get(),
          "write this "
              + sign.get().getText()
              + " in the music of the staff that it is for, not after a \\change Staff");
    }
  }

  /**
   * There is only one key at a time, and every \key and \clef needs a note or rest after it; of
   * several \clef in a row the last one counts, also at the start of the staff
   */
  static void checkKeysAndClefs(List<Item> items, StaffSetup settings) {
    Optional<KeyMark> key = settings.key;
    Optional<LunaParser.ClefContext> clef = settings.clef;
    for (Item item : items) {
      if (item.event.isPresent()) {
        key = Optional.empty();
        clef = Optional.empty();
      } else if (item.key.isPresent()) {
        if (key.isPresent() && !key.get().key.isSame(item.key.get().key)) {
          throw anotherOne(key.get().ctx, item.key.get().ctx);
        }
        key = item.key;
      } else if (item.clef.isPresent()) {
        clef = item.clef;
      }
    }
    // One before all of the music may also be before none at all
    if (key.isPresent() && !isSame(key, settings.key)) {
      throw nothingFollows(key.get().ctx);
    }
    if (clef.isPresent() && !isSame(clef, settings.clef)) {
      throw nothingFollows(clef.get());
    }
    checkKeysAndClefsOfVoices(items, settings);
  }

  /** Whether both are the very same object, or both are empty */
  private static boolean isSame(Optional<?> one, Optional<?> other) {
    if (!one.isPresent() || !other.isPresent()) {
      return one.isPresent() == other.isPresent();
    }
    return one.get() == other.get();
  }

  /** A \key or \clef in one of several voices is for all, so another one at that time must agree */
  private static void checkKeysAndClefsOfVoices(List<Item> items, StaffSetup settings) {
    Map<Integer, KeyMark> keys = new HashMap<Integer, KeyMark>();
    Map<Integer, LunaParser.ClefContext> clefs = new HashMap<Integer, LunaParser.ClefContext>();
    if (settings.key.isPresent()) {
      keys.put(0, settings.key.get());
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
    // The last one of this voice at each time
    Map<Integer, LunaParser.ClefContext> own = new TreeMap<Integer, LunaParser.ClefContext>();
    for (Item item : items) {
      if (item.key.isPresent()) {
        Optional<KeyMark> before = Optional.ofNullable(keys.put(position, item.key.get()));
        if (before.isPresent() && !before.get().key.isSame(item.key.get().key)) {
          throw anotherOne(before.get().ctx, item.key.get().ctx);
        }
      }
      if (item.clef.isPresent()) {
        own.put(position, item.clef.get());
      }
      position += item.ticks();
    }
    for (Map.Entry<Integer, LunaParser.ClefContext> one : own.entrySet()) {
      Optional<LunaParser.ClefContext> before =
          Optional.ofNullable(clefs.put(one.getKey(), one.getValue()));
      Sheet.Clef written = SymbolReader.clef(one.getValue());
      if (before.isPresent() && !SymbolReader.clef(before.get()).isSame(written)) {
        throw anotherOne(before.get(), one.getValue());
      }
    }
  }

  /** Notes must follow an \ottava, but not \ottava 0: it may be there only to end the one before */
  static void checkOttavas(List<Item> items) {
    Optional<LunaParser.OttavaContext> last = Optional.empty();
    for (Item item : items) {
      if (item.event.isPresent()) {
        last = Optional.empty();
      } else if (item.ottava.isPresent()) {
        last = item.ottava;
      }
    }
    if (last.isPresent() && SymbolReader.octaves(last.get()) != 0) {
      throw nothingFollows(last.get());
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
      if (item.ottava.isPresent()) {
        ottavas.put(position, item.ottava.get());
      }
      position += item.ticks();
    }
    return ottavas;
  }

  /** An \ottava in one of several voices is for all, so another one at that time must agree */
  private static void checkSameOttavas(
      Map<Integer, LunaParser.OttavaContext> first, Map<Integer, LunaParser.OttavaContext> second) {
    for (Map.Entry<Integer, LunaParser.OttavaContext> entry : second.entrySet()) {
      if (!first.containsKey(entry.getKey())) {
        continue;
      }
      LunaParser.OttavaContext before = first.get(entry.getKey());
      if (SymbolReader.octaves(before) != SymbolReader.octaves(entry.getValue())) {
        throw anotherOne(before, entry.getValue());
      }
    }
  }

  /** A note or rest must follow a \numericTimeSignature, an \accidentalStyle and so on */
  static void checkStyles(List<Item> items) {
    Optional<ParserRuleContext> last = Optional.empty();
    for (Item item : items) {
      if (item.event.isPresent()) {
        last = Optional.empty();
      } else if (item.timeStyle.isPresent()) {
        last = Optional.<ParserRuleContext>of(item.timeStyle.get());
      } else if (item.accidentalStyle.isPresent()) {
        last = Optional.<ParserRuleContext>of(item.accidentalStyle.get());
      } else if (item.staffLook.isPresent()) {
        last = Optional.<ParserRuleContext>of(item.staffLook.get().ctx);
      }
    }
    if (last.isPresent()) {
      throw nothingFollows(last.get());
    }
  }

  /**
   * There is one instrument at a time, for all voices of the staff, and one transposition; a note
   * or rest must follow each \transposition; at the very end a \set changes nothing
   */
  static void checkSounds(List<Item> items, boolean isTransposition) {
    Map<Integer, ParserRuleContext> sounds = new HashMap<Integer, ParserRuleContext>();
    addSounds(items, 0, isTransposition, sounds);
    int position = 0;
    Optional<ParserRuleContext> last = Optional.empty();
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addSounds(voice, position, isTransposition, sounds);
      }
      position += item.ticks();
      if (item.event.isPresent()) {
        last = Optional.empty();
      } else if (sound(item, isTransposition).isPresent()) {
        last = sound(item, isTransposition);
      }
    }
    if (isTransposition && last.isPresent()) {
      throw nothingFollows(last.get());
    }
  }

  private static void addSounds(
      List<Item> items,
      int position,
      boolean isTransposition,
      Map<Integer, ParserRuleContext> sounds) {
    for (Item item : items) {
      Optional<ParserRuleContext> sound = sound(item, isTransposition);
      if (sound.isPresent()) {
        Optional<ParserRuleContext> before = Optional.ofNullable(sounds.put(position, sound.get()));
        if (before.isPresent() && !soundName(before.get()).equals(soundName(sound.get()))) {
          throw anotherOne(before.get(), sound.get());
        }
      }
      position += item.ticks();
    }
  }

  private static Optional<ParserRuleContext> sound(Item item, boolean isTransposition) {
    if (isTransposition) {
      return item.transposition.isPresent()
          ? Optional.<ParserRuleContext>of(item.transposition.get())
          : Optional.<ParserRuleContext>empty();
    }
    return item.instrument.isPresent()
        ? Optional.<ParserRuleContext>of(item.instrument.get())
        : Optional.<ParserRuleContext>empty();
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
    return nothingFollows(last.start);
  }

  private static CompileError nothingFollows(Token last) {
    return CompileError.at(
        last, "nothing is played after this " + last.getText() + ": a note or rest must follow");
  }
}
