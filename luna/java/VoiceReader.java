package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.TreeMap;
import java.util.TreeSet;
import org.antlr.v4.runtime.ParserRuleContext;

/** Puts several voices together on one staff, also where a repeat sign cuts them into parts */
final class VoiceReader {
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

  /**
   * Two voices on different staves may have the same name, but not when a \lyricsto looks for it,
   * or when a \context Voice between the staves goes on with the one that is there
   */
  static void checkNames(List<LunaParser.StaffContext> staves, Set<String> sung) {
    Map<String, Integer> lines = new HashMap<String, Integer>();
    for (LunaParser.StaffContext staff : staves) {
      List<LunaParser.VoiceContext> voices = new ArrayList<LunaParser.VoiceContext>(staff.voice());
      for (LunaParser.VoiceTurnContext turn : VoiceTurnReader.turnsOf(staff)) {
        voices.addAll(turn.voice());
      }
      for (LunaParser.VoiceContext voice : voices) {
        if (VoiceTurns.goesOn(voice)) {
          continue;
        }
        if (!Tree.has(voice.name)) {
          continue;
        }
        Optional<Integer> before =
            Optional.ofNullable(lines.put(voice.name.getText(), voice.start.getLine()));
        // VoiceContext.java has put such a voice on a staff of its own
        boolean hasOwnStaff = staff.start.getStartIndex() != voice.start.getStartIndex();
        boolean goesOn = Tree.has(voice.CONTEXT()) && !hasOwnStaff;
        if (before.isPresent() && (goesOn || sung.contains(voice.name.getText()))) {
          throw CompileError.at(
              voice.name,
              "the voice on line "
                  + before.get()
                  + " is "
                  + voice.name.getText()
                  + " already: each needs a name of its own");
        }
      }
    }
  }

  /** << { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>, not << { } \\ { } >> */
  static boolean isSameVoice(LunaParser.EventContext event) {
    return Tree.has(event.voices())
        && Tree.has(event.voices().body())
        && !event.voices().voice().isEmpty();
  }

  /**
   * Voices of which the first one goes on after them have a \oneVoice right after them where they
   * need one; a | may be between
   *
   * @param needOneVoice those that cannot be without one, as ItemReader.java says
   */
  static void checkOneVoice(
      List<LunaParser.EventContext> events, Set<LunaParser.VoicesContext> needOneVoice) {
    Optional<LunaParser.EventContext> open = Optional.empty();
    for (LunaParser.EventContext event : events) {
      if (Tree.has(event.barCheck())) {
        continue;
      }
      if (!Tree.has(event.oneVoice())) {
        checkIsOver(open, needOneVoice);
      }
      open = isSameVoice(event) ? Optional.of(event) : Optional.<LunaParser.EventContext>empty();
    }
    checkIsOver(open, needOneVoice);
  }

  private static void checkIsOver(
      Optional<LunaParser.EventContext> voices, Set<LunaParser.VoicesContext> needOneVoice) {
    if (voices.isPresent() && needOneVoice.contains(voices.get().voices())) {
      throw noOneVoice(voices.get());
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

  /** Whether one of these voices has the repeats of the other items; it may not have others */
  static boolean haveSameRepeats(List<List<Item>> voices, List<Item> others) {
    int repeated = voiceWithRepeats(voices);
    if (repeated < 0 || RepeatReader.voltas(others).isEmpty()) {
      return false;
    }
    checkHasAll(voices.get(repeated), others);
    checkHasAll(others, voices.get(repeated));
    return true;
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
   * << { \repeat volta 2 { c'1 } d' } \\ { e1 f } >> -> \repeat volta 2 { << { c'1 } \\ { e1 } >> }
   * << { d'1 } \\ { f1 } >>, so that a repeat sign is never inside of several voices
   *
   * @param repeated the place of the voice whose repeats these are
   */
  static List<Item> cutAtRepeats(List<List<Item>> voices, int repeated) {
    TreeMap<Integer, List<Item>> between = takeRepeats(voices.get(repeated));
    List<List<Item>> others = new ArrayList<List<Item>>();
    for (int i = 0; i < voices.size(); i++) {
      others.add(i == repeated ? voices.get(i) : withoutRepeats(voices.get(i)));
    }
    takePartials(others, between);
    return cut(others, between, new ArrayList<Boolean>());
  }

  /**
   * << { c'2 \partial 2 d' } \\ { e2 f } >> -> << { c'2 } \\ { e2 } >> \partial 2 << { d' } \\ { f
   * } >>, as it is for all of them; empty without one after the start
   */
  static Optional<List<Item>> cutAtPartials(List<List<Item>> voices) {
    TreeMap<Integer, List<Item>> between = new TreeMap<Integer, List<Item>>();
    takePartials(voices, between);
    return between.isEmpty()
        ? Optional.<List<Item>>empty()
        : Optional.of(cut(voices, between, new ArrayList<Boolean>()));
  }

  /** Takes each \partial out that is neither at the start nor at a repeat sign */
  private static void takePartials(List<List<Item>> voices, TreeMap<Integer, List<Item>> between) {
    TreeMap<Integer, List<Item>> found = new TreeMap<Integer, List<Item>>();
    for (List<Item> voice : voices) {
      int position = 0;
      for (Item item : new ArrayList<Item>(voice)) {
        position += item.ticks();
        if (!item.pickup.isPresent() || position == 0 || between.containsKey(position)) {
          continue;
        }
        voice.remove(item);
        if (found.containsKey(position)) {
          VoiceItemReader.checkSamePickup(found.get(position).get(0), item);
        } else {
          found.put(position, Collections.singletonList(item));
        }
      }
    }
    between.putAll(found);
  }

  /**
   * The same for voices without any repeats
   *
   * @param between the repeat signs, by how many ticks after the start of the voices they are
   * @param goesBack for each repeat that is open at the start, whether it is in an ending that goes
   *     back
   */
  static List<Item> cut(
      List<List<Item>> voices, TreeMap<Integer, List<Item>> between, List<Boolean> goesBack) {
    List<CutVoice> cutVoices = new ArrayList<CutVoice>();
    for (List<Item> voice : voices) {
      cutVoices.add(new CutVoice(voice));
    }
    TreeSet<Integer> places = new TreeSet<Integer>(between.keySet());
    int end = Item.ticks(voices.get(0));
    places.add(end);
    List<Item> items = new ArrayList<Item>();
    for (Integer place : places) {
      if (place > 0) {
        List<List<Item>> parts = new ArrayList<List<Item>>();
        for (CutVoice voice : cutVoices) {
          boolean isLast = place == end;
          parts.add(
              isLast ? voice.takeRest() : voice.take(place, repeatAt(between.get(place)).get()));
          if (goesBack.contains(true)) {
            RepeatReader.checkNoTime(parts.get(parts.size() - 1));
          }
        }
        addPickup(VoiceItemReader.takePickup(parts), items);
        items.addAll(together(parts));
      }
      if (!between.containsKey(place)) {
        continue;
      }
      for (Item item : between.get(place)) {
        items.add(item);
        follow(item, goesBack);
      }
    }
    joinParts(items);
    return items;
  }

  /**
   * Adds the \partial of a part, unless the voice with the repeats has it before its \repeat volta
   */
  private static void addPickup(List<Item> pickup, List<Item> items) {
    for (int i = items.size() - 1; i >= 0 && !pickup.isEmpty(); i--) {
      if (items.get(i).event.isPresent()) {
        break;
      }
      if (items.get(i).pickup.isPresent()) {
        VoiceItemReader.checkSamePickup(items.get(i), pickup.get(0));
        return;
      }
    }
    items.addAll(pickup);
  }

  /** Keeps whether each open repeat is in an ending that goes back, after this item */
  static void follow(Item item, List<Boolean> goesBack) {
    int innermost = goesBack.size() - 1;
    if (item.repeatStart.isPresent()) {
      goesBack.add(false);
    } else if (item.endingStart.isPresent()) {
      goesBack.set(innermost, item.endingStart.get().goesBack());
    } else if (item.repeatEnd.isPresent()) {
      goesBack.remove(innermost);
    }
  }

  /**
   * Lets slurs, ties and so on go from one part of the same voices to the next one: only the start
   * of the first part and the end of the last one are where the voices really start and end
   */
  private static void joinParts(List<Item> items) {
    Optional<Item> first = Optional.empty();
    Optional<Item> lastEdge = Optional.empty();
    for (Item item : items) {
      if (!item.isVoicesEdge) {
        continue;
      }
      if (!first.isPresent()) {
        first = Optional.of(item);
        item.wholeVoices = new ArrayList<List<Item>>();
        for (List<Item> voice : item.otherVoices) {
          item.wholeVoices.add(new ArrayList<Item>(voice));
        }
      } else {
        item.isCut = true;
        lastEdge = Optional.of(item);
        if (!item.otherVoices.isEmpty()) {
          item.wholeVoices = new ArrayList<List<Item>>();
          for (int i = 0; i < item.otherVoices.size(); i++) {
            first.get().wholeVoices.get(i).addAll(item.otherVoices.get(i));
          }
        }
      }
    }
    lastEdge.get().isCut = false;
  }

  /** The \repeat or \alternative with a repeat sign or ending here, or else the \partial */
  static Optional<ParserRuleContext> repeatAt(List<Item> items) {
    Optional<ParserRuleContext> repeat = Optional.empty();
    for (Item item : items) {
      if (item.repeatStart.isPresent()) {
        repeat = Optional.<ParserRuleContext>of(item.repeatStart.get());
      } else if (item.repeatEnd.isPresent()) {
        repeat = Optional.<ParserRuleContext>of(item.repeatEnd.get());
      } else if (item.endingStart.isPresent()) {
        repeat = Optional.<ParserRuleContext>of(item.endings.get());
      } else if (item.pickup.isPresent() && !repeat.isPresent()) {
        repeat = Optional.<ParserRuleContext>of(item.pickup.get());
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
      if (item.event.isPresent()) {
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
        if (before.grace.isPresent()) {
          throw LineCheck.noNoteAfter(before.grace.get());
        }
        boolean isOfVoice = before.direction.isPresent() || before.staffChange.isPresent();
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
    while (!voice.get(i).event.isPresent()) {
      Item item = voice.get(i);
      boolean isBarline = item.barline.isPresent() || item.lineBreak.isPresent();
      boolean isJump = item.jumpSign.isPresent() || item.jump.isPresent();
      if (isBarline || isJump || item.endWords.isPresent()) {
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
    for (int i = voice.size() - 1; !voice.get(i).event.isPresent(); i--) {
      Item item = voice.get(i);
      boolean isSignature =
          item.key.isPresent() || item.time.isPresent() || item.timeStyle.isPresent();
      isSignature |= item.accidentalStyle.isPresent() || item.instrument.isPresent();
      isSignature |= item.staffLook.isPresent() || item.transposition.isPresent();
      isSignature |= item.nameChange.isPresent() || item.headMerge.isPresent();
      isSignature |= item.arpeggioChange.isPresent();
      isSignature |= item.beamChange.isPresent() && !BeamReader.isForVoice(item.beamChange.get());
      boolean isForStaff = isSignature || item.clef.isPresent() || item.ottava.isPresent();
      boolean isMark =
          item.tempo.isPresent() || item.rehearsalMark.isPresent() || item.startWords.isPresent();
      if (isForStaff || isMark || item.markLook.isPresent()) {
        changes.add(0, voice.remove(i));
      }
    }
    return changes;
  }

  /** It would not be clear which staff these changes at the end of the voice are for */
  private static void checkNoStaffChange(List<Item> voice, List<Item> changes) {
    boolean changesStaff = false;
    for (Item item : voice) {
      changesStaff |= item.staffChange.isPresent();
    }
    for (Item item : changes) {
      Optional<ParserRuleContext> sign = StaffCheck.staffSign(item);
      if (changesStaff && sign.isPresent()) {
        throw CompileError.at(
            sign.get(),
            "write this " + sign.get().start.getText() + " after the >>: the voice changes staves");
      }
    }
  }

  /** Two \ottava at the end of the voices must agree, as they are for what follows all of them */
  private static void checkOttavasAtEnd(List<Item> first, List<Item> changes) {
    Optional<LunaParser.OttavaContext> before = Optional.empty();
    for (int i = first.size() - 1; i >= 0 && !before.isPresent(); i--) {
      if (first.get(i).event.isPresent()) {
        break;
      }
      before = first.get(i).ottava;
    }
    Optional<LunaParser.OttavaContext> after = Optional.empty();
    for (Item item : changes) {
      if (item.ottava.isPresent()) {
        after = item.ottava;
      }
    }
    if (before.isPresent()
        && after.isPresent()
        && SymbolReader.octaves(before.get()) != SymbolReader.octaves(after.get())) {
      throw StaffCheck.anotherOne(before.get(), after.get());
    }
  }
}
