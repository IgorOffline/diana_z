package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads the voices of a staff for ItemReader: those after \voices, the ones that pass through
 * others in << { } \\ { } >>, and each one by itself
 */
final class VoiceItemReader {

  private final ItemReader reader;

  VoiceItemReader(ItemReader reader) {
    this.reader = reader;
  }

  /** Drums are only in a \new DrumVoice, frets in a \new TabVoice, other notes in a \new Voice */
  void checkVoiceKind(LunaParser.VoiceContext ctx) {
    if (!reader.staff.isPresent()) {
      return;
    }
    if (StaffReader.isDynamics(reader.staff.get())) {
      throw CompileError.at(ctx, StaffCheck.NO_VOICES_IN_DYNAMICS);
    }
    boolean isTab = StaffReader.isTab(reader.staff.get());
    if (isTab != (ctx.kind.getType() == LunaLexer.TAB_VOICE)) {
      throw CompileError.at(
          ctx.kind,
          isTab
              ? "a voice on a \\new TabStaff is a \\new TabVoice"
              : "a \\new TabVoice is only for a \\new TabStaff");
    }
    boolean isForDrums = StaffReader.isForDrums(reader.staff.get());
    if (!isTab && isForDrums != (ctx.kind.getType() == LunaLexer.DRUM_VOICE)) {
      throw CompileError.at(
          ctx.kind,
          isForDrums
              ? "a voice on a drum staff is a \\new DrumVoice, not a \\new Voice"
              : "a \\new DrumVoice is only for a \\new DrumStaff: here it is a \\new Voice");
    }
  }

  /** \new Voice { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f }, the same as << >> with \\ */
  private List<Item> newVoices(List<LunaParser.VoiceContext> all) {
    List<ParserRuleContext> written = new ArrayList<ParserRuleContext>(all);
    List<List<Item>> voices = new ArrayList<List<Item>>();
    int sideBefore = reader.sideAround;
    reader.sideAround = 0;
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    for (LunaParser.VoiceContext ctx : all) {
      reader.tupletSpan = Optional.empty();
      checkCount(ctx, voices);
      voices.add(numbered(ctx));
    }
    reader.joinReader.join(voices, written, new ArrayList<List<Item>>(), false);
    Meeting.fill(voices);
    for (List<Item> voice : voices) {
      noteOtherVoice(voice);
      noteEnd(voice);
    }
    reader.sideAround = sideBefore;
    reader.tupletSpan = spanBefore;
    voices = VoiceNumber.takeAll(voices, written);
    checkPlayed(written.get(0), voices);
    return together(voices);
  }

  /**
   * Reads one more voice, which starts with its \voiceOne, \voiceTwo and so on
   *
   * @param music a \new Voice, or the braces or other event that has its music
   */
  void addNumbered(ParserRuleContext music, ParserRuleContext ctx, List<List<Item>> voices) {
    checkCount(ctx, voices);
    List<Item> voice = numbered(music);
    VoiceNumber.take(voice, voices.size(), false);
    voices.add(voice);
  }

  /** A voice that may have a \voiceOne and so on, which is still in it */
  List<Item> numbered(ParserRuleContext music) {
    reader.isInNewVoice = true;
    List<Item> voice = nextVoice(music);
    reader.isInNewVoice = false;
    return voice;
  }

  /** The same for notes without a \new Voice, next to others that have one */
  List<Item> numbered(List<LunaParser.EventContext> events) {
    reader.emptyChord.checkBeforeVoices();
    reader.voicesAround++;
    reader.isInNewVoice = true;
    for (LunaParser.EventContext event : events) {
      checkVoice(event, reader.voicesAround > 1);
    }
    List<Item> voice = reader.items(events);
    reader.isInNewVoice = false;
    reader.emptyChord.checkEnd();
    reader.voicesAround--;
    return voice;
  }

  /** The same for a voice between \\, which has the number of its place from its start */
  void addVoice(ParserRuleContext music, List<List<Item>> voices) {
    checkCount(music, voices);
    List<Item> voice = nextVoice(music);
    VoiceNumber.take(voice, voices.size(), true);
    voices.add(voice);
  }

  static void checkCount(ParserRuleContext ctx, List<List<Item>> voices) {
    if (voices.size() == ItemReader.MAX_VOICES) {
      throw CompileError.at(ctx, "a staff can have only four voices at the same time");
    }
  }

  /**
   * << { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f } >>, where the first voice is the one from
   * before; or with \new Voice for the first one too, and then it is another one
   */
  private List<Item> passingVoices(LunaParser.VoicesContext ctx) {
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      if (Tree.has(voice.CONTEXT()) && !Tree.has(voice.name)) {
        throw CompileError.at(
            voice, "a \\context Voice here goes on with the voice before it: write \\new Voice");
      }
    }
    if (!Tree.has(ctx.body()) && ctx.voice().size() == 1) {
      throw CompileError.at(
          ctx,
          "only one voice is in these << >>: leave them out, as in \\new Staff { \\key d \\major"
              + " \\new Voice { d'4 } }, or write another one next to it");
    }
    List<Item> all = settings(ctx.besideVoice());
    if (reader.voicesAround > 0) {
      all.addAll(reader.passingVoiceReader.beside(ctx));
      return all;
    }
    checkIsInOrder(ctx);
    if (!Tree.has(ctx.body())) {
      all.addAll(newVoices(ctx.voice()));
      return all;
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    List<Item> first = numbered(ctx.body());
    // At the start of a staff the notes after these have a voice of their own
    boolean isNew = !reader.notesTogether.isInVoice(ctx);
    if (isNew) {
      noteOtherVoice(first);
    }
    Optional<Token> number = VoiceNumber.atEnd(first);
    if (isNew && !reader.staffPartReader.isLast(ctx)) {
      reader.needOneVoice.add(ctx);
    }
    VoiceNumber.take(first, 0, false);
    voices.add(first);
    Optional<LunaParser.LengthContext> spanOfFirst = reader.tupletSpan;
    int sideBefore = reader.sideAround;
    reader.sideAround = 0;
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      reader.tupletSpan = Optional.empty();
      addNumbered(voice, voice, voices);
    }
    List<ParserRuleContext> written = new ArrayList<ParserRuleContext>();
    written.add(ctx.body());
    written.addAll(ctx.voice());
    reader.joinReader.join(voices, written, new ArrayList<List<Item>>(), false);
    Meeting.fill(voices);
    for (List<Item> voice : voices.subList(1, voices.size())) {
      noteOtherVoice(voice);
      noteEnd(voice);
    }
    reader.sideAround = sideBefore;
    reader.tupletSpan = spanOfFirst;
    checkPlayed(ctx, voices);
    InnerVoices.refuse(voices);
    List<Item> items = together(voices);
    for (Item item : items) {
      item.isSameVoice = item.isVoicesEdge;
      if (item.isVoicesEdge && ctx.voice(0).start.getText().equals(VoiceGoesOn.UNNAMED)) {
        item.voicesToken = Optional.of(ctx.start);
      }
    }
    all.addAll(items);
    if (number.isPresent() && !isBeforeOneVoice(ctx)) {
      // The voice goes on with its \voiceOne
      all.add(Item.direction(number.get()));
    }
    return all;
  }

  /** Whether a \oneVoice is right after these voices; a | may be between */
  private static boolean isBeforeOneVoice(LunaParser.VoicesContext ctx) {
    List<ParseTree> events = ctx.getParent().getParent().children;
    int next = events.indexOf(ctx.getParent()) + 1;
    while (next < events.size() && events.get(next) instanceof LunaParser.EventContext) {
      LunaParser.EventContext event = (LunaParser.EventContext) events.get(next);
      if (!Tree.has(event.barCheck())) {
        return Tree.has(event.oneVoice());
      }
      next++;
    }
    return false;
  }

  /** Only inside one of several voices, another one can be before the one that goes on */
  private static void checkIsInOrder(LunaParser.VoicesContext ctx) {
    LunaParser.VoiceContext first = ctx.voice(0);
    boolean isBefore =
        Tree.has(ctx.body()) && first.start.getTokenIndex() < ctx.body().start.getTokenIndex();
    if (isBefore) {
      throw CompileError.at(
          ctx.body(),
          "the voice that goes on is written first: << { \\voiceOne c''4 } \\new Voice { \\voiceTwo"
              + " e'4 } >> \\oneVoice");
    }
  }

  /**
   * The \key d \major of << \key d \major \new Voice { } \new Voice { } >>, for all voices there
   */
  private List<Item> settings(List<LunaParser.BesideVoiceContext> written) {
    List<Item> settings = new ArrayList<Item>();
    for (LunaParser.BesideVoiceContext one : written) {
      if (Tree.has(one.staffStart()) && Tree.has(one.staffStart().beamChange())) {
        checkIsForStaff(one.staffStart().beamChange());
      }
      if (Tree.has(one.staffStart()) && Tree.has(one.staffStart().setting())) {
        settings.add(setting(one.staffStart().setting()));
      } else if (Tree.has(one.staffStart())) {
        reader.staffPartReader.addStart(one.staffStart(), settings);
      } else {
        Token direction = one.direction().start;
        if (!SignLook.isForStaff(direction)) {
          throw CompileError.at(
              direction,
              "this "
                  + direction.getText()
                  + " is not for the voices beside it: write it in the braces of each voice that it"
                  + " is for");
        }
        settings.add(Item.direction(direction));
      }
    }
    return settings;
  }

  /** Stops at a \set subdivideBeams, which is for one voice, without the Staff. in front of it */
  private static void checkIsForStaff(LunaParser.BeamChangeContext change) {
    if (BeamReader.isForVoice(change)) {
      String[] words = change.start.getText().split("[\\s.]+");
      String name = words[words.length - 1];
      throw CompileError.at(
          change,
          "this is not for the voices beside it: write \\set Staff." + name + " for all of them");
    }
  }

  private Item setting(LunaParser.SettingContext setting) {
    if (Tree.has(setting.clef())) {
      return Item.clef(setting.clef());
    }
    if (Tree.has(setting.keySignature())) {
      return Item.key(reader.pitchReader.transposedKey(setting.keySignature()));
    }
    if (Tree.has(setting.timeSignature())) {
      return Item.time(setting.timeSignature());
    }
    return Item.pickup(setting.pickup());
  }

  /**
   * << { c'4 d' } \\ { e4 f } >> -> the notes of the first voice, with those of the others at their
   * start; they are read one voice after the other, so a length or octave carries over
   */
  List<Item> voices(LunaParser.VoicesContext ctx) {
    if (!ctx.voice().isEmpty()) {
      return passingVoices(ctx);
    }
    if (!ctx.staff().isEmpty()) {
      return withPassingStaves(ctx);
    }
    if (ctx.NEXT_VOICE().isEmpty()) {
      return reader.staffPartReader.oneVoice(ctx);
    }
    List<List<LunaParser.VoicePartContext>> sides = sides(ctx);
    if (sides.size() > ItemReader.MAX_VOICES) {
      throw CompileError.at(
          ctx,
          "a staff can have two, three or four voices here, like << { c'4 } \\\\ { e4 } >>,"
              + " no more and no fewer");
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    int sideBefore = reader.sideAround;
    for (List<LunaParser.VoicePartContext> side : sides) {
      reader.tupletSpan = Optional.empty();
      reader.sideAround = voices.size() + 1;
      if (side.size() == 1) {
        voices.add(nextVoice(music(side.get(0))));
      } else if (side.isEmpty()) {
        voices.add(new ArrayList<Item>());
      } else if (hasDirectionsFirst(side)) {
        List<Item> voice = new ArrayList<Item>();
        for (LunaParser.VoicePartContext part : side.subList(0, side.size() - 1)) {
          voice.add(Item.direction(part.event().direction().start));
        }
        voice.addAll(nextVoice(music(side.get(side.size() - 1))));
        voices.add(voice);
      } else {
        List<Item> chord = new ArrayList<Item>();
        chord.add(reader.notesTogether.chord(events(side)));
        voices.add(chord);
      }
      // The first voice inside the first one of others is that one again, and so on
      if (voices.size() != sideBefore) {
        noteOtherVoice(voices.get(voices.size() - 1));
      }
      // Inside of others, one of those has its number and goes on
      if (sideBefore == 0) {
        noteEnd(voices.get(voices.size() - 1));
      }
    }
    reader.sideAround = sideBefore;
    reader.tupletSpan = spanBefore;
    for (int place = 0; place < voices.size(); place++) {
      VoiceNumber.take(voices.get(place), place, true);
    }
    checkPlayed(ctx, voices);
    List<Item> items = together(voices);
    for (Item item : items) {
      if (item.isVoicesEdge) {
        item.voicesToken = Optional.of(ctx.start);
        item.sideAround = sideBefore;
      }
    }
    return items;
  }

  /** Whether it is \stemUp { c''4 } or the like, where the \stemUp is for what is beside it */
  private static boolean hasDirectionsFirst(List<LunaParser.VoicePartContext> side) {
    for (LunaParser.VoicePartContext part : side.subList(0, side.size() - 1)) {
      if (!PartSetting.isAlone(part)) {
        return false;
      }
    }
    return !PartSetting.isAlone(side.get(side.size() - 1));
  }

  /** What is on each side of a \\ */
  private static List<List<LunaParser.VoicePartContext>> sides(LunaParser.VoicesContext ctx) {
    List<List<LunaParser.VoicePartContext>> sides =
        new ArrayList<List<LunaParser.VoicePartContext>>();
    sides.add(new ArrayList<LunaParser.VoicePartContext>());
    for (ParseTree child : ctx.children) {
      if (child instanceof LunaParser.VoicePartContext) {
        sides.get(sides.size() - 1).add((LunaParser.VoicePartContext) child);
      } else if (ctx.NEXT_VOICE().contains(child)) {
        sides.add(new ArrayList<LunaParser.VoicePartContext>());
      }
    }
    return sides;
  }

  /** The braces of a part, or its only event */
  static ParserRuleContext music(LunaParser.VoicePartContext part) {
    if (Tree.has(part.body())) {
      return part.body();
    }
    StaffPartReader.checkPart(part.event(), true);
    return part.event();
  }

  /** Single notes that are in one voice at the same time */
  private static List<LunaParser.EventContext> events(List<LunaParser.VoicePartContext> side) {
    List<LunaParser.EventContext> events = new ArrayList<LunaParser.EventContext>();
    for (LunaParser.VoicePartContext part : side) {
      if (!Tree.has(part.event())) {
        throw CompileError.at(
            part, "each \\\\ is between two voices, as in << { c'4 } \\\\ { e4 } \\\\ { g4 } >>");
      }
      events.add(part.event());
    }
    return events;
  }

  /** << { d'1 e' } \new Staff { g'1 a' } >>: the notes in the first braces, and who joins them */
  private List<Item> withPassingStaves(LunaParser.VoicesContext ctx) {
    PassingStaff.checkPlace(ctx);
    List<Item> notes = reader.items(ctx.body());
    if (!Item.hasEvent(notes)) {
      throw CompileError.at(ctx.body(), "nothing is played here: write s1, for example");
    }
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.StaffContext staff : ctx.staff()) {
      List<Item> others = passingItems(staff);
      if (!Item.hasEvent(others)) {
        throw CompileError.at(staff, "nothing is played on this staff: write s1, for example");
      }
      if (Item.ticks(others) > Item.ticks(notes)) {
        throw CompileError.at(
            staff,
            "this staff lasts longer than the notes before it in the same << >>: fill these up with"
                + " rests, or with s for silence");
      }
      items.add(Item.passingStaff(new PassingStaff(staff, others)));
    }
    items.addAll(notes);
    return items;
  }

  /** What is in a staff for a part of the music, which goes on with the last length and octave */
  private List<Item> passingItems(LunaParser.StaffContext ctx) {
    Optional<LunaParser.StaffContext> staffBefore = reader.staff;
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    boolean wasInDrumMode = reader.isInDrumMode;
    int sideBefore = reader.sideAround;
    int voicesBefore = reader.voicesAround;
    reader.sideAround = 0;
    reader.voicesAround = 0;
    reader.staff = Optional.of(ctx);
    reader.tupletSpan = Optional.empty();
    reader.isInDrumMode = false;
    List<Item> items = reader.itemsOf(ctx);
    reader.staff = staffBefore;
    reader.voicesAround = voicesBefore;
    reader.sideAround = sideBefore;
    reader.tupletSpan = spanBefore;
    reader.isInDrumMode = wasInDrumMode;
    return items;
  }

  /** Notes that this voice is another one than that around its << >> */
  private static void noteOtherVoice(List<Item> voice) {
    for (Item item : voice) {
      item.isInOtherVoice = true;
      for (List<Item> inside : item.otherVoices) {
        noteOtherVoice(inside);
      }
    }
  }

  static void noteEnd(List<Item> voice) {
    int last = voice.size() - 1;
    while (last >= 0 && !voice.get(last).event.isPresent()) {
      last--;
    }
    if (last >= 0) {
      // A \repeat unfold has the same item for each of its times, and only the last one ends it
      Item end = voice.get(last);
      if (voice.indexOf(end) < last) {
        end = end.again();
        voice.set(last, end);
      }
      end.endsVoice = true;
    }
  }

  static Optional<Item> lastEvent(List<Item> voice) {
    for (int i = voice.size() - 1; i >= 0; i--) {
      if (voice.get(i).event.isPresent()) {
        return Optional.of(voice.get(i));
      }
    }
    return Optional.empty();
  }

  private List<Item> nextVoice(ParserRuleContext music) {
    reader.emptyChord.checkBeforeVoices();
    reader.voicesAround++;
    List<Item> voice = voice(music);
    reader.emptyChord.checkEnd();
    reader.voicesAround--;
    return voice;
  }

  /** A voice that ends before the longest one, or that has nothing at all, is silent from there */
  static void fill(List<List<Item>> voices) {
    int longest = 0;
    for (List<Item> voice : voices) {
      longest = Math.max(longest, Item.ticks(voice));
    }
    for (List<Item> voice : voices) {
      int left = longest - Item.ticks(voice);
      if (left > 0) {
        List<Item> silence = InnerVoices.silence(left, startIn(voices));
        if (voice.isEmpty() || voice.get(0).isInOtherVoice) {
          noteOtherVoice(silence);
        }
        voice.addAll(silence);
      }
    }
  }

  /** Where the first note or rest in any of the voices is written */
  private static Optional<Token> startIn(List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      for (Item item : voice) {
        if (item.marks.start.isPresent()) {
          return item.marks.start;
        }
      }
    }
    return Optional.empty();
  }

  static void checkPlayed(ParserRuleContext ctx, List<List<Item>> voices) {
    boolean isPlayed = false;
    for (List<Item> voice : voices) {
      isPlayed |= Item.hasEvent(voice);
    }
    if (!isPlayed) {
      throw CompileError.at(ctx, "nothing is played in these voices: write s1, for example");
    }
  }

  /**
   * A \partial at the start of any voice, which is for all of them; it comes out of the voices,
   * which are cut at each later one
   */
  static List<Item> takePickup(List<List<Item>> voices) {
    List<Item> found = new ArrayList<Item>();
    for (List<Item> voice : voices) {
      boolean isAtStart = true;
      for (Item item : new ArrayList<Item>(voice)) {
        isAtStart = isAtStart && !item.event.isPresent();
        if (!item.pickup.isPresent() || !isAtStart) {
          continue;
        }
        voice.remove(item);
        if (found.isEmpty()) {
          found.add(item);
        } else {
          checkSamePickup(found.get(0), item);
        }
      }
    }
    return found;
  }

  static void checkSamePickup(Item one, Item other) {
    LunaParser.PickupContext pickup = other.pickup.get();
    if (!BarPlace.isSame(one.pickup.get(), pickup)) {
      throw CompileError.at(
          pickup,
          "another voice has another \\partial, on line "
              + one.pickup.get().start.getLine()
              + ": it is for all of them, so one is enough");
    }
  }

  static List<Item> together(List<List<Item>> voices) {
    List<Item> pickup = takePickup(voices);
    fill(voices);
    VoiceNumber.checkHigh(voices);
    boolean hasInner = InnerVoices.areIn(voices);
    List<List<Item>> all = hasInner ? InnerVoices.spread(voices) : voices;
    int repeated = VoiceReader.voiceWithRepeats(all);
    Optional<List<Item>> cut =
        repeated < 0
            ? VoiceReader.cutAtPartials(all)
            : Optional.of(VoiceReader.cutAtRepeats(all, repeated));
    List<Item> items = cut.isPresent() ? cut.get() : VoiceReader.together(all);
    for (Item item : items) {
      item.hasInnerVoices = hasInner && !item.otherVoices.isEmpty();
    }
    pickup.addAll(items);
    return pickup;
  }

  private List<Item> voice(ParserRuleContext music) {
    ParserRuleContext ctx = music;
    if (music instanceof LunaParser.VoiceContext) {
      checkVoiceKind((LunaParser.VoiceContext) music);
      ctx = ((LunaParser.VoiceContext) music).body();
    }
    checkVoice(ctx, reader.voicesAround > 1);
    List<Item> items =
        ctx instanceof LunaParser.BodyContext
            ? reader.items((LunaParser.BodyContext) ctx)
            : reader.items(Collections.singletonList((LunaParser.EventContext) ctx));
    if (music instanceof LunaParser.VoiceContext) {
      Token name = ((LunaParser.VoiceContext) music).name;
      for (Item item : items) {
        item.voiceName = Tree.has(name) ? Optional.of(name.getText()) : Optional.<String>empty();
      }
    }
    return items;
  }

  /** Whether it is a << e'4 g' >> or << { \key d \major s1 } { d'2 e' } >> */
  private static boolean isOneVoice(LunaParser.VoicesContext ctx) {
    return ctx.NEXT_VOICE().isEmpty() && !ctx.voicePart().isEmpty();
  }

  /**
   * @param isInner whether the voice is inside another one, and so can have none itself
   */
  private void checkVoice(ParseTree tree, boolean isInner) {
    if (tree instanceof LunaParser.VoicesContext && !isOneVoice((LunaParser.VoicesContext) tree)) {
      LunaParser.VoicesContext voices = (LunaParser.VoicesContext) tree;
      if (!voices.staff().isEmpty()) {
        // The staves next to the music of the voice have voices of their own
        checkVoice(voices.body(), isInner);
        return;
      }
      boolean isPassing = !voices.voice().isEmpty();
      if (!isInner && isPassing) {
        checkInside(tree, isInner);
        return;
      }
      if (isInner || voices.NEXT_VOICE().isEmpty()) {
        throw CompileError.at(
            voices,
            isInner
                ? "voices inside voices that are inside another one are not supported"
                : "inside one of several voices only << { } \\\\ { } >> can have more voices");
      }
      // Its voices are checked when they are read
      return;
    }
    if (tree instanceof LunaParser.CadenzaContext) {
      LunaParser.CadenzaContext cadenza = (LunaParser.CadenzaContext) tree;
      throw CompileError.at(
          cadenza,
          "a " + cadenza.getText() + " goes before or after the << >> of the voices, not inside");
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : reader.eventsOf((LunaParser.NamedContext) tree)) {
        checkVoice(event, isInner);
      }
    }
    checkInside(tree, isInner);
  }

  private void checkInside(ParseTree tree, boolean isInner) {
    for (int i = 0; i < tree.getChildCount(); i++) {
      checkVoice(tree.getChild(i), isInner);
    }
  }
}
