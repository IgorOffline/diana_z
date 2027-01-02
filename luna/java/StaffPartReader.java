package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.TerminalNode;

/**
 * Reads the parts of a \new Staff << \global \melody >>, for ItemReader: one with notes is a voice,
 * and one with only skips has settings for all of them, such as each \key and \time of the piece
 */
final class StaffPartReader {

  private final ItemReader reader;

  StaffPartReader(ItemReader reader) {
    this.reader = reader;
  }

  /**
   * The voices of this staff, in order: each \new Voice, and each event with notes but without one
   */
  List<ParserRuleContext> voices(LunaParser.StaffContext staff) {
    List<LunaParser.VoiceTurnContext> turns = VoiceTurnReader.turnsOf(staff);
    if (!turns.isEmpty()) {
      return voicesInTurns(turns);
    }
    List<ParserRuleContext> voices = new ArrayList<ParserRuleContext>();
    for (ParseTree child : staff.children) {
      boolean isPart = Tree.has(staff.SIM_START()) && child instanceof LunaParser.EventContext;
      isPart = isPart && !isJoined(child);
      if (child instanceof LunaParser.VoiceContext || isPart && hasNotes(child)) {
        voices.add((ParserRuleContext) child);
      }
    }
    return voices;
  }

  /**
   * The same for voices that come one after the other: each is only there where it starts, and all
   * notes without a \new Voice are one voice
   */
  List<ParserRuleContext> voicesInTurns(List<LunaParser.VoiceTurnContext> turns) {
    List<ParserRuleContext> voices = new ArrayList<ParserRuleContext>();
    boolean hasNotes = false;
    for (LunaParser.VoiceTurnContext turn : turns) {
      for (LunaParser.VoiceContext voice : turn.voice()) {
        if (!VoiceTurns.goesOn(voice)) {
          voices.add(voice);
        }
      }
      if (turn.voice().isEmpty() && !hasNotes && plays(turn)) {
        voices.add(turn);
        hasNotes = true;
      }
    }
    return voices;
  }

  /** Whether any time goes by in it, also when it has only skips */
  boolean plays(ParseTree tree) {
    if (tree instanceof LunaParser.SkipRestContext
        || tree instanceof LunaParser.SkipLengthContext) {
      return true;
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : reader.eventsOf((LunaParser.NamedContext) tree)) {
        if (plays(event)) {
          return true;
        }
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      if (plays(tree.getChild(i))) {
        return true;
      }
    }
    return hasNotes(tree);
  }

  /**
   * Adds the voices with this name that are inside of the music in `tree`; one that is played more
   * than once is there as often, as in \repeat unfold 2 { << { } \new Voice = "alto" { } >> }
   */
  void addInside(ParseTree tree, String name, List<ParserRuleContext> found) {
    for (int i = 0; i < tree.getChildCount(); i++) {
      ParseTree child = tree.getChild(i);
      if (child instanceof LunaParser.StaffContext) {
        continue;
      }
      if (child instanceof LunaParser.VoiceContext) {
        Token voice = ((LunaParser.VoiceContext) child).name;
        if (Tree.has(voice) && voice.getText().equals(name)) {
          found.add((ParserRuleContext) child);
        }
      }
      if (child instanceof LunaParser.NamedContext) {
        for (LunaParser.EventContext event : reader.eventsOf((LunaParser.NamedContext) child)) {
          addInside(event, name, found);
        }
      }
      addInside(child, name, found);
      if (child instanceof LunaParser.RepeatContext
          && !RepeatReader.hasSigns((LunaParser.RepeatContext) child)) {
        addInside(child, name, found);
      }
    }
  }

  /** Whether it is a \context Voice whose music is for another voice of the staff */
  private static boolean isJoined(ParseTree child) {
    return child instanceof LunaParser.EventContext
        && Tree.has(((LunaParser.EventContext) child).joined());
  }

  /**
   * Whether it is the \stemUp of \new Staff << \stemUp { c''4 } >>, which does nothing: the notes
   * have a voice of their own
   */
  private static boolean isLoneDirection(ParseTree child) {
    if (!(child instanceof LunaParser.EventContext)) {
      return false;
    }
    LunaParser.EventContext event = (LunaParser.EventContext) child;
    return Tree.has(event.direction())
        && event.direction().getText().matches("\\\\(stem|slur|tie)(Up|Down)");
  }

  /** Whether there is more than skips in it, where a skip with a sign counts as a note */
  private boolean hasNotes(ParseTree tree) {
    return hasNotes(tree, true);
  }

  /**
   * @param areGracesNotes false when a voice is there already: then the notes of a \grace are for
   *     the note that is in another part at that time, see PartGrace.java
   */
  private boolean hasNotes(ParseTree tree, boolean areGracesNotes) {
    if (tree instanceof LunaParser.SkipLengthContext) {
      // Only the length of the c4 in a \skip c4 counts
      return false;
    }
    if (tree instanceof LunaParser.SkipRestContext) {
      return !((LunaParser.SkipRestContext) tree).mark().isEmpty();
    }
    if (tree instanceof LunaParser.EmptyChordContext) {
      return !((LunaParser.EmptyChordContext) tree).mark().isEmpty();
    }
    if (tree instanceof LunaParser.GraceContext) {
      return areGracesNotes;
    }
    boolean isNote =
        tree instanceof LunaParser.NoteContext
            || tree instanceof LunaParser.SameNoteContext
            || tree instanceof LunaParser.ChordContext
            || tree instanceof LunaParser.SameChordContext
            || tree instanceof LunaParser.RestContext
            || tree instanceof LunaParser.BarRestContext;
    if (isNote) {
      return true;
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : reader.eventsOf((LunaParser.NamedContext) tree)) {
        if (hasNotes(event, areGracesNotes)) {
          return true;
        }
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      if (hasNotes(tree.getChild(i), areGracesNotes)) {
        return true;
      }
    }
    return false;
  }

  /** What is before the music of a staff, except its clef, key, time and pickup */
  void addStart(LunaParser.StaffStartContext start, List<Item> items) {
    if (Tree.has(start.timeStyle())) {
      items.add(Item.timeStyle(start.timeStyle()));
    } else if (Tree.has(start.accidentalStyle())) {
      items.add(Item.accidentalStyle(start.accidentalStyle()));
    } else if (Tree.has(start.staffLook())) {
      items.add(Item.staffLook(StaffLook.read(start.staffLook())));
    } else if (Tree.has(start.headMerge())) {
      items.add(Item.headMerge(start.headMerge()));
    } else if (Tree.has(start.instrument())) {
      items.add(Item.instrument(start.instrument()));
    } else if (Tree.has(start.transposition())) {
      items.add(Item.transposition(start.transposition()));
    } else if (Tree.has(start.nameChange())) {
      items.add(Item.nameChange(start.nameChange()));
    } else if (Tree.has(start.beamChange())) {
      items.add(Item.beamChange(start.beamChange()));
    } else if (Tree.has(start.arpeggioChange())) {
      items.add(ArpeggioReader.item(start.arpeggioChange()));
    } else if (Tree.has(start.tabChange())) {
      items.add(Item.tabChange(start.tabChange()));
    } else if (Tree.has(start.tempo())) {
      items.add(reader.pitchReader.tempo(start.tempo()));
    } else if (Tree.has(start.rehearsalMark())) {
      items.add(Item.rehearsalMark(start.rehearsalMark()));
    } else if (Tree.has(start.markLook())) {
      items.add(Item.markLook(start.markLook().start));
    } else if (Tree.has(start.startWords())) {
      items.add(Item.startWords(start.startWords()));
    } else if (Tree.has(start.partTexts())) {
      reader.partCombineReader.readTexts(start.partTexts());
    }
  }

  /** All that is between the << and >>, after the settings of the staff */
  List<Item> items(LunaParser.StaffContext staff) {
    boolean isNumbered = staff.NEXT_VOICE().isEmpty();
    List<ParserRuleContext> written = voices(staff);
    if (!isNumbered) {
      checkSeparated(staff);
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    List<List<Item>> settings = new ArrayList<List<Item>>();
    List<ParserRuleContext> settingParts = new ArrayList<ParserRuleContext>();
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    List<ParserRuleContext> noteParts = new ArrayList<ParserRuleContext>();
    List<ParserRuleContext> numbered = new ArrayList<ParserRuleContext>();
    List<List<Item>> joined = new ArrayList<List<Item>>();
    PartStart starts = new PartStart();
    boolean isSideEmpty = true;
    boolean hasLoneDirection = false;
    for (ParseTree child : staff.children) {
      if (isNumbered && !written.isEmpty() && voices.isEmpty() && isLoneDirection(child)) {
        hasLoneDirection = true;
        continue;
      }
      if (isJoined(child)) {
        reader.tupletSpan = Optional.empty();
        joined.add(part((LunaParser.EventContext) child));
        continue;
      }
      if (child instanceof LunaParser.EventContext) {
        LunaParser.EventContext event = (LunaParser.EventContext) child;
        // << { } \\ { } >> beside settings only, which has all the voices
        boolean hasAllVoices = isNumbered && written.size() == 1 && Tree.has(event.voices());
        if (!hasAllVoices) {
          checkPart(event, !isNumbered || written.size() == 1);
        }
      }
      if (written.contains(child)) {
        ParserRuleContext part = (ParserRuleContext) child;
        noteParts.add(part);
        reader.tupletSpan = Optional.empty();
        isSideEmpty = false;
        if (isNumbered && written.size() == 1) {
          voices.add(onlyVoice(part));
          if (hasLoneDirection) {
            PartStart.checkIsNew(part, voices.get(0));
          }
        } else if (isNumbered) {
          addOwnVoice(part, voices, numbered, starts);
        } else {
          reader.sideAround = voices.size() + 1;
          reader.voiceItemReader.addVoice(part, voices);
          reader.sideAround = 0;
        }
      } else if (child instanceof LunaParser.EventContext) {
        List<Item> setting = part((LunaParser.EventContext) child);
        starts.addSetting(setting);
        settings.add(setting);
        settingParts.add((ParserRuleContext) child);
      } else if (child instanceof LunaParser.StaffStartContext) {
        LunaParser.StaffStartContext start = (LunaParser.StaffStartContext) child;
        LaterClef.apply(voices, noteParts, start);
        if (Tree.has(start.setting()) && Tree.has(start.setting().keySignature())) {
          starts.addKey();
        }
      } else if (isToken(child, LunaLexer.NEXT_VOICE) || isToken(child, LunaLexer.SIM_END)) {
        // A side without notes is a silent voice
        if (isSideEmpty && !isNumbered && !written.isEmpty()) {
          voices.add(new ArrayList<Item>());
          noteParts.add(staff);
        }
        isSideEmpty = true;
      }
    }
    reader.tupletSpan = spanBefore;
    if (voices.isEmpty() && settings.isEmpty()) {
      return new ArrayList<Item>();
    }
    LaterClef.apply(voices, noteParts, settings, settingParts);
    reader.joinReader.join(voices, written, joined, numbered.size() > 1);
    if (numbered.size() > 1) {
      reader.passingVoiceReader.spread(voices, numbered);
    }
    if (voices.size() > 1) {
      VoiceItemReader.checkPlayed(staff, voices);
    }
    if (!numbered.isEmpty()) {
      voices = VoiceNumber.takeAll(voices, numbered);
    }
    return together(voices, settings, settingParts);
  }

  /** << { \key d \major s1 } { d'2 e' } >> in the middle of music or in a \new Voice: one voice */
  List<Item> oneVoice(LunaParser.VoicesContext ctx) {
    List<List<Item>> voices = new ArrayList<List<Item>>();
    List<List<Item>> settings = new ArrayList<List<Item>>();
    List<ParserRuleContext> settingParts = new ArrayList<ParserRuleContext>();
    List<ParserRuleContext> noteParts = new ArrayList<ParserRuleContext>();
    // Notes at the very start of a staff have a voice of their own there
    boolean goesOn = reader.lastNotes.isPresent() || reader.duration.isPresent();
    boolean isInVoice = reader.notesTogether.isInVoice(ctx);
    if (!goesOn && !isLast(ctx) && !isInVoice) {
      throw CompileError.at(
          ctx,
          "nothing in this staff is before these << >>, so the notes after them would be in another"
              + " voice: write those in the last { } of the << >> too");
    }
    List<LunaParser.EventContext> notes = new ArrayList<LunaParser.EventContext>();
    // \once \override Script.color = "red" and the like beside notes, which is for their chord
    List<Item> directions = new ArrayList<Item>();
    for (LunaParser.VoicePartContext part : ctx.voicePart()) {
      ParserRuleContext music = partOf(part, isInVoice);
      if (PartSetting.isAlone(part)) {
        directions.add(Item.direction(part.event().direction().start));
      }
      if (Tree.has(part.event()) && NotesTogether.isAlone(part.event())) {
        notes.add(part.event());
      }
      if (!hasNotes(music, !isInVoice)) {
        settingParts.add(music);
      }
    }
    boolean isChord =
        notes.size() > 1 && notes.size() + directions.size() == ctx.voicePart().size();
    if (isChord) {
      if (!isInVoice) {
        throw CompileError.at(
            ctx,
            "no voice is here yet, so each note in these << >> would have a voice of its own: write"
                + " a chord, like <c' e'>4, or \\\\ between two voices, as in << c'4 \\\\ e >>");
      }
      directions.add(reader.notesTogether.chord(notes));
      return directions;
    }
    // At the start of a staff that has nothing else, each part is a voice of its own
    boolean areVoices = !goesOn && !isInVoice && ctx.voicePart().size() > settingParts.size() + 1;
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    PartStart starts = new PartStart();
    for (LunaParser.VoicePartContext part : ctx.voicePart()) {
      ParserRuleContext music = partOf(part, isInVoice);
      if (settingParts.contains(music)) {
        List<Item> setting = itemsOf(part);
        starts.addSetting(setting);
        settings.add(setting);
      } else if (areVoices) {
        reader.tupletSpan = Optional.empty();
        addOwnVoice(music, voices, noteParts, starts);
      } else if (voices.isEmpty()) {
        voices.add(itemsOf(part));
        noteParts.add(music);
      } else {
        throw CompileError.at(
            music,
            "these << >> have notes already: write \\\\ between two voices, as in << { c'4 }"
                + " \\\\ { e4 } >>");
      }
    }
    LaterClef.apply(voices, noteParts, settings, settingParts);
    if (areVoices) {
      reader.tupletSpan = spanBefore;
      voices = VoiceNumber.takeAll(voices, noteParts);
    }
    PartSetting forVoice = new PartSetting();
    if (isInVoice) {
      forVoice.take(settings, settingParts, noteParts);
      if (voices.isEmpty() && settings.isEmpty()) {
        return forVoice.before;
      }
      if (!voices.isEmpty()) {
        forVoice.addTo(voices.get(0));
      }
    }
    List<Item> items = new ArrayList<Item>(forVoice.before);
    items.addAll(together(voices, settings, settingParts));
    return items;
  }

  /** Reads a part that is a voice next to these, and may have a \voiceOne and so on */
  private void addOwnVoice(
      ParserRuleContext part,
      List<List<Item>> voices,
      List<ParserRuleContext> written,
      PartStart starts) {
    List<Item> voice = reader.voiceItemReader.numbered(part);
    starts.add(part, voice);
    VoiceItemReader.checkCount(part, voices);
    voices.add(voice);
    written.add(part);
  }

  private static ParserRuleContext partOf(LunaParser.VoicePartContext part, boolean isInVoice) {
    boolean isSetting = isInVoice && PartSetting.isAlone(part);
    return isSetting ? part.event() : VoiceItemReader.music(part);
  }

  private List<Item> itemsOf(LunaParser.VoicePartContext part) {
    return Tree.has(part.body()) ? reader.items(part.body()) : part(part.event());
  }

  /** Whether no notes come after it in its staff or \new Voice, as far as can be seen from here */
  boolean isLast(ParserRuleContext ctx) {
    int uses = reader.uses.size();
    ParserRuleContext last = ctx;
    ParserRuleContext around = ctx.getParent();
    while (!(around instanceof LunaParser.VoiceContext)) {
      boolean isStaff = around instanceof LunaParser.StaffContext;
      if (isStaff && Tree.has(((LunaParser.StaffContext) around).SIM_START())) {
        return true;
      }
      boolean isAgain =
          around instanceof LunaParser.RepeatContext || around instanceof LunaParser.EndingContext;
      if (isAgain) {
        return false;
      }
      if (around instanceof LunaParser.MusicContext
          || around instanceof LunaParser.VariableContext) {
        if (uses == 0) {
          return false;
        }
        // What comes after it goes on where \melody is used
        uses--;
        last = reader.uses.get(uses);
        around = last.getParent();
        continue;
      }
      List<ParseTree> all = around.children;
      for (ParseTree after : all.subList(all.indexOf(last) + 1, all.size())) {
        if (after instanceof LunaParser.EventContext) {
          return false;
        }
      }
      if (isStaff) {
        return true;
      }
      last = around;
      around = around.getParent();
    }
    return true;
  }

  /** The voices, with the settings in them; `parts` are where these are written */
  private static List<Item> together(
      List<List<Item>> voices, List<List<Item>> settings, List<ParserRuleContext> parts) {
    if (voices.isEmpty()) {
      voices.add(settings.remove(0));
      parts.remove(0);
    }
    if (voices.size() > 1) {
      for (List<Item> voice : voices) {
        VoiceItemReader.noteEnd(voice);
      }
    }
    VoiceItemReader.fill(voices);
    List<Item> atStart = new ArrayList<Item>();
    for (int i = 0; i < settings.size(); i++) {
      if (Item.ticks(settings.get(i)) > Item.ticks(voices.get(0))) {
        throw CompileError.at(
            parts.get(i),
            "this lasts longer than the notes in the same << >>: fill these up with rests, or with"
                + " s for silence");
      }
      addAll(settings.get(i), voices, atStart);
    }
    atStart.addAll(voices.size() == 1 ? voices.get(0) : VoiceItemReader.together(voices));
    return atStart;
  }

  private List<Item> onlyVoice(ParserRuleContext part) {
    if (part instanceof LunaParser.VoiceContext) {
      LunaParser.VoiceContext voice = (LunaParser.VoiceContext) part;
      reader.voiceItemReader.checkVoiceKind(voice);
      return reader.items(voice.body());
    }
    return part((LunaParser.EventContext) part);
  }

  private List<Item> part(LunaParser.EventContext event) {
    return reader.items(Collections.singletonList(event));
  }

  /**
   * Between << and >> each part has braces, or something that has some
   *
   * @param canBeNote whether it can also be a single note, as in << e'4 \\ c' >>
   */
  static void checkPart(LunaParser.EventContext event, boolean canBeNote) {
    boolean isPart =
        Tree.has(event.block())
            || Tree.has(event.named())
            || Tree.has(event.relative())
            || Tree.has(event.fixed())
            || Tree.has(event.transpose())
            || Tree.has(event.compressed())
            || Tree.has(event.filtered())
            || Tree.has(event.retrograde())
            || Tree.has(event.inversion())
            || Tree.has(event.modal())
            || Tree.has(event.drumMode())
            || Tree.has(event.chordMode())
            || Tree.has(event.repeat())
            || Tree.has(event.endings())
            || Tree.has(event.unfolded())
            || Tree.has(event.partCombine())
            || Tree.has(event.autoChange());
    // \set Staff.autoBeaming = ##f is for all voices there
    boolean isForStaff = event.getText().matches("\\\\(un)?set\\s+Staff\\.[\\s\\S]*");
    if (Tree.has(event.direction()) && isForStaff) {
      return;
    }
    if (Tree.has(event.direction())) {
      throw CompileError.at(
          event,
          "this "
              + event.getText()
              + " would have a voice of its own here, without notes: write it in the braces with"
              + " the notes, as in \\new Staff << { \\stemUp c''4 } >>");
    }
    if (!isPart && !(canBeNote && (PartSetting.isForAll(event) || NotesTogether.isAlone(event)))) {
      throw CompileError.at(
          event,
          "what is between << and >> is all at the same time: write music in braces there, as in"
              + " \\new Staff << { \\key d \\major s1 } { d'2 e' } >>");
    }
  }

  /** << { c'4 } \\ { e4 } >>, with at most one voice on each side of a \\ */
  private void checkSeparated(LunaParser.StaffContext staff) {
    int count = 0;
    for (ParseTree child : staff.children) {
      if (child instanceof LunaParser.VoiceContext) {
        throw CompileError.at(
            (LunaParser.VoiceContext) child,
            "a \\\\ makes voices by itself: leave out the \\new Voice, or the \\\\");
      }
      if (child instanceof LunaParser.EventContext && hasNotes(child)) {
        count++;
      }
      boolean isEnd = isToken(child, LunaLexer.NEXT_VOICE) || isToken(child, LunaLexer.SIM_END);
      if (!isEnd) {
        continue;
      }
      if (count > 1) {
        throw CompileError.at(
            ((TerminalNode) child).getSymbol(),
            "each side of a \\\\ has one voice, as in << { c'4 } \\\\ { e4 } >>, but there is"
                + " more than one before this");
      }
      count = 0;
    }
  }

  private static boolean isToken(ParseTree tree, int type) {
    return tree instanceof TerminalNode && ((TerminalNode) tree).getSymbol().getType() == type;
  }

  /**
   * Adds the settings between these skips to the voices, each at the same time as there
   *
   * @param atStart gets those from before the first skip, which are not in any voice
   */
  private static void addAll(List<Item> settings, List<List<Item>> voices, List<Item> atStart) {
    // The same repeats in both are only there once
    boolean hasRepeats = VoiceReader.haveSameRepeats(voices, settings);
    TreeMap<Integer, List<Item>> found = new TreeMap<Integer, List<Item>>();
    int position = 0;
    for (Item item : settings) {
      if (item.isSkip()) {
        position += item.ticks();
        continue;
      }
      if (item.grace.isPresent()) {
        PartGrace.add(item, position, voices);
        continue;
      }
      checkIsForAll(item);
      if (hasRepeats && item.isRepeat()) {
        continue;
      }
      if (position == 0 && !item.isRepeat()) {
        atStart.add(item);
        continue;
      }
      if (!found.containsKey(position)) {
        found.put(position, new ArrayList<Item>());
      }
      found.get(position).add(item);
    }
    for (Map.Entry<Integer, List<Item>> entry : found.entrySet()) {
      addAt(entry.getKey(), entry.getValue(), voices);
    }
  }

  private static void addAt(int position, List<Item> items, List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      int place = place(position, voice);
      if (place >= 0) {
        voice.addAll(place, items);
        return;
      }
    }
    throw CompileError.at(
        start(items.get(0)),
        "no note or rest of the staff starts here, so this cannot be here either: move it, or tie"
            + " two notes, as in d'2~ d'");
  }

  /** Where an item at this many ticks from the start of a voice goes in it; -1 inside a note */
  static int place(int position, List<Item> voice) {
    int place = 0;
    int ticks = 0;
    while (ticks < position && place < voice.size()) {
      ticks += voice.get(place).ticks();
      place++;
    }
    if (ticks != position) {
      return -1;
    }
    while (position > 0 && place < voice.size() && endsThere(voice.get(place))) {
      place++;
    }
    return place;
  }

  /** Whether it belongs to what is before it, such as the end of several voices or of a repeat */
  static boolean endsThere(Item item) {
    boolean isVoicesEnd = item.isVoicesEdge && item.otherVoices.isEmpty();
    boolean isRepeatEnd = item.repeatEnd.isPresent() || item.isEndingEnd;
    boolean isOtherEnd = item.isPartsEnd || item.fine.isPresent();
    boolean isEnd = isVoicesEnd || isRepeatEnd || isOtherEnd || item.endingStart.isPresent();
    return isEnd || !item.event.isPresent() && item.isAfterNote();
  }

  /** What is only for the notes of its own voice does nothing between skips */
  static void checkIsForAll(Item item) {
    // Such as \set Staff.autoBeaming = ##f
    boolean isStaffSetting =
        item.direction.isPresent()
            && item.direction.get().getText().matches("\\\\(un)?set\\s+Staff\\.[\\s\\S]*");
    boolean isForStaff =
        isStaffSetting || StaffCheck.staffSign(item).isPresent() || item.time.isPresent();
    boolean isForScore =
        item.tempo.isPresent()
            || item.pickup.isPresent()
            || item.barline.isPresent()
            || item.lineBreak.isPresent()
            || item.barCheck.isPresent()
            || item.rehearsalMark.isPresent()
            || item.markLook.isPresent()
            || item.jumpSign.isPresent()
            || item.jump.isPresent()
            || item.startWords.isPresent()
            || item.endWords.isPresent()
            || item.timeStyle.isPresent()
            || item.isRepeat();
    if (!isForStaff && !isForScore) {
      Token start = start(item);
      throw CompileError.at(
          start,
          start.getText()
              + " is not for a part with only skips, which has settings for the whole staff, such"
              + " as \\key, \\time, \\tempo or \\bar: write it with the notes");
    }
  }

  private static Token start(Item item) {
    if (item.repeatStart.isPresent()) {
      return item.repeatStart.get().start;
    }
    if (item.repeatEnd.isPresent()) {
      return item.repeatEnd.get().start;
    }
    if (item.endings.isPresent()) {
      return item.endings.get().start;
    }
    return item.written.get().start;
  }
}
