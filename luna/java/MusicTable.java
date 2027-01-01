package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;

/** The music of a file that can be used by its name: that of its blocks and of its variables */
final class MusicTable {
  private final Map<String, LunaParser.MusicContext> blocks =
      new HashMap<String, LunaParser.MusicContext>();

  /** In the order of the file; several can have the same name */
  private final List<LunaParser.VariableContext> variables =
      new ArrayList<LunaParser.VariableContext>();

  void add(LunaParser.MusicContext block) {
    blocks.put(block.name.getText(), block);
  }

  void add(LunaParser.VariableContext variable) {
    variables.add(variable);
  }

  /** The notes of \melody; LunaError has checked that there is music with this name before it */
  List<LunaParser.EventContext> eventsOf(LunaParser.NamedContext use) {
    String name = use.MUSIC_NAME().getText().substring(1);
    Optional<LunaParser.VariableContext> variable = variable(name, use);
    if (!variable.isPresent()) {
      return blocks.get(name).event();
    }
    List<LunaParser.EventContext> events = variable.get().event();
    boolean isOnlyBlock = events.size() == 1 && Tree.has(events.get(0).block());
    return isOnlyBlock ? events.get(0).block().event() : events;
  }

  /**
   * The last variable with this name that is before its use, by their places in the file: those do
   * not change where VariableTable.java puts a staff that uses it in another place
   */
  private Optional<LunaParser.VariableContext> variable(String name, ParserRuleContext use) {
    Optional<LunaParser.VariableContext> found = Optional.empty();
    for (LunaParser.VariableContext variable : variables) {
      boolean isBefore = variable.stop.getStopIndex() < use.start.getStartIndex();
      if (isBefore && VariableTable.name(variable.start).equals(name)) {
        found = Optional.of(variable);
      }
    }
    return found;
  }

  /**
   * An error in music that is fine on its own, but not where this score or other music uses it,
   * also says so
   */
  CompileError withUse(CompileError error, ParserRuleContext user, String name) {
    for (LunaParser.MusicContext block : blocks.values()) {
      if (block != user && error.isBetween(block.start, block.stop)) {
        return withUse(error, name, block.name.getText());
      }
    }
    for (LunaParser.VariableContext variable : variables) {
      if (error.isBetween(variable.start, variable.stop)) {
        return withUse(error, name, VariableTable.name(variable.start));
      }
    }
    return error;
  }

  private static CompileError withUse(CompileError error, String user, String used) {
    return error.withText(error.text() + " (where '" + user + "' uses \\" + used + ")");
  }
}
