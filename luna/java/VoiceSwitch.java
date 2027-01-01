package luna;

import compiler.CompileError;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/** Whether something is on in a voice, by the last \set doubleSlurs = ##t or the like */
final class VoiceSwitch {
  /** Empty for what nothing says; the voice goes before all voices of its staff */
  private Optional<Boolean> ofVoice = Optional.empty();

  private Optional<Boolean> ofStaff = Optional.empty();

  private Optional<SwitchDirection> once = Optional.empty();

  void startWith(LunaParser.FieldContext field) {
    ofStaff = Optional.of(SwitchDirection.ofWith(field));
  }

  void takeStaff(VoiceSwitch other) {
    ofStaff = other.ofStaff;
  }

  void take(VoiceSwitch other) {
    takeStaff(other);
    ofVoice = other.ofVoice;
  }

  void takeOnce(VoiceSwitch other) {
    once = other.once;
  }

  void endOnce() {
    once = Optional.empty();
  }

  void checkBeforeGrace() {
    if (once.isPresent()) {
      throw DirectionRule.onceBeforeGrace(once.get().token);
    }
  }

  void change(Token direction, boolean isInVoices) {
    SwitchDirection parts = new SwitchDirection(direction);
    if (!parts.isForStaff() && !parts.owner.equals("Voice")) {
      throw CompileError.at(
          direction, "this is only supported for a voice or a staff: write " + parts.with(""));
    }
    if (parts.isForStaff() && parts.isOnce) {
      throw CompileError.at(
          direction, "a \\once is only supported for a voice: write " + parts.with(""));
    }
    if (parts.isForStaff() && isInVoices) {
      throw CompileError.at(
          direction,
          "this is for all voices of the staff: write it before they start, or "
              + parts.with("")
              + " in each of them");
    }
    if (parts.isOnce) {
      once = Optional.of(parts);
    } else if (parts.isForStaff()) {
      ofStaff = parts.value;
    } else {
      ofVoice = parts.value;
    }
  }

  boolean isOn() {
    if (once.isPresent()) {
      return once.get().value.get();
    }
    return ofVoice.isPresent() ? ofVoice.get() : ofStaff.orElse(false);
  }
}
