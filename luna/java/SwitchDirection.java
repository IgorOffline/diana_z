package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.Token;

/** The parts of a \set doubleSlurs = ##t or \set Staff.connectArpeggios = ##t, or of its end */
final class SwitchDirection {
  private static final Pattern PARTS =
      Pattern.compile(
          "(\\\\once\\s+)?\\\\(set|unset)\\s+(?:([a-zA-Z]+)\\s*\\.\\s*)?([a-zA-Z]+)"
              + "(?:\\s*=\\s*##([tf]))?");

  final Token token;

  final boolean isOnce;

  /** What is before the dot, such as Staff; Voice without one, as it is then for the voice */
  final String owner;

  final String name;

  /** Empty where it ends one */
  final Optional<Boolean> value;

  private final String command;

  SwitchDirection(Token token) {
    Matcher parts = PARTS.matcher(token.getText());
    parts.matches();
    this.token = token;
    isOnce = Optional.ofNullable(parts.group(1)).isPresent();
    command = "\\" + parts.group(2);
    owner = Optional.ofNullable(parts.group(3)).orElse("Voice");
    name = parts.group(4);
    Optional<String> letter = Optional.ofNullable(parts.group(5));
    value = letter.isPresent() ? Optional.of(letter.get().equals("t")) : Optional.<Boolean>empty();
  }

  boolean isForStaff() {
    return owner.equals("Staff");
  }

  /** The same with this in front of its name, such as "Staff." */
  String with(String place) {
    String end = value.isPresent() ? " = " + (value.get() ? "##t" : "##f") : "";
    return (isOnce ? "\\once " : "") + command + " " + place + name + end;
  }

  /** The value of one in a \with, such as connectArpeggios = ##t */
  static boolean ofWith(LunaParser.FieldContext field) {
    String code = Tree.has(field.code) ? field.code.getText() : "";
    if (!code.equals("##t") && !code.equals("##f")) {
      String name = field.name.getText();
      throw CompileError.at(field, name + " needs ##t or ##f, as in " + name + " = ##t");
    }
    return code.equals("##t");
  }
}
