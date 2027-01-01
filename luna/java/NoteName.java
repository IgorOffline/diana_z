package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/**
 * The names of notes in each language: \language "english" has cs for C sharp and bf for B flat
 * from there on, up to the next \language, also after the braces around it end. Without one they
 * are those of "nederlands": cis and bes
 */
final class NoteName {

  private NoteName() {}

  static final String DEFAULT = "nederlands";

  /** Each language and its names, in the order that errors name them */
  private static final Map<String, Map<String, String[]>> LANGUAGES =
      new HashMap<String, Map<String, String[]>>();

  private static final List<String> ORDER = new ArrayList<String>();

  private static final String[] LETTERS = {"C", "D", "E", "F", "G", "A", "B"};

  private static final String[] SYLLABLES = {"Do", "Re", "Mi", "Fa", "Sol", "La", "Si"};

  /**
   * Where each \language of the file being translated starts, by its place in the file. The readers
   * that look up names are static, so this is set again at the start of each file
   */
  private static final TreeMap<Integer, String> IN_FORCE = new TreeMap<Integer, String>();

  static {
    Map<String, String[]> nederlands = language(DEFAULT);
    for (String letter : LETTERS) {
      String name = letter.toLowerCase();
      add(nederlands, letter, name, name + "is", name + "isis", name + "es", name + "eses");
      addQuarters(nederlands, letter, name + "ih", name + "isih", name + "eh", name + "eseh");
    }
    // e and a can drop the e of es: es is ees and as is aes
    add(nederlands, "E", "Flat", "es");
    add(nederlands, "E", "DoubleFlat", "eses");
    add(nederlands, "A", "Flat", "as");
    add(nederlands, "A", "DoubleFlat", "ases");

    Map<String, String[]> english = language("english");
    for (String letter : LETTERS) {
      String name = letter.toLowerCase();
      add(english, letter, name, name + "s", name + "ss", name + "f", name + "ff");
      add(english, letter, "DoubleSharp", name + "x");
      addQuarters(english, letter, name + "qs", name + "tqs", name + "qf", name + "tqf");
      add(
          english,
          letter,
          name + "-natural",
          name + "-sharp",
          name + "-sharpsharp",
          name + "-flat",
          name + "-flatflat");
    }

    // Their h is B, and b is B flat
    Map<String, String[]> deutsch = language("deutsch");
    add(deutsch, "C", "c", "cis", "cisis", "ces", "ceses");
    add(deutsch, "D", "d", "dis", "disis", "des", "deses");
    add(deutsch, "E", "e", "eis", "eisis", "es", "eses");
    add(deutsch, "F", "f", "fis", "fisis", "fes", "feses");
    add(deutsch, "G", "g", "gis", "gisis", "ges", "geses");
    add(deutsch, "A", "a", "ais", "aisis", "as", "asas");
    add(deutsch, "A", "DoubleFlat", "ases");
    add(deutsch, "B", "h", "his", "hisis", "b", "heses");
    for (String letter : LETTERS) {
      String name = letter.equals("B") ? "h" : letter.toLowerCase();
      addQuarters(deutsch, letter, name + "ih", name + "isih", name + "eh", name + "eseh");
    }
    // Two of these have other names: es and as are short for ees and aes
    deutsch.remove("eeseh");
    deutsch.remove("aeseh");
    add(deutsch, "E", "HalfFlat", "eh");
    add(deutsch, "E", "FlatAndHalf", "eseh");
    add(deutsch, "A", "HalfFlat", "ah");
    add(deutsch, "A", "FlatAndHalf", "asah");
    add(deutsch, "A", "FlatAndHalf", "aseh");

    // d for diesis (sharp) and b for bemolle (flat)
    Map<String, String[]> italiano = language("italiano");
    String[] syllables = {"do", "re", "mi", "fa", "sol", "la", "si"};
    for (int i = 0; i < syllables.length; i++) {
      String name = syllables[i];
      add(italiano, LETTERS[i], name, name + "d", name + "dd", name + "b", name + "bb");
      addQuarters(italiano, LETTERS[i], name + "sd", name + "dsd", name + "sb", name + "bsb");
    }

    // The same but for quarter tones, and a sharp can also be an s
    Map<String, String[]> catalan = language("catalan");
    for (int i = 0; i < syllables.length; i++) {
      String name = syllables[i];
      add(catalan, LETTERS[i], name, name + "d", name + "dd", name + "b", name + "bb");
      add(catalan, LETTERS[i], "Sharp", name + "s");
      add(catalan, LETTERS[i], "DoubleSharp", name + "ss");
      addQuarters(catalan, LETTERS[i], name + "qd", name + "tqd", name + "qb", name + "tqb");
      add(catalan, LETTERS[i], "HalfSharp", name + "qs");
      add(catalan, LETTERS[i], "SharpAndHalf", name + "tqs");
    }
    // Its own name for itself, which no error has to name
    LANGUAGES.put("català", catalan);
  }

  private static Map<String, String[]> language(String name) {
    Map<String, String[]> names = new HashMap<String, String[]>();
    LANGUAGES.put(name, names);
    ORDER.add(name);
    return names;
  }

  private static void add(
      Map<String, String[]> names,
      String letter,
      String natural,
      String sharp,
      String doubleSharp,
      String flat,
      String doubleFlat) {
    add(names, letter, "Natural", natural);
    add(names, letter, "Sharp", sharp);
    add(names, letter, "DoubleSharp", doubleSharp);
    add(names, letter, "Flat", flat);
    add(names, letter, "DoubleFlat", doubleFlat);
  }

  /** The names of the quarter tones of a letter */
  private static void addQuarters(
      Map<String, String[]> names,
      String letter,
      String halfSharp,
      String sharpAndHalf,
      String halfFlat,
      String flatAndHalf) {
    add(names, letter, "HalfSharp", halfSharp);
    add(names, letter, "SharpAndHalf", sharpAndHalf);
    add(names, letter, "HalfFlat", halfFlat);
    add(names, letter, "FlatAndHalf", flatAndHalf);
  }

  private static void add(
      Map<String, String[]> names, String letter, String accidental, String name) {
    names.put(name, new String[] {letter, accidental});
  }

  /** Before each file: no \language yet */
  static void reset() {
    IN_FORCE.clear();
  }

  /** \language "english": its names are in force from here on, if Luna has them */
  static void use(Token language) {
    String text = language.getText();
    int quote = text.indexOf('"');
    if (quote < 0) {
      throw CompileError.at(
          language, "a \\language needs its name in quotes, as in \\language \"english\"");
    }
    String name = text.substring(quote + 1, text.length() - 1);
    if (!LANGUAGES.containsKey(name)) {
      throw CompileError.at(
          language, "\\language \"" + name + "\" is not supported: use " + languages());
    }
    IN_FORCE.put(language.getStartIndex(), name);
  }

  /** "nederlands", "english", "deutsch", "italiano" or "catalan" */
  private static String languages() {
    String text = "";
    for (int i = 0; i < ORDER.size(); i++) {
      if (i > 0) {
        text += i == ORDER.size() - 1 ? " or " : ", ";
      }
      text += "\"" + ORDER.get(i) + "\"";
    }
    return text;
  }

  /** Whether it is the name of a note in any of the languages */
  static boolean isName(String name) {
    for (String language : ORDER) {
      if (LANGUAGES.get(language).containsKey(name)) {
        return true;
      }
    }
    return false;
  }

  /** cs after \language "english" -> C */
  static String letter(Token name) {
    return find(name.getText(), name)[0];
  }

  /** cs after \language "english" -> Sharp */
  static String accidental(Token name) {
    return find(name.getText(), name)[1];
  }

  /**
   * The letter and the accidental of this name, which is at the token, such as the e of the /e of a
   * chord, in the language in force there
   */
  static String[] find(String name, Token at) {
    String language = languageAt(at);
    if (LANGUAGES.get(language).containsKey(name)) {
      return LANGUAGES.get(language).get(name);
    }
    String error = name + " is not a note name in \"" + language + "\"";
    for (String other : ORDER) {
      if (LANGUAGES.get(other).containsKey(name)) {
        throw CompileError.at(
            at,
            error
                + ", but it is one in \""
                + other
                + "\": write \\language \""
                + other
                + "\" before it");
      }
    }
    throw CompileError.at(at, error);
  }

  /** The name of a note at this token, without its octave: bes for B flat, or bf in English */
  static String written(Pitch pitch, Token at) {
    String shortest = "";
    for (Map.Entry<String, String[]> entry : LANGUAGES.get(languageAt(at)).entrySet()) {
      String[] found = entry.getValue();
      String name = entry.getKey();
      // Some notes have two names, such as es and ees
      boolean isBetter =
          shortest.isEmpty()
              || name.length() < shortest.length()
              || name.length() == shortest.length() && name.compareTo(shortest) < 0;
      if (found[0].equals(pitch.letter) && found[1].equals(pitch.accidental) && isBetter) {
        shortest = name;
      }
    }
    return shortest;
  }

  private static String languageAt(Token at) {
    Optional<Map.Entry<Integer, String>> entry =
        Optional.ofNullable(IN_FORCE.floorEntry(at.getStartIndex()));
    return entry.isPresent() ? entry.get().getValue() : DEFAULT;
  }

  /**
   * The name and the accidental that a root or bass has in the name of a chord
   *
   * @param style \germanChords, for example, or \englishChords for the usual ones
   * @param isBass whether it is after a /, where German names have small letters and are spelled
   *     out
   */
  static String[] inChord(Pitch pitch, String style, boolean isBass) {
    boolean isGerman = style.equals("\\germanChords") || style.equals("\\semiGermanChords");
    if (isGerman && isBass) {
      return new String[] {german(pitch), "Natural"};
    }
    String name = pitch.letter;
    if (isGerman && pitch.letter.equals("B")) {
      if (!pitch.accidental.equals("Flat")) {
        name = "H";
      } else if (style.equals("\\germanChords")) {
        return new String[] {"B", "Natural"};
      }
    } else if (style.equals("\\italianChords") || style.equals("\\frenchChords")) {
      name = SYLLABLES[Arrays.asList(LETTERS).indexOf(pitch.letter)];
      if (name.equals("Re") && style.equals("\\frenchChords")) {
        name = "Ré";
      }
    }
    return new String[] {name, pitch.accidental};
  }

  /** fis for F sharp, and as for A flat */
  private static String german(Pitch pitch) {
    if (pitch.letter.equals("A") && pitch.accidental.equals("DoubleFlat")) {
      return "asas";
    }
    for (Map.Entry<String, String[]> entry : LANGUAGES.get("deutsch").entrySet()) {
      String[] named = entry.getValue();
      if (named[0].equals(pitch.letter) && named[1].equals(pitch.accidental)) {
        return entry.getKey();
      }
    }
    return pitch.letter;
  }
}
