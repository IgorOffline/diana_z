package luna;

/** Which voice of a \partCombine something is in; a beam never goes from one to another */
enum PartVoice {
  UPPER,
  LOWER,
  /** For both parts together, which looks like the only voice of its staff */
  SHARED,
  /** For one part while the other one rests, which looks like the only voice too */
  SOLO;

  boolean isAlone() {
    return this == SHARED || this == SOLO;
  }
}
