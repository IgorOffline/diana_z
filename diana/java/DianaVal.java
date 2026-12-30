package diana;

import java.util.Optional;

/** A val or var */
final class DianaVal {
  /** With the ? of what may be missing */
  final String name;

  /** One of DianaType: str, i32, ara_i32, i32?, ... */
  final String type;

  /** How the Rust reads it */
  final String rust;

  final boolean isVar;

  private DianaVal(String name, String type, String rust, boolean isVar) {
    this.name = name;
    this.type = type;
    this.rust = rust;
    this.isVar = isVar;
  }

  /** Names each value as it is given, so that two of one type cannot trade places */
  static final class Builder {
    private Optional<String> name = Optional.empty();
    private Optional<String> type = Optional.empty();
    private Optional<String> rust = Optional.empty();
    private Optional<Boolean> isVar = Optional.empty();

    Builder name(String name) {
      this.name = Optional.of(name);
      return this;
    }

    Builder type(String type) {
      this.type = Optional.of(type);
      return this;
    }

    Builder rust(String rust) {
      this.rust = Optional.of(rust);
      return this;
    }

    Builder isVar(boolean isVar) {
      this.isVar = Optional.of(isVar);
      return this;
    }

    DianaVal build() {
      if (!name.isPresent() || !type.isPresent() || !rust.isPresent() || !isVar.isPresent()) {
        throw new IllegalStateException("a DianaVal needs its name, type, rust and isVar");
      }
      return new DianaVal(name.get(), type.get(), rust.get(), isVar.get());
    }
  }

  /** The Rust copies a number by itself; a str or an array stays, and a clone goes on */
  String given() {
    return DianaType.isCopy(type) ? rust : rust.replaceFirst("^\\*", "") + ".clone()";
  }
}
