package luna;

import java.util.List;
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

    public Tuplet(int notes, int normal, boolean isLast, boolean isPart) {
      this.notes = notes;
      this.normal = normal;
      this.isLast = isLast;
      this.isPart = isPart;
    }
  }

  /** How beams go after a \set for them; null for what none of them says */
  static class BeamRule {
    /** How many beats each beam may go over */
    List<Integer> beats;

    /** Whether eighths too go by these beats, or by those of the time signature */
    Boolean isOnlyByBeat;

    /** Whether fewer beams go on between the parts of a long group */
    Boolean isDivided;

    /** What this one does not say is as in the other one */
    BeamRule within(BeamRule around) {
      BeamRule rule = new BeamRule();
      rule.beats = beats == null ? around.beats : beats;
      rule.isOnlyByBeat = isOnlyByBeat == null ? around.isOnlyByBeat : isOnlyByBeat;
      rule.isDivided = isDivided == null ? around.isDivided : isDivided;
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

    public final Tuplet tuplet;

    public final Tuplet innerTuplet;

    /** How long it is where the rest does not say it exactly, otherwise 0 */
    public final int exactTicks;

    public Length(String duration, int dots) {
      this(duration, dots, 1, 1, null, null, 0);
    }

    private Length(
        String duration,
        int dots,
        int times,
        int parts,
        Tuplet tuplet,
        Tuplet innerTuplet,
        int exactTicks) {
      this.duration = duration;
      this.dots = dots;
      this.times = times;
      this.parts = parts;
      this.tuplet = tuplet;
      this.innerTuplet = innerTuplet;
      this.exactTicks = exactTicks;
    }

    /** Written the same, but times / parts as long */
    Length multiplied(int times, int parts) {
      return new Length(duration, dots, times, parts, tuplet, innerTuplet, 0);
    }

    /** Written the same, but so many ticks long: not all notes of a \tuplet 13/8 have the same */
    Length lasting(int ticks) {
      Length plain = new Length(duration, dots, times, parts, tuplet, innerTuplet, 0);
      if (plain.ticks() == ticks) {
        return plain;
      }
      return new Length(duration, dots, times, parts, tuplet, innerTuplet, ticks);
    }

    /** Whether it lasts longer or shorter than it is written, and not by a tuplet */
    boolean isMultiplied() {
      return times != parts || exactTicks > 0 && tuplet == null;
    }

    /** The same length in a tuplet, which goes around the one that it is in already, if any */
    Length inTuplet(Tuplet around) {
      return new Length(duration, dots, times, parts, around, tuplet, 0);
    }

    int ticks() {
      return exactTicks > 0 ? exactTicks : inTuplets(writtenTicks() * times / parts);
    }

    boolean isWrittenAs(Length other) {
      return ticks() == other.ticks() && writtenTicks() == other.writtenTicks();
    }

    /** How long something that is written this long sounds in the same tuplets */
    int inTuplets(int ticks) {
      for (Tuplet each : new Tuplet[] {innerTuplet, tuplet}) {
        if (each != null) {
          ticks = ticks * each.normal / each.notes;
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
    /** Null without any */
    public final List<TextPart> words;

    /** Null when it has only words, which leave the music as fast as it was */
    public final Length beat;

    /** 0 when it has only words */
    public final int perMinute;

    /** The same number again, unless it is a range such as 72 - 80 */
    public final int fastest;

    public Tempo(List<TextPart> words, Length beat, int perMinute, int fastest) {
      this.words = words;
      this.beat = beat;
      this.perMinute = perMinute;
      this.fastest = fastest;
    }

    boolean isSame(Tempo other) {
      return TextPart.areSame(words, other.words)
          && perMinute == other.perMinute
          && fastest == other.fastest
          && (beat == null || beat.ticks() == other.beat.ticks());
    }
  }
}
