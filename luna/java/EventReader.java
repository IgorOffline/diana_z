package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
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
      StaffCheck.checkDynamics(items);
    }
    StaffCheck.checkStaffChanges(items, settings.index, settings);
    StaffCheck.checkKeysAndClefs(items, settings);
    StaffCheck.checkOttavas(items);
    StaffCheck.checkStyles(items);
    StaffCheck.checkSounds(items, false);
    StaffCheck.checkSounds(items, true);
    LineCheck.checkGraces(items);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    SpanCheck.checkLines(items);
    SpanCheck.checkBeams(items, bars, bars.start);
    SpanCheck.checkHairpins(items);
    SpanCheck.checkMelismas(items);
    SpanCheck.checkPedals(items, "\\sustainOn", "\\sustainOff");
    SpanCheck.checkPedals(items, "\\sostenutoOn", "\\sostenutoOff");
    SpanCheck.checkPedals(items, "\\unaCorda", "\\treCorde");
    List<Event> checked = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    int position = 0;
    Token lastMark = null;
    Token lastWords = null;
    Token lastSign = null;
    // The \fine that the music ends at, after which nothing may be played, and why
    Token endsAt = null;
    String whyEnds = null;
    Token lastFine = null;
    TreeMap<Integer, Token> fines = new TreeMap<Integer, Token>();
    if (!settings.isDynamics) {
      musicReader.finesOfStaves.add(fines);
    }
    int staff = settings.index;
    boolean isInVoices = false;
    // Where the staff goes on after several voices
    int staffAround = staff;
    HandDirection around = new HandDirection(false);
    HandDirection directions = around;
    // The repeats with signs that are open here, where each one starts, and how many endings each
    // of them has had
    List<LunaParser.RepeatContext> openRepeats = new ArrayList<LunaParser.RepeatContext>();
    List<Integer> repeatPositions = new ArrayList<Integer>();
    List<Integer> endingCounts = new ArrayList<Integer>();
    Ending ending = null;
    for (Item item : items) {
      if (item.rehearsalMark != null) {
        lastMark = item.rehearsalMark.start;
        changes.mark = musicReader.sharedReader.sharedMark(item.rehearsalMark, position);
      } else if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.key != null) {
        changes.key = item.key.key;
      } else if (item.clef != null) {
        changes.clef = SymbolReader.clef(item.clef);
      } else if (item.staffChange != null) {
        staff = StaffCheck.place(item.staffChange, settings);
        changes.staff = staff;
      } else if (item.time != null) {
        changes.time = SymbolReader.time(item.time);
      } else if (item.pickup != null && position > 0) {
        changes.partial = SymbolReader.written(item.pickup.length());
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = directions.withLook(item.grace.grace);
        noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
      } else if (!item.otherVoices.isEmpty()) {
        staffAround = staff;
        directions = item.isSameVoice ? around.inVoices() : new HandDirection(true);
        around.endOnce();
        isInVoices = !item.isSameVoice;
        int start = bars.start + position;
        for (List<Item> voice : item.wholeVoices) {
          checkOtherVoice(voice, bars, start);
        }
        for (List<Item> voice : item.otherVoices) {
          List<Event> events = otherVoice(voice, bars, start, staff, settings);
          changes.otherVoices.add(events);
          if (events.get(0).changes.grace != null) {
            noteGrace(position, changes.mark == null ? null : lastMark, lastSign);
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
          changes.staff = staff;
        }
      } else if (item.repeatStart != null) {
        changes.repeatStarts++;
        openRepeats.add(item.repeatStart);
        repeatPositions.add(position);
        endingCounts.add(0);
        if (RepeatReader.isSegno(item.repeatStart)) {
          changes.bySegno = true;
          if (position > 0) {
            lastSign = item.repeatStart.kind;
            SharedReader.checkSegnoPlace(lastSign, "a \\repeat segno", position, bars);
            checked.get(checked.size() - 1).changes.sign =
                musicReader.sharedReader.sharedSign("Segno", 0, lastSign, position);
          }
        }
      } else if (item.repeatEnd != null) {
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
      } else if (item.endingStart != null) {
        changes.ending = item.endingStart;
        ending = item.endingStart;
        LunaParser.RepeatContext repeat = openRepeats.get(openRepeats.size() - 1);
        int endingCount = endingCounts.get(endingCounts.size() - 1) + 1;
        endingCounts.set(endingCounts.size() - 1, endingCount);
        if (RepeatReader.isSegno(repeat)) {
          changes.bySegno = true;
          lastSign = repeat.kind;
          SharedReader.checkSegnoPlace(lastSign, "an ending of a \\repeat segno", position, bars);
          checked.get(checked.size() - 1).changes.sign =
              musicReader.sharedReader.sharedSign("Coda", endingCount, lastSign, position);
        }
      } else if (item.isEndingEnd) {
        Event last = checked.get(checked.size() - 1);
        last.changes.endingEnds++;
        LunaParser.RepeatContext repeat = openRepeats.get(openRepeats.size() - 1);
        if (RepeatReader.isSegno(repeat)) {
          last.changes.bySegno = true;
          // A \repeat segno has no other one in it, so this is the ending that started last
          if (ending.goesBack()) {
            boolean isAtStart = repeatPositions.get(repeatPositions.size() - 1) == 0;
            SharedReader.addJumpWords(repeat, ending.count(), true, isAtStart, checked);
          }
        }
      } else if (item.ottava != null) {
        changes.ottava = SymbolReader.octaves(item.ottava);
      } else if (item.startsCadenza()) {
        changes.startsCadenza = true;
      } else if (item.endsCadenza()) {
        checked.get(checked.size() - 1).changes.endsCadenza = true;
      } else if (item.timeStyle != null) {
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.accidentalStyle != null) {
        changes.accidentalStyle =
            SymbolReader.accidentalStyle(item.accidentalStyle, settings.isInPiano);
      } else if (item.staffLook != null) {
        item.staffLook.checkAfter(changes.grace);
        changes.staffSigns.add(item.staffLook.change);
      } else if (item.instrument != null) {
        changes.instrument = InstrumentReader.instrument(item.instrument);
      } else if (item.transposition != null) {
        changes.transposition = SymbolReader.absolute(item.transposition.pitch());
      } else if (item.lineBreak != null) {
        SharedReader.addLineBreak(item.lineBreak, checked);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        SharedReader.checkSignPlace(lastSign, position, bars);
        checked.get(checked.size() - 1).changes.sign =
            musicReader.sharedReader.sharedSign(item.jumpSign, position);
      } else if (item.startWords != null) {
        lastWords = item.startWords.start;
        SharedReader.checkOnlyWords(musicReader.startWords, lastWords, position);
        changes.startWords = SharedReader.words(item.startWords.words, item.startWords.markup());
      } else if (item.endWords != null) {
        musicReader.sharedReader.addEndWords(item.endWords, position, checked);
      } else if (item.jump != null) {
        musicReader.sharedReader.addJump(item.jump, position, checked);
      } else if (item.breath != null) {
        SharedReader.addBreath(item.breath, checked);
      } else if (item.afterGrace != null) {
        checked.get(checked.size() - 1).changes.afterGrace = directions.withLook(item.afterGrace);
      } else if (item.fine != null) {
        SharedReader.addFine(item, checked);
        lastFine = item.fine;
        fines.put(position, item.fine);
        if (!item.isPassFine) {
          endsAt = item.fine;
          whyEnds = "the music ends at this \\fine: nothing can come after it";
        }
      } else if (item.barline != null) {
        ChangeGroup last = checked.get(checked.size() - 1).changes;
        // A \section after a \fine leaves its final barline
        if (!last.isFine || item.barline.SECTION() == null) {
          last.barline = SymbolReader.barline(item.barline);
        }
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.beamChange != null && BeamReader.isForVoice(item.beamChange)) {
        directions.changeBeams(item.beamChange);
      } else if (item.event != null) {
        if (endsAt != null) {
          throw CompileError.at(endsAt, whyEnds);
        }
        directions.addTo(item.event, changes);
        Event event = item.event.withChanges(changes);
        event.isInVoices = isInVoices;
        directions.addLook(event);
        checked.add(event);
        changes = new ChangeGroup();
        lastSign = null;
        position += item.ticks();
      }
    }
    if (changes.mark != null) {
      throw CompileError.at(
          lastMark, "nothing is played at this \\mark: a note or rest must follow");
    }
    if (changes.startWords != null) {
      throw CompileError.at(
          lastWords,
          "nothing is played at this \\textMark: a note or rest must follow, or use \\textEndMark");
    }
    return checked;
  }

  private static void checkOtherVoice(List<Item> items, BarCounter bars, int start) {
    BarCheck.checkBars(items, bars, start);
    items = BarCheck.withBars(items, bars, start);
    LineCheck.checkGraces(items);
    SpanCheck.checkBeams(items, bars, start);
    LineCheck.checkTies(items);
    LineCheck.checkSlides(items);
    LineCheck.checkSlurs(items);
    SpanCheck.checkLines(items);
    SpanCheck.checkHairpins(items);
    SpanCheck.checkMelismas(items);
  }

  /**
   * The events of a voice next to the first one, or of a part of it, that starts at this position
   *
   * @param staff the staff where all voices start
   */
  private List<Event> otherVoice(
      List<Item> items, BarCounter bars, int start, int staff, StaffSetup settings) {
    items = BarCheck.withBars(items, bars, start);
    List<Event> events = new ArrayList<Event>();
    ChangeGroup changes = new ChangeGroup();
    if (staff != settings.index) {
      changes.staff = staff;
    }
    HandDirection directions = new HandDirection(true);
    Token lastMark = null;
    Token lastSign = null;
    int position = start - bars.start;
    for (Item item : items) {
      if (item.rehearsalMark != null) {
        lastMark = item.rehearsalMark.start;
        changes.mark = musicReader.sharedReader.sharedMark(item.rehearsalMark, position);
      } else if (item.tempo != null) {
        changes.tempo = item.tempo.tempo;
      } else if (item.startWords != null) {
        SharedReader.checkOnlyWords(musicReader.startWords, item.startWords.start, position);
        changes.startWords = SharedReader.words(item.startWords.words, item.startWords.markup());
      } else if (item.endWords != null) {
        musicReader.sharedReader.addEndWords(item.endWords, position, events);
      } else if (item.jump != null) {
        musicReader.sharedReader.addJump(item.jump, position, events);
      } else if (item.jumpSign != null) {
        lastSign = item.jumpSign.start;
        SharedReader.checkSignPlace(lastSign, position, bars);
        events.get(events.size() - 1).changes.sign =
            musicReader.sharedReader.sharedSign(item.jumpSign, position);
      } else if (item.timeStyle != null) {
        changes.numericTimes = item.timeStyle.NUMERIC_TIMES() != null;
      } else if (item.accidentalStyle != null) {
        changes.accidentalStyle =
            SymbolReader.accidentalStyle(item.accidentalStyle, settings.isInPiano);
      } else if (item.staffLook != null) {
        item.staffLook.checkAfter(changes.grace);
        changes.staffSigns.add(item.staffLook.change);
      } else if (item.instrument != null) {
        changes.instrument = InstrumentReader.instrument(item.instrument);
      } else if (item.transposition != null) {
        changes.transposition = SymbolReader.absolute(item.transposition.pitch());
      } else if (item.grace != null) {
        directions.checkBefore(item.grace);
        changes.grace = directions.withLook(item.grace.grace);
        noteGrace(position, lastMark, lastSign);
      } else if (item.staffChange != null) {
        changes.staff = StaffCheck.place(item.staffChange, settings);
      } else if (item.clef != null) {
        changes.clef = SymbolReader.clef(item.clef);
      } else if (item.key != null) {
        changes.key = item.key.key;
      } else if (item.time != null) {
        changes.time = SymbolReader.time(item.time);
      } else if (item.ottava != null) {
        changes.ottava = SymbolReader.octaves(item.ottava);
      } else if (item.lineBreak != null) {
        SharedReader.addLineBreak(item.lineBreak, events);
      } else if (item.barline != null) {
        events.get(events.size() - 1).changes.barline = SymbolReader.barline(item.barline);
      } else if (item.breath != null) {
        SharedReader.addBreath(item.breath, events);
      } else if (item.afterGrace != null) {
        events.get(events.size() - 1).changes.afterGrace = directions.withLook(item.afterGrace);
      } else if (item.direction != null) {
        directions.change(item.direction, item.goesOn);
      } else if (item.beamChange != null && BeamReader.isForVoice(item.beamChange)) {
        directions.changeBeams(item.beamChange);
      } else if (item.event != null) {
        directions.addTo(item.event, changes);
        Event event = item.event.withChanges(changes);
        directions.addLook(event);
        events.add(event);
        changes = new ChangeGroup();
        lastMark = null;
        lastSign = null;
        position += item.ticks();
      }
    }
    return events;
  }

  /**
   * Checks the \mark and the \segnoMark or \codaMark right before grace notes at this tick; each is
   * null when there is none
   */
  private void noteGrace(int position, Token mark, Token sign) {
    if (mark != null) {
      SharedMark shared = musicReader.rehearsalMarks.get(position);
      shared.isBeforeGrace = true;
      SharedReader.checkMarkAndGrace(shared, mark);
    }
    if (sign != null) {
      SharedSign shared = musicReader.jumpSigns.get(position);
      shared.isBeforeGrace = true;
      SharedReader.checkSignAndGrace(shared, sign);
    }
  }
}
