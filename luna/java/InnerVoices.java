package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * A << { } \\ { } >> inside one of two voices: its own two are \voiceOne and \voiceTwo, so the
 * voices around them become \voiceThree and \voiceFour, which look the same where they are alone.
 * Each of the four is silent where it has nothing to play. Where the other outer voice has the same
 * number as one of those inside, it stays at its place, and may cover that one
 */
final class InnerVoices {
  private static final int OUTER_VOICES = 2;

  /** \voiceOne and \voiceTwo, which are those inside, and then those around them */
  private final List<List<Item>> voices = new ArrayList<List<Item>>();

  /** How long the first two are so far */
  private int filled = 0;

  private InnerVoices() {
    for (int i = 0; i < OUTER_VOICES; i++) {
      voices.add(new ArrayList<Item>());
    }
  }

  static boolean areIn(List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      if (firstEdge(voice).isPresent()) {
        return true;
      }
    }
    return false;
  }

  private static Optional<Item> firstEdge(List<Item> voice) {
    for (Item item : voice) {
      if (item.isVoicesEdge) {
        return Optional.of(item);
      }
    }
    return Optional.empty();
  }

  /** Refuses those in a voice that goes on from before << >> and after them */
  static void refuse(List<List<Item>> voices) {
    for (List<Item> voice : voices) {
      Optional<Item> edge = firstEdge(voice);
      if (edge.isPresent()) {
        throw CompileError.at(
            startOf(edge.get()), "these voices can only be inside one of several \\new Voice");
      }
    }
  }

  /** The two voices and those inside them, as four voices that have none inside */
  static List<List<Item>> spread(List<List<Item>> outer) {
    InnerVoices inner = new InnerVoices();
    if (outer.size() > OUTER_VOICES) {
      for (List<Item> voice : outer) {
        Optional<Item> edge = firstEdge(voice);
        if (edge.isPresent()) {
          throw CompileError.at(
              startOf(edge.get()),
              "voices inside another one are only supported where the staff has two voices, not "
                  + outer.size());
        }
      }
    }
    List<Integer> starts = new ArrayList<Integer>();
    List<Integer> places = new ArrayList<Integer>();
    for (int place = 0; place < OUTER_VOICES; place++) {
      int position = 0;
      for (Item item : outer.get(place)) {
        if (!item.otherVoices.isEmpty()) {
          int at = 0;
          while (at < starts.size() && starts.get(at) <= position) {
            at++;
          }
          starts.add(at, position);
          places.add(at, place);
        }
        position += item.ticks();
      }
    }
    for (int i = 0; i < starts.size(); i++) {
      inner.take(outer, places.get(i), starts.get(i));
    }
    int left = Item.ticks(outer.get(0)) - inner.filled;
    for (int i = 0; i < OUTER_VOICES; i++) {
      if (left > 0) {
        inner.voices.get(i).addAll(silence(left, Optional.<Token>empty()));
      }
    }
    inner.voices.addAll(outer);
    return inner.voices;
  }

  /** Takes the voices that start here out of the one that they are in, which is silent there */
  private void take(List<List<Item>> outer, int place, int start) {
    List<Item> around = outer.get(place);
    int first = 0;
    int position = 0;
    while (position < start || around.get(first).otherVoices.isEmpty()) {
      position += around.get(first).ticks();
      first++;
    }
    Item edge = around.get(first);
    int last = first + 1;
    while (!around.get(last).isVoicesEdge) {
      last++;
    }
    List<List<Item>> inside = new ArrayList<List<Item>>();
    inside.add(new ArrayList<Item>(around.subList(first + 1, last)));
    inside.addAll(edge.otherVoices);
    Token at = startOf(edge);
    if (edge.isCut || around.get(last).isCut || edge.isSameVoice) {
      throw CompileError.at(at, "voices inside another one can have no \\repeat with signs");
    }
    if (inside.size() > OUTER_VOICES) {
      throw CompileError.at(at, "only two voices can be inside another one, not " + inside.size());
    }
    int ticks = Item.ticks(inside.get(0));
    if (start < filled) {
      throw CompileError.at(at, "the other voice has voices inside it here already");
    }
    placeOther(outer.get(1 - place), start, start + ticks);
    // One with the same number is the voice around them itself, and stays there
    boolean isAround = edge.sideAround == place + 1;
    for (int i = 0; i < OUTER_VOICES; i++) {
      List<Item> voice = voices.get(i);
      if (isAround && i == place) {
        voice.addAll(silence(start + ticks - filled, Optional.of(at)));
        continue;
      }
      EventReader.checkLines(inside.get(i));
      if (start > filled) {
        voice.addAll(silence(start - filled, Optional.of(at)));
      } else if (!voice.isEmpty()) {
        checkNextTo(voice, inside.get(i), at);
      }
      voice.addAll(inside.get(i));
    }
    filled = start + ticks;
    List<Item> rests = around.subList(first, last + 1);
    rests.clear();
    if (!isAround) {
      rests.addAll(silence(ticks, Optional.of(at)));
      return;
    }
    for (Item item : inside.get(place)) {
      item.keepsPlace = true;
    }
    rests.addAll(inside.get(place));
  }

  /**
   * What is in the other voice at the same time keeps its place next to those inside, where one of
   * them has the same number; a \voiceThree or \voiceFour stands aside as usual
   */
  private static void placeOther(List<Item> other, int start, int end) {
    if (VoiceNumber.isHigh(other)) {
      return;
    }
    int position = 0;
    for (Item item : other) {
      if (position < end && position + item.ticks() > start) {
        item.keepsPlace = true;
      }
      position += item.ticks();
    }
  }

  /** Voices right after others are new ones, so nothing goes on from those before them */
  private static void checkNextTo(List<Item> before, List<Item> after, Token at) {
    boolean hasDirection = false;
    for (Item item : before) {
      hasDirection |= item.direction.isPresent() || item.beamChange.isPresent();
    }
    if (hasDirection || isShort(before) && isShort(after)) {
      throw CompileError.at(
          at, "these voices come right after others: write them all in one << { } \\\\ { } >>");
    }
  }

  /** Whether all that is played could be under one beam with what is next to it */
  private static boolean isShort(List<Item> voice) {
    boolean isShort = false;
    for (Item item : voice) {
      isShort |= item.isNote() && item.ticks() < Music.TICKS.get("Quarter");
    }
    return isShort;
  }

  /**
   * Skips that are as long together
   *
   * @param start where a later mistake in them is
   */
  static List<Item> silence(int ticks, Optional<Token> start) {
    List<Length> lengths = new ArrayList<Length>();
    if (ticks % SymbolReader.TICKS_PER_256TH == 0) {
      lengths.addAll(SymbolReader.lengths(ticks));
    } else {
      // Voices that start or end inside a tuplet; as nothing is drawn, any other length is as good
      lengths.add(SymbolReader.lengths(SymbolReader.TICKS_PER_QUARTER).get(0).lasting(ticks));
    }
    List<Item> silence = new ArrayList<Item>();
    for (Length length : lengths) {
      MarkTokenGroup tokens = new MarkTokenGroup();
      tokens.start = start;
      silence.add(Item.event(new Skip(length, new MarkGroup()), tokens));
    }
    return silence;
  }

  private static Token startOf(Item edge) {
    return edge.voicesToken.get();
  }
}
