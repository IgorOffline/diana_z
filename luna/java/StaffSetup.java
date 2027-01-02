package luna;

import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/** What the settings of one staff say; empty for what they do not say */
final class StaffSetup {
  Optional<LunaParser.ClefContext> clef = Optional.empty();
  Optional<KeyMark> key = Optional.empty();
  Optional<LunaParser.TimeSignatureContext> time = Optional.empty();
  Optional<LunaParser.PickupContext> pickup = Optional.empty();

  int index = 0;

  /** How many steps smaller its notes and lines are, see StaffSize.java: -4, or 0 as usual */
  int size = 0;

  /** Whether it is a \new DrumStaff or \drums, which has only drums and the clef for them */
  boolean isForDrums = false;

  /** Whether it is a \new RhythmicStaff, which shows no pitches */
  boolean isRhythmic = false;

  /** What its \with says about the places of fingers and strings */
  FingerDirection fingers = new FingerDirection();

  /** What its \with says about slurs that are drawn twice */
  SwitchGroup switches = new SwitchGroup();

  /** What an \override in its \with says for all of its voices */
  SignLook looks = new SignLook();

  /** Whether it has the \consists that can join arpeggios, and whether it joins them at first */
  boolean canJoinArpeggios = false;

  boolean joinsArpeggios = false;

  /** Its strings, for a \new TabStaff; empty for all others */
  Optional<Tuning> tuning = Optional.empty();

  /** The minimumFret and the restrainOpenStrings that it starts with */
  int lowestFret = 0;

  boolean hasNoOpenStrings = false;

  /** Whether it has a \tabFullNotation, and so shows how long its notes are */
  boolean isFullTab = false;

  /** Whether it is a \new Dynamics, which has only skips with signs */
  boolean isDynamics = false;

  boolean isInPiano = false;

  /** The accidental style of that piano, as in PianoStaff << \accidentalStyle piano ... >> */
  Optional<String> pianoStyle = Optional.empty();

  boolean isInOnlyPiano = false;

  /** The places of all staves that have a name; none in a music block */
  Map<String, Integer> places = new HashMap<String, Integer>();

  /** The names of those that no voice of another staff can go to: they show no pitches */
  Set<String> stavesWithoutPitches = new HashSet<String>();
}
