package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import org.antlr.v4.runtime.Token;

/** A \tag "part", \keepWithTag "part" or \removeWithTag "part" among syllables, with its names */
final class LyricsTag {
  private static final Pattern QUOTED = Pattern.compile("\"([^\"]*)\"");
  private static final Pattern PLAIN = Pattern.compile("[a-zA-Z_][a-zA-Z0-9_-]*");

  private LyricsTag() {}

  /** Whether it leaves out some of what is after it, and is not a \tag */
  static boolean isFilter(Token tag) {
    return !tag.getText().startsWith("\\tag");
  }

  static TagFilter filter(Token tag) {
    return new TagFilter(names(tag), tag.getText().startsWith("\\keepWithTag"));
  }

  /** Those of "a","b", #'a or #'(a b) */
  static List<String> names(Token tag) {
    String text = tag.getText().replaceFirst("^\\\\[a-zA-Z]+", "");
    boolean isQuoted = text.contains("\"");
    Matcher name = (isQuoted ? QUOTED : PLAIN).matcher(text);
    List<String> names = new ArrayList<String>();
    while (name.find()) {
      names.add(isQuoted ? name.group(1) : name.group());
    }
    return names;
  }
}
