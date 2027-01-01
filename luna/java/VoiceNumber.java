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
 * The \voiceOne, \voiceTwo and so on of several voices. Each voice has its own one, but not always
 * from its start: what comes before it, or after a \oneVoice, looks as in the only voice of a
 * staff, so no other voice may have notes there
 */
final class VoiceNumber {
  private static final List<String> NUMBERS =
      Arrays.asList("\\voiceOne", "\\voiceTwo", "\\voiceThree", "\\voiceFour");

  private final ParserRuleContext ctx;

  /** 0 for the first voice */
  private final int place;

  private boolean isWritten = false;

  /** The one that the voice has, which is another one than its place says for a high one */
  private Optional<String> name = Optional.empty();

  private VoiceNumber(ParserRuleContext ctx, int place) {
    this.ctx = ctx;
    this.place = place;
  }

  /**
   * Takes the numbers out of voices that are written in any order, and puts the one with \voiceOne
   * first
   *
   * @param written where each of them is written
   */
  static List<List<Item>> takeAll(List<List<Item>> voices, List<ParserRuleContext> written) {
    List<List<Item>> all = new ArrayList<List<Item>>();
    List<Integer> places = places(voices, written);
    for (int place = 0; place < voices.size(); place++) {
      int from = places.indexOf(place);
      List<Item> voice = voices.get(from);
      take(voice, written.get(from), place);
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

  /** Takes the numbers out of a voice, and marks each note that has none */
  static void take(List<Item> items, ParserRuleContext ctx, int place) {
    VoiceNumber number = new VoiceNumber(ctx, place);
    boolean isNumbered = false;
    boolean isAtStart = true;
    List<Item> all = new ArrayList<Item>();
    for (Item item : items) {
      if (item.event.isPresent()) {
        isAtStart = false;
        item.withoutNumber = isNumbered ? Optional.<VoiceNumber>empty() : Optional.of(number);
      }
      if (!item.voiceNumber.isPresent()) {
        all.add(item);
        continue;
      }
      Token written = item.voiceNumber.get();
      boolean isOneVoice = written.getType() == LunaLexer.ONE_VOICE;
      if (!isOneVoice && !number.canBe(written.getText())) {
        throw isAtStart ? number.missing() : otherNumber(written);
      }
      if (!isOneVoice) {
        number.name = Optional.of(written.getText());
      }
      number.isWritten |= !isOneVoice;
      isNumbered = !isOneVoice;
      // Both end each \stemUp and the like before them
      Item direction = Item.direction(oneVoice(written));
      direction.isHighNumber = !isOneVoice && !written.getText().equals(NUMBERS.get(place));
      all.add(direction);
    }
    items.clear();
    items.addAll(all);
  }

  /**
   * Its own number, or the other one on the same side: alone, a \\voiceThree looks like a
   * \\voiceOne
   */
  private boolean canBe(String written) {
    if (name.isPresent()) {
      return written.equals(name.get());
    }
    boolean isHigh = place < 2 && written.equals(NUMBERS.get(place + 2));
    return isHigh || written.equals(NUMBERS.get(place));
  }

  static String name(int place) {
    return NUMBERS.get(place);
  }

  /** Whether it has a \\voiceThree or \\voiceFour in the place of a \\voiceOne or \\voiceTwo */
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

  private static Token oneVoice(Token written) {
    CommonToken token = new CommonToken(written);
    token.setType(LunaLexer.ONE_VOICE);
    token.setText("\\oneVoice");
    return token;
  }

  /** Stops at a note or rest without a number where another voice has something too */
  static void check(List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      if (voices.size() > 2 && highNumber(voice).isPresent()) {
        throw CompileError.at(
            highNumber(voice).get(),
            "of three or four voices the first one has \\voiceOne and the second one \\voiceTwo");
      }
      int position = 0;
      for (Item item : voice) {
        if (item.withoutNumber.isPresent() && !item.isSkip()) {
          checkAlone(item, position, voice, voices);
        }
        position += item.ticks();
      }
    }
  }

  private static void checkAlone(Item item, int position, List<Item> own, List<List<Item>> voices) {
    boolean isRest = item.isRest() || item.isBarRest();
    for (List<Item> voice : voices) {
      if (voice == own) {
        continue;
      }
      int start = 0;
      for (Item other : voice) {
        boolean isAtSameTime = start < position + item.ticks() && start + other.ticks() > position;
        boolean isOtherRest = other.isRest() || other.isBarRest();
        boolean isHeard = other.event.isPresent() && !other.isSkip();
        if (isAtSameTime && isHeard && (isRest || !isOtherRest)) {
          throw item.withoutNumber.get().neededAt(item);
        }
        start += other.ticks();
      }
    }
  }

  private CompileError neededAt(Item item) {
    if (!isWritten || !item.written.isPresent()) {
      return missing();
    }
    return CompileError.at(
        item.written.get(),
        "another voice has something here too, so this one needs its "
            + NUMBERS.get(place)
            + " before this");
  }

  private CompileError missing() {
    String number = NUMBERS.get(place);
    return CompileError.at(
        ctx,
        "this is voice "
            + (place + 1)
            + " of its staff: start it with "
            + number
            + (ctx instanceof LunaParser.VoiceContext ? ", as in \\new Voice { " : ", as in { ")
            + number
            + " c'4 }");
  }

  private static CompileError otherNumber(Token number) {
    return CompileError.at(
        number,
        "the voices of a staff keep their order, so each has only one number: write a \\new"
            + " Voice for this "
            + number.getText());
  }

  /** For a number in a voice that has none, such as one between \\ */
  static CompileError notAtStart(Token number) {
    return CompileError.at(
        number,
        "a "
            + number.getText()
            + " in several voices is only for a \\new Voice, as in \\new Staff << \\new Voice {"
            + " \\voiceOne c''4 } \\new Voice { \\voiceTwo e'4 } >>");
  }
}
