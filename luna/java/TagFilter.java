package luna;

import java.util.ArrayList;
import java.util.List;

/** A \keepWithTag or \removeWithTag around some music, and what it leaves out of it */
final class TagFilter {
  private final List<String> names;
  private final boolean isKeeping;

  /** How many \relative and \fixed are around it, and how many \retrograde */
  private final int octavesAround;

  private final int retrogradesAround;

  TagFilter(List<String> names, boolean isKeeping, ItemReader reader) {
    this.names = new ArrayList<String>(names);
    this.isKeeping = isKeeping;
    this.octavesAround = reader.octavesAround;
    this.retrogradesAround = reader.retrogradesAround;
  }

  /** One among syllables, which have no octaves and are never turned around */
  TagFilter(List<String> names, boolean isKeeping) {
    this.names = new ArrayList<String>(names);
    this.isKeeping = isKeeping;
    this.octavesAround = 0;
    this.retrogradesAround = 0;
  }

  /** Whether music with all of these tags is left out: with \keepWithTag that is without its own */
  boolean leavesOut(List<String> tags) {
    for (String tag : tags) {
      if (names.contains(tag)) {
        return !isKeeping;
      }
    }
    return isKeeping;
  }

  /**
   * Whether it is inside the \relative that the music is in: then the notes that it leaves out do
   * not count for the octave of the next one
   */
  boolean isBeforeRelative(ItemReader reader) {
    return octavesAround == reader.octavesAround;
  }

  /** The same for a \retrograde, which gives each q its chord before it turns the music around */
  boolean isBeforeRetrograde(ItemReader reader) {
    return retrogradesAround == reader.retrogradesAround;
  }
}
