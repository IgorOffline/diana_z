package luna;

import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Set;
import org.antlr.v4.runtime.Token;

/**
 * { << \new Staff = "up" { c''1 } \new Staff = "low" { c1 } >> << \context Staff = "up" { d''1 }
 * \context Staff = "low" { d1 } >> }: the same staves go on, so before the parser each of them gets
 * all of its music, with a MEETING between the parts of it, as in { << \new Staff = "up" { c''1
 * d''1 } \new Staff = "low" { c1 d1 } >> }. Lyrics may be between them: new ones of a later place
 * are under all of the staves
 */
final class StaffTurns {
  /** One of the staves, or the lyrics after one, at one of the places where they have music */
  private static final class Part {
    final int place;
    final String name;
    final int start;
    final int end;

    Part(int place, String name, int start, int end) {
      this.place = place;
      this.name = name;
      this.start = start;
      this.end = end;
    }
  }

  private final VoiceContext words;
  private final List<Token> all;

  /** How many such braces there are so far, so that each MEETING has a name of its own */
  private int count = 0;

  StaffTurns(VoiceContext words) {
    this.words = words;
    this.all = words.all;
  }

  void place() {
    for (int i = 0; i < all.size(); i++) {
      if (type(i) == LunaLexer.MUSIC_LBRACE) {
        placeIn(i);
      }
    }
  }

  private int type(int place) {
    return place >= 0 && place < all.size() ? all.get(place).getType() : Token.EOF;
  }

  private void placeIn(int open) {
    int close = words.afterMusic(open) - 1;
    List<List<Part>> turns = new ArrayList<List<Part>>();
    List<List<Part>> lyrics = new ArrayList<List<Part>>();
    for (int i = open + 1; i < close; ) {
      List<Part> turn = new ArrayList<Part>();
      boolean isOpen = type(i) == LunaLexer.SIM_START;
      int place = isOpen ? i + 1 : i;
      List<Part> sung = new ArrayList<Part>();
      while (addPart(place, turns.isEmpty(), turn) || !turn.isEmpty() && addLyrics(place, sung)) {
        place = Math.max(end(turn), end(sung));
        if (!isOpen) {
          break;
        }
      }
      boolean isWhole = !isOpen || type(place) == LunaLexer.SIM_END;
      if (turn.isEmpty() || !isWhole || place > close || !isSame(turn, turns)) {
        return;
      }
      turns.add(turn);
      lyrics.add(sung);
      i = isOpen ? place + 1 : place;
    }
    if (turns.size() < 2 || !areNew(lyrics)) {
      return;
    }
    count++;
    List<Token> staves = new ArrayList<Token>();
    staves.add(VoiceContext.as(all.get(open + 1), LunaLexer.SIM_START, "<<"));
    for (int k = 0; k < turns.get(0).size(); k++) {
      Part first = turns.get(0).get(k);
      staves.addAll(all.subList(first.place, first.start));
      staves.add(VoiceContext.as(all.get(first.start), LunaLexer.MUSIC_LBRACE, "{"));
      for (int i = 0; i < turns.size(); i++) {
        Part part = named(first.name, turns.get(i));
        if (i > 0 && turns.get(0).size() > 1) {
          String name = count + ":" + i;
          staves.add(VoiceContext.as(all.get(part.place), LunaLexer.MEETING, name));
        }
        staves.addAll(words.inBraces(part.start, part.end));
      }
      staves.add(VoiceContext.as(all.get(first.end - 1), LunaLexer.RBRACE, "}"));
      boolean isLast = k + 1 == turns.get(0).size();
      int next = isLast ? close : turns.get(0).get(k + 1).place;
      for (Part line : lyrics.get(0)) {
        if (line.place > first.place && line.place < next) {
          staves.addAll(all.subList(line.place, line.end));
        }
      }
    }
    for (List<Part> later : lyrics.subList(1, lyrics.size())) {
      for (Part line : later) {
        staves.addAll(all.subList(line.place, line.end));
      }
    }
    staves.add(VoiceContext.as(all.get(close - 1), LunaLexer.SIM_END, ">>"));
    all.subList(open + 1, close).clear();
    all.addAll(open + 1, staves);
  }

  /** Adds the staff with a name that is here, if any; only the first one may have a \with */
  private boolean addPart(int place, boolean isFirst, List<Part> turn) {
    boolean isStart = type(place) == LunaLexer.CONTEXT || isFirst && type(place) == LunaLexer.NEW;
    if (!isStart || !VoiceTurns.STAVES.contains(type(place + 1))) {
      return false;
    }
    String name = words.name(place);
    int start = words.afterName(place + 2);
    if (isFirst && type(start) == LunaLexer.WITH) {
      start = words.afterMusic(start);
    }
    int end = words.afterBody(start);
    if (name.isEmpty() || type(start) == LunaLexer.WITH || end <= start) {
      return false;
    }
    turn.add(new Part(place, name, start, end));
    return true;
  }

  /** Adds the lyrics for a voice that are here, if any; others have lengths of their own */
  private boolean addLyrics(int place, List<Part> sung) {
    boolean isStart = type(place) == LunaLexer.CONTEXT || type(place) == LunaLexer.NEW;
    if (!isStart || type(place + 1) != LunaLexer.LYRICS) {
      return false;
    }
    String name = words.name(place);
    int start = words.afterName(place + 2);
    int end = words.afterBody(start);
    boolean goesOn = type(place) == LunaLexer.CONTEXT && name.isEmpty();
    if (goesOn || type(start) != LunaLexer.LYRICS_TO || end <= start) {
      return false;
    }
    sung.add(new Part(place, name, start, end));
    return true;
  }

  private static int end(List<Part> parts) {
    return parts.isEmpty() ? 0 : parts.get(parts.size() - 1).end;
  }

  /** Whether none of these lyrics goes on with an earlier line, which has another voice then */
  private static boolean areNew(List<List<Part>> lyrics) {
    Set<String> names = new HashSet<String>();
    for (List<Part> sung : lyrics) {
      for (Part line : sung) {
        if (!line.name.isEmpty() && !names.add(line.name)) {
          return false;
        }
      }
    }
    return true;
  }

  /** Whether these are the same staves as those at the start, each of them once */
  private static boolean isSame(List<Part> turn, List<List<Part>> turns) {
    Set<String> names = names(turn);
    return names.size() == turn.size() && (turns.isEmpty() || names.equals(names(turns.get(0))));
  }

  private static Set<String> names(List<Part> turn) {
    Set<String> names = new HashSet<String>();
    for (Part part : turn) {
      names.add(part.name);
    }
    return names;
  }

  private static Part named(String name, List<Part> turn) {
    for (Part part : turn) {
      if (part.name.equals(name)) {
        return part;
      }
    }
    throw new IllegalStateException("no staff " + name);
  }
}
