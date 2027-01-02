package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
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
  private static final List<String> ENDED_BY_VOICE =
      Arrays.asList("\\stem", "\\slur", "\\tie", "\\phrasingSlur", "\\tuplet", "\\dots", "\\shift");

  /** The last \stemUp, \slurDashed and so on of each kind */
  private final DirectionTable table = new DirectionTable();

  /**
   * The \voiceOne or the like that holds outside of several voices, and on in the first one of
   * them, which has all of these on one side where nothing after it says otherwise
   */
  private Optional<Token> voice = Optional.empty();

  /** Whether \textLengthOn has what comes after words wait for their end */
  private boolean hasRoomForWords = false;

  /** The \stemUp and so on, and the \slurUp, since the last note or rest; empty without one */
  private Optional<Token> newStem = Optional.empty();

  private Optional<Token> newSlur = Optional.empty();

  private BeamDirection beams = new BeamDirection();

  /** What a \set subdivideBeams or the like says for this voice */
  private BeamRule beamRule = new BeamRule();

  private String arpeggio = "Wave";

  /** The HairpinWord that is written for each \< and each \>; empty for a wedge */
  private HairpinText louder = HairpinText.wedge("Crescendo");

  private HairpinText softer = HairpinText.wedge("Decrescendo");

  private final HeadDirection heads = new HeadDirection();

  private final BracketDirection brackets = new BracketDirection();

  private final FingerDirection fingers = new FingerDirection();

  private final SwitchGroup switches = new SwitchGroup();

  /** Whether \hideNotes leaves out notes and rests, but not what is around them */
  private boolean isHidden = false;

  /** The \tiny or the like that notes and rests go by; empty after a \normalsize, as before any */
  private Optional<Token> size = Optional.empty();

  /** That of the whole staff, which they have without one of those; 0 in a usual staff */
  private int staffSize = 0;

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

  static HandDirection ofStaff(StaffSetup staff) {
    HandDirection first = new HandDirection(false);
    first.staffSize = staff.size;
    first.fingers.takeStaff(staff.fingers);
    first.switches.takeStaff(staff.switches);
    first.looks.takeStaff(staff.looks);
    first.heads.isInTab = staff.tuning.isPresent();
    return first;
  }

  HandDirection newVoice() {
    HandDirection voice = new HandDirection(true);
    voice.staffSize = staffSize;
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
    part.staffSize = staffSize;
    part.beams = beams.newVoice();
    part.fingers.takeStaff(fingers);
    part.looks.takeStaff(looks);
    part.switches.takeStaff(switches);
    part.heads.isInTab = heads.isInTab;
    return part;
  }

  /** For the first of several voices that starts here, when it is the same one as before them */
  HandDirection inVoices() {
    return goOn(true);
  }

  /** After those voices, where the first one goes on; a \oneVoice there ends each \stemUp */
  HandDirection afterVoices() {
    return goOn(false);
  }

  private HandDirection goOn(boolean isInVoices) {
    HandDirection music = new HandDirection(isInVoices);
    music.staffSize = staffSize;
    music.beams = beams.goOn();
    music.arpeggio = arpeggio;
    music.heads.take(heads);
    music.isHidden = isHidden;
    music.takeStyles(this);
    // Up to its own \voiceOne, if it has one
    music.table.takeAll(table);
    music.voice = voice;
    music.last = last;
    music.onceSize = onceSize;
    music.onceOmitted.putAll(onceOmitted);
    music.onceHidden.putAll(onceHidden);
    music.colors.takeOnce(colors);
    music.looks.takeOnce(looks);
    music.heads.takeOnce(heads);
    music.brackets.takeOnce(brackets);
    music.fingers.takeOnce(fingers);
    music.switches.takeOnce(switches);
    return music;
  }

  private void takeStyles(HandDirection other) {
    // The voices have no sides of their own for these two
    table.take(other.table, "\\dynamic");
    table.take(other.table, "\\textSpanner");
    for (String curve : Arrays.asList("\\slur", "\\phrasingSlur", "\\tie")) {
      table.take(other.table, DirectionRule.styleKind(curve));
    }
    beamRule = other.beamRule;
    louder = other.louder;
    softer = other.softer;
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
    table.endOnce();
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
      table.put(direction);
      return;
    }
    if (DirectionRule.isForHairpins(direction)) {
      changeHairpins(direction);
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
      table.put(direction);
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
    changeSide(direction, goesOn);
  }

  /** \stemUp, \slurNeutral and so on */
  private void changeSide(Token direction, boolean goesOn) {
    String name = DirectionRule.lastWord(direction);
    boolean isNeutral = name.endsWith("Neutral");
    boolean isStem = name.startsWith("\\stem");
    boolean isTie = name.startsWith("\\tie");
    boolean isForVoice = !isStem && !isTie && !name.startsWith("\\dynamic");
    if (isNeutral && isForVoice && voice.isPresent()) {
      throw CompileError.at(
          direction,
          "a "
              + name
              + " after this "
              + voice.get().getText()
              + " is not supported yet: write a \\oneVoice before it");
    }
    if (isNeutral && isForVoice && isInVoices && !table.isAlwaysNeutral("\\stem")) {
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
    table.put(direction);
    if (isStem) {
      newStem = goesOn ? Optional.<Token>empty() : Optional.of(direction);
    } else if (name.startsWith("\\slur")) {
      newSlur = goesOn ? Optional.<Token>empty() : table.side("\\slur");
    }
  }

  /** Whether a \stemNeutral has the stems go by the notes again, and not by their voice */
  private boolean hasFreeStem() {
    return isFree("\\stem");
  }

  private boolean isFree(String kind) {
    return table.isNeutral(kind) && (voice.isPresent() || isInVoices);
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
    for (String kind : ENDED_BY_VOICE) {
      table.remove(kind);
    }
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

  private void changeHairpins(Token direction) {
    if (HairpinText.isLouder(direction)) {
      louder = louder.with(direction);
    } else {
      softer = softer.with(direction);
    }
  }

  /**
   * Grace notes have directions of their own, except for what is right before them; their stems go
   * up anyway, but not always in a lower voice
   */
  void checkBefore() {
    if (newStem.isPresent() && !newStem.get().getText().endsWith("Up")) {
      throw DirectionRule.notBeforeGrace(newStem.get(), "stems");
    }
  }

  /**
   * The sides that the first of some grace notes has for all of them: that of their slur to the
   * main note, and after a \stemUp that of their stems, which only a lower voice needs
   */
  private void addGraceSides(boolean isSlurred, Event first, List<SignSide> sides) {
    Optional<Token> stem = table.side("\\stem");
    if (isInVoices && stem.isPresent() && DirectionRule.isUp(stem.get())) {
      sides.add(new SignSide("Stem", true));
    }
    boolean hasSlurSide =
        DirectionRule.hasSide(first.marks.sides, "Slur") || DirectionRule.hasSide(sides, "Slur");
    if (isSlurred && !hasSlurSide && newSlur.isPresent()) {
      sides.add(new SignSide("Slur", DirectionRule.isUp(newSlur.get())));
    }
  }

  /** Grace notes have a size of their own, and all their signs */
  private void checkLook(Grace grace) {
    table.checkBeforeGrace();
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
    event.laterSize = size.isPresent() ? DirectionRule.steps(size) : staffSize;
    event.size = onceSize.isPresent() ? DirectionRule.steps(onceSize) : event.laterSize;
    event.louder = louder;
    event.softer = softer;
    Optional<Token> laterDynamics = table.laterSide("\\dynamic");
    event.isLaterAbove =
        laterDynamics.isPresent()
            ? Optional.of(DirectionRule.isUp(laterDynamics.get()))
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
    own.table.take(table, "\\dynamic");
    own.louder = louder;
    own.softer = softer;
    own.hasRoomForWords = hasRoomForWords;
    own.beamRule = beamRule;
    own.colors.takeAll(colors);
    own.looks.takeAll(looks);
    own.brackets.take(brackets);
    own.fingers.take(fingers);
    own.switches.take(switches);
    Optional<Token> tie = table.side("\\tie");
    Optional<Token> dots = table.side("\\dots");
    Optional<String> slurStyle = table.style("\\slur");
    List<Event> notes = new ArrayList<Event>();
    for (Event note : grace.notes) {
      ChangeGroup changes = new ChangeGroup();
      Event copy = note.withChanges(changes);
      SignTweak.refuseAtGrace(copy.marks);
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
      DirectionRule.addSlurSides(copy, changes.sides, true, table.side("\\phrasingSlur"));
      own.addDynamicSides(copy, changes.sides);
      DirectionRule.addSlurSides(copy, changes.sides, false, newSlur);
      if (notes.isEmpty()) {
        addGraceSides(grace.isSlurred, copy, changes.sides);
      }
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
    Optional<Token> stem = table.side("\\stem");
    Optional<Token> dots = table.side("\\dots");
    Optional<Token> tuplet = table.side("\\tuplet");
    Optional<Token> words = table.side("\\textSpanner");
    Optional<Token> tie = table.side("\\tie");
    addArpeggio(event, changes);
    newStem = Optional.empty();
    newSlur = Optional.empty();
    // A rest has a place for a stem in a beam, which counts when the beam chooses its side
    boolean isRestInBeam = event instanceof Rest && SpanCheck.isShort(event);
    boolean hasStem = event instanceof Note || isRestInBeam;
    Optional<Boolean> beamSide = beams.side(event);
    changes.hasFreeStem = hasFreeStem() && hasStem && !beamSide.isPresent();
    if (hasStem && (beamSide.isPresent() || stem.isPresent())) {
      boolean isUp = beamSide.isPresent() ? beamSide.get() : DirectionRule.isUp(stem.get());
      sides.add(new SignSide("Stem", isUp));
    }
    changes.hasFreeTies = isFree("\\tie") && event instanceof Note;
    if (voice.isPresent()) {
      changes.isUpperVoice = Optional.of(DirectionRule.isUpperVoice(voice.get()));
    }
    if (event instanceof Note) {
      changes.shift = table.shift();
      // A voice turned by a number stands aside from the others as that number says
      if (isInVoices && voice.isPresent() && !changes.shift.isPresent()) {
        changes.shift = Optional.of(DirectionRule.isHighVoice(voice.get()) ? 1 : 0);
      }
      if (dots.isPresent() && event.length.dots > 0) {
        sides.add(new SignSide("Dots", DirectionRule.isUp(dots.get())));
      }
    }
    addRoomForWords(event, changes);
    // The first note or rest of a tuplet decides for all of it
    if (tuplet.isPresent() && event.length.tuplet.isPresent()) {
      sides.add(new SignSide("Tuplet", DirectionRule.isUp(tuplet.get())));
    }
    DirectionRule.addSlurSides(event, sides, false, table.side("\\slur"));
    DirectionRule.addSlurSides(event, sides, true, table.side("\\phrasingSlur"));
    boolean hasLine = event.marks.wordsWithLine.isPresent();
    if (words.isPresent() && hasLine && !DirectionRule.hasSide(event.marks.sides, "WordsLine")) {
      sides.add(new SignSide("WordsLine", DirectionRule.isUp(words.get())));
    }
    addDynamicSides(event, sides);
    boolean mayHaveTie = event instanceof Note && event.marks.hasAnyTie();
    boolean hasTieSide = DirectionRule.hasSide(event.marks.sides, "Tie");
    if (tie.isPresent() && mayHaveTie && !hasTieSide) {
      sides.add(new SignSide("Tie", DirectionRule.isUp(tie.get())));
    }
    addStyles(event, changes.styles, mayHaveTie);
  }

  private void addStyles(Event event, List<SignStyle> styles, boolean mayHaveTie) {
    for (SlurPoint point : event.marks.slurs) {
      Optional<String> style = table.style(point.isPhrase ? "\\phrasingSlur" : "\\slur");
      if (point.isStart && style.isPresent()) {
        styles.add(new SignStyle.Builder().sign(point.sign()).style(style.get()).build());
      }
    }
    Optional<String> tieStyle = table.style("\\tie");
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
    Optional<Token> dynamics = table.side("\\dynamic");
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
