package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import luna.Music.ChangeGroup;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Rest;
import luna.Music.SignSide;
import org.antlr.v4.runtime.Token;

/**
 * Where the stems, slurs, ties and so on of a voice are, by the last \stemUp or the like in it;
 * null for those that go by the music, as before any of these or after a \stemNeutral
 */
final class HandDirection {
  private Token stem;
  private Token slur;
  private Token tie;
  private Token phrase;
  private Token words;
  private Token dynamics;
  private Token tuplet;

  /** The \stemUp and so on, and the \slurUp, since the last note or rest; null without one */
  private Token newStem;

  private Token newSlur;

  /** Whether \autoBeamOff leaves all beams to [ and ], and whether one of those is open */
  private boolean isAutoBeamOff = false;

  private boolean isInBeam = false;

  /** How an \arpeggio is drawn: Wave, ArrowUp, ArrowDown, Bracket or Parenthesis */
  private String arpeggio = "Wave";

  /** Cross, Diamond or Slash, or null for the usual heads; and the \xNotesOn or the like for it */
  private String headShape;

  private Token heads;

  /** Whether \hideNotes leaves out notes and rests, but not what is around them */
  private boolean isHidden = false;

  private final boolean isInVoices;

  HandDirection(boolean isInVoices) {
    this.isInVoices = isInVoices;
  }

  /** For the first of several voices that starts here, when it is the same one as before them */
  HandDirection inVoices() {
    HandDirection inside = new HandDirection(true);
    inside.isAutoBeamOff = isAutoBeamOff;
    inside.arpeggio = arpeggio;
    inside.headShape = headShape;
    inside.heads = heads;
    inside.isHidden = isHidden;
    inside.words = words;
    inside.dynamics = dynamics;
    return inside;
  }

  /** After its \oneVoice, which also ends every \stemUp and so on from before */
  HandDirection afterVoices() {
    HandDirection after = new HandDirection(false);
    after.isAutoBeamOff = isAutoBeamOff;
    after.arpeggio = arpeggio;
    after.headShape = headShape;
    after.heads = heads;
    after.isHidden = isHidden;
    after.words = words;
    after.dynamics = dynamics;
    return after;
  }

  /** \stem for a \stemUp: a later one of the same kind ends it */
  static String kind(Token direction) {
    if (direction.getType() == LunaLexer.ARPEGGIO_SHAPE) {
      return "\\arpeggio";
    }
    if (direction.getType() == LunaLexer.HEAD_SHAPE) {
      return "heads";
    }
    if (direction.getType() == LunaLexer.HIDE) {
      return "\\hideNotes";
    }
    return direction.getText().replaceAll("(Up|Down|Neutral|On|Off)$", "");
  }

  /**
   * @param goesOn whether it only repeats one from before a repeat sign, so it is no new one since
   *     the last note or rest
   */
  void change(Token direction, boolean goesOn) {
    String name = direction.getText();
    if (direction.getType() == LunaLexer.AUTO_BEAM) {
      isAutoBeamOff = name.endsWith("Off");
      return;
    }
    if (direction.getType() == LunaLexer.ARPEGGIO_SHAPE) {
      String shape = name.substring("\\arpeggio".length());
      arpeggio = shape.equals("Normal") ? "Wave" : shape;
      return;
    }
    if (direction.getType() == LunaLexer.HEAD_SHAPE) {
      changeHeads(direction, goesOn);
      return;
    }
    if (direction.getType() == LunaLexer.HIDE) {
      isHidden = name.equals("\\hideNotes");
      return;
    }
    boolean isNeutral = name.endsWith("Neutral");
    if (name.startsWith("\\dynamic")) {
      // The voices have no sides of their own for these
      dynamics = isNeutral ? null : direction;
      return;
    }
    if (isNeutral && isInVoices) {
      String kind = name.substring(0, name.length() - "Neutral".length());
      throw CompileError.at(
          direction,
          "a "
              + name
              + " in one of several voices is not supported yet: write "
              + kind
              + "Up or "
              + kind
              + "Down");
    }
    Token side = isNeutral ? null : direction;
    if (name.startsWith("\\stem")) {
      stem = side;
      newStem = goesOn ? null : direction;
    } else if (name.startsWith("\\slur")) {
      slur = side;
      newSlur = goesOn ? null : side;
    } else if (name.startsWith("\\phrasingSlur")) {
      phrase = side;
    } else if (name.startsWith("\\textSpanner")) {
      words = side;
    } else if (name.startsWith("\\tuplet")) {
      tuplet = side;
    } else {
      tie = side;
    }
  }

  private void changeHeads(Token direction, boolean goesOn) {
    String name = direction.getText();
    if (name.endsWith("Off")) {
      headShape = null;
      heads = null;
      return;
    }
    if (heads != null && !goesOn) {
      String before = heads.getText();
      throw CompileError.at(
          direction,
          "the "
              + before
              + " before this still holds here: write "
              + before.replaceAll("On$", "Off")
              + " first");
    }
    if (name.equals("\\harmonicsOn")) {
      headShape = "Diamond";
    } else if (name.equals("\\improvisationOn")) {
      headShape = "Slash";
    } else {
      headShape = "Cross";
    }
    heads = direction;
  }

  /**
   * Grace notes have directions of their own, except for what is right before them; their stems go
   * up anyway, and their slurs are below
   */
  void checkBefore(GraceMark grace) {
    if (newStem != null && !newStem.getText().endsWith("Up")) {
      throw notBeforeGrace(newStem, "stems");
    }
    boolean hasOwnSlur = grace.grace.isSlurred && grace.slurStart == null;
    if (hasOwnSlur && newSlur != null && isUp(newSlur)) {
      throw notBeforeGrace(newSlur, "slur");
    }
  }

  private static CompileError notBeforeGrace(Token direction, String what) {
    return CompileError.at(
        direction,
        "write this "
            + direction.getText()
            + " after the grace notes: before them it is for their "
            + what
            + " too, which is not supported yet");
  }

  /** What \autoBeamOff, \xNotesOn and \hideNotes do to this note, which is a copy of its own */
  void addLook(Event event) {
    boolean startsBeam = event.marks.startsBeam;
    if (isAutoBeamOff && event instanceof Note) {
      event.isHeldByBeam = isInBeam;
      event.hasOwnFlag = !isInBeam && !startsBeam && LineCheck.isShort(event);
    }
    event.headShape = event instanceof Note ? headShape : null;
    event.isHidden = isHidden && (event instanceof Note || event instanceof Rest);
    isInBeam = (isInBeam || startsBeam) && !event.marks.endsBeam;
  }

  /**
   * The same small notes, with flags of their own after \autoBeamOff, heads and arpeggios as around
   * them, and ties, phrasing slurs and dynamics on the side that \tieUp, \phrasingSlurUp or
   * \dynamicUp says
   */
  Grace withLook(Grace grace) {
    HandDirection own = new HandDirection(isInVoices);
    own.arpeggio = arpeggio;
    own.isAutoBeamOff = isAutoBeamOff;
    own.headShape = headShape;
    own.isHidden = isHidden;
    own.dynamics = dynamics;
    own.phrase = phrase;
    List<Event> notes = new ArrayList<Event>();
    for (Event note : grace.notes) {
      ChangeGroup changes = new ChangeGroup();
      Event copy = note.withChanges(changes);
      own.addLook(copy);
      own.addArpeggio(copy, changes);
      if (tie != null && copy.marks.isTied) {
        changes.sides.add(new SignSide("Tie", isUp(tie)));
      }
      own.addPhraseSide(copy, changes.sides);
      own.addDynamicSides(copy, changes.sides);
      notes.add(copy);
    }
    return new Grace(notes, grace.isSlashed, grace.isSlurred);
  }

  void addTo(Event event, ChangeGroup changes) {
    List<SignSide> sides = changes.sides;
    addArpeggio(event, changes);
    newStem = null;
    newSlur = null;
    // A rest has a place for a stem in a beam, which counts when the beam chooses its side
    boolean isRestInBeam = event instanceof Rest && LineCheck.isShort(event);
    if (stem != null && (event instanceof Note || isRestInBeam)) {
      sides.add(new SignSide("Stem", isUp(stem)));
    }
    // The first note or rest of a tuplet decides for all of it
    if (tuplet != null && event.length.tuplet != null) {
      sides.add(new SignSide("Tuplet", isUp(tuplet)));
    }
    // A ^( or _( has its side already
    if (slur != null && event.marks.startsSlur && !hasSide(event.marks.sides, "Slur")) {
      sides.add(new SignSide("Slur", isUp(slur)));
    }
    addPhraseSide(event, sides);
    boolean hasWords = event.marks.wordsWithLine != null;
    if (words != null && hasWords && !hasSide(event.marks.sides, "WordsLine")) {
      sides.add(new SignSide("WordsLine", isUp(words)));
    }
    addDynamicSides(event, sides);
    // One without a ~ may still be cut into tied pieces, at a barline
    if (tie != null && event instanceof Note) {
      sides.add(new SignSide("Tie", isUp(tie)));
    }
  }

  private void addPhraseSide(Event event, List<SignSide> sides) {
    if (phrase != null && event.marks.startsPhrase && !hasSide(event.marks.sides, "Phrase")) {
      sides.add(new SignSide("Phrase", isUp(phrase)));
    }
  }

  private void addArpeggio(Event event, ChangeGroup changes) {
    if (event.marks.hasArpeggio) {
      changes.arpeggio = arpeggio;
    }
  }

  private void addDynamicSides(Event event, List<SignSide> sides) {
    boolean hasDynamic = event.marks.dynamic != null;
    if (dynamics != null && hasDynamic && !hasSide(event.marks.sides, "Dynamic")) {
      sides.add(new SignSide("Dynamic", isUp(dynamics)));
    }
    boolean hasHairpin = event.marks.hairpin != null || event.marks.hairpinWord != null;
    if (dynamics != null && hasHairpin && !hasSide(event.marks.sides, "Hairpin")) {
      sides.add(new SignSide("Hairpin", isUp(dynamics)));
    }
  }

  private static boolean isUp(Token direction) {
    return direction.getText().endsWith("Up");
  }

  private static boolean hasSide(List<SignSide> sides, String sign) {
    for (SignSide side : sides) {
      if (side.sign.equals(sign)) {
        return true;
      }
    }
    return false;
  }
}
