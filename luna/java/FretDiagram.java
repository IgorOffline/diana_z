package luna;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Optional;

/** A small grid that shows where the fingers go: string 1 is the highest one of a guitar */
final class FretDiagram {
  final int strings;

  /** How many frets it shows, unless its dots need more */
  int leastFrets = 4;

  /** How large it is: 100 has its strings one staff space apart */
  int percent = 100;

  /** A diana_music DiagramFingers: Hidden, InDot or UnderString */
  String fingers = "Hidden";

  final List<Dot> dots = new ArrayList<Dot>();

  final List<Integer> open = new ArrayList<Integer>();

  final List<Integer> muted = new ArrayList<Integer>();

  final List<Barre> barres = new ArrayList<Barre>();

  FretDiagram(int strings) {
    this.strings = strings;
  }

  /** A place where a string is pressed down */
  static final class Dot {
    final int string;
    final int fret;

    /** 1 to 4, or T for the thumb */
    final Optional<String> finger;

    private Dot(int string, int fret, Optional<String> finger) {
      this.string = string;
      this.fret = fret;
      this.finger = finger;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<Integer> string = Optional.empty();
      private Optional<Integer> fret = Optional.empty();
      private Optional<String> finger = Optional.empty();

      Builder string(int string) {
        this.string = Optional.of(string);
        return this;
      }

      Builder fret(int fret) {
        this.fret = Optional.of(fret);
        return this;
      }

      Builder finger(Optional<String> finger) {
        this.finger = finger;
        return this;
      }

      Dot build() {
        if (!string.isPresent() || !fret.isPresent()) {
          throw new IllegalStateException("a Dot needs its string and fret");
        }
        return new Dot(string.get(), fret.get(), finger);
      }
    }
  }

  /** One finger over several strings */
  static final class Barre {
    /** The lowest string, whose number is the higher one */
    final int from;

    final int to;
    final int fret;

    private Barre(int from, int to, int fret) {
      this.from = from;
      this.to = to;
      this.fret = fret;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<Integer> from = Optional.empty();
      private Optional<Integer> to = Optional.empty();
      private Optional<Integer> fret = Optional.empty();

      Builder from(int string) {
        this.from = Optional.of(string);
        return this;
      }

      Builder to(int string) {
        this.to = Optional.of(string);
        return this;
      }

      Builder fret(int fret) {
        this.fret = Optional.of(fret);
        return this;
      }

      Barre build() {
        if (!from.isPresent() || !to.isPresent() || !fret.isPresent()) {
          throw new IllegalStateException("a Barre needs its two strings and its fret");
        }
        return new Barre(from.get(), to.get(), fret.get());
      }
    }
  }

  /** Whether an x or o is over this string already */
  boolean hasSign(int string) {
    return open.contains(string) || muted.contains(string);
  }

  /** Whether all barres are at a fret that can be seen, which only the dots choose */
  boolean showsBarres() {
    int highest = 0;
    for (Dot dot : dots) {
      highest = Math.max(highest, dot.fret);
    }
    int last = Math.max(highest, leastFrets);
    for (Barre barre : barres) {
      if (barre.fret > last) {
        return false;
      }
    }
    return true;
  }

  /** The Rust code for it: FretDiagram::new(6).with_muted(6).with_dot(5, 3).with_open(1) */
  String rust() {
    String rust = "FretDiagram::new(" + strings + ")";
    rust += leastFrets == 4 ? "" : ".with_frets(" + leastFrets + ")";
    rust += percent == 100 ? "" : ".with_percent(" + percent + ")";
    if (!fingers.equals("Hidden")) {
      rust += ".with_fingers(DiagramFingers::" + fingers + ")";
    }
    for (int string : inOrder(muted)) {
      rust += ".with_muted(" + string + ")";
    }
    for (int string : inOrder(open)) {
      rust += ".with_open(" + string + ")";
    }
    for (Dot dot : dots) {
      String place = dot.string + ", " + dot.fret;
      if (dot.finger.isPresent()) {
        rust += ".with_finger(" + place + ", '" + dot.finger.get() + "')";
      } else {
        rust += ".with_dot(" + place + ")";
      }
    }
    for (Barre barre : barres) {
      rust += ".with_barre(" + barre.from + ", " + barre.to + ", " + barre.fret + ")";
    }
    return rust;
  }

  /** From the lowest string to the highest one */
  private static List<Integer> inOrder(List<Integer> strings) {
    List<Integer> sorted = new ArrayList<Integer>(strings);
    Collections.sort(sorted, Collections.reverseOrder());
    return sorted;
  }
}
