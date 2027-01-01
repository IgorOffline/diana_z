package luna;

import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import org.antlr.v4.runtime.Token;

/**
 * The last \stemUp, \slurDown, \slurDashed and so on of each kind in a voice, by what
 * DirectionRule.kind says; one after a \once is only for the next note or rest
 */
final class DirectionTable {
  private final Map<String, Token> always = new TreeMap<String, Token>();
  private final Map<String, Token> once = new TreeMap<String, Token>();

  void put(Token direction) {
    String kind = DirectionRule.kind(direction);
    if (DirectionRule.isOnce(direction)) {
      once.put(kind, direction);
      return;
    }
    // One that stays also ends a \once right before it
    once.remove(kind);
    always.put(kind, direction);
  }

  void remove(String kind) {
    once.remove(kind);
    always.remove(kind);
  }

  void take(DirectionTable other, String kind) {
    if (other.always.containsKey(kind)) {
      always.put(kind, other.always.get(kind));
    }
    if (other.once.containsKey(kind)) {
      once.put(kind, other.once.get(kind));
    }
  }

  void takeAll(DirectionTable other) {
    always.putAll(other.always);
    once.putAll(other.once);
  }

  void endOnce() {
    once.clear();
  }

  void checkBeforeGrace() {
    for (Token direction : once.values()) {
      throw DirectionRule.onceBeforeGrace(direction);
    }
  }

  /** The \stemUp or \stemDown that holds; empty without one, and after a \stemNeutral */
  Optional<Token> side(String kind) {
    return withoutNeutral(last(kind));
  }

  /** The same for what comes after the next note or rest */
  Optional<Token> laterSide(String kind) {
    return withoutNeutral(Optional.ofNullable(always.get(kind)));
  }

  boolean isNeutral(String kind) {
    return last(kind).isPresent() && !side(kind).isPresent();
  }

  boolean isAlwaysNeutral(String kind) {
    return always.containsKey(kind) && !laterSide(kind).isPresent();
  }

  /** How the \slur, \tie or \phrasingSlur is drawn, such as Dashed; empty for a solid one */
  Optional<String> style(String curve) {
    Optional<Token> style = last(DirectionRule.styleKind(curve));
    if (!style.isPresent() || style.get().getText().endsWith(curve + "Solid")) {
      return Optional.empty();
    }
    return Optional.of(DirectionRule.lastWord(style.get()).substring(curve.length()));
  }

  /** How far aside the notes stand, 1 for a \shiftOn; empty when their voice says it */
  Optional<Integer> shift() {
    Optional<Token> shift = last("\\shift");
    if (!shift.isPresent()) {
      return Optional.empty();
    }
    String name = DirectionRule.lastWord(shift.get());
    // One n for \shiftOn, two for \shiftOnn
    return Optional.of(name.endsWith("Off") ? 0 : name.length() - "\\shiftO".length());
  }

  private Optional<Token> last(String kind) {
    return Optional.ofNullable(once.containsKey(kind) ? once.get(kind) : always.get(kind));
  }

  private static Optional<Token> withoutNeutral(Optional<Token> direction) {
    boolean isNeutral = direction.isPresent() && direction.get().getText().endsWith("Neutral");
    return isNeutral ? Optional.<Token>empty() : direction;
  }
}
