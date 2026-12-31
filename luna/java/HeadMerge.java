package luna;

import org.antlr.v4.runtime.Token;

/** A \mergeDifferentlyHeadedOn or the like, for all voices of a staff */
final class HeadMerge {
  /** A diana_music MergeKind: DifferentHeads or DifferentDots */
  final String kind;

  final boolean isOn;

  /** Whether it is only for the notes at this place, by a \once */
  final boolean isOnce;

  private HeadMerge(String text) {
    kind = text.contains("Headed") ? "DifferentHeads" : "DifferentDots";
    isOn = text.endsWith("On");
    isOnce = text.startsWith("\\once");
  }

  static HeadMerge read(Token token) {
    return new HeadMerge(token.getText());
  }
}
