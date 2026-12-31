package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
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

  /**
   * Drums are only in a \new DrumVoice, frets only in a \new TabVoice, and other notes only in a
   * \new Voice
   */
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
  List<Item> newVoices(List<LunaParser.VoiceContext> written) {
    List<List<Item>> voices = new ArrayList<List<Item>>();
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    for (LunaParser.VoiceContext ctx : written) {
      checkVoiceKind(ctx);
      reader.tupletSpan = Optional.empty();
      addNumbered(ctx.body(), ctx, voices);
    }
    reader.tupletSpan = spanBefore;
    return together(voices);
  }

  /** Reads one more voice, which starts with its \voiceOne, \voiceTwo and so on */
  private void addNumbered(
      LunaParser.BodyContext body, ParserRuleContext ctx, List<List<Item>> voices) {
    if (voices.size() == ItemReader.MAX_VOICES) {
      throw CompileError.at(ctx, "a staff can have only four voices at the same time");
    }
    reader.isInNewVoice = true;
    List<Item> voice = nextVoice(body, voices);
    reader.isInNewVoice = false;
    VoiceReader.takeNumber(voice, ctx, voices.size());
    voices.add(voice);
  }

  /**
   * << { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f } >>, where the first voice is the one from
   * before; or with \new Voice for the first one too, and then it is another one
   */
  private List<Item> passingVoices(LunaParser.VoicesContext ctx) {
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      if (Tree.has(voice.name)) {
        throw CompileError.at(
            voice.name,
            "only a \\new Voice that lasts as long as its staff can have a name, for its lyrics:"
                + " leave this one out");
      }
    }
    if (ctx.body().isEmpty()) {
      return newVoices(ctx.voice());
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    addNumbered(ctx.body(0), ctx.body(0), voices);
    Optional<LunaParser.LengthContext> spanOfFirst = reader.tupletSpan;
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      checkVoiceKind(voice);
      reader.tupletSpan = Optional.empty();
      addNumbered(voice.body(), voice, voices);
    }
    reader.tupletSpan = spanOfFirst;
    List<Item> items = together(voices);
    for (Item item : items) {
      item.isSameVoice = item.isVoicesEdge;
    }
    return items;
  }

  /**
   * << { c'4 d' } \\\\ { e4 f } >> -> the notes of the first voice, with those of the others at
   * their start; they are read one voice after the other, so a length or octave carries over
   */
  List<Item> voices(LunaParser.VoicesContext ctx) {
    if (!ctx.voice().isEmpty()) {
      return passingVoices(ctx);
    }
    if (!ctx.staff().isEmpty()) {
      return withPassingStaves(ctx);
    }
    if (ctx.body().size() < 2 || ctx.body().size() > ItemReader.MAX_VOICES) {
      throw CompileError.at(
          ctx,
          "a staff can have two, three or four voices here, like << { c'4 } \\\\ { e4 } >>,"
              + " no more and no fewer");
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    for (LunaParser.BodyContext body : ctx.body()) {
      reader.tupletSpan = Optional.empty();
      voices.add(nextVoice(body, voices));
    }
    reader.tupletSpan = spanBefore;
    return together(voices);
  }

  /** << { d'1 e' } \new Staff { g'1 a' } >>: the notes in the first braces, and who joins them */
  private List<Item> withPassingStaves(LunaParser.VoicesContext ctx) {
    PassingStaff.checkPlace(ctx);
    List<Item> notes = reader.items(ctx.body(0));
    if (!Item.hasEvent(notes)) {
      throw CompileError.at(ctx.body(0), "nothing is played here: write s1, for example");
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
    reader.staff = Optional.of(ctx);
    reader.tupletSpan = Optional.empty();
    reader.isInDrumMode = false;
    List<Item> items = reader.itemsOf(ctx);
    reader.staff = staffBefore;
    reader.tupletSpan = spanBefore;
    reader.isInDrumMode = wasInDrumMode;
    return items;
  }

  /** A voice that is as long as the first of those before it, if there are any */
  private List<Item> nextVoice(LunaParser.BodyContext body, List<List<Item>> before) {
    reader.voicesAround++;
    List<Item> voice = voice(body);
    reader.voicesAround--;
    int ticks = before.isEmpty() ? Item.ticks(voice) : Item.ticks(before.get(0));
    int otherTicks = Item.ticks(voice);
    if (ticks != otherTicks) {
      throw CompileError.at(
          body,
          "all voices must be equally long, but this one is "
              + (otherTicks < ticks ? "shorter" : "longer")
              + " than the first: fill the shorter one with rests, or with s for silence");
    }
    return voice;
  }

  private static List<Item> together(List<List<Item>> voices) {
    int repeated = VoiceReader.voiceWithRepeats(voices);
    return repeated < 0 ? VoiceReader.together(voices) : VoiceReader.cutAtRepeats(voices, repeated);
  }

  private List<Item> voice(LunaParser.BodyContext ctx) {
    checkVoice(ctx);
    List<Item> items = reader.items(ctx);
    if (!Item.hasEvent(items)) {
      throw CompileError.at(ctx, "nothing is played in this voice: write s1, for example");
    }
    return items;
  }

  private void checkVoice(ParseTree tree) {
    if (tree instanceof LunaParser.VoicesContext) {
      throw CompileError.at(
          (LunaParser.VoicesContext) tree, "voices inside one of several voices are not supported");
    }
    if (tree instanceof LunaParser.CadenzaContext) {
      LunaParser.CadenzaContext cadenza = (LunaParser.CadenzaContext) tree;
      throw CompileError.at(
          cadenza,
          "a " + cadenza.getText() + " goes before or after the << >> of the voices, not inside");
    }
    if (tree instanceof LunaParser.PickupContext) {
      throw CompileError.at(
          (LunaParser.PickupContext) tree, "a \\partial goes before the << of the voices");
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : reader.eventsOf((LunaParser.NamedContext) tree)) {
        checkVoice(event);
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      checkVoice(tree.getChild(i));
    }
  }
}
