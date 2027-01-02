package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import org.antlr.v4.runtime.ParserRuleContext;

/**
 * What is set for a voice beside its notes: \new Voice { << \autoBeamOff { \dynamicUp s4 } { c'8 d'
 * } >> } is \new Voice { \autoBeamOff \dynamicUp c'8 d' }
 */
final class PartSetting {

  /** Those before the notes, whose own ones come after them */
  final List<Item> before = new ArrayList<Item>();

  /** Those after the notes, which come after their own ones */
  private final List<Item> after = new ArrayList<Item>();

  /**
   * Whether this is only a \stemUp or the like, without braces, which needs a voice that is there
   */
  static boolean isAlone(LunaParser.VoicePartContext part) {
    return Tree.has(part.event()) && Tree.has(part.event().direction());
  }

  /** Whether this is a \clef or the like for the whole staff, which needs no braces either */
  static boolean isForAll(LunaParser.EventContext event) {
    return Tree.has(event.clef())
        || Tree.has(event.keySignature())
        || Tree.has(event.timeSignature())
        || Tree.has(event.tempo())
        || Tree.has(event.pickup())
        || Tree.has(event.timeStyle());
  }

  /**
   * Takes out those before the first skip of these parts, and each part that is empty then
   *
   * @param notes where the notes are written; empty when there are none
   */
  void take(
      List<List<Item>> settings, List<ParserRuleContext> parts, List<ParserRuleContext> notes) {
    for (int i = settings.size() - 1; i >= 0; i--) {
      List<Item> found = new ArrayList<Item>();
      for (Item item : settings.get(i)) {
        if (item.ticks() > 0) {
          break;
        }
        if (item.direction.isPresent()) {
          found.add(item);
        }
      }
      settings.get(i).removeAll(found);
      boolean isAfter =
          !notes.isEmpty()
              && parts.get(i).start.getTokenIndex() > notes.get(0).start.getTokenIndex();
      (isAfter ? after : before).addAll(0, found);
      if (!found.isEmpty() && settings.get(i).isEmpty()) {
        settings.remove(i);
        parts.remove(i);
      }
    }
  }

  /** Puts those that are written after the notes of a voice in front of its first note */
  void addTo(List<Item> voice) {
    int place = 0;
    while (place < voice.size() && isBeforeNotes(voice.get(place))) {
      place++;
    }
    List<Item> all = new ArrayList<Item>(before);
    all.addAll(after);
    if (!all.isEmpty() && place < voice.size() && voice.get(place).grace.isPresent()) {
      throw CompileError.at(
          all.get(0).direction.get(),
          "these << >> start with small notes, which come before this "
              + all.get(0).direction.get().getText()
              + ": write it before the <<, or with the notes");
    }
    voice.addAll(place, after);
  }

  private static boolean isBeforeNotes(Item item) {
    return item.ticks() == 0 && !item.grace.isPresent() && !item.isVoicesEdge;
  }
}
