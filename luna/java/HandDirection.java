package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Marking.SignSide;
import luna.Marking.SignStyle;
import luna.Marking.SlurPoint;
import luna.Music.BarRest;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Rest;
import luna.Sheet.ChangeGroup;
import luna.Timing.BeamRule;
import org.antlr.v4.runtime.Token;

/**
 * Where the stems, slurs, ties and so on of a voice are, by the last \stemUp or the like in it;
 * empty for those that go by the music, as before any of these or after a \stemNeutral
 */
final class HandDirection {
  private Optional<Token> stem = Optional.empty();

  /** Whether a \stemNeutral has the stems go by the notes again, and not by their voice */
  private boolean hasFreeStem = false;

  private Optional<Token> slur = Optional.empty();
  private Optional<Token> tie = Optional.empty();
  private Optional<Token> phrase = Optional.empty();
  private Optional<Token> words = Optional.empty();
  private Optional<Token> dynamics = Optional.empty();
  private Optional<Token> tuplet = Optional.empty();
  Optional<Token> dots = Optional.empty();

  /**
   * The \voiceOne or the like that holds outside of several voices, which has all of these on one
   * side where nothing after it says otherwise
   */
  private Optional<Token> voice = Optional.empty();

  /** How far aside the notes stand, by a \shiftOnn or the like; empty when their voice says it */
  private Optional<Integer> shift = Optional.empty();

  /** Whether \textLengthOn has what comes after words wait for their end */
  private boolean hasRoomForWords = false;

  /** The \stemUp and so on, and the \slurUp, since the last note or rest; empty without one */
  private Optional<Token> newStem = Optional.empty();

  private Optional<Token> newSlur = Optional.empty();

  private BeamDirection beams = new BeamDirection();

  /** What a \set subdivideBeams or the like says for this voice */
  private BeamRule beamRule = new BeamRule();

  /** How an \arpeggio is drawn: Wave, ArrowUp, ArrowDown, Bracket or Parenthesis */
  private String arpeggio = "Wave";

  /** How slurs, phrasing slurs and ties are drawn, such as Dashed; empty for solid ones */
  private Optional<String> slurStyle = Optional.empty();

  private Optional<String> phraseStyle = Optional.empty();
  private Optional<String> tieStyle = Optional.empty();

  /** The HairpinWord that is written for each \< and each \>; empty for a wedge */
  private Optional<String> louderWord = Optional.empty();

  private Optional<String> softerWord = Optional.empty();

  private final HeadDirection heads = new HeadDirection();

  private final BracketDirection brackets = new BracketDirection();

  private final FingerDirection fingers = new FingerDirection();

  private final SwitchGroup switches = new SwitchGroup();

  /** Whether \hideNotes leaves out notes and rests, but not what is around them */
  private boolean isHidden = false;

  /** The \tiny or the like that notes and rests go by; empty after a \normalsize, as before any */
  private Optional<Token> size = Optional.empty();

  /** The \omit for each sign that is left out, by the name of that sign */
  private final Map<String, Token> omitted = new TreeMap<String, Token>();

  /** The same for each \hide, which leaves the room of the sign empty */
  private final Map<String, Token> hiddenSigns = new TreeMap<String, Token>();

  private Optional<Token> onceSize = Optional.empty();

  private final Map<String, Token> onceOmitted = new TreeMap<String, Token>();
  private final Map<String, Token> onceHidden = new TreeMap<String, Token>();

  private final SignColor colors = new SignColor();
  private final SignLook looks = new SignLook();

  /** The last note or rest so far, whose breath mark goes by what is in force after it */
  private Optional<Event> last = Optional.empty();

  private final boolean isInVoices;

  HandDirection(boolean isInVoices) {
    this.isInVoices = isInVoices;
  }

  /** For the first voice of this staff */
  static HandDirection ofStaff(StaffSetup staff) {
    HandDirection first = new HandDirection(false);
    first.fingers.takeStaff(staff.fingers);
    first.switches.takeStaff(staff.switches);
    first.looks.takeStaff(staff.looks);
    first.heads.isInTab = staff.tuning.isPresent();
    return first;
  }

  /** For a new voice in the staff of this one */
  HandDirection newVoice() {
    HandDirection voice = new HandDirection(true);
    voice.beams = beams.newVoice();
    voice.fingers.takeStaff(fingers);
    voice.looks.takeStaff(looks);
    voice.switches.takeStaff(switches);
    voice.heads.isInTab = heads.isInTab;
    return voice;
  }

  /** For the voices of a \partCombine in the staff of this one */
  HandDirection newPart() {
    HandDirection part = new HandDirection(false);
    part.beams = beams.newVoice();
    part.fingers.takeStaff(fingers);
    part.looks.takeStaff(looks);
    part.switches.takeStaff(switches);
    part.heads.isInTab = heads.isInTab;
    return part;
  }

  /** For the first of several voices that starts here, when it is the same one as before them */
  HandDirection inVoices() {
    HandDirection inside = new HandDirection(true);
    inside.beams = beams.goOn();
    inside.arpeggio = arpeggio;
    inside.heads.take(heads);
    inside.isHidden = isHidden;
    inside.words = words;
    inside.dynamics = dynamics;
    inside.takeStyles(this);
    inside.last = last;
    inside.onceSize = onceSize;
    inside.onceOmitted.putAll(onceOmitted);
    inside.onceHidden.putAll(onceHidden);
    inside.colors.takeOnce(colors);
    inside.looks.takeOnce(looks);
    inside.heads.takeOnce(heads);
    inside.brackets.takeOnce(brackets);
    inside.fingers.takeOnce(fingers);
    inside.switches.takeOnce(switches);
    return inside;
  }

  /** After its \oneVoice, which also ends every \stemUp and so on from before */
  HandDirection afterVoices() {
    HandDirection after = new HandDirection(false);
    after.beams = beams.goOn();
    after.arpeggio = arpeggio;
    after.heads.take(heads);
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
    colors.takeAll(other.colors);
    looks.takeAll(other.looks);
    brackets.take(other.brackets);
    fingers.take(other.fingers);
    switches.take(other.switches);
    hasRoomForWords = other.hasRoomForWords;
  }

  /** After the note or rest that a \once is for */
  void endOnce() {
    onceSize = Optional.empty();
    onceOmitted.clear();
    onceHidden.clear();
    colors.endOnce();
    looks.endOnce();
    heads.endOnce();
    brackets.endOnce();
    fingers.endOnce();
    switches.endOnce();
  }

  /**
   * @param goesOn whether it only repeats one from before a repeat sign, so it is no new one since
   *     the last note or rest
   */
  void change(Token direction, boolean goesOn) {
    String name = direction.getText();
    if (direction.getType() == LunaLexer.AUTO_BEAM) {
      beams.change(direction, last, isInVoices);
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
      heads.change(direction, goesOn);
      return;
    }
    if (direction.getType() == LunaLexer.HEAD_STYLE) {
      heads.changeStyle(direction);
      return;
    }
    if (direction.getType() == LunaLexer.TUPLET_LOOK) {
      brackets.change(direction);
      return;
    }
    if (direction.getType() == LunaLexer.FINGER_PLACE) {
      fingers.change(direction, isInVoices);
      return;
    }
    if (direction.getType() == LunaLexer.VOICE_SWITCH) {
      switches.change(direction, isInVoices);
      return;
    }
    if (direction.getType() == LunaLexer.HIDE) {
      isHidden = name.equals("\\hideNotes");
      return;
    }
    if (direction.getType() == LunaLexer.SIZE) {
      // After a \once \tiny, a \small at the same note is only for that note too
      if (DirectionRule.isOnce(direction) || onceSize.isPresent()) {
        onceSize = Optional.of(direction);
      } else {
        size = Optional.of(direction);
      }
      return;
    }
    if (direction.getType() == LunaLexer.OMIT) {
      changeOmitted(direction);
      return;
    }
    if (direction.getType() == LunaLexer.COLOR) {
      colors.change(direction);
      return;
    }
    if (direction.getType() == LunaLexer.SIGN_LOOK) {
      looks.change(direction, isInVoices);
      return;
    }
    if (direction.getType() == LunaLexer.SHIFT) {
      // One n for \shiftOn, two for \shiftOnn
      shift = Optional.of(name.endsWith("Off") ? 0 : name.length() - "\\shiftO".length());
      return;
    }
    if (direction.getType() == LunaLexer.TEXT_LENGTH) {
      hasRoomForWords = name.endsWith("On");
      return;
    }
    if (direction.getType() == LunaLexer.VOICE_NUMBER) {
      endSides();
      voice = Optional.of(direction);
      return;
    }
    if (direction.getType() == LunaLexer.ONE_VOICE) {
      endSides();
      return;
    }
    boolean isNeutral = name.endsWith("Neutral");
    if (name.startsWith("\\dynamic")) {
      // The voices have no sides of their own for these
      dynamics = isNeutral ? Optional.<Token>empty() : Optional.of(direction);
      return;
    }
    if (name.startsWith("\\stem")) {
      hasFreeStem = isNeutral && (voice.isPresent() || isInVoices);
    } else if (isNeutral && voice.isPresent()) {
      throw CompileError.at(
          direction,
          "a "
              + name
              + " after this "
              + voice.get().getText()
              + " is not supported yet: write a \\oneVoice before it");
    }
    if (isNeutral && isInVoices && !hasFreeStem) {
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
    Optional<Token> side = isNeutral ? Optional.<Token>empty() : Optional.of(direction);
    if (name.startsWith("\\stem")) {
      stem = side;
      newStem = goesOn ? Optional.<Token>empty() : Optional.of(direction);
    } else if (name.startsWith("\\slur")) {
      slur = side;
      newSlur = goesOn ? Optional.<Token>empty() : side;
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
    voice = Optional.empty();
    shift = Optional.empty();
    stem = Optional.empty();
    hasFreeStem = false;
    slur = Optional.empty();
    tie = Optional.empty();
    phrase = Optional.empty();
    tuplet = Optional.empty();
    dots = Optional.empty();
    newStem = Optional.empty();
    newSlur = Optional.empty();
  }

  private void changeOmitted(Token direction) {
    String sign = DirectionRule.lastWord(direction);
    Map<String, Token> once = DirectionRule.isHide(direction) ? onceHidden : onceOmitted;
    Map<String, Token> all = DirectionRule.isHide(direction) ? hiddenSigns : omitted;
    if (DirectionRule.isOnce(direction)) {
      once.put(sign, direction);
    } else if (DirectionRule.name(direction).equals("\\undo")) {
      all.remove(sign);
    } else {
      all.put(sign, direction);
    }
  }

  private void changeStyle(Token direction) {
    String curve = DirectionRule.curve(direction);
    String written = direction.getText().substring(curve.length());
    Optional<String> style =
        written.equals("Solid") ? Optional.<String>empty() : Optional.of(written);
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
        louderWord = Optional.of("Crescendo");
        return;
      case "\\crescHairpin":
        louderWord = Optional.empty();
        return;
      case "\\dimTextDecresc":
        softerWord = Optional.of("Decrescendo");
        return;
      case "\\dimTextDecr":
        softerWord = Optional.of("ShortDecrescendo");
        return;
      case "\\dimTextDim":
        softerWord = Optional.of("Diminuendo");
        return;
      default:
        softerWord = Optional.empty();
        return;
    }
  }

  /**
   * Grace notes have directions of their own, except for what is right before them; their stems go
   * up anyway, and their slurs are below
   */
  void checkBefore(GraceMark grace) {
    if (newStem.isPresent() && !newStem.get().getText().endsWith("Up")) {
      throw DirectionRule.notBeforeGrace(newStem.get(), "stems");
    }
    boolean hasOwnSlur = grace.grace.isSlurred && !grace.slurStart.isPresent();
    if (hasOwnSlur && newSlur.isPresent() && DirectionRule.isUp(newSlur.get())) {
      throw DirectionRule.notBeforeGrace(newSlur.get(), "slur");
    }
  }

  /** Grace notes have a size of their own, and all their signs */
  private void checkLook(Grace grace) {
    if (onceSize.isPresent()) {
      throw DirectionRule.onceBeforeGrace(onceSize.get());
    }
    for (Token direction : onceOmitted.values()) {
      throw DirectionRule.onceBeforeGrace(direction);
    }
    for (Token direction : onceHidden.values()) {
      throw DirectionRule.onceBeforeGrace(direction);
    }
    if (DirectionRule.steps(size) != 0) {
      throw CompileError.at(
          size.get(),
          "grace notes after this "
              + size.get().getText()
              + " are not supported yet: write \\normalsize before them");
    }
    DirectionRule.checkOmissions(omitted, grace);
    DirectionRule.checkOmissions(hiddenSigns, grace);
    colors.checkBefore(grace);
    looks.checkBefore(grace);
    heads.checkBeforeGrace();
    brackets.checkBeforeGrace();
    fingers.checkBeforeGrace();
    switches.checkBeforeGrace();
  }

  /**
   * What \autoBeamOff, \xNotesOn, \xNote, \hideNotes, \tiny, \omit and \crescTextCresc do to this
   * note, which is a copy of its own
   */
  void addLook(Event event) {
    beams.addTo(event);
    heads.addTo(event);
    brackets.addTo(event);
    fingers.addTo(event);
    switches.addTo(event);
    event.beamRule = beamRule;
    event.isHidden = isHidden && (event instanceof Note || event instanceof Rest);
    event.size = DirectionRule.steps(onceSize.isPresent() ? onceSize : size);
    event.laterSize = DirectionRule.steps(size);
    event.louderWord = louderWord;
    event.softerWord = softerWord;
    event.isLaterAbove =
        dynamics.isPresent()
            ? Optional.of(DirectionRule.isUp(dynamics.get()))
            : Optional.<Boolean>empty();
    colors.addBreath(last, event);
    colors.addTo(event);
    looks.addTo(event);
    addBreathLook(event);
    event.laterOmitted.addAll(omitted.keySet());
    event.laterHidden.addAll(hiddenSigns.keySet());
    DirectionRule.addOmissions(
        event, DirectionRule.withOnce(omitted, onceOmitted), event.omissions);
    DirectionRule.addOmissions(
        event, DirectionRule.withOnce(hiddenSigns, onceHidden), event.hiddenSigns);
    endOnce();
  }

  /**
   * Whether the breath mark between the last note and this one is left out; that after this one is,
   * until the next one says otherwise, when it holds from there on
   */
  private void addBreathLook(Event event) {
    String sign = "BreathingSign";
    if (last.isPresent()) {
      last.get().omissions.remove(sign);
      last.get().hiddenSigns.remove(sign);
      addBreathLook(
          last.get(),
          DirectionRule.withOnce(omitted, onceOmitted),
          DirectionRule.withOnce(hiddenSigns, onceHidden));
    }
    addBreathLook(
        event,
        new ArrayList<String>(omitted.keySet()),
        new ArrayList<String>(hiddenSigns.keySet()));
    last = Optional.of(event);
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
    own.beams = beams.goOn();
    own.heads.take(heads);
    own.isHidden = isHidden;
    own.dynamics = dynamics;
    own.louderWord = louderWord;
    own.softerWord = softerWord;
    own.hasRoomForWords = hasRoomForWords;
    own.beamRule = beamRule;
    own.colors.takeAll(colors);
    own.looks.takeAll(looks);
    own.brackets.take(brackets);
    own.fingers.take(fingers);
    own.switches.take(switches);
    List<Event> notes = new ArrayList<Event>();
    for (Event note : grace.notes) {
      ChangeGroup changes = new ChangeGroup();
      Event copy = note.withChanges(changes);
      own.addLook(copy);
      own.addArpeggio(copy, changes);
      own.addRoomForWords(copy, changes);
      boolean hasTieSide = DirectionRule.hasSide(copy.marks.sides, "Tie");
      if (tie.isPresent() && copy.marks.hasTie() && !hasTieSide) {
        changes.sides.add(new SignSide("Tie", DirectionRule.isUp(tie.get())));
      }
      if (dots.isPresent() && copy.length.dots > 0) {
        changes.sides.add(new SignSide("Dots", DirectionRule.isUp(dots.get())));
      }
      DirectionRule.addSlurSides(copy, changes.sides, true, phrase);
      own.addDynamicSides(copy, changes.sides);
      // The first note also has the style of the slur from all of them to their main note
      if (grace.isSlurred && notes.isEmpty()) {
        own.switches.addToFirst(copy);
      }
      if (slurStyle.isPresent() && grace.isSlurred && notes.isEmpty()) {
        changes.styles.add(new SignStyle.Builder().sign("Slur").style(slurStyle.get()).build());
      }
      addStyles(copy, changes.styles, copy.marks.hasTie());
      notes.add(copy);
    }
    return new Grace.Builder()
        .notes(notes)
        .isSlashed(grace.isSlashed)
        .isSlurred(grace.isSlurred)
        .build();
  }

  void addTo(Event event, ChangeGroup changes) {
    List<SignSide> sides = changes.sides;
    addArpeggio(event, changes);
    newStem = Optional.empty();
    newSlur = Optional.empty();
    // A rest has a place for a stem in a beam, which counts when the beam chooses its side
    boolean isRestInBeam = event instanceof Rest && SpanCheck.isShort(event);
    boolean hasStem = event instanceof Note || isRestInBeam;
    Optional<Boolean> beamSide = beams.side(event);
    changes.hasFreeStem = hasFreeStem && hasStem && !beamSide.isPresent();
    if (hasStem && (beamSide.isPresent() || stem.isPresent())) {
      boolean isUp = beamSide.isPresent() ? beamSide.get() : DirectionRule.isUp(stem.get());
      sides.add(new SignSide("Stem", isUp));
    }
    if (voice.isPresent()) {
      changes.isUpperVoice = Optional.of(DirectionRule.isUpperVoice(voice.get()));
    }
    if (event instanceof Note) {
      changes.shift = shift;
      if (dots.isPresent() && event.length.dots > 0) {
        sides.add(new SignSide("Dots", DirectionRule.isUp(dots.get())));
      }
    }
    addRoomForWords(event, changes);
    // The first note or rest of a tuplet decides for all of it
    if (tuplet.isPresent() && event.length.tuplet.isPresent()) {
      sides.add(new SignSide("Tuplet", DirectionRule.isUp(tuplet.get())));
    }
    DirectionRule.addSlurSides(event, sides, false, slur);
    DirectionRule.addSlurSides(event, sides, true, phrase);
    boolean hasLine = event.marks.wordsWithLine.isPresent();
    if (words.isPresent() && hasLine && !DirectionRule.hasSide(event.marks.sides, "WordsLine")) {
      sides.add(new SignSide("WordsLine", DirectionRule.isUp(words.get())));
    }
    addDynamicSides(event, sides);
    // One without a ~ may still be cut into tied pieces, at a barline
    boolean hasTieSide = DirectionRule.hasSide(event.marks.sides, "Tie");
    if (tie.isPresent() && event instanceof Note && !hasTieSide) {
      sides.add(new SignSide("Tie", DirectionRule.isUp(tie.get())));
    }
    addStyles(event, changes.styles, event instanceof Note);
  }

  private void addStyles(Event event, List<SignStyle> styles, boolean mayHaveTie) {
    for (SlurPoint point : event.marks.slurs) {
      Optional<String> style = point.isPhrase ? phraseStyle : slurStyle;
      if (point.isStart && style.isPresent()) {
        styles.add(new SignStyle.Builder().sign(point.sign()).style(style.get()).build());
      }
    }
    if (tieStyle.isPresent() && mayHaveTie) {
      styles.add(new SignStyle.Builder().sign("Tie").style(tieStyle.get()).build());
    }
  }

  private void addArpeggio(Event event, ChangeGroup changes) {
    if (event.marks.hasArpeggio) {
      changes.arpeggio = Optional.of(arpeggio);
    }
  }

  /** Nothing waits for the words of an R */
  private void addRoomForWords(Event event, ChangeGroup changes) {
    boolean hasWords = !event.marks.textsOver.isEmpty() || !event.marks.textsUnder.isEmpty();
    changes.hasRoomForWords = hasRoomForWords && hasWords && !(event instanceof BarRest);
  }

  private void addDynamicSides(Event event, List<SignSide> sides) {
    boolean hasDynamic = event.marks.dynamic.isPresent();
    if (dynamics.isPresent()
        && hasDynamic
        && !DirectionRule.hasSide(event.marks.sides, "Dynamic")) {
      sides.add(new SignSide("Dynamic", DirectionRule.isUp(dynamics.get())));
    }
    boolean hasHairpin = event.marks.hairpin.isPresent() || event.marks.hairpinWord.isPresent();
    if (dynamics.isPresent()
        && hasHairpin
        && !DirectionRule.hasSide(event.marks.sides, "Hairpin")) {
      sides.add(new SignSide("Hairpin", DirectionRule.isUp(dynamics.get())));
    }
  }
}
