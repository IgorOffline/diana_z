package luna;

import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/**
 * Finds each staff whose voices come one after the other, as in \new Staff { \new Voice = "top" {
 * c''2 } \new Voice = "low" { e'2 } \context Voice = "top" { d''2 } }: before the parser its { gets
 * a type of its own, and VoiceTurnReader.java reads it
 */
final class VoiceTurns {
  /**
   * What a \context Voice that goes on with an earlier one is written as: it starts no voice, so it
   * is not a CONTEXT, which ContextCheck.java would refuse
   */
  private static final String GOES_ON = "\\context";

  static final List<Integer> STAVES =
      Arrays.asList(
          LunaLexer.STAFF, LunaLexer.DRUM_STAFF, LunaLexer.RHYTHMIC_STAFF, LunaLexer.TAB_STAFF);

  private static final List<Integer> PLAYED =
      Arrays.asList(
          LunaLexer.NOTE_NAME,
          LunaLexer.REST,
          LunaLexer.SKIP_REST,
          LunaLexer.SKIP_LENGTH,
          LunaLexer.BAR_REST,
          LunaLexer.MUSIC_NAME);

  /** What a note name comes after when it is not played */
  private static final List<Integer> BEFORE_NAMES =
      Arrays.asList(LunaLexer.KEY, LunaLexer.TRANSPOSITION);

  private final VoiceContext words;
  private final List<Token> all;

  VoiceTurns(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  /** Whether this voice goes on with the one of the same name that is before it in its staff */
  static boolean goesOn(LunaParser.VoiceContext voice) {
    return Tree.has(voice.NEW()) && voice.start.getText().equals(GOES_ON) && Tree.has(voice.name);
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (STAVES.contains(words.kindBefore(i))) {
        placeInStaff(i);
      }
    }
  }

  /** In the braces of a staff, or in those of a \relative c'' { } that has all of its music */
  private void placeInStaff(int start) {
    int open = words.afterTurns(start);
    while (type(open) == LunaLexer.MUSIC_LBRACE) {
      placeIn(open);
      int inner = type(open) == LunaLexer.VOICE_TURNS ? -1 : innerMusic(open);
      if (inner < 0) {
        return;
      }
      open = inner;
    }
  }

  /**
   * The last { in this one, when there is a \relative or the like with it and only settings before
   */
  private int innerMusic(int open) {
    int close = words.afterMusic(open) - 1;
    for (int i = open + 1; i < close; i++) {
      int inner = words.afterTurns(i);
      if (inner > i && type(inner) == LunaLexer.MUSIC_LBRACE && words.afterMusic(i) == close) {
        return inner;
      }
      boolean isPlayed = PLAYED.contains(type(i)) && !BEFORE_NAMES.contains(type(i - 1));
      if (isPlayed || TokenCheck.depthChange(all.get(i)) != 0) {
        return -1;
      }
    }
    return -1;
  }

  private int type(int place) {
    return place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  private void placeIn(int open) {
    int close = words.afterMusic(open) - 1;
    List<Integer> again = new ArrayList<Integer>();
    Set<String> names = new HashSet<String>();
    boolean hasVoice = false;
    boolean isOnlyVoice = true;
    for (int i = open + 1; i < close; ) {
      int end;
      if (words.isVoice(i)) {
        end = afterBody(words.afterName(i + 2));
        hasVoice = true;
        isOnlyVoice &= end == close;
        findAgain(i, names, again);
      } else if (hasOnlyVoices(i)) {
        end = words.afterMusic(i);
        for (int k = i + 1; k < end - 1; k = afterBody(words.afterName(k + 2))) {
          findAgain(k, names, again);
        }
        isOnlyVoice = false;
      } else {
        boolean isOpen = TokenCheck.depthChange(all.get(i)) > 0;
        boolean isPlayed = PLAYED.contains(type(i)) && !BEFORE_NAMES.contains(type(i - 1));
        isOnlyVoice &= !isPlayed && !isMusic(i);
        end = isOpen ? words.afterMusic(i) : i + 1;
      }
      if (end <= i || end > close) {
        // LunaError.java refuses braces that do not end
        return;
      }
      i = end;
    }
    if (hasVoice ? isOnlyVoice : again.isEmpty()) {
      return;
    }
    for (int place : again) {
      all.set(place, VoiceContext.as(all.get(place), LunaLexer.NEW, GOES_ON));
    }
    all.set(open, VoiceContext.as(all.get(open), LunaLexer.VOICE_TURNS, "{"));
  }

  private boolean isMusic(int place) {
    return type(place) == LunaLexer.MUSIC_LBRACE || type(place) == LunaLexer.SIM_START;
  }

  private void findAgain(int voice, Set<String> names, List<Integer> again) {
    String name = words.name(voice);
    if (!name.isEmpty() && !names.add(name) && words.isContext(voice)) {
      again.add(voice);
    }
  }

  /** Whether it is a << \new Voice { } \new Voice { } >>, with nothing else in it */
  private boolean hasOnlyVoices(int start) {
    if (type(start) != LunaLexer.SIM_START) {
      return false;
    }
    int end = words.afterMusic(start) - 1;
    int place = start + 1;
    while (place < end && words.isVoice(place)) {
      place = afterBody(words.afterName(place + 2));
    }
    return place == end && end > start + 1;
  }

  /** The place after the music of a voice: its braces, with what is before them, or its name */
  private int afterBody(int start) {
    return words.afterBody(start);
  }
}
