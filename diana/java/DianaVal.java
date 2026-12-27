package diana;

/** A val or var */
final class DianaVal {
  /** With the ? of what may be missing */
  final String name;

  /** One of DianaType: str, i32, ara_i32, i32?, ... */
  final String type;

  /** How the Rust reads it */
  final String rust;

  /** Whether it can be set again */
  final boolean isVar;

  DianaVal(String name, String type, String rust, boolean isVar) {
    this.name = name;
    this.type = type;
    this.rust = rust;
    this.isVar = isVar;
  }

  /** The Rust copies a number by itself; a str or an array stays, and a clone goes on */
  String given() {
    return DianaType.isCopy(type) ? rust : rust.replaceFirst("^\\*", "") + ".clone()";
  }
}
