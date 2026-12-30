package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.TreeSet;
import luna.Music.Event;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * Checks the other marks that go on over several notes, for LineCheck: lines such as trills and
 * text spanners, beams, hairpins, pedals and melismas
 */
final class SpanCheck {

  private SpanCheck() {}

  /** Every \( needs a \) on a later note of the same voice, before the next \(, and so on */
  static void checkLines(List<Item> items) {
    for (int label : LineCheck.slurLabels(items, true)) {
      checkLine(items, Line.PHRASE, label);
    }
    checkLine(items, Line.TRILL, -1);
    checkLine(items, Line.WORDS, -1);
  }

  /**
   * @param label of the phrasing slurs to check; below 0 for those without one, and other lines
   */
  private static void checkLine(List<Item> items, Line line, int label) {
    String startText = SlurToken.withLabel(line.start(), label);
    String endText = SlurToken.withLabel(line.end(), label);
    String example = ", like d4" + SlurToken.withLabel(exampleStart(line), label) + " e" + endText;
    Token open = null;
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : LineCheck.withSmallNotes(items)) {
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw LineCheck.acrossVoicesEdge(open);
        }
      }
      // Whichever is written first: a note ends the one before it, and then starts its own
      Token end = lineToken(item.marks, line, label, false);
      if (end != null) {
        if (open == null) {
          throw CompileError.at(
              end,
              "this " + endText + " ends nothing: an earlier note needs a " + startText + example);
        }
        if (isInVoices != isOpenInVoices) {
          throw LineCheck.acrossVoicesEdge(end);
        }
        open = null;
      }
      Token start = lineToken(item.marks, line, label, true);
      if (start != null) {
        if (open != null) {
          String hint = "";
          if (line == Line.PHRASE) {
            hint = MarkReader.labelHint(item.marks.slur(true, true, label));
          }
          throw CompileError.at(
              start,
              "this "
                  + startText
                  + " is inside the one from line "
                  + open.getLine()
                  + ": that one must end with a "
                  + endText
                  + " first"
                  + hint);
        }
        open = start;
        isOpenInVoices = isInVoices;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open, "this " + startText + " never ends: a later note needs a " + endText + example);
    }
  }

  private static Token lineToken(MarkTokenGroup marks, Line line, int label, boolean isStart) {
    if (line == Line.PHRASE) {
      SlurToken slur = marks.slur(isStart, true, label);
      return slur == null ? null : slur.token;
    }
    LineTokenPair tokens = marks.of(line);
    return isStart ? tokens.start : tokens.end;
  }

  private static String exampleStart(Line line) {
    return line == Line.WORDS ? MarkReader.WORDS_LINE_EXAMPLE : line.start();
  }

  private static Token firstOf(Token... tokens) {
    for (Token token : tokens) {
      if (token != null) {
        return token;
      }
    }
    return null;
  }

  static CompileError slurInside(SlurToken start, SlurToken open) {
    int label = start.point.label;
    return CompileError.at(
        start.token,
        "this "
            + start.text()
            + " starts a slur inside the one from line "
            + open.token.getLine()
            + ": that one must end with a "
            + SlurToken.withLabel(")", label)
            + " first"
            + MarkReader.labelHint(start));
  }

  /**
   * Every [ needs a ] on a later note of the same bar, before the next [, and what is between them
   * must be short enough for a beam
   *
   * @param bars null for grace notes, which are in no bar
   * @param from where the first of the items starts
   */
  static void checkBeams(List<Item> items, BarCounter bars, int from) {
    Token open = null;
    int start = from;
    int position = from;
    for (Item item : items) {
      if (open != null && (item.isOuterEdge() || item.isSameVoice && !item.isCut)) {
        throw CompileError.at(open, "a beam cannot go into or out of the voices of a << >>");
      }
      if (open != null && item.lineBreak != null) {
        throw CompileError.at(
            item.lineBreak, "a " + item.lineBreak.getText() + " cannot be under a beam");
      }
      Token end = item.marks.beamEnd;
      Token next = item.marks.beamStart;
      if (end != null && open == null) {
        throw CompileError.at(end, "this ] ends no beam: an earlier note needs a [, like d8[ e]");
      }
      if (next != null && open != null) {
        throw CompileError.at(
            next,
            "this [ starts a beam inside the one from line "
                + open.getLine()
                + ": that one must end with a ] on an earlier note");
      }
      if (next != null) {
        open = next;
        start = position;
      }
      if (open != null && item.event != null && !isShort(item.event)) {
        throw CompileError.at(
            open,
            "a beam joins only eighths and shorter notes: something under this one is longer");
      }
      if (open != null && item.marks.noBeam != null) {
        throw CompileError.at(item.marks.noBeam, "a note under a beam cannot have a \\noBeam");
      }
      position += item.ticks();
      if (end != null) {
        int last = position - 1;
        if (bars != null && !bars.isSameBar(start, last)) {
          throw CompileError.at(
              open,
              "this beam crosses a barline: it must stay within one " + bars.time(start) + " bar");
        }
        open = null;
      }
    }
    if (open != null) {
      throw CompileError.at(open, "this beam never ends: a later note needs a ], like d8[ e]");
    }
  }

  /** Whether it has a flag or a beam, or as a rest a hook; a \repeat tremolo has its own beams */
  static boolean isShort(Event event) {
    boolean isTremolo = event.marks.tremoloPlace != null;
    return !isTremolo && Music.TICKS.get(event.length.duration) < SymbolReader.TICKS_PER_QUARTER;
  }

  /**
   * Every \< or \>, or \cresc and so on, needs an end on a later note: a \!, a dynamic, or the next
   * one of them; one that goes on over several voices is the only one that the first of them can
   * have
   */
  static void checkHairpins(List<Item> items) {
    checkHairpinsInOrder(withLaterMarks(LineCheck.withSmallNotes(items)));
  }

  /** Each item, and after it one for each \after that it has */
  private static List<Item> withLaterMarks(List<Item> items) {
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      all.add(item);
      for (MarkTokenGroup later : item.marks.laters) {
        all.add(Item.event(item.event, later));
      }
    }
    return all;
  }

  private static void checkHairpinsInOrder(List<Item> items) {
    Token open = null;
    boolean isInVoices = false;
    boolean isOpenInVoices = false;
    for (Item item : items) {
      MarkTokenGroup marks = item.marks;
      if (item.isOuterEdge()) {
        isInVoices = !item.otherVoices.isEmpty();
        if (open != null && isOpenInVoices) {
          throw LineCheck.acrossVoicesEdge(open);
        }
      }
      Token inside = firstOf(marks.hairpinEnd, marks.dynamic, marks.hairpin);
      if (open != null && isInVoices && !isOpenInVoices && inside != null) {
        throw CompileError.at(
            inside,
            "this "
                + inside.getText()
                + " is under the "
                + open.getText()
                + " that starts before the voices, on line "
                + open.getLine()
                + ": end that one before them");
      }
      if (marks.hairpinEnd != null && open == null) {
        throw CompileError.at(
            marks.hairpinEnd,
            "this "
                + marks.hairpinEnd.getText()
                + " ends no hairpin: an earlier note or rest needs a \\< or \\>, like d4\\<"
                + " e\\!");
      }
      if (marks.hairpinEnd != null || marks.dynamic != null) {
        open = null;
      }
      if (marks.hairpin != null) {
        open = marks.hairpin;
        isOpenInVoices = isInVoices;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open,
          "this "
              + open.getText()
              + " never ends: a later note or rest needs a \\! or a dynamic, like d4\\< e\\f");
    }
  }

  /**
   * Every {@code up} needs a {@code down} before it, in any voice, as a staff has only one of each
   * pedal; without an {@code up} after it, the pedal stays down
   */
  static void checkPedals(List<Item> items, String down, String up) {
    TreeMap<Integer, Token> lifted = new TreeMap<Integer, Token>();
    TreeSet<Integer> pressed = new TreeSet<Integer>();
    int position = 0;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addPedals(voice, position, down, up, lifted, pressed);
      }
      position += item.ticks();
    }
    addPedals(items, 0, down, up, lifted, pressed);
    int last = 0;
    for (Map.Entry<Integer, Token> lift : lifted.entrySet()) {
      if (pressed.subSet(last, lift.getKey()).isEmpty()) {
        throw CompileError.at(
            lift.getValue(),
            "this pedal is not down here: an earlier note or rest needs a "
                + down
                + ", like d4"
                + down
                + " e"
                + up);
      }
      // One that goes up and down at once is down again
      last = lift.getKey();
    }
  }

  /** Every \melisma needs a \melismaEnd on a later note of the same voice, before the next one */
  static void checkMelismas(List<Item> items) {
    Token open = null;
    for (Item item : items) {
      Token start = item.marks.melismaStart;
      Token end = item.marks.melismaEnd;
      if (start != null && end != null) {
        throw CompileError.at(
            end,
            "a note has a \\melisma or a \\melismaEnd, not both: one syllable is sung to all"
                + " notes from the first to the last one"
                + LineCheck.MELISMA);
      }
      if (end != null && open == null) {
        throw CompileError.at(
            end,
            "this \\melismaEnd ends nothing: an earlier note needs a \\melisma"
                + LineCheck.MELISMA);
      }
      if (start != null && open != null) {
        throw CompileError.at(
            start,
            "a \\melisma from line "
                + open.getLine()
                + " is still open here: end it first with a \\melismaEnd"
                + LineCheck.MELISMA);
      }
      if (start != null) {
        open = start;
      } else if (end != null) {
        open = null;
      }
    }
    if (open != null) {
      throw CompileError.at(
          open, "this \\melisma never ends: a later note needs a \\melismaEnd" + LineCheck.MELISMA);
    }
  }

  private static void addPedals(
      List<Item> items,
      int position,
      String down,
      String up,
      Map<Integer, Token> lifted,
      TreeSet<Integer> pressed) {
    for (Item item : items) {
      Token lift = withText(item.marks.pedalsUp, up);
      if (lift != null) {
        lifted.put(position, lift);
      }
      if (withText(item.marks.pedalsDown, down) != null) {
        pressed.add(position);
      }
      position += item.ticks();
    }
  }

  private static Token withText(List<Token> tokens, String text) {
    for (Token token : tokens) {
      if (token.getText().equals(text)) {
        return token;
      }
    }
    return null;
  }

  static boolean haveOneTogether(List<Pitch> some, List<Pitch> others) {
    for (Pitch pitch : some) {
      if (isIn(others, pitch)) {
        return true;
      }
    }
    return false;
  }

  static boolean isIn(List<Pitch> pitches, Pitch wanted) {
    for (Pitch pitch : pitches) {
      if (pitch.isSame(wanted)) {
        return true;
      }
    }
    return false;
  }

  /** D3 for a note, <C3 E3> for a chord, and sn for a drum */
  static String show(List<Pitch> pitches) {
    if (pitches.size() == 1) {
      return pitches.get(0).toString();
    }
    List<String> all = new ArrayList<String>();
    for (Pitch pitch : pitches) {
      all.add(pitch.toString());
    }
    return "<" + String.join(" ", all) + ">";
  }
}
