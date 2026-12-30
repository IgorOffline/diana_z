package luna;

import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;

/** What the settings of one staff say; null for what they do not say */
final class StaffSetup {
  LunaParser.ClefContext clef;
  KeyMark key;
  LunaParser.TimeSignatureContext time;
  LunaParser.PickupContext pickup;

  int index = 0;

  /** Whether it is a \new DrumStaff or \drums, which has only drums and the clef for them */
  boolean isForDrums = false;

  /** Whether it is a \new RhythmicStaff, which shows no pitches */
  boolean isRhythmic = false;

  /** Whether it is a \new Dynamics, which has only skips with signs */
  boolean isDynamics = false;

  boolean isInPiano = false;

  /** The places of all staves that have a name; none in a music block */
  Map<String, Integer> places = new HashMap<String, Integer>();

  /** The names of those that no voice of another staff can go to: they show no pitches */
  Set<String> stavesWithoutPitches = new HashSet<String>();
}
