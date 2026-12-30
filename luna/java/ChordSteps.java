package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.Token;

/**
 * Finds the steps of a chord such as c:m7.5- or c:9^7
 *
 * <p>The first number stacks thirds up to it, so 9 is 1, 3, 5, 7 and 9. A word such as m changes
 * the steps it finds, and each number after that adds a step, or takes the place of the same one
 */
final class ChordSteps {
  private static final Pattern PART = Pattern.compile("([a-z]+)|(\\d+)([+-]?)");

  private static final String KINDS =
      " is not supported: after the : come m, dim, aug, maj or sus, and steps from 1 to 13 with"
          + " dots between them, each with a + or - when it is raised or lowered, as in c:m7.5-";

  private ChordSteps() {}

  /**
   * From the lowest to the highest, with step 1 for the root
   *
   * @param kind the : and what is after it, or null for a major chord
   * @param removed the ^ and the steps to take out, or null
   */
  static List<ChordStep> of(Token kind, Token removed) {
    List<String> parts = kind == null ? new ArrayList<String>() : parts(kind);
    int next = 0;
    String word = "";
    if (next < parts.size() && isWord(parts.get(next))) {
      word = parts.get(next);
      next++;
    }
    ChordStep top = new ChordStep(5, 0);
    boolean isPower = false;
    Set<Integer> given = new HashSet<Integer>();
    if (next < parts.size() && !isWord(parts.get(next)) && !word.equals("sus")) {
      top = step(parts.get(next), kind);
      // c:5 has no third
      isPower = top.number == 5 && top.change == 0;
      given.add(top.number);
      next++;
    }
    List<ChordStep> steps = stacked(top);
    change(steps, word);
    for (int i = next; i < parts.size(); i++) {
      if (isWord(parts.get(i))) {
        change(steps, parts.get(i));
        continue;
      }
      ChordStep step = step(parts.get(i), kind);
      if (step.number == 1) {
        throw CompileError.at(kind, "every chord has its root, so leave out this 1");
      }
      if (!given.add(step.number)) {
        throw CompileError.at(kind, "the step " + step.number + " is in this chord twice");
      }
      put(steps, step);
    }
    if (removed != null) {
      remove(steps, removed);
    }
    if (word.equals("sus") && !given.contains(2) && !given.contains(4)) {
      put(steps, new ChordStep(4, 0));
    }
    // An 11 that is not written would be too close to a major third
    ChordStep third = ChordStep.find(steps, 3);
    ChordStep eleventh = ChordStep.find(steps, 11);
    boolean areClose =
        third != null && third.change == 0 && eleventh != null && eleventh.change == 0;
    if (areClose && !given.contains(11)) {
      steps.remove(eleventh);
    }
    if (isPower && !given.contains(3) && third != null) {
      steps.remove(third);
    }
    return steps;
  }

  /** :m7.5- -> m, 7 and 5- */
  private static List<String> parts(Token kind) {
    String text = kind.getText().substring(1);
    List<String> parts = new ArrayList<String>();
    Matcher part = PART.matcher(text);
    int at = 0;
    while (at < text.length()) {
      // A dot goes between two numbers, and nowhere else
      boolean isAfterNumber = !parts.isEmpty() && !isWord(parts.get(parts.size() - 1));
      boolean isDot = text.charAt(at) == '.';
      if (isDot) {
        at++;
      }
      boolean isFound = part.find(at) && part.start() == at;
      boolean isNumber = isFound && part.group(1) == null;
      if (!isFound
          || isDot != (isAfterNumber && isNumber)
          || !isNumber && !isKnown(part.group(1))) {
        throw CompileError.at(kind, "chord :" + text + KINDS);
      }
      parts.add(part.group().equals("min") ? "m" : part.group());
      at = part.end();
    }
    return parts;
  }

  private static boolean isWord(String part) {
    return Character.isLetter(part.charAt(0));
  }

  private static boolean isKnown(String word) {
    return word.equals("m")
        || word.equals("min")
        || word.equals("dim")
        || word.equals("aug")
        || word.equals("maj")
        || word.equals("sus");
  }

  /** 5- -> step 5, lowered */
  private static ChordStep step(String part, Token kind) {
    int change = 0;
    String digits = part;
    if (part.endsWith("+") || part.endsWith("-")) {
      change = part.endsWith("+") ? 1 : -1;
      digits = part.substring(0, part.length() - 1);
    }
    int number = digits.length() > 2 ? 0 : Integer.parseInt(digits);
    if (number < 1 || number > ChordStep.MAX || number == 1 && change != 0) {
      throw CompileError.at(kind, "chord " + kind.getText() + KINDS);
    }
    return new ChordStep(number, change);
  }

  /** 1, 3, 5 and so on as long as they are under this step, and then the step */
  private static List<ChordStep> stacked(ChordStep top) {
    List<ChordStep> steps = new ArrayList<ChordStep>();
    for (int number = 1; number < top.number; number += 2) {
      steps.add(new ChordStep(number, 0));
    }
    steps.add(top);
    return steps;
  }

  /** What a word such as m does to the steps that are there */
  private static void change(List<ChordStep> steps, String word) {
    if (word.equals("m")) {
      replace(steps, new ChordStep(3, -1));
    } else if (word.equals("dim")) {
      replace(steps, new ChordStep(3, -1));
      replace(steps, new ChordStep(5, -1));
      replace(steps, new ChordStep(7, -1));
    } else if (word.equals("aug")) {
      replace(steps, new ChordStep(3, 0));
      replace(steps, new ChordStep(5, 1));
    } else if (word.equals("maj")) {
      put(steps, new ChordStep(7, 1));
    } else if (word.equals("sus")) {
      steps.remove(ChordStep.find(steps, 3));
    }
  }

  /** Only when the chord has a step with this number */
  private static void replace(List<ChordStep> steps, ChordStep step) {
    if (ChordStep.find(steps, step.number) != null) {
      put(steps, step);
    }
  }

  /** Adds this step at its place, instead of the one with the same number if there is one */
  private static void put(List<ChordStep> steps, ChordStep step) {
    steps.remove(ChordStep.find(steps, step.number));
    int at = 0;
    while (at < steps.size() && steps.get(at).number < step.number) {
      at++;
    }
    steps.add(at, step);
  }

  /** ^7.9 takes out the steps 7 and 9 */
  private static void remove(List<ChordStep> steps, Token removed) {
    String text = removed.getText().substring(1);
    if (!text.matches("\\d{1,2}(\\.\\d{1,2})*")) {
      throw CompileError.at(
          removed, "after the ^ come the steps to take out of the chord, as in c:9^7 or c:13^9.11");
    }
    for (String digits : text.split("\\.")) {
      int number = Integer.parseInt(digits);
      if (number == 1) {
        throw CompileError.at(
            removed, "a chord is named after its root, so it cannot be taken out");
      }
      ChordStep step = ChordStep.find(steps, number);
      if (step == null) {
        throw CompileError.at(
            removed, "this chord has no step " + number + " that could be taken out");
      }
      steps.remove(step);
    }
  }
}
