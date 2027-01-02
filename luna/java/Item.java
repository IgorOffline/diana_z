package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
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
  /** Empty for anything that is between events */
  final Optional<Event> event;

  /** A chord like <c e>4, or a q */
  boolean isChord;

  /** The q, or the length alone, that repeats what was before it; empty for anything else */
  Optional<Token> repeat = Optional.empty();

  /** Verified once the music is known; empty for anything else */
  Optional<Token> barCheck = Optional.empty();

  Optional<LunaParser.OttavaContext> ottava = Optional.empty();

  Optional<LunaParser.TimeStyleContext> timeStyle = Optional.empty();

  Optional<LunaParser.AccidentalStyleContext> accidentalStyle = Optional.empty();
  Optional<LunaParser.InstrumentContext> instrument = Optional.empty();
  Optional<LunaParser.TranspositionContext> transposition = Optional.empty();
  Optional<LunaParser.NameChangeContext> nameChange = Optional.empty();
  Optional<LunaParser.BeamChangeContext> beamChange = Optional.empty();
  Optional<LunaParser.ArpeggioChangeContext> arpeggioChange = Optional.empty();

  Optional<LunaParser.TabChangeContext> tabChange = Optional.empty();

  Optional<StaffLook> staffLook = Optional.empty();

  /** Another staff that is only there from here on, for as long as its own music */
  Optional<PassingStaff> passingStaff = Optional.empty();

  Optional<LunaParser.HeadMergeContext> headMerge = Optional.empty();

  Optional<Token> cadenza = Optional.empty();

  Optional<LunaParser.PickupContext> pickup = Optional.empty();

  Optional<Token> lineBreak = Optional.empty();

  Optional<Token> breath = Optional.empty();

  Optional<LunaParser.BarlineContext> barline = Optional.empty();

  Optional<TempoMark> tempo = Optional.empty();

  Optional<LunaParser.RehearsalMarkContext> rehearsalMark = Optional.empty();

  /** An \override for where the marks from here on are */
  Optional<Token> markLook = Optional.empty();

  /** The figures of a <6 4>4, or a \bassFigureExtendersOn or Off between them */
  Optional<LunaParser.FigureEventContext> figures = Optional.empty();

  /** A \germanChords or the like in a line of chord names */
  Optional<Token> chordStyle = Optional.empty();

  Optional<LunaParser.JumpSignContext> jumpSign = Optional.empty();

  Optional<LunaParser.StartWordsContext> startWords = Optional.empty();

  Optional<LunaParser.EndWordsContext> endWords = Optional.empty();

  Optional<LunaParser.JumpContext> jump = Optional.empty();

  Optional<KeyMark> key = Optional.empty();

  Optional<LunaParser.ClefContext> clef = Optional.empty();

  /** A \stemUp, \slurDown, \tieNeutral or the like; empty for anything else */
  Optional<Token> direction = Optional.empty();

  Optional<StaffMove> staffChange = Optional.empty();

  /** The \autoChange that starts with this, for its first item; empty for all others */
  Optional<Token> startsAutoChange = Optional.empty();

  /** The same for its last item */
  Optional<Token> endsAutoChange = Optional.empty();

  boolean isFirstOfStaff;

  Optional<LunaParser.TimeSignatureContext> time = Optional.empty();

  Optional<GraceMark> grace = Optional.empty();

  /** Empty for anything but the small notes of an \afterGrace, which are at the event before */
  Optional<Grace> afterGrace = Optional.empty();

  /** Those small notes as they were read, for their slurs; empty for anything else */
  Optional<List<Item>> smallNotes = Optional.empty();

  /** The voices after the first one, where that one starts; empty for anything else */
  List<List<Item>> otherVoices = new ArrayList<List<Item>>();

  /** Where several voices start, or where they end */
  boolean isVoicesEdge;

  /** The << that starts voices inside another one; empty for anything else */
  Optional<Token> voicesToken = Optional.empty();

  /** Whether the first two voices are from inside the last two, see InnerVoices */
  boolean hasInnerVoices;

  /** Whether it is a \voiceThree or \voiceFour in the place of a \voiceOne or \voiceTwo */
  boolean isHighNumber;

  /**
   * Whether it does not stand aside as one of the third or fourth voice, as its voice only became
   * that one for others inside the staff; its own \shiftOn still counts
   */
  boolean keepsPlace;

  /** Whether the first voice there is the same as before and after them, up to a \oneVoice */
  boolean isSameVoice;

  /** Whether the same voices continue on the other side of that edge, which is at a repeat sign */
  boolean isCut;

  /** Where voices start: the others from there to the end of the last part of them, to check */
  List<List<Item>> wholeVoices = new ArrayList<List<Item>>();

  /** Whether a \stemUp, for example, is only there because it was before a repeat sign */
  boolean goesOn;

  /** The \voiceOne at the start of a \new Voice, if any */
  Optional<Token> voiceNumber = Optional.empty();

  /** For an event of one of several voices where that has no \voiceOne and so on */
  boolean hasNoNumber = false;

  /**
   * Whether the music around the << >> that it is in goes on in another voice, which has the number
   * of a \tuplet around them
   */
  boolean isInOtherVoice = false;

  /** Whether its voice ends with it, also where the others beside it go on */
  boolean endsVoice = false;

  /**
   * At the edges of voices between \\: the place of the one of them, from 1, that is the same voice
   * as the one around them; 0 when none is
   */
  int sideAround = 0;

  /** The name of its \new Voice when that is inside the music, for a \lyricsto */
  Optional<String> voiceName = Optional.empty();

  /** What starts here in another voice, which a \context Voice goes on with; empty without that */
  Optional<JoinedNotes> joined = Optional.empty();

  /** Another voice that starts here, inside this one; empty without that */
  Optional<PassingVoice> passing = Optional.empty();

  /** Where its staff or voice waits for what is beside it, see Meeting.java */
  Optional<Token> meeting = Optional.empty();

  Optional<LunaParser.RepeatContext> repeatStart = Optional.empty();

  Optional<LunaParser.RepeatContext> repeatEnd = Optional.empty();

  /** The ending that starts here, and the \alternative it is in, if any */
  Optional<Ending> endingStart = Optional.empty();

  Optional<LunaParser.EndingsContext> endings = Optional.empty();

  boolean isEndingEnd;

  /** Where it is written; empty when it is not all of an event */
  Optional<LunaParser.EventContext> written = Optional.empty();

  Optional<PartPair> partsStart = Optional.empty();

  boolean isPartsEnd;

  /** Where a \partCombine puts it; empty outside of one */
  Optional<PartVoice> partVoice = Optional.empty();

  /** What a \partCombine writes over it, such as Solo, if anything */
  Optional<String> partWords = Optional.empty();

  /** The \fine that ends the music after the event before it, if any */
  Optional<Token> fine = Optional.empty();

  /** Whether that \fine is written \volta 2 \fine, for the last pass of a \repeat segno */
  boolean isPassFine;

  /** The marks as they were written at the event; none for anything that is between events */
  final MarkTokenGroup marks;

  /** The \tuplet that this note or rest is in, the outer one of two, if any */
  final Optional<Token> tuplet;

  private Item(Optional<Event> event, MarkTokenGroup marks, Optional<Token> tuplet) {
    this.event = event;
    this.marks = marks;
    this.tuplet = tuplet;
  }

  static Item event(Event event, MarkTokenGroup marks) {
    return new Item(Optional.of(event), marks, Optional.<Token>empty());
  }

  static Item barCheck(Token bar) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.barCheck = Optional.of(bar);
    return item;
  }

  static Item ottava(LunaParser.OttavaContext ottava) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.ottava = Optional.of(ottava);
    return item;
  }

  static Item pickup(LunaParser.PickupContext pickup) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.pickup = Optional.of(pickup);
    return item;
  }

  static Item timeStyle(LunaParser.TimeStyleContext timeStyle) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.timeStyle = Optional.of(timeStyle);
    return item;
  }

  static Item accidentalStyle(LunaParser.AccidentalStyleContext style) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.accidentalStyle = Optional.of(style);
    return item;
  }

  static Item headMerge(LunaParser.HeadMergeContext merge) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.headMerge = Optional.of(merge);
    return item;
  }

  static Item staffLook(StaffLook look) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.staffLook = Optional.of(look);
    return item;
  }

  static Item passingStaff(PassingStaff staff) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.passingStaff = Optional.of(staff);
    return item;
  }

  static Item instrument(LunaParser.InstrumentContext instrument) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.instrument = Optional.of(instrument);
    return item;
  }

  static Item transposition(LunaParser.TranspositionContext transposition) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.transposition = Optional.of(transposition);
    return item;
  }

  static Item beamChange(LunaParser.BeamChangeContext beamChange) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.beamChange = Optional.of(beamChange);
    return item;
  }

  static Item arpeggioChange(LunaParser.ArpeggioChangeContext arpeggioChange) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.arpeggioChange = Optional.of(arpeggioChange);
    return item;
  }

  static Item tabChange(LunaParser.TabChangeContext tabChange) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.tabChange = Optional.of(tabChange);
    return item;
  }

  /**
   * @param event a skip that lasts as long as the figures; empty for what is between them
   */
  static Item figures(LunaParser.FigureEventContext figures, Optional<Event> event) {
    Item item = new Item(event, new MarkTokenGroup(), Optional.<Token>empty());
    item.figures = Optional.of(figures);
    return item;
  }

  static Item nameChange(LunaParser.NameChangeContext nameChange) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.nameChange = Optional.of(nameChange);
    return item;
  }

  static Item cadenza(Token cadenza) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.cadenza = Optional.of(cadenza);
    return item;
  }

  static Item lineBreak(Token lineBreak) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.lineBreak = Optional.of(lineBreak);
    return item;
  }

  static Item breath(Token breath) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.breath = Optional.of(breath);
    return item;
  }

  static Item barline(LunaParser.BarlineContext barline) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.barline = Optional.of(barline);
    return item;
  }

  static Item tempo(TempoMark tempo) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.tempo = Optional.of(tempo);
    return item;
  }

  static Item markLook(Token change) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.markLook = Optional.of(change);
    return item;
  }

  static Item rehearsalMark(LunaParser.RehearsalMarkContext rehearsalMark) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.rehearsalMark = Optional.of(rehearsalMark);
    return item;
  }

  static Item chordStyle(Token chordStyle) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.chordStyle = Optional.of(chordStyle);
    return item;
  }

  static Item jumpSign(LunaParser.JumpSignContext jumpSign) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.jumpSign = Optional.of(jumpSign);
    return item;
  }

  static Item startWords(LunaParser.StartWordsContext startWords) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.startWords = Optional.of(startWords);
    return item;
  }

  static Item endWords(LunaParser.EndWordsContext endWords) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.endWords = Optional.of(endWords);
    return item;
  }

  static Item jump(LunaParser.JumpContext jump) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.jump = Optional.of(jump);
    return item;
  }

  static Item key(KeyMark key) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.key = Optional.of(key);
    return item;
  }

  static Item clef(LunaParser.ClefContext clef) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.clef = Optional.of(clef);
    return item;
  }

  static Item passing(PassingVoice voice) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.passing = Optional.of(voice);
    return item;
  }

  static Item voiceNumber(Token number) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.voiceNumber = Optional.of(number);
    return item;
  }

  static Item meeting(Token meeting) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.meeting = Optional.of(meeting);
    return item;
  }

  static Item direction(Token direction) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.direction = Optional.of(direction);
    return item;
  }

  /** The same \stemUp or \change again, as it also holds for this part of its voice */
  Item goingOn() {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.direction = direction;
    item.staffChange = staffChange;
    item.goesOn = true;
    return item;
  }

  boolean isOuterEdge() {
    return isVoicesEdge && !isCut && !isSameVoice;
  }

  boolean isRepeat() {
    return repeatStart.isPresent()
        || repeatEnd.isPresent()
        || endingStart.isPresent()
        || isEndingEnd;
  }

  boolean startsCadenza() {
    return cadenza.isPresent() && cadenza.get().getText().endsWith("On");
  }

  boolean endsCadenza() {
    return cadenza.isPresent() && !startsCadenza();
  }

  /** Whether it belongs to the note or rest before it, or to the barline after that one */
  boolean isAfterNote() {
    boolean isAtBarline = barCheck.isPresent() || barline.isPresent() || lineBreak.isPresent();
    boolean isAtNote = afterGrace.isPresent() || breath.isPresent() || endsCadenza();
    boolean isJump = jumpSign.isPresent() || jump.isPresent();
    return isAtBarline || isAtNote || isJump || endWords.isPresent();
  }

  static Item partsStart(PartPair parts) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.partsStart = Optional.of(parts);
    return item;
  }

  static Item partsEnd() {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.isPartsEnd = true;
    return item;
  }

  static Item staffChange(StaffMove staffChange) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.staffChange = Optional.of(staffChange);
    return item;
  }

  static Item time(LunaParser.TimeSignatureContext time) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.time = Optional.of(time);
    return item;
  }

  static Item grace(GraceMark grace, List<Item> smallNotes) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.grace = Optional.of(grace);
    item.smallNotes = Optional.of(smallNotes);
    return item;
  }

  static Item afterGrace(Grace afterGrace, List<Item> smallNotes) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.afterGrace = Optional.of(afterGrace);
    item.smallNotes = Optional.of(smallNotes);
    return item;
  }

  static Item voicesStart(List<List<Item>> otherVoices) {
    Item item = voicesEnd();
    item.otherVoices = otherVoices;
    return item;
  }

  static Item voicesEnd() {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.isVoicesEdge = true;
    return item;
  }

  static Item repeatStart(LunaParser.RepeatContext repeat) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.repeatStart = Optional.of(repeat);
    return item;
  }

  static Item repeatEnd(LunaParser.RepeatContext repeat) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.repeatEnd = Optional.of(repeat);
    return item;
  }

  static Item endingStart(LunaParser.EndingsContext endings, Ending ending) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.endings = Optional.of(endings);
    item.endingStart = Optional.of(ending);
    return item;
  }

  static Item fine(Token fine, boolean isPassFine) {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.fine = Optional.of(fine);
    item.isPassFine = isPassFine;
    return item;
  }

  static Item endingEnd() {
    Item item = new Item(Optional.<Event>empty(), new MarkTokenGroup(), Optional.<Token>empty());
    item.isEndingEnd = true;
    return item;
  }

  Item inTuplet(Token token, Tuplet tuplet, int ticks) {
    return withLength(event.get().length.inTuplet(tuplet).lasting(ticks), Optional.of(token));
  }

  /** The same in the same tuplet, if any, but with another length */
  Item withLength(Length length) {
    return withLength(length, tuplet);
  }

  /** The same once more, as another item */
  Item again() {
    Item item = withLength(event.get().length);
    item.joined = joined;
    item.written = written;
    item.partVoice = partVoice;
    item.partWords = partWords;
    return item;
  }

  private Item withLength(Length length, Optional<Token> tuplet) {
    Item item = new Item(Optional.of(event.get().withLength(length)), marks, tuplet);
    item.isChord = isChord;
    item.repeat = repeat;
    item.hasNoNumber = hasNoNumber;
    item.isInOtherVoice = isInOtherVoice;
    item.endsVoice = endsVoice;
    item.voiceName = voiceName;
    item.keepsPlace = keepsPlace;
    return item;
  }

  /** The same note or rest in a voice of a \partCombine, with these words over it, if any */
  Item inPart(PartVoice voice, Optional<String> words) {
    return inPart(event.get(), marks, voice, words);
  }

  /** The same, but with this event and these marks in place of its own */
  Item inPart(Event event, MarkTokenGroup marks, PartVoice voice, Optional<String> words) {
    Item item = new Item(Optional.of(event), marks, tuplet);
    item.isChord = isChord;
    item.partVoice = Optional.of(voice);
    item.partWords = words;
    return item;
  }

  /** This event in the place of the one that is here, in the same voice and tuplet */
  Item withEvent(Event other, MarkTokenGroup marks) {
    Item item = new Item(Optional.of(other), marks, tuplet);
    item.isChord = other instanceof Note && ((Note) other).pitches.size() > 1;
    item.takeVoice(this);
    return item;
  }

  /** Makes it a part of the voice that the other one is in */
  void takeVoice(Item other) {
    voiceName = other.voiceName;
    isInOtherVoice = other.isInOtherVoice;
  }

  int ticks() {
    return event.isPresent() ? event.get().ticks() : 0;
  }

  /** One for a note, more for a chord, and none for anything else */
  List<Pitch> pitches() {
    if (event.isPresent() && event.get() instanceof Note) {
      return ((Note) event.get()).pitches;
    }
    return new ArrayList<Pitch>();
  }

  boolean isNote() {
    return event.isPresent() && event.get() instanceof Note;
  }

  boolean isRest() {
    return event.isPresent() && event.get() instanceof Music.Rest;
  }

  boolean isSkip() {
    return event.isPresent() && event.get() instanceof Music.Skip;
  }

  boolean isBarRest() {
    return event.isPresent() && event.get() instanceof Music.BarRest;
  }

  boolean isAgain() {
    return event.isPresent() && event.get() instanceof Music.Again;
  }

  static boolean hasEvent(List<Item> items) {
    for (Item item : items) {
      if (item.event.isPresent()) {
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
