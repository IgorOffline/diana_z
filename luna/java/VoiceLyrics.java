package luna;

import java.util.ArrayList;
import java.util.List;
import org.antlr.v4.runtime.Token;

/**
 * An \addlyrics in the << >> of a staff, which becomes a \new Lyrics for the voice before it: \new
 * Staff << { c4 } \addlyrics { la } >> -> \new Staff << \new Voice = "sung 1" { c4 } \new Lyrics
 * \lyricsto "sung 1" { la } >>. In the { } of a staff it goes after them
 */
final class VoiceLyrics {
  private final VoiceContext words;
  private final List<Token> all;

  /** How many voices have a name from here */
  private int named = 0;

  VoiceLyrics(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (type(i) == LunaLexer.SIM_START && words.kindBefore(i) == LunaLexer.STAFF) {
        placeIn(i + 1);
      } else if (type(i) == LunaLexer.MUSIC_LBRACE && words.kindBefore(i) == LunaLexer.STAFF) {
        moveOut(i);
      }
    }
  }

  private int type(int place) {
    return place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  /**
   * \new Staff { \new Voice { c4 } \addlyrics { la } } -> \new Staff { \new Voice { c4 } }
   * \addlyrics { la }, when that is the only voice there
   */
  private void moveOut(int open) {
    int close = TokenCheck.end(all, open);
    int voice = open + 1;
    while (voice < close && !words.isVoice(voice)) {
      voice++;
    }
    if (voice >= close || ContextAgain.around(all, voice) != open) {
      return;
    }
    int lyrics = words.afterMusic(words.afterName(voice + 2));
    int end = lyrics;
    while (type(end) == LunaLexer.ADD_LYRICS) {
      end = TokenCheck.end(all, end) + 1;
    }
    if (end > lyrics && end == close) {
      all.add(lyrics, all.remove(close));
    }
  }

  /**
   * @param start the first thing in the << >>
   */
  private void placeIn(int start) {
    int place = start;
    while (type(place) != LunaLexer.SIM_END && place < all.size()) {
      int music = words.isVoice(place) ? words.afterName(place + 2) : place;
      int end = Math.max(words.afterMusic(music), place + 1);
      if (type(end) == LunaLexer.ADD_LYRICS && (music > place || !hasVoice(music, end))) {
        end = addTo(place, end);
      }
      place = end;
    }
  }

  /** Such a voice sings nothing, as it is another one than that of the braces around it */
  private boolean hasVoice(int start, int end) {
    for (int i = start; i < end; i++) {
      if (words.isVoice(i)) {
        return true;
      }
    }
    return false;
  }

  /**
   * @param part where the voice starts
   * @param lyrics where its first \addlyrics is
   * @return the place after the last one
   */
  private int addTo(int part, int lyrics) {
    Token first = all.get(part);
    List<Token> added = new ArrayList<Token>();
    String name = "";
    int afterKind = part;
    if (words.isVoice(part)) {
      name = words.nameText(part);
      afterKind = part + 2;
    } else {
      added.add(VoiceContext.as(first, LunaLexer.NEW, "\\new"));
      added.add(VoiceContext.as(first, LunaLexer.VOICE, "Voice"));
    }
    if (name.isEmpty()) {
      named++;
      name = "sung " + named;
      added.add(VoiceContext.as(first, LunaLexer.EQUALS, "="));
      added.add(VoiceContext.as(first, LunaLexer.STRING, "\"" + name + "\""));
    }
    all.addAll(afterKind, added);
    int place = lyrics + added.size();
    while (type(place) == LunaLexer.ADD_LYRICS) {
      Token written = all.get(place);
      int end = TokenCheck.end(all, place) + 1;
      String start = "\\lyricsto \"" + name + "\" {";
      all.set(place, VoiceContext.as(written, LunaLexer.LYRICS_TO, start));
      all.add(place, VoiceContext.as(written, LunaLexer.LYRICS, "Lyrics"));
      all.add(place, VoiceContext.as(written, LunaLexer.NEW, "\\new"));
      place = end + 2;
    }
    return place;
  }
}
