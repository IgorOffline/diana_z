package luna;

import java.util.Optional;
import luna.Music.Pitch;

/** The two pitches after an \inversion or \modalTranspose: the first one becomes the second one */
final class ScaleMove {
  final Pitch from;
  final Pitch to;

  private ScaleMove(Pitch from, Pitch to) {
    this.from = from;
    this.to = to;
  }

  /** Names each value as it is given, so that two of one type cannot trade places */
  static final class Builder {
    private Optional<Pitch> from = Optional.empty();
    private Optional<Pitch> to = Optional.empty();

    Builder from(Pitch from) {
      this.from = Optional.of(from);
      return this;
    }

    Builder to(Pitch to) {
      this.to = Optional.of(to);
      return this;
    }

    ScaleMove build() {
      if (!from.isPresent() || !to.isPresent()) {
        throw new IllegalStateException("a ScaleMove needs its from and to");
      }
      return new ScaleMove(from.get(), to.get());
    }
  }
}
