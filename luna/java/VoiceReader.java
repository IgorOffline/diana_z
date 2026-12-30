package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.TreeSet;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** Puts several voices together on one staff, also where a repeat sign cuts them into parts */
final class VoiceReader {
  private static final List<String> NUMBERS =
      Arrays.asList("\\voiceOne", "\\voiceTwo", "\\voiceThree", "\\voiceFour");

  /** Voices without repeat signs, as one list: the first voice, with the others where it starts */
  static List<Item> together(List<List<Item>> voices) {
    List<Item> first = voices.get(0);
    List<Item> items = new ArrayList<Item>();
    List<List<Item>> others = new ArrayList<List<Item>>();
    List<Item> changes = new ArrayList<Item>();
    for (List<Item> other : voices.subList(1, voices.size())) {
      List<Item> atEnd = takeChangesAtEnd(other);
      checkNoStaffChange(other, atEnd);
      checkOttavasAtEnd(first, atEnd);
      checkOttavasAtEnd(changes, atEnd);
      changes.addAll(atEnd);
      items.addAll(takeSignsAtStart(other));
      others.add(other);
    }
    Item start = Item.voicesStart(others);
    start.wholeVoices = others;
    items.add(start);
    items.addAll(first);
    items.add(Item.voicesEnd());
    items.addAll(changes);
    return items;
  }

  /** Each \new Voice with a name needs one of its own, so that lyrics are for only one of them */
  static void checkNames(List<LunaParser.StaffContext> staves) {
    Map<String, Integer> lines = new HashMap<String, Integer>();
    for (LunaParser.StaffContext staff : staves) {
      for (LunaParser.VoiceContext voice : staff.voice()) {
        if (voice.name == null) {
          continue;
        }
        Integer before = lines.put(voice.name.getText(), voice.start.getLine());
        if (before != null) {
          throw CompileError.at(
              voice.name,
              "the voice on line "
                  + before
                  + " is "
                  + voice.name.getText()
                  + " already: each needs a name of its own");
        }
      }
    }
  }

  /** Takes out the \voiceOne that the first of several \new Voice starts with, and so on */
  static void takeNumber(List<Item> items, ParserRuleContext ctx, int place) {
    String expected = NUMBERS.get(place);
    if (items.isEmpty() || !isNumber(items.get(0), expected)) {
      throw CompileError.at(
          ctx,
          "this is voice "
              + (place + 1)
              + " of its staff: start it with "
              + expected
              + (ctx instanceof LunaParser.VoiceContext ? ", as in \\new Voice { " : ", as in { ")
              + expected
              + " c'4 }");
    }
    items.remove(0);
    for (Item item : items) {
      if (item.voiceNumber != null) {
        throw notAtStart(item.voiceNumber);
      }
    }
  }

  private static boolean isNumber(Item item, String expected) {
    return item.voiceNumber != null && item.voiceNumber.getText().equals(expected);
  }

  static CompileError notAtStart(Token number) {
    return CompileError.at(
        number,
        "a "
            + number.getText()
            + " in several voices is only for the start of a \\new Voice, as in \\new Staff"
            + " << \\new Voice { \\voiceOne c''4 } \\new Voice { \\voiceTwo e'4 } >>");
  }

  /** << { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>, not << { } \\ { } >> */
  static boolean isSameVoice(LunaParser.EventContext event) {
    return event.voices() != null
        && !event.voices().body().isEmpty()
        && !event.voices().voice().isEmpty();
  }

  /**
   * Each \oneVoice is right after voices of which the first one goes on, and they all have one; a |
   * may be between. Outside of several voices it may also end a \voiceTwo
   *
   * @param isInVoices whether these events are in one of several voices
   */
  static void checkOneVoice(List<LunaParser.EventContext> events, boolean isInVoices) {
    LunaParser.EventContext open = null;
    for (LunaParser.EventContext event : events) {
      if (event.barCheck() != null) {
        continue;
      }
      if (event.oneVoice() == null) {
        if (open != null) {
          throw noOneVoice(open);
        }
      } else if (open == null && isInVoices) {
        throw CompileError.at(
            event,
            "a \\oneVoice comes right after several voices, as in << { \\voiceOne c''4 } \\new"
                + " Voice { \\voiceTwo e'4 } >> \\oneVoice");
      }
      open = isSameVoice(event) ? event : null;
    }
    if (open != null) {
      throw noOneVoice(open);
    }
  }

  private static CompileError noOneVoice(LunaParser.EventContext voices) {
    return CompileError.at(
        voices.stop,
        "write \\oneVoice after this >>, as the voice in the first { } goes on: << { \\voiceOne"
            + " c''4 } \\new Voice { \\voiceTwo e'4 } >> \\oneVoice");
  }

  /**
   * The place of the first voice that has a \repeat volta, which is for all of them, or -1; any
   * other voice has the same ones or none
   */
  static int voiceWithRepeats(List<List<Item>> voices) {
    int found = -1;
    for (int i = 0; i < voices.size(); i++) {
      if (RepeatReader.voltas(voices.get(i)).isEmpty()) {
        continue;
      }
      if (found < 0) {
        found = i;
        continue;
      }
      checkHasAll(voices.get(found), voices.get(i));
      checkHasAll(voices.get(i), voices.get(found));
    }
    return found;
  }

  private static void checkHasAll(List<Item> voice, List<Item> other) {
    for (Volta volta : RepeatReader.voltas(other)) {
      if (!RepeatReader.hasAsMany(voice, other, volta)) {
        throw CompileError.at(
            volta.ctx,
            "another voice has another \\repeat volta: write the same ones in every voice, or in"
                + " only one of them, which is enough");
      }
    }
  }

  /**
   * << { \repeat volta 2 { c'1 } d' } \\\\ { e1 f } >> -> \repeat volta 2 { << { c'1 } \\\\ { e1 }
   * >> } << { d'1 } \\\\ { f1 } >>, so that a repeat sign is never inside of several voices
   *
   * @param repeated the place of the voice whose repeats these are
   */
  static List<Item> cutAtRepeats(List<List<Item>> voices, int repeated) {
    TreeMap<Integer, List<Item>> between = takeRepeats(voices.get(repeated));
    List<CutVoice> cutVoices = new ArrayList<CutVoice>();
    for (int i = 0; i < voices.size(); i++) {
      cutVoices.add(new CutVoice(i == repeated ? voices.get(i) : withoutRepeats(voices.get(i))));
    }
    TreeSet<Integer> places = new TreeSet<Integer>(between.keySet());
    int end = Item.ticks(voices.get(0));
    places.add(end);
    List<Item> items = new ArrayList<Item>();
    // For each repeat that is open there, whether it is in an ending that goes back
    List<Boolean> goesBack = new ArrayList<Boolean>();
    for (Integer place : places) {
      if (place > 0) {
        List<List<Item>> parts = new ArrayList<List<Item>>();
        for (CutVoice voice : cutVoices) {
          boolean isLast = place == end;
          parts.add(isLast ? voice.takeRest() : voice.take(place, repeatAt(between.get(place))));
          if (goesBack.contains(true)) {
            RepeatReader.checkNoTime(parts.get(parts.size() - 1));
          }
        }
        items.addAll(together(parts));
      }
      if (!between.containsKey(place)) {
        continue;
      }
      for (Item item : between.get(place)) {
        items.add(item);
        int innermost = goesBack.size() - 1;
        if (item.repeatStart != null) {
          goesBack.add(false);
        } else if (item.endingStart != null) {
          goesBack.set(innermost, item.endingStart.goesBack());
        } else if (item.repeatEnd != null) {
          goesBack.remove(innermost);
        }
      }
    }
    joinParts(items);
    return items;
  }

  /**
   * Lets slurs, ties and so on go from one part of the same voices to the next one: only the start
   * of the first part and the end of the last one are where the voices really start and end
   */
  private static void joinParts(List<Item> items) {
    Item first = null;
    Item lastEdge = null;
    for (Item item : items) {
      if (!item.isVoicesEdge) {
        continue;
      }
      if (first == null) {
        first = item;
        first.wholeVoices = new ArrayList<List<Item>>();
        for (List<Item> voice : first.otherVoices) {
          first.wholeVoices.add(new ArrayList<Item>(voice));
        }
      } else {
        item.isCut = true;
        lastEdge = item;
        if (!item.otherVoices.isEmpty()) {
          item.wholeVoices = new ArrayList<List<Item>>();
          for (int i = 0; i < item.otherVoices.size(); i++) {
            first.wholeVoices.get(i).addAll(item.otherVoices.get(i));
          }
        }
      }
    }
    lastEdge.isCut = false;
  }

  /** The \repeat or \alternative that has a repeat sign or an ending among these items */
  private static ParserRuleContext repeatAt(List<Item> items) {
    ParserRuleContext repeat = null;
    for (Item item : items) {
      if (item.repeatStart != null) {
        repeat = item.repeatStart;
      } else if (item.repeatEnd != null) {
        repeat = item.repeatEnd;
      } else if (item.endingStart != null) {
        repeat = item.endings;
      }
    }
    return repeat;
  }

  /**
   * Takes the repeats out of a voice, by how many ticks after its start they start or end; a \key
   * or \tempo, for example, right before one stays before it
   */
  private static TreeMap<Integer, List<Item>> takeRepeats(List<Item> voice) {
    TreeMap<Integer, List<Item>> taken = new TreeMap<Integer, List<Item>>();
    List<Item> kept = new ArrayList<Item>();
    List<Item> waiting = new ArrayList<Item>();
    int position = 0;
    for (Item item : voice) {
      if (item.event != null) {
        kept.addAll(waiting);
        waiting.clear();
        kept.add(item);
        position += item.ticks();
        continue;
      }
      if (!item.isRepeat()) {
        waiting.add(item);
        continue;
      }
      if (!taken.containsKey(position)) {
        taken.put(position, new ArrayList<Item>());
      }
      for (Item before : waiting) {
        if (before.grace != null) {
          throw LineCheck.noNoteAfter(before.grace);
        }
        boolean isOfVoice = before.direction != null || before.staffChange != null;
        if (isOfVoice || before.isAfterNote()) {
          kept.add(before);
        } else {
          taken.get(position).add(before);
        }
      }
      waiting.clear();
      taken.get(position).add(item);
    }
    kept.addAll(waiting);
    voice.clear();
    voice.addAll(kept);
    return taken;
  }

  private static List<Item> withoutRepeats(List<Item> voice) {
    List<Item> others = new ArrayList<Item>();
    for (Item item : voice) {
      if (!item.isRepeat()) {
        others.add(item);
      }
    }
    return others;
  }

  /**
   * Takes every \bar, \break, \pageBreak, \segnoMark, \codaMark, \jump and \textEndMark before the
   * first note or rest out of a voice: they belong to what is before all voices
   */
  private static List<Item> takeSignsAtStart(List<Item> voice) {
    List<Item> signs = new ArrayList<Item>();
    int i = 0;
    while (voice.get(i).event == null) {
      Item item = voice.get(i);
      boolean isBarline = item.barline != null || item.lineBreak != null;
      boolean isJump = item.jumpSign != null || item.jump != null;
      if (isBarline || isJump || item.endWords != null) {
        signs.add(voice.remove(i));
      } else {
        i++;
      }
    }
    return signs;
  }

  /**
   * Takes every \clef, \key, \time, \ottava, \tempo, \mark and so on after the last note or rest
   * out of a voice: they are for what follows all voices
   */
  private static List<Item> takeChangesAtEnd(List<Item> voice) {
    List<Item> changes = new ArrayList<Item>();
    for (int i = voice.size() - 1; voice.get(i).event == null; i--) {
      Item item = voice.get(i);
      boolean isSignature = item.key != null || item.time != null || item.timeStyle != null;
      isSignature |= item.accidentalStyle != null || item.instrument != null;
      isSignature |= item.staffLook != null || item.transposition != null;
      isSignature |= item.nameChange != null;
      isSignature |= item.beamChange != null && !BeamReader.isForVoice(item.beamChange);
      boolean isForStaff = isSignature || item.clef != null || item.ottava != null;
      boolean isMark = item.tempo != null || item.rehearsalMark != null || item.startWords != null;
      if (isForStaff || isMark) {
        changes.add(0, voice.remove(i));
      }
    }
    return changes;
  }

  /** It would not be clear which staff these changes at the end of the voice are for */
  private static void checkNoStaffChange(List<Item> voice, List<Item> changes) {
    boolean changesStaff = false;
    for (Item item : voice) {
      changesStaff |= item.staffChange != null;
    }
    for (Item item : changes) {
      ParserRuleContext sign = StaffCheck.staffSign(item);
      if (changesStaff && sign != null) {
        throw CompileError.at(
            sign, "write this " + sign.start.getText() + " after the >>: the voice changes staves");
      }
    }
  }

  /** Two \ottava at the end of the voices must agree, as they are for what follows all of them */
  private static void checkOttavasAtEnd(List<Item> first, List<Item> changes) {
    LunaParser.OttavaContext before = null;
    for (int i = first.size() - 1; i >= 0 && before == null; i--) {
      if (first.get(i).event != null) {
        break;
      }
      before = first.get(i).ottava;
    }
    LunaParser.OttavaContext after = null;
    for (Item item : changes) {
      after = item.ottava == null ? after : item.ottava;
    }
    if (before != null
        && after != null
        && SymbolReader.octaves(before) != SymbolReader.octaves(after)) {
      throw StaffCheck.anotherOne(before, after);
    }
  }
}
