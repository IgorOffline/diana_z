package luna;

import java.util.HashMap;
import java.util.Map;
import luna.Marking.SlurPoint;
import luna.Music.Event;
import luna.Music.Note;
import org.antlr.v4.runtime.Token;

/** What is on and off in a voice, by the last \set doubleSlurs = ##t and the like */
final class SwitchGroup {
  /** Whether each slur is drawn twice */
  private static final String DOUBLE_SLURS = "doubleSlurs";

  /** Whether accidentals are over the staff, as those that an editor adds */
  private static final String ACCIDENTALS_OUTSIDE = "suggestAccidentals";

  private final Map<String, VoiceSwitch> switches = new HashMap<String, VoiceSwitch>();

  SwitchGroup() {
    switches.put(DOUBLE_SLURS, new VoiceSwitch());
    switches.put(ACCIDENTALS_OUTSIDE, new VoiceSwitch());
  }

  static boolean isName(String name) {
    return name.equals(DOUBLE_SLURS) || name.equals(ACCIDENTALS_OUTSIDE);
  }

  /** What the \with of a staff says for all of its voices */
  void startWith(LunaParser.FieldContext field) {
    switches.get(field.name.getText()).startWith(field);
  }

  void takeStaff(SwitchGroup other) {
    for (String name : switches.keySet()) {
      switches.get(name).takeStaff(other.switches.get(name));
    }
  }

  void take(SwitchGroup other) {
    for (String name : switches.keySet()) {
      switches.get(name).take(other.switches.get(name));
    }
  }

  void takeOnce(SwitchGroup other) {
    for (String name : switches.keySet()) {
      switches.get(name).takeOnce(other.switches.get(name));
    }
  }

  void endOnce() {
    for (VoiceSwitch each : switches.values()) {
      each.endOnce();
    }
  }

  void checkBeforeGrace() {
    for (VoiceSwitch each : switches.values()) {
      each.checkBeforeGrace();
    }
  }

  void change(Token direction, boolean isInVoices) {
    switches.get(new SwitchDirection(direction).name).change(direction, isInVoices);
  }

  /** Phrasing slurs and those at one note of a chord stay single */
  void addTo(Event event) {
    event.hasAccidentalsOutside = event instanceof Note && switches.get(ACCIDENTALS_OUTSIDE).isOn();
    for (SlurPoint point : event.marks.slurs) {
      if (point.isStart && !point.isPhrase && point.note < 0) {
        event.hasDoubleSlurs |= switches.get(DOUBLE_SLURS).isOn();
      }
    }
  }

  /** For the first of small notes that have a slur to the note after them */
  void addToFirst(Event small) {
    small.hasDoubleSlurs |= switches.get(DOUBLE_SLURS).isOn();
  }
}
