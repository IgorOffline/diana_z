package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.List;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * How each part of \new Staff << { \key c \major } { c''4 } { \voiceTwo e'4 } >> starts: with a
 * note or rest it is a voice of its own, but with a \stemUp or the like it goes on in the first
 * voice that is there. A part without notes that starts with a \key or a skip makes an empty voice,
 * so the first one after it that goes on has that voice for itself; in a voice with notes it is
 * refused
 */
final class PartStart {
  private boolean hasVoice = false;
  private boolean isFirstVoiceEmpty = false;

  /** One without notes, which is for all voices of the staff */
  void addSetting(List<Item> items) {
    if (hasVoice || items.isEmpty()) {
      return;
    }
    Item first = items.get(0);
    isFirstVoiceEmpty = first.key.isPresent() || first.event.isPresent();
    hasVoice = isFirstVoiceEmpty || isForVoice(first);
  }

  /** A \key without braces around it */
  void addKey() {
    isFirstVoiceEmpty |= !hasVoice;
    hasVoice = true;
  }

  /** One with notes, after all those before it */
  void add(ParserRuleContext part, List<Item> items) {
    if (goesOn(part, items)) {
      if (hasVoice && !isFirstVoiceEmpty) {
        throw needsVoice(part);
      }
      isFirstVoiceEmpty = false;
    }
    hasVoice = true;
  }

  static void checkIsNew(ParserRuleContext part, List<Item> items) {
    if (goesOn(part, items)) {
      throw needsVoice(part);
    }
  }

  private static boolean goesOn(ParserRuleContext part, List<Item> items) {
    if (part instanceof LunaParser.VoiceContext) {
      LunaParser.VoiceContext voice = (LunaParser.VoiceContext) part;
      return !Tree.has(voice.NEW()) && !Tree.has(voice.name);
    }
    for (int i = 0; i < items.size(); i++) {
      Item item = items.get(i);
      if (isForVoice(item)) {
        return true;
      }
      if (item.event.isPresent()) {
        // An \after or \afterGrace is in front of its note
        boolean hasLater = !item.marks.laters.isEmpty();
        return hasLater || i + 1 < items.size() && items.get(i + 1).afterGrace.isPresent();
      }
      if (item.grace.isPresent() || item.key.isPresent()) {
        return false;
      }
    }
    return false;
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
