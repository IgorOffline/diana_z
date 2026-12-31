package luna;

import java.util.Optional;

/** How the two parts of a \partCombine go together at one moment */
enum PartState {
  /** Each part has stems of its own, those of the first one up and those of the second one down */
  APART,
  /** Two notes on one stem */
  CHORD,
  /** Both parts have the same notes, which are drawn once */
  UNISON,
  FIRST_SOLO,
  SECOND_SOLO,
  /** The same rests, which are drawn once */
  BOTH_SILENT,
  /** Different rests, which are all drawn */
  SILENT_APART,
  /** Only the rests of the first part are drawn */
  FIRST_SILENT,
  SECOND_SILENT;

  boolean isSilent() {
    switch (this) {
      case BOTH_SILENT:
      case SILENT_APART:
      case FIRST_SILENT:
      case SECOND_SILENT:
        return true;
      default:
        return false;
    }
  }

  /** What is over the staff where this starts, if anything */
  Optional<String> words() {
    switch (this) {
      case UNISON:
        return Optional.of("a2");
      case FIRST_SOLO:
        return Optional.of("Solo");
      case SECOND_SOLO:
        return Optional.of("Solo II");
      default:
        return Optional.empty();
    }
  }

  /**
   * Where what starts now in a part is drawn; empty when only the other part is
   *
   * @param isFirst whether it is the first part
   * @param isLeading whether it is the part that is drawn for both where they are the same
   */
  Optional<PartVoice> voice(boolean isFirst, boolean isLeading) {
    switch (this) {
      case APART:
      case SILENT_APART:
        return Optional.of(isFirst ? PartVoice.UPPER : PartVoice.LOWER);
      case CHORD:
        return Optional.of(PartVoice.SHARED);
      case FIRST_SOLO:
      case SECOND_SOLO:
        return isLeading ? Optional.of(PartVoice.SOLO) : Optional.<PartVoice>empty();
      default:
        return isLeading ? Optional.of(PartVoice.SHARED) : Optional.<PartVoice>empty();
    }
  }
}
