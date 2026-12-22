package compiler;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.DynamicTest.dynamicTest;

import java.util.ArrayList;
import java.util.List;
import java.util.function.UnaryOperator;
import org.antlr.v4.runtime.CharStreams;
import org.junit.jupiter.api.DynamicTest;

/** Tests written as a list: a source, what it should become, the next source, ... */
public final class Cases {

  private Cases() {}

  /** One test for each source, named after it */
  public static List<DynamicTest> each(
      UnaryOperator<String> translate, String... sourcesAndExpected) {
    if (sourcesAndExpected.length % 2 != 0) {
      throw new IllegalArgumentException("the last source has nothing it should become");
    }
    List<DynamicTest> tests = new ArrayList<>();
    for (int i = 0; i < sourcesAndExpected.length; i += 2) {
      String source = sourcesAndExpected[i];
      String expected = sourcesAndExpected[i + 1];
      tests.add(dynamicTest(source, () -> assertEquals(expected, translate.apply(source))));
    }
    return tests;
  }

  /** The Rust a module becomes, or the mistake the translator finds in it */
  public static String translate(Translator.Language language, String source) {
    try {
      return language.translate(CharStreams.fromString(source), true);
    } catch (CompileError e) {
      return e.getMessage();
    }
  }
}
