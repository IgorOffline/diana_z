package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import org.antlr.v4.runtime.Token;

/**
 * A property that a staff has for all its voices, such as OttavaBracket.padding, or that all staves
 * have together: what each \override, \set or the like says about it, and from when on
 */
final class StaffProperty {
  private final String name;

  /** One that is at this tick of this staff */
  private static final class Change {
    final Token token;
    final StaffSetup staff;

    Change(Token token, StaffSetup staff) {
      this.token = token;
      this.staff = staff;
    }
  }

  /** By the tick they are at; those of one tick are in the order that they are read in */
  private final TreeMap<Integer, List<Change>> changes = new TreeMap<Integer, List<Change>>();

  StaffProperty(String name) {
    this.name = name;
  }

  void add(Token change, int position, StaffSetup staff) {
    if (!changes.containsKey(position)) {
      changes.put(position, new ArrayList<Change>());
    }
    changes.get(position).add(new Change(change, staff));
  }

  /**
   * What counts for something at this tick of this staff, when all staves are read: that of the
   * staff itself, or else that of the score
   */
  Optional<Token> at(int position, StaffSetup staff) {
    Optional<Token> own = at("Staff." + name, position, staff);
    return own.isPresent() ? own : at("Score." + name, position, staff);
  }

  /** What is at the same tick counts too, whether it is written before or after it */
  private Optional<Token> at(String fullName, int position, StaffSetup staff) {
    boolean isForAll = fullName.startsWith("Score.");
    SignLook look = new SignLook();
    for (Map.Entry<Integer, List<Change>> each : changes.headMap(position, true).entrySet()) {
      for (Change change : each.getValue()) {
        boolean isHere = isForAll || change.staff == staff;
        if (isHere && SignLook.name(change.token).equals(fullName)) {
          look.put(change.token);
        }
      }
      if (each.getKey() < position) {
        look.endOnce();
      }
    }
    return look.now(fullName);
  }
}
