package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.Token;

/**
 * Other places of a \new Voice or \context Voice, which become the usual ones before the parser: in
 * a \relative, in the << >> of a score without a staff, and in the voice itself
 */
final class VoiceContext {
  private static final List<Integer> VOICES =
      Arrays.asList(LunaLexer.VOICE, LunaLexer.DRUM_VOICE, LunaLexer.TAB_VOICE);

  private static final List<Integer> GROUPS =
      Arrays.asList(
          LunaLexer.PIANO_STAFF,
          LunaLexer.GRAND_STAFF,
          LunaLexer.STAFF_GROUP,
          LunaLexer.CHOIR_STAFF);

  /** The words of the whole file */
  final List<Token> all;

  private VoiceContext(List<Token> tokens) {
    all = new ArrayList<Token>(tokens);
  }

  static List<Token> place(List<Token> tokens) {
    VoiceContext words = new VoiceContext(tokens);
    words.checkNullVoices();
    new ScoreTime(words).place();
    new DynamicsAbove(words).place();
    new PianoInstrument(words).place();
    new FirstStaffSetting(words).place();
    new StaffAgain(words).place();
    new StaffTurns(words).place();
    new VoiceLyrics(words).place();
    new VoiceGoesOn(words).place();
    new ContextAgain(words).place();
    // From the outside in: \relative c' \context Voice is \context Voice \relative c' for the rest
    for (int i = 0; i < words.all.size(); i++) {
      words.putFirst(i);
    }
    new JoinedVoice(words).place();
    words.takeUnnamed();
    words.takeInner();
    words.joinNext();
    new InnerVoiceAgain(words).place();
    new VoiceInside(words).place();
    new VoiceTurns(words).place();
    words.addStaves();
    return words.all;
  }

  private void checkNullVoices() {
    for (int i = 1; i < all.size(); i++) {
      if (all.get(i).getType() != LunaLexer.NULL_VOICE) {
        continue;
      }
      int around = ContextAgain.around(all, i - 1);
      boolean isInStaff =
          around >= 0
              && all.get(around).getType() == LunaLexer.SIM_START
              && kindBefore(around) == LunaLexer.STAFF;
      if (!isInStaff || nameText(i - 1).isEmpty()) {
        throw CompileError.at(
            all.get(i),
            "a \\new NullVoice has a name, and is between the << >> of a staff with a voice that"
                + " can be seen, as in \\new Staff << { c'4 d' } \\new NullVoice = \"words\" { c'2"
                + " } >> \\new Lyrics \\lyricsto \"words\" { la }");
      }
    }
  }

  /** \relative c'' \context Voice = "top" { c4 } -> \context Voice = "top" \relative c'' { c4 } */
  private void putFirst(int start) {
    int end = afterTurns(start);
    if (end > start && isVoice(end)) {
      List<Token> turns = new ArrayList<Token>(all.subList(start, end));
      int afterName = afterName(end + 2);
      all.addAll(afterName, turns);
      all.subList(start, end).clear();
    }
  }

  /** The place after each \relative c', \fixed c' and \transpose c d from this one on */
  int afterTurns(int start) {
    int place = start;
    while (place < all.size()) {
      int type = all.get(place).getType();
      if (type != LunaLexer.RELATIVE && type != LunaLexer.FIXED && type != LunaLexer.TRANSPOSE) {
        return place;
      }
      place++;
      while (place < all.size() && isPitch(all.get(place).getType())) {
        place++;
      }
    }
    return place;
  }

  private static boolean isPitch(int type) {
    return type == LunaLexer.NOTE_NAME
        || type == LunaLexer.OCTAVE_UP
        || type == LunaLexer.OCTAVE_DOWN;
  }

  boolean isVoice(int place) {
    if (place < 0 || place + 2 >= all.size()) {
      return false;
    }
    int type = all.get(place).getType();
    return (type == LunaLexer.NEW || type == LunaLexer.CONTEXT)
        && VOICES.contains(all.get(place + 1).getType());
  }

  /** Whether a { or << or the like is here, which ends later */
  boolean isOpen(int place) {
    return TokenCheck.depthChange(all.get(place)) > 0;
  }

  boolean isContext(int place) {
    return isVoice(place) && all.get(place).getType() == LunaLexer.CONTEXT;
  }

  /** The place after a name that is here, or this one without a name */
  int afterName(int place) {
    if (all.get(place).getType() == LunaLexer.BARE_NAME) {
      return place + 1;
    }
    return all.get(place).getType() == LunaLexer.EQUALS ? place + 2 : place;
  }

  /** The alto of \new Voice = "alto", with or without quotes; an empty text without a name */
  String name(int voice) {
    return nameText(voice).replaceAll("\\s", "");
  }

  /** The same with the spaces in it */
  String nameText(int voice) {
    int end = afterName(voice + 2);
    if (end == voice + 2 || end > all.size()) {
      return "";
    }
    return all.get(end - 1).getText().replaceAll("[=\"]", "").trim();
  }

  /** The place after the braces of music that starts here, with the \relative before them */
  int afterMusic(int start) {
    int place = afterTurns(start);
    if (place >= all.size() || TokenCheck.depthChange(all.get(place)) <= 0) {
      return place;
    }
    int depth = 0;
    while (place < all.size()) {
      depth += TokenCheck.depthChange(all.get(place));
      place++;
      if (depth == 0) {
        return place;
      }
    }
    return place;
  }

  /**
   * The place after all that a \new Voice or \new Staff has after its name: its braces, with a
   * \repeat unfold 2 or the like before them, or the name of its music; the end without any
   */
  int afterBody(int start) {
    for (int i = start; i < all.size(); i++) {
      if (all.get(i).getType() == LunaLexer.MUSIC_NAME) {
        return i + 1;
      }
      int change = TokenCheck.depthChange(all.get(i));
      if (change != 0) {
        return change > 0 ? afterMusic(i) : i;
      }
    }
    return all.size();
  }

  /** What is between the { } here, or all of music that has something else around it */
  List<Token> inBraces(int start, int end) {
    boolean isPlain =
        all.get(start).getType() == LunaLexer.MUSIC_LBRACE && afterMusic(start) == end;
    return new ArrayList<Token>(
        isPlain ? all.subList(start + 1, end - 1) : all.subList(start, end));
  }

  /**
   * \new Staff { c4 \context Voice { d } } -> \new Staff { c4 { d } }, in the voice that is there
   */
  private void takeUnnamed() {
    List<Integer> around = new ArrayList<Integer>();
    boolean isInStaff = false;
    for (int i = 0; i < all.size(); i++) {
      if (i > 0 && all.get(i - 1).getType() == LunaLexer.NEW || isAfterContext(i)) {
        isInStaff = isInStaff && isVoice(i - 1) || all.get(i).getType() == LunaLexer.STAFF;
      }
      boolean isInBraces =
          !around.isEmpty() && around.get(around.size() - 1) == LunaLexer.MUSIC_LBRACE;
      if (isInStaff && isInBraces && isContext(i) && isUsual(i) && name(i).isEmpty()) {
        all.subList(i, i + 2).clear();
      }
      int change = TokenCheck.depthChange(all.get(i));
      if (change > 0) {
        around.add(all.get(i).getType());
      } else if (change < 0 && !around.isEmpty()) {
        around.remove(around.size() - 1);
      }
    }
  }

  private boolean isAfterContext(int place) {
    return place > 0 && all.get(place - 1).getType() == LunaLexer.CONTEXT;
  }

  /**
   * \new Voice = "alto" { c4 \context Voice = "alto" { d } } -> \new Voice = "alto" { c4 { d } },
   * as it is in that voice anyway; so is one without a name
   */
  private void takeInner() {
    for (int i = 0; i < all.size(); i++) {
      if (!isVoice(i)) {
        continue;
      }
      int start = afterName(i + 2);
      String name = name(i);
      while (isContext(start) && (name(start).isEmpty() || name(start).equals(name))) {
        all.subList(start, afterName(start + 2)).clear();
      }
      // The { and << around the place that is read now, where the innermost one is last
      List<Integer> around = new ArrayList<Integer>();
      int end = afterMusic(start);
      for (int k = start; k < end; k++) {
        boolean isInBraces =
            around.isEmpty() || around.get(around.size() - 1) == LunaLexer.MUSIC_LBRACE;
        if (isContext(k) && isInBraces && (name(k).isEmpty() || name(k).equals(name))) {
          int length = afterName(k + 2) - k;
          all.subList(k, k + length).clear();
          end = afterMusic(start);
          if (k >= end) {
            break;
          }
        }
        int change = TokenCheck.depthChange(all.get(k));
        if (change > 0) {
          around.add(all.get(k).getType());
        } else if (change < 0 && !around.isEmpty()) {
          around.remove(around.size() - 1);
        }
      }
    }
  }

  /**
   * { \context Voice = "alto" { c4 } \context Voice = "alto" { d } } -> { \context Voice = "alto" {
   * { c4 } { d } } }
   */
  private void joinNext() {
    List<Integer> around = new ArrayList<Integer>();
    for (int i = 0; i < all.size(); i++) {
      boolean isInBraces =
          !around.isEmpty() && around.get(around.size() - 1) == LunaLexer.MUSIC_LBRACE;
      while (isInBraces && isVoice(i) && joinNext(i)) {
        isInBraces = true;
      }
      int change = TokenCheck.depthChange(all.get(i));
      if (change > 0) {
        around.add(all.get(i).getType());
      } else if (change < 0 && !around.isEmpty()) {
        around.remove(around.size() - 1);
      }
    }
  }

  /** Whether the voice here goes on in the one right after it, which is now in it */
  private boolean joinNext(int voice) {
    int start = afterName(voice + 2);
    int next = afterMusic(start);
    boolean goesOn = isContext(next) && !name(voice).isEmpty() && name(next).equals(name(voice));
    if (!goesOn) {
      return false;
    }
    int music = afterName(next + 2);
    int end = afterMusic(music);
    if (end <= music) {
      return false;
    }
    all.add(end, as(all.get(end - 1), LunaLexer.RBRACE, "}"));
    all.subList(next, music).clear();
    all.add(start, as(all.get(start), LunaLexer.MUSIC_LBRACE, "{"));
    return true;
  }

  /**
   * << \new Voice { c4 } { e4 } >> in a score or a piano -> << \new Staff \new Voice { c4 } \new
   * Staff { e4 } >>
   */
  private void addStaves() {
    List<Boolean> areGroups = new ArrayList<Boolean>();
    boolean isInScore = false;
    BarePart parts = new BarePart(this);
    for (int i = 0; i < all.size(); i++) {
      Token token = all.get(i);
      if (areGroups.isEmpty()) {
        isInScore |= token.getType() == LunaLexer.SCORE;
        isInScore &= token.getType() != LunaLexer.VARIABLE && token.getType() != LunaLexer.MUSIC;
      }
      boolean isInGroup = !areGroups.isEmpty() && areGroups.get(areGroups.size() - 1);
      boolean hasStaff = i > 0 && all.get(i - 1).getType() == LunaLexer.STAFF;
      boolean isNewVoice = !hasStaff && isVoice(i) && isUsual(i) && !isAfterStaff(i);
      if (isInGroup && (isNewVoice || parts.isAt(i))) {
        all.add(i, as(token, LunaLexer.STAFF, "Staff"));
        all.add(i, as(token, LunaLexer.NEW, "\\new"));
        i += 2;
      }
      int change = TokenCheck.depthChange(token);
      if (change > 0) {
        boolean isOpen = token.getType() == LunaLexer.SIM_START;
        areGroups.add(isOpen && (areGroups.isEmpty() ? isInScore : isInGroup && isGroup(i)));
      } else if (change < 0 && !areGroups.isEmpty()) {
        areGroups.remove(areGroups.size() - 1);
      }
    }
  }

  /** Drums and frets need a staff for them, so only a plain voice gets one by itself */
  private boolean isUsual(int voice) {
    return all.get(voice + 1).getType() == LunaLexer.VOICE;
  }

  /** Whether it is the music of the \new Staff = "one" \with { } right before it */
  private boolean isAfterStaff(int place) {
    return kindBefore(place) != 0 && !GROUPS.contains(kindBefore(place));
  }

  /** Whether the << here is that of a \new PianoStaff or the like */
  private boolean isGroup(int place) {
    return GROUPS.contains(kindBefore(place));
  }

  /** The Staff of the \new Staff = "one" \with { } that ends right before this place, or 0 */
  int kindBefore(int place) {
    int last = place - 1;
    if (last >= 0 && all.get(last).getType() == LunaLexer.RBRACE) {
      int depth = 0;
      while (last >= 0) {
        depth += TokenCheck.depthChange(all.get(last));
        if (depth == 0) {
          break;
        }
        last--;
      }
      if (last < 0 || all.get(last).getType() != LunaLexer.WITH) {
        return 0;
      }
      last--;
    }
    if (last >= 1 && all.get(last).getType() == LunaLexer.BARE_NAME) {
      last--;
    } else if (last >= 2 && all.get(last - 1).getType() == LunaLexer.EQUALS) {
      last -= 2;
    }
    boolean isStart =
        last >= 1
            && (all.get(last - 1).getType() == LunaLexer.NEW
                || all.get(last - 1).getType() == LunaLexer.CONTEXT);
    return isStart ? all.get(last).getType() : 0;
  }

  static Token as(Token place, int type, String text) {
    CommonToken token = new CommonToken(place);
    token.setType(type);
    token.setText(text);
    return token;
  }
}
