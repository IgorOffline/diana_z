package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Music.BarRest;
import luna.Music.BeamRule;
import luna.Music.ChangeGroup;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.MarkGroup;
import luna.Music.Note;
import luna.Music.Rest;
import luna.Music.SignSide;
import luna.Music.SignStyle;
import luna.Music.SlurPoint;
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
  private Token dots;

  /**
   * The \voiceOne or the like that holds outside of several voices, which has all of these on one
   * side where nothing after it says otherwise
   */
  private Token voice;

  /** How far aside the notes stand, by a \shiftOnn or the like; null when their voice says it */
  private Integer shift;

  /** Whether \textLengthOn has what comes after words wait for their end */
  private boolean hasRoomForWords = false;

  /** The \stemUp and so on, and the \slurUp, since the last note or rest; null without one */
  private Token newStem;

  private Token newSlur;

  /** Whether \autoBeamOff leaves all beams to [ and ], and whether one of those is open */
  private boolean isAutoBeamOff = false;

  private boolean isInBeam = false;

  /** What a \set subdivideBeams or the like says for this voice */
  private BeamRule beamRule = new BeamRule();

  /** How an \arpeggio is drawn: Wave, ArrowUp, ArrowDown, Bracket or Parenthesis */
  private String arpeggio = "Wave";

  /** How slurs, phrasing slurs and ties are drawn, such as Dashed; null for solid ones */
  private String slurStyle;

  private String phraseStyle;
  private String tieStyle;

  /** The HairpinWord that is written for each \< and each \>; null for a wedge */
  private String louderWord;

  private String softerWord;

  /** Cross, Diamond or Slash, or null for the usual heads; and the \xNotesOn or the like for it */
  private String headShape;

  private Token heads;

  /** Whether \hideNotes leaves out notes and rests, but not what is around them */
  private boolean isHidden = false;

  /** The \tiny or the like that notes and rests go by; null after a \normalsize, as before any */
  private Token size;

  /** The \omit for each sign that is left out, by the name of that sign */
  private final Map<String, Token> omitted = new TreeMap<String, Token>();

  /** The same for each \hide, which leaves the room of the sign empty */
  private final Map<String, Token> hiddenSigns = new TreeMap<String, Token>();

  /** The same after a \once, only for the next note or rest */
  private Token onceSize;

  private final Map<String, Token> onceOmitted = new TreeMap<String, Token>();
  private final Map<String, Token> onceHidden = new TreeMap<String, Token>();

  /** The last note or rest so far, whose breath mark goes by what is in force after it */
  private Event last;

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
    inside.takeStyles(this);
    inside.last = last;
    inside.onceSize = onceSize;
    inside.onceOmitted.putAll(onceOmitted);
    inside.onceHidden.putAll(onceHidden);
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
    after.takeStyles(this);
    return after;
  }

  private void takeStyles(HandDirection other) {
    slurStyle = other.slurStyle;
    beamRule = other.beamRule;
    phraseStyle = other.phraseStyle;
    tieStyle = other.tieStyle;
    louderWord = other.louderWord;
    softerWord = other.softerWord;
    size = other.size;
    omitted.putAll(other.omitted);
    hiddenSigns.putAll(other.hiddenSigns);
    hasRoomForWords = other.hasRoomForWords;
  }

  static boolean isOnce(Token direction) {
    return direction.getText().startsWith("\\once");
  }

  /** After the note or rest that a \once is for */
  void endOnce() {
    onceSize = null;
    onceOmitted.clear();
    onceHidden.clear();
  }

  /** \tiny for a \once \tiny, and Stem for an \omit Stem */
  private static String lastWord(Token direction) {
    String[] words = direction.getText().split("\\s+");
    return words[words.length - 1];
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
    if (direction.getType() == LunaLexer.SIZE) {
      return "size";
    }
    if (direction.getType() == LunaLexer.OMIT) {
      return (isHide(direction) ? "\\hide " : "\\omit ") + lastWord(direction);
    }
    if (direction.getType() == LunaLexer.CURVE_STYLE) {
      // Not the same as that of a \slurUp, which holds together with a \slurDashed
      return curve(direction) + " style";
    }
    if (direction.getType() == LunaLexer.HAIRPIN_STYLE) {
      return direction.getText().startsWith("\\cresc") ? "\\< style" : "\\> style";
    }
    return direction.getText().replaceAll("(Up|Down|Neutral|On+|Off)$", "");
  }

  /** \slur for a \slurHalfDashed */
  private static String curve(Token style) {
    return style.getText().replaceAll("(Half)?(Solid|Dashed|Dotted)$", "");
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
    if (direction.getType() == LunaLexer.CURVE_STYLE) {
      changeStyle(direction);
      return;
    }
    if (direction.getType() == LunaLexer.HAIRPIN_STYLE) {
      changeHairpins(name);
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
    if (direction.getType() == LunaLexer.SIZE) {
      // After a \once \tiny, a \small at the same note is only for that note too
      if (isOnce(direction) || onceSize != null) {
        onceSize = direction;
      } else {
        size = direction;
      }
      return;
    }
    if (direction.getType() == LunaLexer.OMIT) {
      changeOmitted(direction);
      return;
    }
    if (direction.getType() == LunaLexer.SHIFT) {
      // One n for \shiftOn, two for \shiftOnn
      shift = name.endsWith("Off") ? 0 : name.length() - "\\shiftO".length();
      return;
    }
    if (direction.getType() == LunaLexer.TEXT_LENGTH) {
      hasRoomForWords = name.endsWith("On");
      return;
    }
    if (direction.getType() == LunaLexer.VOICE_NUMBER) {
      endSides();
      voice = direction;
      return;
    }
    if (direction.getType() == LunaLexer.ONE_VOICE) {
      endSides();
      return;
    }
    boolean isNeutral = name.endsWith("Neutral");
    if (name.startsWith("\\dynamic")) {
      // The voices have no sides of their own for these
      dynamics = isNeutral ? null : direction;
      return;
    }
    if (isNeutral && voice != null) {
      throw CompileError.at(
          direction,
          "a "
              + name
              + " after this "
              + voice.getText()
              + " is not supported yet: write a \\oneVoice before it");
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
    } else if (name.startsWith("\\dots")) {
      dots = side;
    } else {
      tie = side;
    }
  }

  /** \set subdivideBeams = ##t, for the voice that it is in */
  void changeBeams(LunaParser.BeamChangeContext ctx) {
    if (isInVoices) {
      throw CompileError.at(
          ctx,
          "a \\set for the beams of one of several voices is not supported yet: write it for all of"
              + " them, as in \\set Staff.subdivideBeams = ##t");
    }
    // The notes before it keep the rule that they have
    beamRule = beamRule.within(new BeamRule());
    BeamReader.change(beamRule, ctx);
  }

  /** A \voiceOne and a \oneVoice end every \stemUp and the like before them */
  private void endSides() {
    voice = null;
    shift = null;
    stem = null;
    slur = null;
    tie = null;
    phrase = null;
    tuplet = null;
    dots = null;
    newStem = null;
    newSlur = null;
  }

  private void changeOmitted(Token direction) {
    String sign = lastWord(direction);
    Map<String, Token> once = isHide(direction) ? onceHidden : onceOmitted;
    Map<String, Token> all = isHide(direction) ? hiddenSigns : omitted;
    if (isOnce(direction)) {
      once.put(sign, direction);
    } else if (name(direction).equals("\\undo")) {
      all.remove(sign);
    } else {
      all.put(sign, direction);
    }
  }

  /** Whether it is a \hide Stem, not an \omit Stem */
  private static boolean isHide(Token direction) {
    return direction.getText().contains("\\hide");
  }

  /** The first word of it, such as \once */
  private static String name(Token direction) {
    return direction.getText().split("\\s+")[0];
  }

  /** -2 for a \tiny: six steps more are twice as large */
  private static int steps(Token size) {
    if (size == null) {
      return 0;
    }
    switch (lastWord(size)) {
      case "\\teeny":
        return -3;
      case "\\tiny":
        return -2;
      case "\\small":
        return -1;
      case "\\large":
        return 1;
      case "\\huge":
        return 2;
      default:
        return 0;
    }
  }

  private void changeStyle(Token direction) {
    String curve = curve(direction);
    String style = direction.getText().substring(curve.length());
    if (style.equals("Solid")) {
      style = null;
    }
    if (curve.equals("\\slur")) {
      slurStyle = style;
    } else if (curve.equals("\\phrasingSlur")) {
      phraseStyle = style;
    } else {
      tieStyle = style;
    }
  }

  private void changeHairpins(String name) {
    switch (name) {
      case "\\crescTextCresc":
        louderWord = "Crescendo";
        break;
      case "\\crescHairpin":
        louderWord = null;
        break;
      case "\\dimTextDecresc":
        softerWord = "Decrescendo";
        break;
      case "\\dimTextDecr":
        softerWord = "ShortDecrescendo";
        break;
      case "\\dimTextDim":
        softerWord = "Diminuendo";
        break;
      default:
        softerWord = null;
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

  /** Grace notes have a size of their own, and all their signs */
  private void checkLook(Grace grace) {
    if (onceSize != null) {
      throw onceBeforeGrace(onceSize);
    }
    for (Token direction : onceOmitted.values()) {
      throw onceBeforeGrace(direction);
    }
    for (Token direction : onceHidden.values()) {
      throw onceBeforeGrace(direction);
    }
    if (steps(size) != 0) {
      throw CompileError.at(
          size,
          "grace notes after this "
              + size.getText()
              + " are not supported yet: write \\normalsize before them");
    }
    checkOmissions(omitted, grace);
    checkOmissions(hiddenSigns, grace);
  }

  /** Stops at an \omit of a sign that one of these small notes has */
  private static void checkOmissions(Map<String, Token> signs, Grace grace) {
    for (Map.Entry<String, Token> one : signs.entrySet()) {
      String sign = one.getKey();
      boolean hasSign = sign.equals("Slur") && grace.isSlurred;
      for (Event note : grace.notes) {
        // One small note alone has a flag
        boolean isBeam = sign.equals("Beam") && grace.notes.size() < 2;
        hasSign |= !isBeam && canHave(note, sign);
      }
      if (hasSign) {
        String name = kind(one.getValue());
        throw CompileError.at(
            one.getValue(),
            "grace notes after this "
                + name
                + " are not supported yet: write \\undo "
                + name
                + " before them");
      }
    }
  }

  private static CompileError onceBeforeGrace(Token direction) {
    return CompileError.at(
        direction,
        "write this "
            + String.join(" ", direction.getText().split("\\s+"))
            + " after the grace notes: before them it is only for the first of these, which is not"
            + " supported yet");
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

  /**
   * What \autoBeamOff, \xNotesOn, \xNote, \hideNotes, \tiny, \omit and \crescTextCresc do to this
   * note, which is a copy of its own
   */
  void addLook(Event event) {
    boolean startsBeam = event.marks.startsBeam;
    if (isAutoBeamOff && event instanceof Note) {
      event.isHeldByBeam = isInBeam;
      event.hasOwnFlag = !isInBeam && !startsBeam && LineCheck.isShort(event);
    }
    boolean hasCross = event.marks.hasCross || !event.marks.crosses.isEmpty();
    if (hasCross && "Slash".equals(headShape)) {
      throw CompileError.at(
          heads, "notes after this cannot have an \\xNote: write \\improvisationOff before them");
    }
    event.headShape = event instanceof Note ? headShape : null;
    if (event.marks.hasCross) {
      event.headShape = "Cross";
    }
    event.beamRule = beamRule;
    event.isHidden = isHidden && (event instanceof Note || event instanceof Rest);
    event.size = steps(onceSize == null ? size : onceSize);
    event.laterSize = steps(size);
    event.louderWord = louderWord;
    event.softerWord = softerWord;
    event.isLaterAbove = dynamics == null ? null : isUp(dynamics);
    addBreathLook(event);
    event.laterOmitted.addAll(omitted.keySet());
    event.laterHidden.addAll(hiddenSigns.keySet());
    addOmissions(event, withOnce(omitted, onceOmitted), event.omissions);
    addOmissions(event, withOnce(hiddenSigns, onceHidden), event.hiddenSigns);
    endOnce();
    isInBeam = (isInBeam || startsBeam) && !event.marks.endsBeam;
  }

  /**
   * Whether the breath mark between the last note and this one is left out; that after this one is,
   * until the next one says otherwise, when it holds from there on
   */
  private void addBreathLook(Event event) {
    String sign = "BreathingSign";
    if (last != null) {
      last.omissions.remove(sign);
      last.hiddenSigns.remove(sign);
      addBreathLook(last, withOnce(omitted, onceOmitted), withOnce(hiddenSigns, onceHidden));
    }
    addBreathLook(
        event,
        new ArrayList<String>(omitted.keySet()),
        new ArrayList<String>(hiddenSigns.keySet()));
    last = event;
  }

  private static void addBreathLook(Event event, List<String> omitted, List<String> hidden) {
    String sign = "BreathingSign";
    if (omitted.contains(sign)) {
      event.omissions.add(sign);
    }
    if (hidden.contains(sign)) {
      event.hiddenSigns.add(sign);
    }
  }

  private static List<String> withOnce(Map<String, Token> always, Map<String, Token> once) {
    Map<String, Token> all = new TreeMap<String, Token>(always);
    all.putAll(once);
    return new ArrayList<String>(all.keySet());
  }

  /** Adds only those of signs that this note or rest could have */
  static void addOmissions(Event event, List<String> all, List<String> signs) {
    for (String sign : all) {
      if (canHave(event, sign)) {
        signs.add(sign);
      }
    }
  }

  private static boolean canHave(Event event, String sign) {
    MarkGroup marks = event.marks;
    switch (sign) {
      case "TupletNumber":
      case "TupletBracket":
        return event.length.tuplet != null;
      case "Dots":
        return event instanceof Note || event instanceof Rest;
      case "Rest":
        return event instanceof Rest;
      case "Beam":
        return LineCheck.isShort(event) || marks.tremoloPlace != null;
      case "Slur":
        return startsSlur(marks, false);
      case "PhrasingSlur":
        return startsSlur(marks, true);
      case "Script":
        // Some drums have signs of their own; those of an R1 are of another kind
        return isDrum(event) || hasScript(event);
      case "Fingering":
        return !marks.fingers.isEmpty() || !marks.noteFingers.isEmpty();
      case "TextScript":
        boolean hasText = !marks.textsOver.isEmpty() || !marks.textsUnder.isEmpty();
        return hasText && !(event instanceof BarRest);
      case "DynamicText":
        return marks.dynamic != null;
      case "Hairpin":
        return marks.hairpin != null;
      case "BreathingSign":
        // It comes after the note, and what is right before the note is not for it
        return false;
      default:
        return event instanceof Note;
    }
  }

  private static boolean isDrum(Event event) {
    return event instanceof Note && ((Note) event).pitches.get(0).drum != null;
  }

  private static boolean startsSlur(MarkGroup marks, boolean isPhrase) {
    for (SlurPoint point : marks.slurs) {
      if (point.isStart && point.isPhrase == isPhrase) {
        return true;
      }
    }
    return false;
  }

  private static boolean hasScript(Event event) {
    MarkGroup marks = event.marks;
    boolean hasSome = !marks.articulations.isEmpty() || !marks.noteArticulations.isEmpty();
    hasSome |= !marks.techniques.isEmpty() || !marks.noteTechniques.isEmpty();
    hasSome |= marks.fermata != null || marks.bow != null;
    return hasSome && !(event instanceof BarRest);
  }

  /**
   * The same small notes, with flags of their own after \autoBeamOff, heads and arpeggios as around
   * them, ties, dots, phrasing slurs and dynamics on the side that \tieUp, \dotsUp, \phrasingSlurUp
   * or \dynamicUp says, dashed curves after a \slurDashed or the like, and cresc. after a
   * \crescTextCresc
   */
  Grace withLook(Grace grace) {
    checkLook(grace);
    HandDirection own = new HandDirection(isInVoices);
    own.arpeggio = arpeggio;
    own.isAutoBeamOff = isAutoBeamOff;
    own.headShape = headShape;
    own.heads = heads;
    own.isHidden = isHidden;
    own.dynamics = dynamics;
    own.louderWord = louderWord;
    own.softerWord = softerWord;
    own.hasRoomForWords = hasRoomForWords;
    own.beamRule = beamRule;
    List<Event> notes = new ArrayList<Event>();
    for (Event note : grace.notes) {
      ChangeGroup changes = new ChangeGroup();
      Event copy = note.withChanges(changes);
      own.addLook(copy);
      own.addArpeggio(copy, changes);
      own.addRoomForWords(copy, changes);
      if (tie != null && copy.marks.hasTie()) {
        changes.sides.add(new SignSide("Tie", isUp(tie)));
      }
      if (dots != null && copy.length.dots > 0) {
        changes.sides.add(new SignSide("Dots", isUp(dots)));
      }
      addSlurSides(copy, changes.sides, true, phrase);
      own.addDynamicSides(copy, changes.sides);
      // The first note also has the style of the slur from all of them to their main note
      if (slurStyle != null && grace.isSlurred && notes.isEmpty()) {
        changes.styles.add(new SignStyle("Slur", slurStyle));
      }
      addStyles(copy, changes.styles, copy.marks.hasTie());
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
    if (voice != null) {
      changes.isUpperVoice = isUpperVoice(voice);
    }
    if (event instanceof Note) {
      changes.shift = shift;
      if (dots != null && event.length.dots > 0) {
        sides.add(new SignSide("Dots", isUp(dots)));
      }
    }
    addRoomForWords(event, changes);
    // The first note or rest of a tuplet decides for all of it
    if (tuplet != null && event.length.tuplet != null) {
      sides.add(new SignSide("Tuplet", isUp(tuplet)));
    }
    addSlurSides(event, sides, false, slur);
    addSlurSides(event, sides, true, phrase);
    boolean hasLine = event.marks.wordsWithLine != null;
    if (words != null && hasLine && !hasSide(event.marks.sides, "WordsLine")) {
      sides.add(new SignSide("WordsLine", isUp(words)));
    }
    addDynamicSides(event, sides);
    // One without a ~ may still be cut into tied pieces, at a barline
    if (tie != null && event instanceof Note) {
      sides.add(new SignSide("Tie", isUp(tie)));
    }
    addStyles(event, changes.styles, event instanceof Note);
  }

  private void addStyles(Event event, List<SignStyle> styles, boolean mayHaveTie) {
    for (SlurPoint point : event.marks.slurs) {
      String style = point.isPhrase ? phraseStyle : slurStyle;
      if (point.isStart && style != null) {
        styles.add(new SignStyle(point.sign(), style));
      }
    }
    if (tieStyle != null && mayHaveTie) {
      styles.add(new SignStyle("Tie", tieStyle));
    }
  }

  /** Those of the slurs, or of the phrasing slurs, that start here without a side of their own */
  private static void addSlurSides(
      Event event, List<SignSide> sides, boolean isPhrase, Token direction) {
    for (SlurPoint point : event.marks.slurs) {
      boolean isFree = point.isStart && point.isPhrase == isPhrase && point.isAbove == null;
      if (direction != null && isFree) {
        sides.add(new SignSide(point.sign(), isUp(direction)));
      }
    }
  }

  private void addArpeggio(Event event, ChangeGroup changes) {
    if (event.marks.hasArpeggio) {
      changes.arpeggio = arpeggio;
    }
  }

  /** Nothing waits for the words of an R */
  private void addRoomForWords(Event event, ChangeGroup changes) {
    boolean hasWords = !event.marks.textsOver.isEmpty() || !event.marks.textsUnder.isEmpty();
    changes.hasRoomForWords = hasRoomForWords && hasWords && !(event instanceof BarRest);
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

  /** Whether it is a \voiceOne or a \voiceThree */
  private static boolean isUpperVoice(Token voice) {
    String name = voice.getText();
    return name.equals("\\voiceOne") || name.equals("\\voiceThree");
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
