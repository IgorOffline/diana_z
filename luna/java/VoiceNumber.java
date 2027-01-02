package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.Pitch;
import org.antlr.v4.runtime.CommonToken;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * The \voiceOne, \voiceTwo and so on of several voices. What comes before the first one of a voice,
 * or after a \oneVoice, looks as in the only voice of a staff; one for the other side than that of
 * the voice turns its stems, slurs, ties and rests to that side
 */
final class VoiceNumber {
  private static final List<String> NUMBERS =
      Arrays.asList("\\voiceOne", "\\voiceTwo", "\\voiceThree", "\\voiceFour");

  private VoiceNumber() {}

  /**
   * Takes the numbers out of voices that are written in any order, and puts the one with \voiceOne
   * first
   */
  static List<List<Item>> takeAll(List<List<Item>> voices, List<ParserRuleContext> written) {
    List<List<Item>> all = new ArrayList<List<Item>>();
    List<Integer> places = places(voices, written);
    for (int place = 0; place < voices.size(); place++) {
      int from = places.indexOf(place);
      List<Item> voice = voices.get(from);
      take(voice, place, false);
      for (int other = place + 1; other < voices.size(); other++) {
        if (places.indexOf(other) < from) {
          checkSameSharps(voice, voices.get(places.indexOf(other)), written.get(from));
        }
      }
      all.add(voice);
    }
    return all;
  }

  /**
   * After a c and a cis at the same time, the one of the voice that is written first counts for the
   * notes after them, so a voice with both cannot move in front of the other one
   */
  private static void checkSameSharps(
      List<Item> voice, List<Item> other, ParserRuleContext written) {
    Map<Integer, List<Pitch>> pitches = pitchesByTime(other);
    for (Map.Entry<Integer, List<Pitch>> entry : pitchesByTime(voice).entrySet()) {
      if (!pitches.containsKey(entry.getKey())) {
        continue;
      }
      for (Pitch pitch : entry.getValue()) {
        for (Pitch another : pitches.get(entry.getKey())) {
          boolean isSameLine =
              pitch.letter.equals(another.letter) && pitch.octave == another.octave;
          if (isSameLine && !pitch.accidental.equals(another.accidental)) {
            throw CompileError.at(
                written,
                "this voice and one before it have the same note with different accidentals at the"
                    + " same time, like c and cis: write the voices in order here, with the"
                    + " \\voiceOne first");
          }
        }
      }
    }
  }

  /** The notes that start at each time, with the small ones there */
  private static Map<Integer, List<Pitch>> pitchesByTime(List<Item> voice) {
    Map<Integer, List<Pitch>> found = new TreeMap<Integer, List<Pitch>>();
    int position = 0;
    for (Item item : voice) {
      if (!found.containsKey(position)) {
        found.put(position, new ArrayList<Pitch>());
      }
      found.get(position).addAll(item.pitches());
      if (item.smallNotes.isPresent()) {
        for (Item small : item.smallNotes.get()) {
          found.get(position).addAll(small.pitches());
        }
      }
      position += item.ticks();
    }
    return found;
  }

  /** The place that each voice has by its number, or else the one where it is written */
  private static List<Integer> places(List<List<Item>> voices, List<ParserRuleContext> written) {
    List<Integer> numbers = new ArrayList<Integer>();
    List<Integer> inOrder = new ArrayList<Integer>();
    boolean canMove = true;
    for (int i = 0; i < voices.size(); i++) {
      inOrder.add(i);
      numbers.add(firstNumber(voices.get(i)));
      // A \lyricsto finds a voice with a name by where it is written
      ParserRuleContext ctx = written.get(i);
      boolean isVoice = ctx instanceof LunaParser.VoiceContext;
      canMove &= !isVoice || !Tree.has(((LunaParser.VoiceContext) ctx).name);
    }
    return canMove && numbers.containsAll(inOrder) ? numbers : inOrder;
  }

  /** 0 for a voice whose first number is \voiceOne, and so on; -1 without any */
  private static int firstNumber(List<Item> voice) {
    for (Item item : voice) {
      if (item.voiceNumber.isPresent()) {
        return NUMBERS.indexOf(item.voiceNumber.get().getText());
      }
    }
    return -1;
  }

  /** Whether a voice still has a \voiceOne, \voiceTwo or the like where it ends */
  static boolean isAtEnd(List<Item> voice) {
    return atEnd(voice).isPresent();
  }

  /** That \voiceOne or the like, if any */
  static Optional<Token> atEnd(List<Item> voice) {
    Optional<Token> number = Optional.empty();
    for (Item item : voice) {
      if (item.voiceNumber.isPresent()) {
        boolean isOver = item.voiceNumber.get().getType() == LunaLexer.ONE_VOICE;
        number = isOver ? Optional.<Token>empty() : item.voiceNumber;
      }
    }
    return number;
  }

  /**
   * Takes the numbers out of a voice, and marks each note that has none: one for the other side
   * turns the voice there, the others stay as a \oneVoice that ends each \stemUp and the like
   *
   * @param hasOwn whether it has the number of its place from its start, as between \\
   */
  static void take(List<Item> items, int place, boolean hasOwn) {
    boolean isNumbered = hasOwn;
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      if (item.event.isPresent()) {
        item.hasNoNumber = !isNumbered;
      }
      if (!item.voiceNumber.isPresent()) {
        all.add(item);
        continue;
      }
      Token written = item.voiceNumber.get();
      isNumbered = written.getType() != LunaLexer.ONE_VOICE;
      boolean isTurned = isNumbered && !isOwn(written.getText(), place);
      Item direction = Item.direction(isTurned ? written : oneVoice(written));
      direction.isHighNumber =
          isNumbered && !isTurned && !written.getText().equals(NUMBERS.get(place));
      all.add(direction);
    }
    items.clear();
    items.addAll(all);
  }

  /**
   * Whether it is the number of this place, or the other one on the same side: alone, a \voiceThree
   * looks like a \voiceOne
   */
  private static boolean isOwn(String written, int place) {
    boolean isHigh = place < 2 && written.equals(NUMBERS.get(place + 2));
    return isHigh || written.equals(NUMBERS.get(place));
  }

  /** Whether it has a \voiceThree or \voiceFour in the place of a \voiceOne or \voiceTwo */
  static boolean isHigh(List<Item> voice) {
    return highNumber(voice).isPresent();
  }

  private static Optional<Token> highNumber(List<Item> voice) {
    for (Item item : voice) {
      if (item.isHighNumber) {
        return item.direction;
      }
    }
    return Optional.empty();
  }

  static Token oneVoice(Token written) {
    CommonToken token = new CommonToken(written);
    token.setType(LunaLexer.ONE_VOICE);
    token.setText("\\oneVoice");
    return token;
  }

  /** Stops at a \voiceThree or \voiceFour in the place of a \voiceOne or \voiceTwo */
  static void checkHigh(List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      if (voices.size() > 2 && highNumber(voice).isPresent()) {
        throw CompileError.at(
            highNumber(voice).get(),
            "of three or four voices the first one has \\voiceOne and the second one \\voiceTwo");
      }
    }
  }
}
