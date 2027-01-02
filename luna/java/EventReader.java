package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.Event;
import luna.Sheet.ChangeGroup;
import luna.Sheet.Ending;
import org.antlr.v4.runtime.Token;

/**
 * Reads the events of a staff for MusicReader, once everything about them is checked, with the
 * voices that pass through others and the grace notes of their notes
 */
final class EventReader {

  private final MusicReader musicReader;

  EventReader(MusicReader musicReader) {
    this.musicReader = musicReader;
  }

  /**
   * The events of these items, once everything about them is checked
   *
   * @param settings the \key and \clef before all of them, if any
   */
  List<Event> events(List<Item> items, BarCounter bars, StaffSetup settings) {
    StaffCheck.checkAutoChanges(items, settings);
    PartCombineLook.checkBefore(items);
    BarCheck.checkBars(items, bars, bars.start);
    items = BarCheck.withBars(items, bars, bars.start);
    musicReader.sharedReader.checkTempos(items);
    if (settings.isForDrums) {
      StaffCheck.checkDrumStaff(items, settings);
    }
    if (settings.isRhythmic) {
      StaffCheck.checkRhythmicStaff(items);
    }
    if (settings.isDynamics) {
      StaffCheck.hideRests(items);
      StaffCheck.removeKeys(items);
      StaffCheck.checkDynamics(items);
    }
    if (settings.tuning.isPresent()) {
      TabReader.addFrets(items, settings);
    } else {
      TabReader.checkOtherStaff(items, settings);
    }
    StaffCheck.checkStaffChanges(items, settings.index, settings);
    StaffCheck.checkKeysAndClefs(items, settings);
    StaffCheck.checkOttavas(items);
    VoiceJoin.joinNext(items);
    StaffCheck.checkStyles(items);
    StaffCheck.checkSounds(items, false);
    StaffCheck.checkSounds(items, true);
    LineCheck.checkGraces(items);
    LineCheck.checkTies(items);
    if (settings.isFullTab) {
      TabReader.checkTies(items);
    }
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    SpanCheck.checkLines(items);
    SpanCheck.checkBeams(items);
    SpanCheck.checkHairpins(items);
    SpanCheck.checkMelismas(items);
    SpanCheck.checkPedals(items, "\\sustainOn", "\\sustainOff");
    SpanCheck.checkPedals(items, "\\sostenutoOn", "\\sostenutoOff");
    SpanCheck.checkPedals(items, "\\unaCorda", "\\treCorde");
    List<Event> checked = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    if (!settings.isDynamics) {
      changes.accidentalStyle = settings.pianoStyle;
    }
    int position = 0;
    Optional<Token> lastMark = Optional.empty();
    Optional<Token> lastWords = Optional.empty();
    Optional<Token> lastSign = Optional.empty();
    // The \fine that the music ends at, after which nothing may be played, and why
    Optional<Token> endsAt = Optional.empty();
    String whyEnds = "";
    Optional<Token> lastFine = Optional.empty();
    TreeMap<Integer, Token> fines = new TreeMap<Integer, Token>();
    if (!settings.isDynamics) {
      musicReader.finesOfStaves.add(fines);
    }
    int staff = settings.index;
    boolean isInVoices = false;
    // Where the staff goes on after several voices
    int staffAround = staff;
    HandDirection around = HandDirection.ofStaff(settings);
    HandDirection directions = around;
    // The open repeats with signs, where each starts, and how many endings each has had
    List<LunaParser.RepeatContext> openRepeats = new ArrayList<LunaParser.RepeatContext>();
    List<Integer> repeatPositions = new ArrayList<Integer>();
    List<Integer> endingCounts = new ArrayList<Integer>();
    Optional<Ending> ending = Optional.empty();
    // What holds for the staff around a \partCombine does not hold for the voices in it
    HandDirection outside = around;
    Optional<PartVoice> lastPart = Optional.empty();
    for (Item item : items) {
      if (item.rehearsalMark.isPresent()) {
        lastMark = Optional.of(item.rehearsalMark.get().start);
        changes.mark =
            Optional.of(musicReader.sharedReader.sharedMark(item.rehearsalMark.get(), position));
      } else if (item.markLook.isPresent()) {
        musicReader.addLook(item.markLook.get(), position, settings);
      } else if (item.tempo.isPresent()) {
        changes.tempo = Optional.of(item.tempo.get().tempo);
      } else if (item.key.isPresent()) {
        changes.key = Optional.of(item.key.get().key);
      } else if (item.clef.isPresent()) {
        changes.clef = Optional.of(SymbolReader.clef(item.clef.get()));
      } else if (item.staffChange.isPresent()) {
        staff = StaffCheck.place(item.staffChange.get(), settings);
        changes.staff = Optional.of(staff);
      } else if (item.time.isPresent()) {
        changes.time = Optional.of(SymbolReader.time(item.time.get()));
      } else if (item.pickup.isPresent() && position > 0) {
        changes.partial =
            Optional.of(BarPlace.rest(item.pickup.get(), bars.time(bars.start + position)));
      } else if (item.grace.isPresent()) {
        directions.checkBefore();
        changes.grace = Optional.of(directions.withLook(item.grace.get().grace));
        noteGrace(
            position, changes.mark.isPresent() ? lastMark : Optional.<Token>empty(), lastSign);
      } else if (!item.otherVoices.isEmpty()) {
        staffAround = staff;
        directions = item.isSameVoice ? around.inVoices() : around.newVoice();
        around.endOnce();
        isInVoices = !item.isSameVoice;
        changes.hasInnerVoices = item.hasInnerVoices;
        changes.goesOnInVoices = item.isSameVoice;
        int start = bars.start + position;
        for (List<Item> voice : item.wholeVoices) {
          checkOtherVoice(voice, bars, start);
        }
        for (List<Item> voice : item.otherVoices) {
          List<Event> events = otherVoice(voice, bars, start, staff, settings, around.newVoice());
          changes.otherVoices.add(events);
          if (events.get(0).changes.grace.isPresent()) {
            noteGrace(
                position, changes.mark.isPresent() ? lastMark : Optional.<Token>empty(), lastSign);
          }
        }
      } else if (item.isVoicesEdge) {
        isInVoices = false;
        if (item.isSameVoice) {
          around = directions.afterVoices();
        }
        directions = around;
        if (staff != staffAround && !item.isSameVoice) {
          staff = staffAround;
          changes.staff = Optional.of(staff);
        }
      } else if (item.partsStart.isPresent()) {
        for (List<Item> part : item.partsStart.get().both()) {
          checkOtherVoice(part, bars, bars.start + position);
        }
        outside = around;
        outside.endOnce();
        around = outside.newPart();
        directions = around;
      } else if (item.isPartsEnd) {
        around = outside;
        directions = around;
      } else if (item.repeatStart.isPresent()) {
        changes.repeatStarts++;
        openRepeats.add(item.repeatStart.get());
        repeatPositions.add(position);
        endingCounts.add(0);
        if (RepeatReader.isSegno(item.repeatStart.get())) {
          changes.bySegno = true;
          if (position > 0) {
            Token kind = item.repeatStart.get().kind;
            lastSign = Optional.of(kind);
            SharedReader.checkSegnoPlace(kind, "a \\repeat segno", position, bars);
            checked.get(checked.size() - 1).changes.sign =
                Optional.of(musicReader.sharedReader.sharedSign("Segno", 0, kind, position));
          }
        }
      } else if (item.repeatEnd.isPresent()) {
        LunaParser.RepeatContext repeat = openRepeats.remove(openRepeats.size() - 1);
        boolean isAtStart = repeatPositions.remove(repeatPositions.size() - 1) == 0;
        int endingCount = endingCounts.remove(endingCounts.size() - 1);
        Event last = checked.get(checked.size() - 1);
        if (endingCount == 0) {
          last.changes.passes.add(RepeatReader.passes(repeat));
        }
        if (RepeatReader.isSegno(repeat)) {
          last.changes.bySegno = true;
          if (endingCount == 0) {
            int times = RepeatReader.passes(repeat) - 1;
            SharedReader.addJumpWords(repeat, times, false, isAtStart, checked);
          }
          if (RepeatReader.hasFine(repeat)) {
            endsAt = lastFine;
            whyEnds =
                "the music ends at this \\fine, in the last pass: nothing can come after the"
                    + " \\repeat segno that has it";
          }
        }
      } else if (item.endingStart.isPresent()) {
        changes.ending = item.endingStart;
        ending = item.endingStart;
        LunaParser.RepeatContext repeat = openRepeats.get(openRepeats.size() - 1);
        int endingCount = endingCounts.get(endingCounts.size() - 1) + 1;
        endingCounts.set(endingCounts.size() - 1, endingCount);
        if (RepeatReader.isSegno(repeat)) {
          changes.bySegno = true;
          lastSign = Optional.ofNullable(repeat.kind);
          SharedReader.checkSegnoPlace(
              repeat.kind, "an ending of a \\repeat segno", position, bars);
          checked.get(checked.size() - 1).changes.sign =
              Optional.of(
                  musicReader.sharedReader.sharedSign("Coda", endingCount, repeat.kind, position));
        }
      } else if (item.isEndingEnd) {
        Event last = checked.get(checked.size() - 1);
        last.changes.endingEnds++;
        LunaParser.RepeatContext repeat = openRepeats.get(openRepeats.size() - 1);
        if (RepeatReader.isSegno(repeat)) {
          last.changes.bySegno = true;
          // A \repeat segno has no other one in it, so this is the ending that started last
          if (ending.get().goesBack()) {
            boolean isAtStart = repeatPositions.get(repeatPositions.size() - 1) == 0;
            SharedReader.addJumpWords(repeat, ending.get().count(), true, isAtStart, checked);
          }
        }
      } else if (item.ottava.isPresent()) {
        changes.ottava = Optional.of(SymbolReader.octaves(item.ottava.get()));
        musicReader.ottavaPadding.addBracket(changes, position, settings);
      } else if (item.startsCadenza()) {
        changes.startsCadenza = true;
      } else if (item.endsCadenza()) {
        checked.get(checked.size() - 1).changes.endsCadenza = true;
      } else if (item.timeStyle.isPresent()) {
        changes.takeTimes(item.timeStyle.get());
      } else if (item.accidentalStyle.isPresent()) {
        changes.accidentalStyle =
            Optional.of(SymbolReader.accidentalStyle(item.accidentalStyle.get(), settings));
      } else if (item.staffLook.isPresent()) {
        item.staffLook.get().checkAfter(changes.grace);
        changes.staffSigns.addAll(item.staffLook.get().changes);
      } else if (item.headMerge.isPresent()) {
        changes.addMerge(item.headMerge.get().start);
      } else if (item.instrument.isPresent()) {
        changes.instrument = Optional.of(InstrumentReader.ofStaff(item.instrument.get()));
      } else if (item.transposition.isPresent()) {
        changes.transposition =
            Optional.of(SymbolReader.absolute(item.transposition.get().pitch()));
      } else if (item.lineBreak.isPresent()) {
        SharedReader.addLineBreak(item.lineBreak.get(), checked);
      } else if (item.jumpSign.isPresent()) {
        lastSign = Optional.of(item.jumpSign.get().start);
        SharedReader.checkSignPlace(item.jumpSign.get().start, position, bars);
        checked.get(checked.size() - 1).changes.sign =
            Optional.of(musicReader.sharedReader.sharedSign(item.jumpSign.get(), position));
      } else if (item.startWords.isPresent()) {
        lastWords = Optional.of(item.startWords.get().start);
        SharedReader.checkOnlyWords(musicReader.startWords, item.startWords.get().start, position);
        changes.startWords =
            Optional.of(
                SharedReader.words(item.startWords.get().words, item.startWords.get().markup()));
      } else if (item.endWords.isPresent()) {
        musicReader.sharedReader.addEndWords(item.endWords.get(), position, checked);
      } else if (item.jump.isPresent()) {
        musicReader.sharedReader.addJump(item.jump.get(), position, checked);
      } else if (item.breath.isPresent()) {
        SharedReader.addBreath(item.breath.get(), checked);
      } else if (item.afterGrace.isPresent()) {
        checked.get(checked.size() - 1).changes.afterGrace =
            Optional.of(directions.withLook(item.afterGrace.get()));
      } else if (item.fine.isPresent()) {
        SharedReader.addFine(item, checked);
        lastFine = item.fine;
        fines.put(position, item.fine.get());
        if (!item.isPassFine) {
          endsAt = item.fine;
          whyEnds = "the music ends at this \\fine: nothing can come after it";
        }
      } else if (item.barline.isPresent()) {
        ChangeGroup last = checked.get(checked.size() - 1).changes;
        // A \section after a \fine leaves its final barline
        if (!last.isFine || !Tree.has(item.barline.get().SECTION())) {
          last.barline = Optional.of(SymbolReader.barline(item.barline.get()));
        }
      } else if (item.direction.isPresent()) {
        if (!PedalPlace.isWithoutEffect(item.direction.get(), settings)) {
          directions.change(item.direction.get(), item.goesOn);
        }
      } else if (item.beamChange.isPresent() && BeamReader.isForVoice(item.beamChange.get())) {
        directions.changeBeams(item.beamChange.get());
      } else if (item.event.isPresent()) {
        if (endsAt.isPresent()) {
          throw CompileError.at(endsAt.get(), whyEnds);
        }
        directions.addTo(item.event.get(), changes);
        Event event = item.event.get().withChanges(changes);
        event.voiceName = item.voiceName;
        event.isInVoices = isInVoices;
        PartCombineLook.addTo(event, item, isInVoices, lastPart);
        lastPart = item.partVoice;
        directions.addLook(event);
        ScriptOrder.check(event, item.marks);
        musicReader.pedalStyle.addEvent(event, position, settings);
        checked.add(event);
        changes = new ChangeGroup();
        lastSign = Optional.empty();
        position += item.ticks();
      }
    }
    musicReader.sharedReader.addEndMark(changes.mark, lastMark, position, checked);
    musicReader.musicEnd = Math.max(musicReader.musicEnd, position);
    if (changes.startWords.isPresent()) {
      throw CompileError.at(
          lastWords.get(),
          "nothing is played at this \\textMark: a note or rest must follow, or use \\textEndMark");
    }
    return checked;
  }

  private static void checkOtherVoice(List<Item> items, BarCounter bars, int start) {
    BarCheck.checkBars(items, bars, start);
    items = BarCheck.withBars(items, bars, start);
    SpanCheck.checkBeams(items);
    checkLines(items);
  }

  /** Checks what goes from note to note in one voice, wherever its bars are */
  static void checkLines(List<Item> items) {
    LineCheck.checkGraces(items);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    SpanCheck.checkLines(items);
    SpanCheck.checkHairpins(items);
    SpanCheck.checkMelismas(items);
  }

  /**
   * The events of a voice next to the first one, or of a part of it, that starts at this position
   */
  private List<Event> otherVoice(
      List<Item> items,
      BarCounter bars,
      int start,
      int staff,
      StaffSetup settings,
      HandDirection directions) {
    items = BarCheck.withBars(items, bars, start);
    List<Event> events = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    if (staff != settings.index) {
      changes.staff = Optional.of(staff);
    }
    Optional<Token> lastMark = Optional.empty();
    Optional<Token> lastSign = Optional.empty();
    int position = start - bars.start;
    Optional<PartVoice> lastPart = items.get(0).partVoice;
    for (Item item : items) {
      if (item.rehearsalMark.isPresent()) {
        lastMark = Optional.of(item.rehearsalMark.get().start);
        changes.mark =
            Optional.of(musicReader.sharedReader.sharedMark(item.rehearsalMark.get(), position));
      } else if (item.markLook.isPresent()) {
        musicReader.addLook(item.markLook.get(), position, settings);
      } else if (item.tempo.isPresent()) {
        changes.tempo = Optional.of(item.tempo.get().tempo);
      } else if (item.startWords.isPresent()) {
        SharedReader.checkOnlyWords(musicReader.startWords, item.startWords.get().start, position);
        changes.startWords =
            Optional.of(
                SharedReader.words(item.startWords.get().words, item.startWords.get().markup()));
      } else if (item.endWords.isPresent()) {
        musicReader.sharedReader.addEndWords(item.endWords.get(), position, events);
      } else if (item.jump.isPresent()) {
        musicReader.sharedReader.addJump(item.jump.get(), position, events);
      } else if (item.jumpSign.isPresent()) {
        lastSign = Optional.of(item.jumpSign.get().start);
        SharedReader.checkSignPlace(item.jumpSign.get().start, position, bars);
        events.get(events.size() - 1).changes.sign =
            Optional.of(musicReader.sharedReader.sharedSign(item.jumpSign.get(), position));
      } else if (item.timeStyle.isPresent()) {
        changes.takeTimes(item.timeStyle.get());
      } else if (item.accidentalStyle.isPresent()) {
        changes.accidentalStyle =
            Optional.of(SymbolReader.accidentalStyle(item.accidentalStyle.get(), settings));
      } else if (item.staffLook.isPresent()) {
        item.staffLook.get().checkAfter(changes.grace);
        changes.staffSigns.addAll(item.staffLook.get().changes);
      } else if (item.headMerge.isPresent()) {
        changes.addMerge(item.headMerge.get().start);
      } else if (item.instrument.isPresent()) {
        changes.instrument = Optional.of(InstrumentReader.ofStaff(item.instrument.get()));
      } else if (item.transposition.isPresent()) {
        changes.transposition =
            Optional.of(SymbolReader.absolute(item.transposition.get().pitch()));
      } else if (item.grace.isPresent()) {
        directions.checkBefore();
        changes.grace = Optional.of(directions.withLook(item.grace.get().grace));
        noteGrace(position, lastMark, lastSign);
      } else if (item.staffChange.isPresent()) {
        changes.staff = Optional.of(StaffCheck.place(item.staffChange.get(), settings));
      } else if (item.clef.isPresent()) {
        changes.clef = Optional.of(SymbolReader.clef(item.clef.get()));
      } else if (item.key.isPresent()) {
        changes.key = Optional.of(item.key.get().key);
      } else if (item.time.isPresent()) {
        changes.time = Optional.of(SymbolReader.time(item.time.get()));
      } else if (item.ottava.isPresent()) {
        changes.ottava = Optional.of(SymbolReader.octaves(item.ottava.get()));
        musicReader.ottavaPadding.addBracket(changes, position, settings);
      } else if (item.lineBreak.isPresent()) {
        SharedReader.addLineBreak(item.lineBreak.get(), events);
      } else if (item.barline.isPresent()) {
        events.get(events.size() - 1).changes.barline =
            Optional.of(SymbolReader.barline(item.barline.get()));
      } else if (item.breath.isPresent()) {
        SharedReader.addBreath(item.breath.get(), events);
      } else if (item.afterGrace.isPresent()) {
        events.get(events.size() - 1).changes.afterGrace =
            Optional.of(directions.withLook(item.afterGrace.get()));
      } else if (item.direction.isPresent()) {
        if (!PedalPlace.isWithoutEffect(item.direction.get(), settings)) {
          directions.change(item.direction.get(), item.goesOn);
        }
      } else if (item.beamChange.isPresent() && BeamReader.isForVoice(item.beamChange.get())) {
        directions.changeBeams(item.beamChange.get());
      } else if (item.event.isPresent()) {
        directions.addTo(item.event.get(), changes);
        if (item.keepsPlace && item.isNote() && !changes.shift.isPresent()) {
          changes.shift = Optional.of(0);
        }
        Event event = item.event.get().withChanges(changes);
        event.voiceName = item.voiceName;
        PartCombineLook.addTo(event, item, true, lastPart);
        lastPart = item.partVoice;
        directions.addLook(event);
        ScriptOrder.check(event, item.marks);
        musicReader.pedalStyle.addEvent(event, position, settings);
        events.add(event);
        changes = new ChangeGroup();
        lastMark = Optional.empty();
        lastSign = Optional.empty();
        position += item.ticks();
      }
    }
    musicReader.sharedReader.addEndMark(changes.mark, lastMark, position, events);
    return events;
  }

  /**
   * Checks the \mark and the \segnoMark or \codaMark right before grace notes at this tick; each is
   * empty when there is none
   */
  private void noteGrace(int position, Optional<Token> mark, Optional<Token> sign) {
    if (mark.isPresent()) {
      SharedMark shared = musicReader.rehearsalMarks.get(position);
      shared.isBeforeGrace = true;
      SharedReader.checkMarkAndGrace(shared, mark.get());
    }
    if (sign.isPresent()) {
      SharedSign shared = musicReader.jumpSigns.get(position);
      shared.isBeforeGrace = true;
      SharedReader.checkSignAndGrace(shared, sign.get());
    }
  }
}
