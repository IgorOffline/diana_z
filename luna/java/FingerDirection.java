package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import luna.Marking.MarkGroup;
import luna.Marking.NoteFinger;
import luna.Marking.NotePluck;
import luna.Marking.NoteString;
import luna.Marking.SignSide;
import luna.Music.Event;
import luna.Music.Note;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * Where the fingers, the numbers of strings and the letters of plucking fingers of a voice are, by
 * the last \set fingeringOrientations = #'(left) or the like. Without one they are where they
 * always are
 */
final class FingerDirection {
  private static final String FINGERS = "fingeringOrientations";
  private static final String STRINGS = "stringNumberOrientations";
  private static final String PLUCKS = "strokeFingerOrientations";
  private static final List<String> NAMES = Arrays.asList(FINGERS, STRINGS, PLUCKS);

  private static final List<String> WORDS = Arrays.asList("left", "right", "up", "down");

  /** A \once, a \set or its end, whose it is, its name, and the words if any */
  private static final Pattern PARTS =
      Pattern.compile(
          "(\\\\once\\s+)?\\\\(set|unset)\\s+(?:([a-zA-Z]+)\\s*\\.\\s*)?([a-zA-Z]+)"
              + "(?:\\s*=\\s*#?(#'\\([^)]*\\)))?");

  /** The words of each of the names that is set, for the voice and for all voices of the staff */
  private final Map<String, List<String>> ofVoice = new TreeMap<String, List<String>>();

  private final Map<String, List<String>> ofStaff = new TreeMap<String, List<String>>();

  private final Map<String, List<String>> once = new TreeMap<String, List<String>>();

  private Optional<Token> lastOnce = Optional.empty();

  /** Whether a \with can have it, as in \with { fingeringOrientations = #'(left) } */
  static boolean isName(String name) {
    return NAMES.contains(name);
  }

  void startWith(LunaParser.FieldContext field, String code) {
    ofStaff.put(field.name.getText(), words(field.start, code));
  }

  void takeStaff(FingerDirection other) {
    ofStaff.putAll(other.ofStaff);
  }

  void take(FingerDirection other) {
    takeStaff(other);
    ofVoice.putAll(other.ofVoice);
  }

  void takeOnce(FingerDirection other) {
    once.putAll(other.once);
    lastOnce = other.lastOnce;
  }

  void endOnce() {
    once.clear();
    lastOnce = Optional.empty();
  }

  void checkBeforeGrace() {
    if (lastOnce.isPresent()) {
      throw DirectionRule.onceBeforeGrace(lastOnce.get());
    }
  }

  void change(Token direction, boolean isInVoices) {
    Matcher parts = PARTS.matcher(direction.getText());
    parts.matches();
    boolean isOnce = Optional.ofNullable(parts.group(1)).isPresent();
    String owner = Optional.ofNullable(parts.group(3)).orElse("Voice");
    String name = parts.group(4);
    boolean isForStaff = owner.equals("Staff");
    if (!isForStaff && !owner.equals("Voice")) {
      throw CompileError.at(
          direction,
          "this is only supported for a voice or a staff: write \\" + parts.group(2) + " " + name);
    }
    if (isForStaff && isOnce) {
      throw CompileError.at(
          direction, "a \\once is only supported for a voice: write \\once \\set " + name);
    }
    if (isForStaff && isInVoices) {
      throw CompileError.at(
          direction,
          "this is for all voices of the staff: write it before they start, or \\set "
              + name
              + " in each of them");
    }
    Map<String, List<String>> all = isOnce ? once : isForStaff ? ofStaff : ofVoice;
    if (parts.group(2).equals("unset")) {
      all.remove(name);
      return;
    }
    all.put(name, words(direction, parts.group(5)));
    if (isOnce) {
      lastOnce = Optional.of(direction);
    }
  }

  /** #'(down left) -> down, left */
  private static List<String> words(Token token, String code) {
    List<String> words = new ArrayList<String>();
    boolean isList = code.startsWith("#'(") && code.endsWith(")");
    String inside = isList ? code.substring("#'(".length(), code.length() - 1).trim() : "?";
    if (inside.isEmpty()) {
      return words;
    }
    for (String word : inside.split("\\s+")) {
      if (!WORDS.contains(word)) {
        throw CompileError.at(
            token,
            "the places of fingers and strings are left, right, up and down, between parentheses,"
                + " as in "
                + FINGERS
                + " = #'(left) or #'(up down)");
      }
      words.add(word);
    }
    return words;
  }

  /** The words that hold for the next note; empty when nothing says any */
  private Optional<List<String>> of(String name) {
    Optional<List<String>> now = Optional.ofNullable(once.get(name));
    if (now.isPresent()) {
      return now;
    }
    Optional<List<String>> here = Optional.ofNullable(ofVoice.get(name));
    return here.isPresent() ? here : Optional.ofNullable(ofStaff.get(name));
  }

  /** Gives the signs of the notes of a chord their places */
  void addTo(Event event) {
    if (!(event instanceof Note)) {
      return;
    }
    MarkGroup marks = event.marks;
    List<Integer> fingers = new ArrayList<Integer>();
    for (NoteFinger one : marks.noteFingers) {
      fingers.add(one.note);
    }
    List<Integer> strings = new ArrayList<Integer>();
    for (NoteString one : marks.noteStrings) {
      strings.add(one.note);
    }
    List<Integer> plucks = new ArrayList<Integer>();
    for (NotePluck one : marks.notePlucks) {
      plucks.add(one.note);
    }
    addTo((Note) event, fingers, "NoteFinger", of(FINGERS));
    addTo((Note) event, strings, "NoteString", of(STRINGS));
    addTo((Note) event, plucks, "NotePluck", of(PLUCKS));
  }

  /**
   * One kind of sign, which each of these notes has. Those with a ^ or _ stay there. With left or
   * right among the words, up and down have only one sign each, and none where a ^ or _ has one;
   * the others are beside their heads. Without, the lower half of them is under the chord
   */
  private static void addTo(
      Note event, List<Integer> notes, String kind, Optional<List<String>> given) {
    if (!given.isPresent()) {
      return;
    }
    List<String> words = given.get();
    boolean isBeside = words.contains("left") || words.contains("right");
    boolean canBeUp = words.contains("up");
    boolean canBeDown = words.contains("down") || !isBeside && !canBeUp;
    // From the lowest note up
    List<Integer> free = new ArrayList<Integer>();
    for (int note : notes) {
      Optional<Boolean> side = side(event.marks.sides, sign(kind, note));
      if (side.isPresent()) {
        canBeUp &= !isBeside || !side.get();
        canBeDown &= !isBeside || side.get();
      } else {
        free.add(placeOf(event.pitches, free, note), note);
      }
    }
    if (!isBeside) {
      int below = canBeUp && canBeDown ? free.size() / 2 : canBeDown ? free.size() : 0;
      for (int i = 0; i < free.size(); i++) {
        event.fingerSides.add(new SignSide(sign(kind, free.get(i)), i >= below));
      }
      return;
    }
    if (canBeUp && !free.isEmpty()) {
      event.fingerSides.add(new SignSide(sign(kind, free.remove(free.size() - 1)), true));
    }
    if (canBeDown && !free.isEmpty()) {
      event.fingerSides.add(new SignSide(sign(kind, free.remove(0)), false));
    }
    for (int note : free) {
      event.headSides.put(sign(kind, note), words.contains("right") ? "Right" : "Left");
    }
  }

  private static String sign(String kind, int note) {
    return kind + "(" + note + ")";
  }

  private static Optional<Boolean> side(List<SignSide> sides, String sign) {
    for (SignSide side : sides) {
      if (side.sign.equals(sign)) {
        return Optional.of(side.isAbove);
      }
    }
    return Optional.empty();
  }

  /** Where this note comes among the others, which are sorted from the lowest up */
  private static int placeOf(List<Pitch> pitches, List<Integer> sorted, int note) {
    int place = 0;
    while (place < sorted.size()
        && pitches.get(sorted.get(place)).steps() <= pitches.get(note).steps()) {
      place++;
    }
    return place;
  }
}
