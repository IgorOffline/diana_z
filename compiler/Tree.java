package compiler;

import java.util.Optional;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Asks ANTLR's parse tree about a part that may be missing, such as ctx.NAME(): the generated
 * parser gives null for one, and this is the border where that becomes an Optional
 */
public final class Tree {

  private Tree() {}

  /** Whether the rule matched this part, a rule or a token */
  public static boolean has(ParseTree part) {
    return Optional.ofNullable(part).isPresent();
  }

  /** Whether the rule matched the token of this label, such as name=NAME */
  public static boolean has(Token label) {
    return Optional.ofNullable(label).isPresent();
  }
}
