package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import luna.Marking.TextPart;
import luna.Music.Event;
import luna.Music.JumpSign;
import luna.Music.RehearsalMark;
import luna.Sheet.ChangeGroup;
import luna.Sheet.Time;
import org.antlr.v4.runtime.Token;

/**
 * Reads what all staves share, for MusicReader: rehearsal marks, segno and coda signs, words at the
 * end, jumps, fines, breath marks, tempos and line breaks
 */
final class SharedReader {

  private final MusicReader musicReader;

  SharedReader(MusicReader musicReader) {
    this.musicReader = musicReader;
  }

  /** The \mark at this tick; one that is there already, in any staff, must be the same */
  RehearsalMark sharedMark(LunaParser.RehearsalMarkContext ctx, int position) {
    RehearsalMark mark = rehearsalMark(ctx);
    SharedMark shared = musicReader.rehearsalMarks.get(position);
    if (shared == null) {
      musicReader.rehearsalMarks.put(position, new SharedMark(mark, ctx.start));
      return mark;
    }
    if (!shared.mark.isSame(mark)) {
      throw CompileError.at(
          ctx.start,
          "another \\mark is at the same time, on line "
              + shared.start.getLine()
              + ": all staves of a score share one");
    }
    shared.count++;
    checkMarkAndGrace(shared, ctx.start);
    return shared.mark;
  }

  /** In front of grace notes a \mark is a little earlier than one that is not */
  static void checkMarkAndGrace(SharedMark shared, Token start) {
    if (shared.count > 1 && shared.isBeforeGrace) {
      throw onlyOnce(start);
    }
  }

  static RehearsalMark rehearsalMark(LunaParser.RehearsalMarkContext ctx) {
    if (ctx.words != null) {
      return new RehearsalMark(MarkupReader.plain(ctx.words, new TextStyle()), 0);
    }
    if (ctx.markup() != null) {
      return new RehearsalMark(MarkupReader.parts(ctx.markup(), new TextStyle()), 0);
    }
    if (ctx.number == null) {
      return new RehearsalMark(null, 0);
    }
    return new RehearsalMark(null, markNumber(ctx.number, ctx.start, "an A"));
  }

  /** The number after a \mark, \segnoMark or \codaMark; {@code first} says what its 1 is */
  private static int markNumber(Token number, Token mark, String first) {
    String text = number.getText();
    boolean isTooLong = text.length() > String.valueOf(MusicReader.MAX_MARK).length();
    if (isTooLong || Integer.parseInt(text) < 1 || Integer.parseInt(text) > MusicReader.MAX_MARK) {
      throw CompileError.at(
          number,
          "a "
              + mark.getText()
              + " needs a number from 1, which is "
              + first
              + ", to "
              + MusicReader.MAX_MARK);
    }
    return Integer.parseInt(text);
  }

  /** The segno or coda of a \repeat segno is at a barline: what has it starts a bar */
  static void checkSegnoPlace(Token start, String what, int position, BarCounter bars) {
    int intoBar = bars.intoBar(bars.start + position);
    if (intoBar != 0) {
      Time time = bars.time(bars.start + position);
      throw CompileError.at(
          start,
          what
              + " starts a bar: this one starts "
              + BarCheck.fraction(intoBar, time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** A segno or coda sign is at a barline after some music; {@code start} is the word for it */
  static void checkSignPlace(Token start, int position, BarCounter bars) {
    String name = start.getText();
    if (position == 0) {
      throw CompileError.at(start, "a " + name + " comes after a bar of music, not at the start");
    }
    int intoBar = bars.intoBar(bars.start + position);
    if (intoBar != 0) {
      Time time = bars.time(bars.start + position);
      throw CompileError.at(
          start,
          "a "
              + name
              + " must be at the end of a bar: this one comes "
              + BarCheck.fraction(intoBar, time)
              + " into a "
              + time
              + " bar");
    }
  }

  /** The sign at this tick; one that is there already, in any staff, must be the same */
  JumpSign sharedSign(LunaParser.JumpSignContext ctx, int position) {
    String kind = ctx.kind.getType() == LunaLexer.SEGNO ? "Segno" : "Coda";
    int number = ctx.number == null ? 0 : markNumber(ctx.number, ctx.kind, "the first one");
    return sharedSign(kind, number, ctx.start, position);
  }

  /** The same for a sign of this kind and number, 0 for the next one, written at {@code start} */
  JumpSign sharedSign(String kind, int number, Token start, int position) {
    JumpSign sign = new JumpSign(kind, number);
    SharedSign shared = musicReader.jumpSigns.get(position);
    if (shared == null) {
      musicReader.jumpSigns.put(position, new SharedSign(sign, start));
      return sign;
    }
    if (!shared.sign.isSame(sign)) {
      throw CompileError.at(
          start,
          "another "
              + shared.start.getText()
              + " is at the same time, on line "
              + shared.start.getLine()
              + ": there is only one sign at a time");
    }
    shared.count++;
    checkSignAndGrace(shared, start);
    return shared.sign;
  }

  static void checkSignAndGrace(SharedSign shared, Token start) {
    if (shared.count > 1 && shared.isBeforeGrace) {
      throw onlyOnce(start);
    }
  }

  /**
   * Something that all staves share is there twice, and only one of the two is before grace notes
   */
  private static CompileError onlyOnce(Token start) {
    return CompileError.at(
        start,
        "there is another "
            + start.getText()
            + " here, and grace notes come after one of them: write it only once, in one staff");
  }

  /** The words of a \textEndMark belong to the last one of these events */
  void addEndWords(LunaParser.EndWordsContext ctx, int position, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(
          ctx.start, "a \\textEndMark comes after a note or rest, not at the start");
    }
    checkOnlyWords(musicReader.endWords, ctx.start, position);
    events.get(events.size() - 1).changes.endWords = words(ctx.words, ctx.markup());
  }

  /** Those of a \textMark, for example: between quotes, or else in a \markup */
  static List<TextPart> words(Token words, LunaParser.MarkupContext markup) {
    if (words == null) {
      return MarkupReader.parts(markup, new TextStyle());
    }
    List<TextPart> parts = new ArrayList<TextPart>();
    parts.add(new TextStyle().part(SymbolReader.words(words)));
    return parts;
  }

  /**
   * The words of a \jump belong to the last one of these events; there is only one at a time, and
   * all staves share it
   */
  void addJump(LunaParser.JumpContext ctx, int position, List<Event> events) {
    String words = SymbolReader.words(ctx.words);
    ChangeGroup changes = events.get(events.size() - 1).changes;
    Token other = musicReader.jumps.get(position);
    if (changes.jumpWords != null
        || other != null && !other.getText().equals(ctx.words.getText())) {
      throw CompileError.at(
          ctx, "there are other words under this barline already: write all in one \\jump");
    }
    changes.jumpWords = words;
    musicReader.jumps.put(position, ctx.words);
  }

  /**
   * The D.S. or D.C. under the staff at the end of a \repeat segno, or of an ending of it that is
   * played this many times and goes back, for the last of these events
   */
  static void addJumpWords(
      LunaParser.RepeatContext repeat,
      int times,
      boolean isEnding,
      boolean isAtStart,
      List<Event> events) {
    ChangeGroup changes = events.get(events.size() - 1).changes;
    String words = RepeatReader.jumpWords(times, isEnding, RepeatReader.hasFine(repeat), isAtStart);
    if (changes.jumpWords != null) {
      throw CompileError.at(
          repeat, "this has a " + words + " where it goes back: leave out the \\jump there");
    }
    changes.jumpWords = words;
  }

  /** A final barline after the last of these events, and with a \volta also the word Fine */
  static void addFine(Item item, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(item.fine, "a \\fine comes after a note or rest, not at the start");
    }
    ChangeGroup changes = events.get(events.size() - 1).changes;
    changes.barline = "Final";
    changes.isFine = true;
    if (item.isPassFine) {
      if (changes.jumpWords != null) {
        throw CompileError.at(
            item.fine, "the word Fine is under this barline: leave out the \\jump there");
      }
      changes.jumpWords = "Fine";
    }
  }

  /** Every staff ends at the same \fine, or none of them does */
  void checkSameFines() {
    for (TreeMap<Integer, Token> fines : musicReader.finesOfStaves) {
      for (TreeMap<Integer, Token> others : musicReader.finesOfStaves) {
        for (Map.Entry<Integer, Token> fine : fines.entrySet()) {
          if (!others.containsKey(fine.getKey())) {
            throw CompileError.at(
                fine.getValue(),
                "every staff needs this \\fine, at the same time, as the music ends there");
          }
        }
      }
    }
  }

  /** Adds this \textMark or \textEndMark to those of its kind: there is only one at a time */
  static void checkOnlyWords(Map<Integer, Token> all, Token start, int position) {
    Token other = all.get(position);
    if (other != null) {
      throw CompileError.at(
          start,
          "another "
              + start.getText()
              + " is at the same time, on line "
              + other.getLine()
              + ": write all words in one of them");
    }
    all.put(position, start);
  }

  /** Gives every \segnoMark \default the number after the segno before it, and codas the same */
  void numberSigns() {
    int lastSegno = 0;
    int lastCoda = 0;
    for (SharedSign shared : musicReader.jumpSigns.values()) {
      JumpSign sign = shared.sign;
      boolean isSegno = sign.kind.equals("Segno");
      if (sign.number == 0) {
        sign.number = (isSegno ? lastSegno : lastCoda) + 1;
      }
      if (isSegno) {
        lastSegno = sign.number;
      } else {
        lastCoda = sign.number;
      }
    }
  }

  /** Gives every \mark \default the number after the one before it, in whichever staff that is */
  void numberMarks() {
    int last = 0;
    for (SharedMark shared : musicReader.rehearsalMarks.values()) {
      RehearsalMark mark = shared.mark;
      if (mark.words != null) {
        continue;
      }
      if (mark.number == 0) {
        mark.number = last + 1;
      }
      last = mark.number;
    }
  }

  /** A \breathe or \caesura belongs to the last one of these events */
  static void addBreath(Token breath, List<Event> events) {
    if (events.isEmpty()) {
      throw CompileError.at(
          breath, "a " + breath.getText() + " comes after a note or rest, not at the start");
    }
    ChangeGroup last = events.get(events.size() - 1).changes;
    if (last.breath != null) {
      String before = last.breath.equals("Comma") ? "\\breathe" : "\\caesura";
      throw CompileError.at(breath, "there is a " + before + " here already: one is enough");
    }
    last.breath = breath.getType() == LunaLexer.BREATHE ? "Comma" : "Caesura";
  }

  /**
   * A \tempo right before a \repeat volta is over the repeat sign, so it could be meant for the
   * first pass or for all of them; when the tempo changes during the repeat it must say which
   */
  void checkTemposBeforeRepeats(List<Item> items) {
    List<Volta> voltas = RepeatReader.voltas(items);
    int next = 0;
    TempoMark before = null;
    for (Item item : items) {
      if (item.event != null) {
        before = null;
      } else if (item.tempo != null) {
        before = item.tempo;
      } else if (item.repeatStart != null) {
        Volta volta = voltas.get(next);
        next++;
        boolean hasSpeed = before != null && before.tempo.beat != null;
        if (hasSpeed && hasTempoBetween(volta.start, volta.lastPart())) {
          throw CompileError.at(
              before.start,
              "the tempo changes during the "
                  + RepeatReader.name(volta.ctx)
                  + " after this \\tempo: write this one"
                  + " inside its { }, so that every pass starts with it");
        }
        before = null;
      }
    }
  }

  private boolean hasTempoBetween(int start, int end) {
    for (int tick : musicReader.tempos.keySet()) {
      if (tick > start && tick < end && musicReader.tempos.get(tick).tempo.beat != null) {
        return true;
      }
    }
    return false;
  }

  /**
   * There is only one tempo at a time, also in the staves before this one, and every \tempo needs a
   * note or rest after it
   */
  void checkTempos(List<Item> items) {
    addTempos(items, 0);
    int position = 0;
    TempoMark last = null;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        addTempos(voice, position);
      }
      position += item.ticks();
      if (item.event != null) {
        last = null;
      } else if (item.tempo != null) {
        last = item.tempo;
      }
    }
    if (last != null) {
      throw CompileError.at(
          last.start, "nothing is played at this \\tempo: a note or rest must follow");
    }
  }

  private void addTempos(List<Item> items, int position) {
    for (Item item : items) {
      position += item.ticks();
      if (item.tempo == null) {
        continue;
      }
      TempoMark other = musicReader.tempos.get(position);
      if (other != null && !other.tempo.isSame(item.tempo.tempo)) {
        throw CompileError.at(
            item.tempo.start,
            "another \\tempo starts at the same time, on line "
                + other.start.getLine()
                + ": all staves of a score share one");
      }
      musicReader.tempos.put(position, item.tempo);
    }
  }

  /** At the end of the last of these events */
  /**
   * A \break, \pageBreak, \noBreak or \noPageBreak after the last event; two that disagree get a
   * clear error
   */
  static void addLineBreak(Token lineBreak, List<Event> events) {
    ChangeGroup changes = events.get(events.size() - 1).changes;
    int type = lineBreak.getType();
    if (type == LunaParser.NO_BREAK) {
      changes.hasNoBreak = true;
    } else if (type == LunaParser.NO_PAGE_BREAK) {
      changes.hasNoPageBreak = true;
    } else {
      changes.hasLineBreak = true;
      changes.hasPageBreak |= type == LunaParser.PAGE_BREAK;
    }
    if (changes.hasLineBreak && changes.hasNoBreak) {
      throw CompileError.at(
          lineBreak, "the line cannot both end and go on here: write \\break or \\noBreak");
    }
    if (changes.hasPageBreak && changes.hasNoPageBreak) {
      throw CompileError.at(
          lineBreak, "the page cannot both end and go on here: write \\pageBreak or \\noPageBreak");
    }
  }
}
