package luna;

import compiler.Tree;
import java.util.Collections;
import java.util.List;
import org.antlr.v4.runtime.ParserRuleContext;

/** Which of two clefs at the same time counts: in << { \clef treble c'1 } \clef bass >> the last */
final class LaterClef {
  private LaterClef() {}

  /**
   * Takes the clefs out of the voices that a clef written after them is there instead of
   *
   * @param written where the voices are written, in the same order
   * @param settings the parts without notes, each with only settings and skips
   * @param parts where these are written, in the same order
   */
  static void apply(
      List<List<Item>> voices,
      List<ParserRuleContext> written,
      List<List<Item>> settings,
      List<ParserRuleContext> parts) {
    for (int i = 0; i < settings.size(); i++) {
      int position = 0;
      for (Item item : settings.get(i)) {
        position += item.ticks();
        if (!item.clef.isPresent()) {
          continue;
        }
        for (int j = 0; j < voices.size(); j++) {
          if (isAfter(parts.get(i), written.get(j))) {
            removeAt(position, voices.get(j));
          }
        }
      }
    }
  }

  /** The same for what is for the whole staff, when it is after these voices and is a clef */
  static void apply(
      List<List<Item>> voices,
      List<ParserRuleContext> written,
      LunaParser.StaffStartContext start) {
    if (Tree.has(start.setting()) && Tree.has(start.setting().clef())) {
      List<Item> clef = Collections.singletonList(Item.clef(start.setting().clef()));
      apply(
          voices,
          written,
          Collections.singletonList(clef),
          Collections.<ParserRuleContext>singletonList(start));
    }
  }

  private static boolean isAfter(ParserRuleContext part, ParserRuleContext notes) {
    return part.start.getTokenIndex() > notes.start.getTokenIndex();
  }

  private static void removeAt(int position, List<Item> voice) {
    int ticks = 0;
    for (int i = 0; i < voice.size() && ticks <= position; i++) {
      if (ticks == position && voice.get(i).clef.isPresent()) {
        voice.remove(i);
        i--;
        continue;
      }
      ticks += voice.get(i).ticks();
    }
  }
}
