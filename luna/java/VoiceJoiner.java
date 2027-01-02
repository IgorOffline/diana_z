package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.Token;

/**
 * Adds notes to a voice that has others, or silence, at the same time. Whole notes have no stem, so
 * one that is not as long as another stands beside it, in a voice of its own
 */
final class VoiceJoiner {
  private static final List<String> STEMLESS = Arrays.asList("Whole", "DoubleWhole");

  private final List<Item> voice;
  private final JoinedNotes joined;
  private final boolean canAdd;

  /** What is beside the voice, with the silence between, and when it starts */
  private final List<Item> others = new ArrayList<Item>();

  private int othersStart = 0;

  /**
   * @param canAdd whether there can be a voice beside this one
   */
  VoiceJoiner(List<Item> voice, JoinedNotes joined, boolean canAdd) {
    this.voice = voice;
    this.joined = joined;
    this.canAdd = canAdd;
  }

  /**
   * @param from when the notes start, in ticks from the start of the voice
   */
  void join(int from) {
    int start = from;
    for (Item item : joined.items) {
      if (item.event.isPresent()) {
        add(item, start);
      }
      start += item.ticks();
    }
  }

  /** Gives this reader what has no place in the voice */
  void addOthers(PassingVoiceReader reader) {
    if (!others.isEmpty()) {
      reader.add(joined.name, others, othersStart);
    }
  }

  /** Puts it beside the voice, with the \voiceTwo or the like that the voice has there */
  private void addBeside(Item item, int start) {
    if (others.isEmpty()) {
      othersStart = start;
      Optional<Token> number = Optional.empty();
      int position = 0;
      for (Item one : voice) {
        if (position <= start && one.voiceNumber.isPresent()) {
          number = one.voiceNumber;
        }
        position += one.ticks();
      }
      if (number.isPresent()) {
        others.add(Item.voiceNumber(number.get()));
      }
    }
    int silent = start - othersStart - Item.ticks(others);
    if (silent > 0) {
      others.addAll(InnerVoices.silence(silent, item.marks.start));
    }
    item.keepsPlace = true;
    others.add(item);
  }

  /** Whether it is a rest, or a note without a stem, which needs none together with others */
  private static boolean hasNoStem(Item item) {
    return !item.isNote() || STEMLESS.contains(item.event.get().length.duration);
  }

  private void add(Item item, int start) {
    if (item.isSkip() && item.marks.isEmpty()) {
      return;
    }
    int length = Item.ticks(voice);
    int end = start + item.ticks();
    if (length < end) {
      List<Item> silence = InnerVoices.silence(end - length, item.marks.start);
      for (Item one : silence) {
        takeVoice(one);
      }
      voice.addAll(silence);
    }
    // The events of the voice that are played while this one is
    int first = -1;
    int last = -1;
    int firstStart = 0;
    int lastEnd = 0;
    int ticks = 0;
    for (int i = 0; i < voice.size(); i++) {
      int next = ticks + voice.get(i).ticks();
      if (next > start && ticks < end) {
        if (first < 0) {
          first = i;
          firstStart = ticks;
        }
        last = i;
        lastEnd = next;
      }
      ticks = next;
    }
    Item there = voice.get(first);
    boolean isSign = item.isSkip() && !there.isSkip();
    if (firstStart == start && (first == last && lastEnd == end || isSign)) {
      voice.set(first, VoiceChord.of(there, item, joined.name));
      return;
    }
    boolean canBeBeside = canAdd && !item.isSkip() && hasNoStem(item);
    boolean isBesideNote = false;
    for (Item other : voice.subList(first, last + 1)) {
      canBeBeside &= !other.event.isPresent() || hasNoStem(other);
      isBesideNote |= other.isNote();
    }
    if (canBeBeside && isBesideNote) {
      addBeside(item, start);
      return;
    }
    replaceSkips(item, first, last, start - firstStart, lastEnd - end);
  }

  /**
   * Puts the event in the place of these skips
   *
   * @param before for how long the first of them goes on before it
   * @param after for how long the last one goes on after it
   */
  private void replaceSkips(Item item, int first, int last, int before, int after) {
    for (int i = first; i <= last; i++) {
      Item there = voice.get(i);
      boolean canGo = there.isSkip() && !there.tuplet.isPresent() && !there.joined.isPresent();
      // The signs of the first one are for the event, or stay where they are
      canGo &= i == first || there.marks.isEmpty();
      if (!canGo && !there.barCheck.isPresent()) {
        throw notTogether(item);
      }
    }
    Item skip = voice.get(first);
    Item lastSkip = voice.get(last);
    List<Item> items = new ArrayList<Item>();
    if (before > 0) {
      items.addAll(JoinReader.cut(skip, before));
      takeVoice(item);
      items.add(item);
    } else {
      Item whole = skip.withLength(item.event.get().length);
      items.add(VoiceChord.of(whole, item, joined.name));
    }
    if (after > 0) {
      items.addAll(InnerVoices.silence(after, lastSkip.marks.start));
    }
    for (Item one : items) {
      takeVoice(one);
    }
    voice.subList(first, last + 1).clear();
    voice.addAll(first, items);
  }

  private void takeVoice(Item item) {
    if (!voice.isEmpty()) {
      item.takeVoice(voice.get(0));
    }
  }

  private CompileError notTogether(Item item) {
    Optional<Token> start = item.marks.start;
    return CompileError.at(
        start.orElse(joined.name),
        "the voice "
            + joined.name.getText()
            + " has something else at the same time that does not start and end with this: only"
            + " what is equally long can have one stem, so write a \\new Voice for it");
  }
}
