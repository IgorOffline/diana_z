package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads the voices of a staff that come one after the other, see VoiceTurns.java. Each of them is
 * there all the time, and silent while only others play, so its slurs, its \stemUp and its lyrics
 * go on when it comes again
 */
final class VoiceTurnReader {
  private final ItemReader reader;
  private final List<List<Item>> voices = new ArrayList<List<Item>>();

  /** Where each of the voices starts: a \new Voice, or the first notes without one */
  private final List<ParserRuleContext> written;

  /** What is between voices, such as a \bar, and waits for the next one */
  private final List<Item> waiting = new ArrayList<Item>();

  private final List<LunaParser.VoiceTurnContext> turns;

  VoiceTurnReader(ItemReader reader, List<LunaParser.VoiceTurnContext> turns) {
    this.reader = reader;
    this.turns = turns;
    this.written = reader.staffPartReader.voicesInTurns(turns);
  }

  /** Those of a staff, or of what is in the \relative of a staff */
  static List<LunaParser.VoiceTurnContext> turnsOf(ParseTree tree) {
    if (tree instanceof LunaParser.VoiceTurnsContext) {
      return ((LunaParser.VoiceTurnsContext) tree).voiceTurn();
    }
    if (tree instanceof LunaParser.StaffContext
        && Tree.has(((LunaParser.StaffContext) tree).VOICE_TURNS())) {
      return ((LunaParser.StaffContext) tree).voiceTurn();
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      boolean isOtherStaff = tree.getChild(i) instanceof LunaParser.StaffContext;
      List<LunaParser.VoiceTurnContext> found =
          isOtherStaff ? new ArrayList<LunaParser.VoiceTurnContext>() : turnsOf(tree.getChild(i));
      if (!found.isEmpty()) {
        return found;
      }
    }
    return new ArrayList<LunaParser.VoiceTurnContext>();
  }

  List<Item> items(ParserRuleContext around) {
    for (int i = ItemReader.MAX_VOICES; i < written.size(); i++) {
      throw CompileError.at(
          written.get(i),
          "a staff can have only four voices, also when they come one after the other: write"
              + " \\context Voice with the name of an earlier one to go on with it");
    }
    for (int i = 0; i < written.size(); i++) {
      voices.add(new ArrayList<Item>());
    }
    Optional<LunaParser.LengthContext> spanBefore = reader.tupletSpan;
    int position = 0;
    for (LunaParser.VoiceTurnContext turn : turns) {
      int end = position;
      for (LunaParser.VoiceContext voice : turn.voice()) {
        reader.tupletSpan = Optional.empty();
        end = Math.max(end, add(place(voice), read(voice), position));
      }
      if (turn.voice().isEmpty()) {
        List<Item> items = read(turn.event());
        reader.meeting.take(items, position);
        if (reader.staffPartReader.plays(turn)) {
          end = add(placeOfNotes(), items, position);
        } else {
          for (Item item : items) {
            StaffPartReader.checkIsForAll(item);
          }
          waiting.addAll(items);
        }
      }
      position = end;
    }
    reader.tupletSpan = spanBefore;
    addAtEnd(position);
    if (voices.size() == 1) {
      return voices.get(0);
    }
    VoiceItemReader.checkPlayed(around, voices);
    List<List<Item>> numbered = VoiceNumber.takeAll(voices, written);
    for (List<Item> voice : numbered) {
      VoiceItemReader.noteEnd(voice);
    }
    return VoiceItemReader.together(numbered);
  }

  private List<Item> read(LunaParser.VoiceContext voice) {
    if (written.size() > 1) {
      return reader.voiceItemReader.numbered(voice);
    }
    reader.voiceItemReader.checkVoiceKind(voice);
    return reader.items(voice.body());
  }

  private List<Item> read(List<LunaParser.EventContext> events) {
    return written.size() > 1 ? reader.voiceItemReader.numbered(events) : reader.items(events);
  }

  /**
   * Adds these to the voice at this place, which is silent from its last notes up to there
   *
   * @return when the voice ends then, in ticks from the start of the staff
   */
  private int add(int place, List<Item> items, int position) {
    List<Item> voice = voices.get(place);
    int silent = position - Item.ticks(voice);
    if (silent > 0) {
      List<Item> silence = InnerVoices.silence(silent, Optional.of(written.get(place).start));
      for (Item item : silence) {
        item.voiceName = nameOf(written.get(place));
      }
      voice.addAll(silence);
    }
    voice.addAll(waiting);
    waiting.clear();
    voice.addAll(items);
    return Item.ticks(voice);
  }

  /** What is after the last voice, such as a \bar "|.", goes into one that lasts until there */
  private void addAtEnd(int end) {
    for (List<Item> voice : voices) {
      if (Item.ticks(voice) == end) {
        voice.addAll(waiting);
        waiting.clear();
      }
    }
  }

  private int place(LunaParser.VoiceContext voice) {
    if (!VoiceTurns.goesOn(voice)) {
      return written.indexOf(voice);
    }
    // Of two with the same name the last one goes on
    int found = -1;
    for (int i = 0; i < written.size(); i++) {
      boolean isBefore = written.get(i).start.getTokenIndex() < voice.start.getTokenIndex();
      if (isBefore && nameOf(written.get(i)).equals(nameOf(voice))) {
        found = i;
      }
    }
    return found;
  }

  private int placeOfNotes() {
    for (int i = 0; i < written.size(); i++) {
      if (!(written.get(i) instanceof LunaParser.VoiceContext)) {
        return i;
      }
    }
    return -1;
  }

  private static Optional<String> nameOf(ParserRuleContext voice) {
    if (!(voice instanceof LunaParser.VoiceContext)) {
      return Optional.empty();
    }
    Token name = ((LunaParser.VoiceContext) voice).name;
    return Tree.has(name) ? Optional.of(JoinedNotes.plain(name)) : Optional.<String>empty();
  }
}
