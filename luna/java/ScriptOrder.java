package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Marking.MarkGroup;
import luna.Music.Event;
import org.antlr.v4.runtime.Token;

/**
 * Which signs of a note are next to it after an \override Script.script-priority = #-100: its
 * trill, its fermata and its bow stroke, with a dot, a line, a harmonic and a left heel in the
 * order that they are written in. All others are farther away, and its fingers after those
 */
final class ScriptOrder {
  private ScriptOrder() {}

  /** Whether a note with these has a sign that comes nearer to it */
  static boolean canChange(MarkGroup marks) {
    return marks.techniques.contains("Trill") || marks.fermata.isPresent() || marks.bow.isPresent();
  }

  /** Stops at signs that would be in another order than the one that they are drawn in */
  static void check(Event event, MarkTokenGroup tokens) {
    if (!event.hasScriptsFirst) {
      return;
    }
    // From the note outward, as they are drawn
    List<Token> signs = new ArrayList<Token>();
    for (int i = 0; i < tokens.articulations.size(); i++) {
      String name = event.marks.articulations.get(i);
      if (!name.equals("Staccato") && !name.equals("Tenuto")) {
        throw CompileError.at(
            tokens.articulations.get(i),
            "after an \\override Script.script-priority other signs would come between the note and"
                + " this one, which is not supported yet: write \\revert Script.script-priority"
                + " before the note");
      }
      signs.add(tokens.articulations.get(i));
    }
    addTechnique("Harmonic", event, tokens, signs);
    addTechnique("LeftHeel", event, tokens, signs);
    addTechnique("Trill", event, tokens, signs);
    if (tokens.fermata.isPresent()) {
      signs.add(tokens.fermata.get());
    }
    if (tokens.bow.isPresent()) {
      signs.add(tokens.bow.get());
    }
    for (int i = 1; i < signs.size(); i++) {
      if (signs.get(i).getTokenIndex() < signs.get(i - 1).getTokenIndex()) {
        throw CompileError.at(
            signs.get(i - 1),
            "after an \\override Script.script-priority these signs are in the order that they are"
                + " written in, and only the usual one is supported: write "
                + signs.get(i - 1).getText()
                + " before "
                + signs.get(i).getText());
      }
    }
  }

  private static void addTechnique(
      String name, Event event, MarkTokenGroup tokens, List<Token> signs) {
    int place = event.marks.techniques.indexOf(name);
    if (place >= 0 && place < tokens.techniques.size()) {
      signs.add(tokens.techniques.get(place));
    }
  }
}
