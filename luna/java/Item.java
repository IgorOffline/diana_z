package luna;

import java.util.ArrayList;
import java.util.List;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Sheet.Ending;
import luna.Timing.Length;
import luna.Timing.Tuplet;
import org.antlr.v4.runtime.Token;

/**
 * One written-out event, or something between events: a bar check, \tempo, \key, \clef, \time,
 * grace notes, the small notes of an \afterGrace, or the start or end of several voices, of a
 * \repeat volta or of one of its endings
 */
final class Item {
  /** Null for anything that is between events */
  final Event event;

  /** A chord like <c e>4, or a q */
  boolean isChord;

  /** The q, or the length alone, that repeats what was before it; null for anything else */
  Token repeat;

  /** Verified once the music is known; null for anything else */
  Token barCheck;

  LunaParser.OttavaContext ottava;

  LunaParser.TimeStyleContext timeStyle;

  LunaParser.AccidentalStyleContext accidentalStyle;
  LunaParser.InstrumentContext instrument;
  LunaParser.TranspositionContext transposition;
  LunaParser.NameChangeContext nameChange;
  LunaParser.BeamChangeContext beamChange;

  StaffLook staffLook;

  Token cadenza;

  LunaParser.PickupContext pickup;

  Token lineBreak;

  Token breath;

  LunaParser.BarlineContext barline;

  TempoMark tempo;

  LunaParser.RehearsalMarkContext rehearsalMark;

  /** A \germanChords or the like in a line of chord names */
  Token chordStyle;

  LunaParser.JumpSignContext jumpSign;

  LunaParser.StartWordsContext startWords;

  LunaParser.EndWordsContext endWords;

  LunaParser.JumpContext jump;

  KeyMark key;

  LunaParser.ClefContext clef;

  /** A \stemUp, \slurDown, \tieNeutral or the like; null for anything else */
  Token direction;

  LunaParser.StaffChangeContext staffChange;

  LunaParser.TimeSignatureContext time;

  GraceMark grace;

  /** Null for anything but the small notes of an \afterGrace, which are at the event before */
  Grace afterGrace;

  /** Those small notes as they were read, for their slurs; null for anything else */
  List<Item> smallNotes;

  /** The voices after the first one, where that one starts; empty for anything else */
  List<List<Item>> otherVoices = new ArrayList<List<Item>>();

  /** Where several voices start, or where they end */
  boolean isVoicesEdge;

  /** Whether the first voice there is the same as before and after them, up to a \oneVoice */
  boolean isSameVoice;

  /** Whether the same voices go on on the other side of that edge, which is at a repeat sign */
  boolean isCut;

  /** Where voices start: the others from there to the end of the last part of them, to check */
  List<List<Item>> wholeVoices = new ArrayList<List<Item>>();

  /** Whether a \stemUp, for example, is only there because it was before a repeat sign */
  boolean goesOn;

  /** The \voiceOne at the start of a \new Voice, or null */
  Token voiceNumber;

  /** The \repeat volta that starts here, or null */
  LunaParser.RepeatContext repeatStart;

  /** The \repeat volta that ends here, or null */
  LunaParser.RepeatContext repeatEnd;

  /** The ending that starts here, and the \alternative it is in, or null */
  Ending endingStart;

  LunaParser.EndingsContext endings;

  boolean isEndingEnd;

  /** The \fine that ends the music after the event before it, or null */
  Token fine;

  /** Whether that \fine is written \volta 2 \fine, for the last pass of a \repeat segno */
  boolean isPassFine;

  /** Null for anything that is between events */
  final MarkTokenGroup marks;

  /** The \tuplet that this note or rest is in, the outer one of two, or null */
  final Token tuplet;

  private Item(Event event, MarkTokenGroup marks, Token tuplet) {
    this.event = event;
    this.marks = marks;
    this.tuplet = tuplet;
  }

  static Item event(Event event, MarkTokenGroup marks) {
    return new Item(event, marks, null);
  }

  static Item barCheck(Token bar) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.barCheck = bar;
    return item;
  }

  static Item ottava(LunaParser.OttavaContext ottava) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.ottava = ottava;
    return item;
  }

  static Item pickup(LunaParser.PickupContext pickup) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.pickup = pickup;
    return item;
  }

  static Item timeStyle(LunaParser.TimeStyleContext timeStyle) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.timeStyle = timeStyle;
    return item;
  }

  static Item accidentalStyle(LunaParser.AccidentalStyleContext style) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.accidentalStyle = style;
    return item;
  }

  static Item staffLook(StaffLook look) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.staffLook = look;
    return item;
  }

  static Item instrument(LunaParser.InstrumentContext instrument) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.instrument = instrument;
    return item;
  }

  static Item transposition(LunaParser.TranspositionContext transposition) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.transposition = transposition;
    return item;
  }

  static Item beamChange(LunaParser.BeamChangeContext beamChange) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.beamChange = beamChange;
    return item;
  }

  static Item nameChange(LunaParser.NameChangeContext nameChange) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.nameChange = nameChange;
    return item;
  }

  static Item cadenza(Token cadenza) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.cadenza = cadenza;
    return item;
  }

  static Item lineBreak(Token lineBreak) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.lineBreak = lineBreak;
    return item;
  }

  static Item breath(Token breath) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.breath = breath;
    return item;
  }

  static Item barline(LunaParser.BarlineContext barline) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.barline = barline;
    return item;
  }

  static Item tempo(TempoMark tempo) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.tempo = tempo;
    return item;
  }

  static Item rehearsalMark(LunaParser.RehearsalMarkContext rehearsalMark) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.rehearsalMark = rehearsalMark;
    return item;
  }

  static Item chordStyle(Token chordStyle) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.chordStyle = chordStyle;
    return item;
  }

  static Item jumpSign(LunaParser.JumpSignContext jumpSign) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.jumpSign = jumpSign;
    return item;
  }

  static Item startWords(LunaParser.StartWordsContext startWords) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.startWords = startWords;
    return item;
  }

  static Item endWords(LunaParser.EndWordsContext endWords) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.endWords = endWords;
    return item;
  }

  static Item jump(LunaParser.JumpContext jump) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.jump = jump;
    return item;
  }

  static Item key(KeyMark key) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.key = key;
    return item;
  }

  static Item clef(LunaParser.ClefContext clef) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.clef = clef;
    return item;
  }

  static Item voiceNumber(Token number) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.voiceNumber = number;
    return item;
  }

  static Item direction(Token direction) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.direction = direction;
    return item;
  }

  /** The same \stemUp or \change again, as it also holds for this part of its voice */
  Item goingOn() {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.direction = direction;
    item.staffChange = staffChange;
    item.goesOn = true;
    return item;
  }

  boolean isOuterEdge() {
    return isVoicesEdge && !isCut && !isSameVoice;
  }

  boolean isRepeat() {
    return repeatStart != null || repeatEnd != null || endingStart != null || isEndingEnd;
  }

  boolean startsCadenza() {
    return cadenza != null && cadenza.getText().endsWith("On");
  }

  boolean endsCadenza() {
    return cadenza != null && !startsCadenza();
  }

  /** Whether it belongs to the note or rest before it, or to the barline after that one */
  boolean isAfterNote() {
    boolean isAtBarline = barCheck != null || barline != null || lineBreak != null;
    boolean isAtNote = afterGrace != null || breath != null || endsCadenza();
    boolean isJump = jumpSign != null || jump != null;
    return isAtBarline || isAtNote || isJump || endWords != null;
  }

  static Item staffChange(LunaParser.StaffChangeContext staffChange) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.staffChange = staffChange;
    return item;
  }

  static Item time(LunaParser.TimeSignatureContext time) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.time = time;
    return item;
  }

  static Item grace(GraceMark grace, List<Item> smallNotes) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.grace = grace;
    item.smallNotes = smallNotes;
    return item;
  }

  static Item afterGrace(Grace afterGrace, List<Item> smallNotes) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.afterGrace = afterGrace;
    item.smallNotes = smallNotes;
    return item;
  }

  static Item voicesStart(List<List<Item>> otherVoices) {
    Item item = voicesEnd();
    item.otherVoices = otherVoices;
    return item;
  }

  static Item voicesEnd() {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.isVoicesEdge = true;
    return item;
  }

  static Item repeatStart(LunaParser.RepeatContext repeat) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.repeatStart = repeat;
    return item;
  }

  static Item repeatEnd(LunaParser.RepeatContext repeat) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.repeatEnd = repeat;
    return item;
  }

  static Item endingStart(LunaParser.EndingsContext endings, Ending ending) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.endings = endings;
    item.endingStart = ending;
    return item;
  }

  static Item fine(Token fine, boolean isPassFine) {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.fine = fine;
    item.isPassFine = isPassFine;
    return item;
  }

  static Item endingEnd() {
    Item item = new Item(null, new MarkTokenGroup(), null);
    item.isEndingEnd = true;
    return item;
  }

  /**
   * @param ticks how long it lasts there
   */
  Item inTuplet(Token token, Tuplet tuplet, int ticks) {
    return withLength(event.length.inTuplet(tuplet).lasting(ticks), token);
  }

  /** The same in the same tuplet, if any, but with another length */
  Item withLength(Length length) {
    return withLength(length, tuplet);
  }

  private Item withLength(Length length, Token tuplet) {
    Item item = new Item(event.withLength(length), marks, tuplet);
    item.isChord = isChord;
    item.repeat = repeat;
    return item;
  }

  int ticks() {
    return event == null ? 0 : event.ticks();
  }

  /** One for a note, more for a chord, and none for anything else */
  List<Pitch> pitches() {
    return event instanceof Note ? ((Note) event).pitches : new ArrayList<Pitch>();
  }

  static boolean hasEvent(List<Item> items) {
    for (Item item : items) {
      if (item.event != null) {
        return true;
      }
    }
    return false;
  }

  static int ticks(List<Item> items) {
    int ticks = 0;
    for (Item item : items) {
      ticks += item.ticks();
    }
    return ticks;
  }
}
