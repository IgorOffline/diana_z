package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * How a part of \new Staff << { c''4 } { e'4 } >> starts that is not the first one: with a note or
 * rest it is a voice of its own, but with a \stemUp or the like it goes on in the voice that is
 * there, which is refused
 */
final class PartStart {

  private PartStart() {}

  static void checkIsNew(ParserRuleContext part, List<Item> items) {
    if (part instanceof LunaParser.VoiceContext) {
      LunaParser.VoiceContext voice = (LunaParser.VoiceContext) part;
      if (!Tree.has(voice.NEW()) && !Tree.has(voice.name)) {
        throw needsVoice(part);
      }
      return;
    }
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (isForVoice(item)) {
        throw needsVoice(part);
      }
      if (item.event.isPresent()) {
        // An \after or \afterGrace is in front of its note
        boolean hasLater = !item.marks.laters.isEmpty();
        boolean hasGrace = i + 1 < items.size() && items.get(i + 1).afterGrace.isPresent();
        if (hasLater || hasGrace) {
          throw needsVoice(part);
        }
        return;
      }
      if (item.grace.isPresent() || item.key.isPresent()) {
        return;
      }
    }
  }

  private static boolean isForVoice(Item item) {
    if (item.voiceNumber.isPresent()) {
      return true;
    }
    if (item.beamChange.isPresent()) {
      return BeamReader.isForVoice(item.beamChange.get());
    }
    if (!item.direction.isPresent()) {
      return false;
    }
    Token direction = item.direction.get();
    boolean isForStaff = direction.getText().matches("\\\\(un)?set\\s+Staff\\s*\\.[\\s\\S]*");
    return !isForStaff && !SignLook.isForStaff(direction);
  }

  private static CompileError needsVoice(ParserRuleContext part) {
    return CompileError.at(
        part,
        "this starts with something for the voice that is there already, and not with a note, so it"
            + " would go on in that voice: write a \\new Voice here, as in \\new Staff <<"
            + " { \\voiceOne c''4 } \\new Voice { \\voiceTwo e'4 } >>");
  }
}
