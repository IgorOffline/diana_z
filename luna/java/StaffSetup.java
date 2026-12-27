package luna;

import java.util.HashMap;
import java.util.Map;

/** What the settings of one staff say; null for what they do not say */
final class StaffSetup {
  LunaParser.ClefContext clef;
  KeyMark key;
  LunaParser.TimeSignatureContext time;
  LunaParser.PickupContext pickup;

  /** Its place in the score, from 0 */
  int index = 0;

  /** The places of all staves that have a name; none in a music block */
  Map<String, Integer> places = new HashMap<String, Integer>();
}
