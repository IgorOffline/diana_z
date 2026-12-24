package compiler;

import java.util.Arrays;
import java.util.HashSet;
import java.util.Set;

/** What the names in a Diana or Luna file are called in the Rust */
public final class RustName {

  private RustName() {}

  private static final Set<String> KEYWORDS =
      new HashSet<String>(
          Arrays.asList(
              ("abstract as async await become box break const continue crate do dyn else enum"
                   + " extern false final fn for gen if impl in let loop macro match mod move mut"
                   + " override priv pub ref return self static struct super trait true try type"
                   + " typeof unsafe unsized use virtual where while yield")
                  .split(" ")));

  /** loop -> _loop, as Rust has a meaning for it; any other name stays the same */
  public static String of(String name) {
    return KEYWORDS.contains(name) ? "_" + name : name;
  }
}
