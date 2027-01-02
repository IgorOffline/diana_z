package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Reads each \context Voice = "alto" { } that is played with the "alto" beside it, and puts its
 * notes into that voice: two notes that start and end together are a chord there
 */
final class JoinReader {
  private final ItemReader reader;

  /** Those that are read, but not in their voices yet */
  private final List<JoinedNotes> waiting = new ArrayList<JoinedNotes>();

  JoinReader(ItemReader reader) {
    this.reader = reader;
  }

  /** Silence for as long as its music, which waits at the start of it for its voice */
  List<Item> joined(LunaParser.JoinedContext ctx) {
    boolean isTimed = reader.tupletsAround > 0 || reader.scaling.isPresent();
    if (isTimed || reader.retrogradesAround > 0 || reader.isInGrace) {
      throw CompileError.at(
          ctx,
          "a \\context Voice = "
              + ctx.name.getText()
              + " that plays with that voice cannot be inside of a \\tuplet or the like: write the"
              + " \\tuplet in its braces");
    }
    List<Item> items = reader.items(ctx.body());
    List<Item> silence = new ArrayList<Item>();
    int ticks = 0;
    for (Item item : items) {
      checkItem(item, ctx);
      if (item.barCheck.isPresent()) {
        addSilence(ticks, item.marks.start, silence);
        silence.add(item);
        ticks = 0;
      }
      ticks += item.ticks();
    }
    addSilence(ticks, Optional.of(ctx.start), silence);
    for (Item item : silence) {
      if (item.event.isPresent()) {
        JoinedNotes notes = new JoinedNotes(ctx.name, items);
        item.joined = Optional.of(notes);
        waiting.add(notes);
        return silence;
      }
    }
    throw CompileError.at(ctx, "nothing is played in this voice: write s1, for example");
  }

  private static void addSilence(int ticks, Optional<Token> start, List<Item> silence) {
    if (ticks > 0) {
      silence.addAll(InnerVoices.silence(ticks, start));
    }
  }

  private static void checkItem(Item item, LunaParser.JoinedContext ctx) {
    if (item.passing.isPresent()) {
      return;
    }
    boolean isPlain = item.otherVoices.isEmpty() && !item.joined.isPresent() && !item.isAgain();
    if (isPlain && (item.event.isPresent() || item.barCheck.isPresent())) {
      return;
    }
    Token start = item.written.isPresent() ? item.written.get().start : ctx.start;
    throw CompileError.at(
        start,
        "a \\context Voice = "
            + ctx.name.getText()
            + " that plays with that voice can only have notes, rests and their signs: write all"
            + " else in the voice itself");
  }

  /**
   * Puts what waits in these voices into the ones that it is for
   *
   * @param beside music that is only for one of these voices, from their start
   * @param canAdd whether passingVoiceReader makes voices of their own right after this
   */
  void join(
      List<List<Item>> voices,
      List<ParserRuleContext> written,
      List<List<Item>> beside,
      boolean canAdd) {
    if (waiting.isEmpty()) {
      return;
    }
    List<List<Item>> all = new ArrayList<List<Item>>(voices);
    all.addAll(beside);
    // The same item is there again for each time of a \repeat unfold, and so are its notes
    List<Item> done = new ArrayList<Item>();
    for (List<Item> items : all) {
      int position = 0;
      for (Item item : new ArrayList<Item>(items)) {
        if (item.joined.isPresent()) {
          int place = place(written, JoinedNotes.plain(item.joined.get().name));
          // One that is written later is not there yet when all voices start
          boolean isThere = position > 0 || isBefore(written, place, item);
          if (place >= 0 && place < voices.size() && isThere) {
            JoinedNotes notes = item.joined.get();
            if (canAdd) {
              List<Item> own = reader.passingVoiceReader.takeOut(notes.items, position);
              notes = new JoinedNotes(notes.name, own);
            }
            VoiceJoiner joiner = new VoiceJoiner(voices.get(place), notes, canAdd);
            joiner.join(position);
            joiner.addOthers(reader.passingVoiceReader);
            if (beside.contains(items)) {
              addBarChecks(items, voices.get(place));
            }
            done.add(item);
          }
        }
        position += item.ticks();
      }
    }
    for (Item item : done) {
      if (item.joined.isPresent()) {
        waiting.remove(item.joined.get());
        item.joined = Optional.empty();
      }
    }
  }

  private static boolean isBefore(List<ParserRuleContext> written, int place, Item item) {
    Token name = item.joined.get().name;
    return place >= 0 && written.get(place).start.getTokenIndex() < name.getTokenIndex();
  }

  /** Each | of music that is in no other voice, which counts in the voice that it is for */
  private static void addBarChecks(List<Item> items, List<Item> voice) {
    int position = 0;
    for (Item item : items) {
      position += item.ticks();
      int place = StaffPartReader.place(position, voice);
      if (item.barCheck.isPresent() && place >= 0) {
        voice.add(place, item);
      }
    }
  }

  private static int place(List<ParserRuleContext> written, String name) {
    for (int i = 0; i < written.size(); i++) {
      if (written.get(i) instanceof LunaParser.VoiceContext) {
        Token voice = ((LunaParser.VoiceContext) written.get(i)).name;
        if (Tree.has(voice) && JoinedNotes.plain(voice).equals(name)) {
          return i;
        }
      }
    }
    return -1;
  }

  /** Stops at one that did not get to its voice, as its notes would be lost */
  void checkAllJoined() {
    if (!waiting.isEmpty()) {
      Token name = waiting.get(0).name;
      throw CompileError.at(
          name,
          "the notes of this \\context Voice = "
              + name.getText()
              + " cannot be played with that voice from here: write them in the voice itself");
    }
  }

  /** The same skip, or one for a part of it, with the signs of the skip */
  static List<Item> cut(Item skip, int ticks) {
    List<Item> items = InnerVoices.silence(ticks, skip.marks.start);
    Length first = items.get(0).event.get().length;
    items.set(0, skip.withLength(first));
    return items;
  }
}
