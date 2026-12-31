package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.TextPart;

/**
 * How long music lasts and how fast it goes: lengths, tuplets, rules for beams and tempos; a part
 * of Music
 */
public final class Timing {

  private Timing() {}

  public static class Tuplet {
    /** How many notes last as long as so many normal ones: 3 and 2 in a triplet */
    public final int notes;

    public final int normal;

    /** It ends with this note or rest, or this voice does */
    public final boolean isLast;

    /** This voice has only a part of it, so its number is shown by another one */
    public final boolean isPart;

    private Tuplet(int notes, int normal, boolean isLast, boolean isPart) {
      this.notes = notes;
      this.normal = normal;
      this.isLast = isLast;
      this.isPart = isPart;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    public static final class Builder {
      private Optional<Integer> notes = Optional.empty();
      private Optional<Integer> normal = Optional.empty();
      private Optional<Boolean> isLast = Optional.empty();
      private Optional<Boolean> isPart = Optional.empty();

      public Builder notes(int notes) {
        this.notes = Optional.of(notes);
        return this;
      }

      public Builder normal(int normal) {
        this.normal = Optional.of(normal);
        return this;
      }

      public Builder isLast(boolean isLast) {
        this.isLast = Optional.of(isLast);
        return this;
      }

      public Builder isPart(boolean isPart) {
        this.isPart = Optional.of(isPart);
        return this;
      }

      public Tuplet build() {
        if (!notes.isPresent()
            || !normal.isPresent()
            || !isLast.isPresent()
            || !isPart.isPresent()) {
          throw new IllegalStateException("a Tuplet needs its notes, normal, isLast and isPart");
        }
        return new Tuplet(notes.get(), normal.get(), isLast.get(), isPart.get());
      }
    }
  }

  /** How beams go after a \set for them; empty for what none of them says */
  static class BeamRule {
    /** How many beats each beam may go over */
    Optional<List<Integer>> beats = Optional.empty();

    /** Whether eighths too go by these beats, or by those of the time signature */
    Optional<Boolean> isOnlyByBeat = Optional.empty();

    /** Whether fewer beams go on between the parts of a long group */
    Optional<Boolean> isDivided = Optional.empty();

    /** What this one does not say is as in the other one */
    BeamRule within(BeamRule around) {
      BeamRule rule = new BeamRule();
      rule.beats = beats.isPresent() ? beats : around.beats;
      rule.isOnlyByBeat = isOnlyByBeat.isPresent() ? isOnlyByBeat : around.isOnlyByBeat;
      rule.isDivided = isDivided.isPresent() ? isDivided : around.isDivided;
      return rule;
    }
  }

  /** A note value with its dots */
  public static class Length {
    /** A diana_music Duration such as Quarter */
    public final String duration;

    public final int dots;

    /** It lasts times / parts of what is written: 2 and 3 for c4*2/3, and 1 and 1 without a * */
    public final int times;

    public final int parts;

    /** The tuplet that it is in, if any */
    public final Optional<Tuplet> tuplet;

    /** The tuplet inside that one that it is in too, if any */
    public final Optional<Tuplet> innerTuplet;

    /** How long it is where the rest does not say it exactly, otherwise 0 */
    public final int exactTicks;

    public Length(String duration, int dots) {
      this(duration, dots, 1, 1, Optional.<Tuplet>empty(), Optional.<Tuplet>empty(), 0);
    }

    private Length(
        String duration,
        int dots,
        int times,
        int parts,
        Optional<Tuplet> tuplet,
        Optional<Tuplet> innerTuplet,
        int exactTicks) {
      this.duration = duration;
      this.dots = dots;
      this.times = times;
      this.parts = parts;
      this.tuplet = tuplet;
      this.innerTuplet = innerTuplet;
      this.exactTicks = exactTicks;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    static final class Builder {
      private Optional<String> duration = Optional.empty();
      private Optional<Integer> dots = Optional.empty();
      private Optional<Integer> times = Optional.empty();
      private Optional<Integer> parts = Optional.empty();
      private Optional<Tuplet> tuplet = Optional.empty();
      private Optional<Tuplet> innerTuplet = Optional.empty();
      private Optional<Integer> exactTicks = Optional.empty();

      Builder duration(String duration) {
        this.duration = Optional.of(duration);
        return this;
      }

      Builder dots(int dots) {
        this.dots = Optional.of(dots);
        return this;
      }

      Builder times(int times) {
        this.times = Optional.of(times);
        return this;
      }

      Builder parts(int parts) {
        this.parts = Optional.of(parts);
        return this;
      }

      Builder tuplet(Optional<Tuplet> tuplet) {
        this.tuplet = tuplet;
        return this;
      }

      Builder innerTuplet(Optional<Tuplet> innerTuplet) {
        this.innerTuplet = innerTuplet;
        return this;
      }

      Builder exactTicks(int exactTicks) {
        this.exactTicks = Optional.of(exactTicks);
        return this;
      }

      Length build() {
        if (!duration.isPresent()
            || !dots.isPresent()
            || !times.isPresent()
            || !parts.isPresent()
            || !exactTicks.isPresent()) {
          throw new IllegalStateException(
              "a Length needs its duration, dots, times, parts and exactTicks");
        }
        return new Length(
            duration.get(),
            dots.get(),
            times.get(),
            parts.get(),
            tuplet,
            innerTuplet,
            exactTicks.get());
      }
    }

    /** Written the same, but times / parts as long */
    Length multiplied(int times, int parts) {
      return new Length.Builder()
          .duration(duration)
          .dots(dots)
          .times(times)
          .parts(parts)
          .tuplet(tuplet)
          .innerTuplet(innerTuplet)
          .exactTicks(0)
          .build();
    }

    /** Written the same, but so many ticks long: not all notes of a \tuplet 13/8 have the same */
    Length lasting(int ticks) {
      Length plain =
          new Length.Builder()
              .duration(duration)
              .dots(dots)
              .times(times)
              .parts(parts)
              .tuplet(tuplet)
              .innerTuplet(innerTuplet)
              .exactTicks(0)
              .build();
      if (plain.ticks() == ticks) {
        return plain;
      }
      return new Length.Builder()
          .duration(duration)
          .dots(dots)
          .times(times)
          .parts(parts)
          .tuplet(tuplet)
          .innerTuplet(innerTuplet)
          .exactTicks(ticks)
          .build();
    }

    /** Whether it lasts longer or shorter than it is written, and not by a tuplet */
    boolean isMultiplied() {
      return times != parts || exactTicks > 0 && !tuplet.isPresent();
    }

    /** The same length in a tuplet, which goes around the one that it is in already, if any */
    Length inTuplet(Tuplet around) {
      return new Length.Builder()
          .duration(duration)
          .dots(dots)
          .times(times)
          .parts(parts)
          .tuplet(Optional.of(around))
          .innerTuplet(tuplet)
          .exactTicks(0)
          .build();
    }

    /** The same in the same tuplets, but it is the last note of them or not, as these say */
    Length withTupletEnds(boolean isLast, boolean isInnerLast) {
      return new Length.Builder()
          .duration(duration)
          .dots(dots)
          .times(times)
          .parts(parts)
          .tuplet(withEnd(tuplet, isLast))
          .innerTuplet(withEnd(innerTuplet, isInnerLast))
          .exactTicks(exactTicks)
          .build();
    }

    private static Optional<Tuplet> withEnd(Optional<Tuplet> tuplet, boolean isLast) {
      if (!tuplet.isPresent()) {
        return tuplet;
      }
      return Optional.of(
          new Tuplet.Builder()
              .notes(tuplet.get().notes)
              .normal(tuplet.get().normal)
              .isLast(isLast)
              .isPart(tuplet.get().isPart)
              .build());
    }

    int ticks() {
      return exactTicks > 0 ? exactTicks : inTuplets(writtenTicks() * times / parts);
    }

    boolean isWrittenAs(Length other) {
      return ticks() == other.ticks() && writtenTicks() == other.writtenTicks();
    }

    /** How long something that is written this long sounds in the same tuplets */
    int inTuplets(int ticks) {
      List<Optional<Tuplet>> both = new ArrayList<Optional<Tuplet>>();
      both.add(innerTuplet);
      both.add(tuplet);
      for (Optional<Tuplet> each : both) {
        if (each.isPresent()) {
          ticks = ticks * each.get().normal / each.get().notes;
        }
      }
      return ticks;
    }

    /** Each dot adds half of what was added before it */
    private int writtenTicks() {
      int added = Music.TICKS.get(duration);
      int ticks = added;
      for (int dot = 1; dot <= dots; dot++) {
        added = added / 2;
        ticks += added;
      }
      return ticks;
    }
  }

  /** \tempo "Allegro" 4. = 60: words, how many of its beats there are in a minute, or both */
  public static class Tempo {
    /** Empty without any */
    public final Optional<List<TextPart>> words;

    /** Empty when it has only words, which leave the music as fast as it was */
    public final Optional<Length> beat;

    /** 0 when it has only words */
    public final int perMinute;

    /** The same number again, unless it is a range such as 72 - 80 */
    public final int fastest;

    private Tempo(
        Optional<List<TextPart>> words, Optional<Length> beat, int perMinute, int fastest) {
      this.words = words;
      this.beat = beat;
      this.perMinute = perMinute;
      this.fastest = fastest;
    }

    /** Names each value as it is given, so that two of one type cannot trade places */
    public static final class Builder {
      private Optional<List<TextPart>> words = Optional.empty();
      private Optional<Length> beat = Optional.empty();
      private Optional<Integer> perMinute = Optional.empty();
      private Optional<Integer> fastest = Optional.empty();

      public Builder words(Optional<List<TextPart>> words) {
        this.words = words;
        return this;
      }

      public Builder beat(Optional<Length> beat) {
        this.beat = beat;
        return this;
      }

      public Builder perMinute(int perMinute) {
        this.perMinute = Optional.of(perMinute);
        return this;
      }

      public Builder fastest(int fastest) {
        this.fastest = Optional.of(fastest);
        return this;
      }

      public Tempo build() {
        if (!perMinute.isPresent() || !fastest.isPresent()) {
          throw new IllegalStateException("a Tempo needs its perMinute and fastest");
        }
        return new Tempo(words, beat, perMinute.get(), fastest.get());
      }
    }

    boolean isSame(Tempo other) {
      return TextPart.areSame(words, other.words)
          && perMinute == other.perMinute
          && fastest == other.fastest
          && (!beat.isPresent() || beat.get().ticks() == other.beat.get().ticks());
    }
  }
}
