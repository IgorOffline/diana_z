package luna;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Music.Pitch;
import luna.Sheet.ChordName;
import luna.Timing.Length;
import org.antlr.v4.runtime.Token;

/**
 * What is written at a note or rest besides its pitch and length: words, syllables, fingers,
 * articulations, slurs and the like; a part of Music
 */
public final class Marking {

  private Marking() {}

  public static class Syllable {
    /** Which \addlyrics it is in, from 0 */
    public final int verse;

    public final List<TextPart> parts;

    /** Plain, Hyphen to the next syllable, or Extender: a line under the notes it is held for */
    public String end = "Plain";

    /** Which part of it is at its note: -100 is its start, 0 its middle and 100 its end */
    public int place;

    Syllable(int verse, List<TextPart> parts) {
      this.verse = verse;
      this.parts = parts;
    }
  }

  /** 1. in front of a syllable, or any other words that say who sings it or when */
  public static class VerseNumber {
    /** Which \addlyrics it is in, from 0 */
    public final int verse;

    public final String text;

    VerseNumber(int verse, String text) {
      this.verse = verse;
      this.text = text;
    }
  }

  public static class NoteFinger {
    /** Which one of the chord's notes, counted from 0 */
    public final int note;

    public final int finger;

    private NoteFinger(int note, int finger) {
      this.note = note;
      this.finger = finger;
    }

    static final class Builder {
      private Optional<Integer> note = Optional.empty();
      private Optional<Integer> finger = Optional.empty();

      Builder note(int note) {
        this.note = Optional.of(note);
        return this;
      }

      Builder finger(int finger) {
        this.finger = Optional.of(finger);
        return this;
      }

      NoteFinger build() {
        if (!note.isPresent() || !finger.isPresent()) {
          throw new IllegalStateException("a NoteFinger needs its note and finger");
        }
        return new NoteFinger(note.get(), finger.get());
      }
    }
  }

  public static class NoteArticulation {
    public final int note;

    /** A diana_music Articulation such as Staccato */
    public final String articulation;

    NoteArticulation(int note, String articulation) {
      this.note = note;
      this.articulation = articulation;
    }
  }

  public static class NoteTechnique {
    public final int note;

    /** A diana_music Technique such as Trill */
    public final String technique;

    NoteTechnique(int note, String technique) {
      this.note = note;
      this.technique = technique;
    }
  }

  /** The string that one note is played on, as on a guitar */
  public static class NoteString {
    public final int note;

    /** 1 is the highest one */
    public final int string;

    private NoteString(int note, int string) {
      this.note = note;
      this.string = string;
    }

    static final class Builder {
      private Optional<Integer> note = Optional.empty();
      private Optional<Integer> string = Optional.empty();

      Builder note(int note) {
        this.note = Optional.of(note);
        return this;
      }

      Builder string(int string) {
        this.string = Optional.of(string);
        return this;
      }

      NoteString build() {
        if (!note.isPresent() || !string.isPresent()) {
          throw new IllegalStateException("a NoteString needs its note and string");
        }
        return new NoteString(note.get(), string.get());
      }
    }
  }

  /** Where one note is played on a \new TabStaff */
  public static class NoteFret {
    public final int note;

    public final int string;

    /** 0 is the open string */
    public final int fret;

    private NoteFret(int note, int string, int fret) {
      this.note = note;
      this.string = string;
      this.fret = fret;
    }

    static final class Builder {
      private Optional<Integer> note = Optional.empty();
      private Optional<Integer> string = Optional.empty();
      private Optional<Integer> fret = Optional.empty();

      Builder note(int note) {
        this.note = Optional.of(note);
        return this;
      }

      Builder string(int string) {
        this.string = Optional.of(string);
        return this;
      }

      Builder fret(int fret) {
        this.fret = Optional.of(fret);
        return this;
      }

      NoteFret build() {
        if (!note.isPresent() || !string.isPresent() || !fret.isPresent()) {
          throw new IllegalStateException("a NoteFret needs its note, string and fret");
        }
        return new NoteFret(note.get(), string.get(), fret.get());
      }
    }
  }

  /** The finger of the right hand that plucks one note, as on a guitar */
  public static class NotePluck {
    public final int note;

    /** 1 is the thumb */
    public final int finger;

    private NotePluck(int note, int finger) {
      this.note = note;
      this.finger = finger;
    }

    static final class Builder {
      private Optional<Integer> note = Optional.empty();
      private Optional<Integer> finger = Optional.empty();

      Builder note(int note) {
        this.note = Optional.of(note);
        return this;
      }

      Builder finger(int finger) {
        this.finger = Optional.of(finger);
        return this;
      }

      NotePluck build() {
        if (!note.isPresent() || !finger.isPresent()) {
          throw new IllegalStateException("a NotePluck needs its note and finger");
        }
        return new NotePluck(note.get(), finger.get());
      }
    }
  }

  /** A note whose accidental is drawn even where it would not be needed */
  public static class ShownAccidental {
    /** Which one of the chord's notes, counted from 0; 0 for a single note */
    public final int note;

    public final boolean hasParentheses;

    ShownAccidental(int note, boolean hasParentheses) {
      this.note = note;
      this.hasParentheses = hasParentheses;
    }
  }

  public static class TrillNote {
    public final Pitch pitch;

    public final boolean showsAccidental;

    TrillNote(Pitch pitch, boolean showsAccidental) {
      this.pitch = pitch;
      this.showsAccidental = showsAccidental;
    }
  }

  public static class SlurPoint {
    public final boolean isStart;

    /** Whether it is a longer one, around others */
    public final boolean isPhrase;

    /** The 1 of a \=1( that can overlap other slurs; below 0 without one */
    public final int label;

    /** The note in its chord that it is at; below 0 when it is at the whole chord */
    public final int note;

    /** The side for a ^( or _(, and empty for any other */
    public final Optional<Boolean> isAbove;

    private SlurPoint(
        boolean isStart, boolean isPhrase, int label, int note, Optional<Boolean> isAbove) {
      this.isStart = isStart;
      this.isPhrase = isPhrase;
      this.label = label;
      this.note = note;
      this.isAbove = isAbove;
    }

    static final class Builder {
      private Optional<Boolean> isStart = Optional.empty();
      private Optional<Boolean> isPhrase = Optional.empty();
      private Optional<Integer> label = Optional.empty();
      private Optional<Integer> note = Optional.empty();
      private Optional<Boolean> isAbove = Optional.empty();

      Builder isStart(boolean isStart) {
        this.isStart = Optional.of(isStart);
        return this;
      }

      Builder isPhrase(boolean isPhrase) {
        this.isPhrase = Optional.of(isPhrase);
        return this;
      }

      Builder label(int label) {
        this.label = Optional.of(label);
        return this;
      }

      Builder note(int note) {
        this.note = Optional.of(note);
        return this;
      }

      Builder isAbove(Optional<Boolean> isAbove) {
        this.isAbove = isAbove;
        return this;
      }

      SlurPoint build() {
        if (!isStart.isPresent()
            || !isPhrase.isPresent()
            || !label.isPresent()
            || !note.isPresent()) {
          throw new IllegalStateException(
              "a SlurPoint needs its isStart, isPhrase, label and note");
        }
        return new SlurPoint(isStart.get(), isPhrase.get(), label.get(), note.get(), isAbove);
      }
    }

    /** A diana_music Sign: Slur, Phrase, LabeledSlur(1) or LabeledPhrase(1) */
    public String sign() {
      String kind = isPhrase ? "Phrase" : "Slur";
      return label < 0 ? kind : "Labeled" + kind + "(" + label + ")";
    }
  }

  public static class SignSide {
    /** A diana_music Sign such as Fermata or Articulation(Articulation::Staccato) */
    public final String sign;

    public final boolean isAbove;

    SignSide(String sign, boolean isAbove) {
      this.sign = sign;
      this.isAbove = isAbove;
    }
  }

  /** An \omit or \hide for a sign of a whole staff or score */
  public static class StaffSignChange {
    /** A diana_music StaffSign such as Clef */
    public final String sign;

    /** A diana_music SignLook: Omitted or Hidden */
    public final String look;

    /** A diana_music LookSpan: Here, FromHere or UntilHere */
    public final String span;

    private StaffSignChange(String sign, String look, String span) {
      this.sign = sign;
      this.look = look;
      this.span = span;
    }

    static final class Builder {
      private Optional<String> sign = Optional.empty();
      private Optional<String> look = Optional.empty();
      private Optional<String> span = Optional.empty();

      Builder sign(String sign) {
        this.sign = Optional.of(sign);
        return this;
      }

      Builder look(String look) {
        this.look = Optional.of(look);
        return this;
      }

      Builder span(String span) {
        this.span = Optional.of(span);
        return this;
      }

      StaffSignChange build() {
        if (!sign.isPresent() || !look.isPresent() || !span.isPresent()) {
          throw new IllegalStateException("a StaffSignChange needs its sign, look and span");
        }
        return new StaffSignChange(sign.get(), look.get(), span.get());
      }
    }
  }

  public static class SignStyle {
    /** Slur, Phrase or Tie */
    public final String sign;

    /** A diana_music CurveStyle such as Dashed */
    public final String style;

    private SignStyle(String sign, String style) {
      this.sign = sign;
      this.style = style;
    }

    static final class Builder {
      private Optional<String> sign = Optional.empty();
      private Optional<String> style = Optional.empty();

      Builder sign(String sign) {
        this.sign = Optional.of(sign);
        return this;
      }

      Builder style(String style) {
        this.style = Optional.of(style);
        return this;
      }

      SignStyle build() {
        if (!sign.isPresent() || !style.isPresent()) {
          throw new IllegalStateException("a SignStyle needs its sign and style");
        }
        return new SignStyle(sign.get(), style.get());
      }
    }
  }

  /** Words of one style over or under a note, with a space before the next ones */
  public static class TextPart {
    /** A diana_music TextKind: Words, or another one such as Box or Column for a group of parts */
    public final String kind;

    /** Empty for a group */
    public final String words;

    /** Those of a group, such as the lines of a column; empty for words */
    public final List<TextPart> parts;

    public final boolean isBold;

    public final boolean isItalic;

    /** Whether it is a dynamic such as f, in the letters of dynamics */
    public final boolean isDynamic;

    /** Whether its digits are those of fingers, which are small */
    public boolean isFinger;

    /** Each step is about an eighth larger, and six are twice as large; 0 is that of plain words */
    public final int size;

    /** A diana_music TextSign such as Fermata, when the kind is Sign; otherwise empty */
    public Optional<String> sign = Optional.empty();

    /** What it looks like and on which side its stem is, when the kind is Note; otherwise empty */
    public Optional<Length> note = Optional.empty();

    public boolean isStemUp;

    /** Where the fingers go, when the kind is Diagram; otherwise empty */
    Optional<FretDiagram> diagram = Optional.empty();

    /** By a \with-color, such as Color::new(..); empty for that of what is around it */
    public Optional<String> color = Optional.empty();

    private TextPart(String words, boolean isBold, boolean isItalic, boolean isDynamic, int size) {
      this.kind = "Words";
      this.words = words;
      this.parts = new ArrayList<TextPart>();
      this.isBold = isBold;
      this.isItalic = isItalic;
      this.isDynamic = isDynamic;
      this.size = size;
    }

    static final class Builder {
      private Optional<String> words = Optional.empty();
      private Optional<Boolean> isBold = Optional.empty();
      private Optional<Boolean> isItalic = Optional.empty();
      private Optional<Boolean> isDynamic = Optional.empty();
      private Optional<Integer> size = Optional.empty();

      Builder words(String words) {
        this.words = Optional.of(words);
        return this;
      }

      Builder isBold(boolean isBold) {
        this.isBold = Optional.of(isBold);
        return this;
      }

      Builder isItalic(boolean isItalic) {
        this.isItalic = Optional.of(isItalic);
        return this;
      }

      Builder isDynamic(boolean isDynamic) {
        this.isDynamic = Optional.of(isDynamic);
        return this;
      }

      Builder size(int size) {
        this.size = Optional.of(size);
        return this;
      }

      TextPart build() {
        if (!words.isPresent()
            || !isBold.isPresent()
            || !isItalic.isPresent()
            || !isDynamic.isPresent()
            || !size.isPresent()) {
          throw new IllegalStateException(
              "a TextPart needs its words, isBold, isItalic, isDynamic and size");
        }
        return new TextPart(words.get(), isBold.get(), isItalic.get(), isDynamic.get(), size.get());
      }
    }

    /**
     * A group
     *
     * @param size that of the letters around it, or how many steps farther its lines or words are
     *     apart
     */
    TextPart(String kind, List<TextPart> parts, int size) {
      this.kind = kind;
      this.words = "";
      this.parts = parts;
      this.isBold = false;
      this.isItalic = false;
      this.isDynamic = false;
      this.size = size;
    }

    static TextPart sign(String sign, int size) {
      TextPart part = new TextPart("Sign", new ArrayList<TextPart>(), size);
      part.sign = Optional.of(sign);
      return part;
    }

    static TextPart note(Length note, boolean isStemUp, int size) {
      TextPart part = new TextPart("Note", new ArrayList<TextPart>(), size);
      part.note = Optional.of(note);
      part.isStemUp = isStemUp;
      return part;
    }

    static TextPart diagram(FretDiagram diagram) {
      TextPart part = new TextPart("Diagram", new ArrayList<TextPart>(), 0);
      part.diagram = Optional.of(diagram);
      return part;
    }

    /** A \hspace, by its TextKind */
    static TextPart space(String kind) {
      return new TextPart(kind, new ArrayList<TextPart>(), 0);
    }

    boolean isSpace() {
      return kind.startsWith("Space");
    }

    boolean isWords() {
      return kind.equals("Words");
    }

    boolean isPlain() {
      boolean isUsual = !isBold && !isItalic && !isDynamic && !isFinger;
      return isWords() && isUsual && size == 0 && !color.isPresent();
    }

    TextPart withWords(String others) {
      TextPart part =
          new TextPart.Builder()
              .words(others)
              .isBold(isBold)
              .isItalic(isItalic)
              .isDynamic(isDynamic)
              .size(size)
              .build();
      return part.finger(isFinger).colored(color);
    }

    TextPart finger(boolean isFinger) {
      this.isFinger = isFinger;
      return this;
    }

    TextPart colored(Optional<String> color) {
      this.color = color;
      return this;
    }

    /** Whether both are words, of one style */
    boolean hasSameStyle(TextPart other) {
      return isWords()
          && other.isWords()
          && isBold == other.isBold
          && isItalic == other.isItalic
          && isDynamic == other.isDynamic
          && isFinger == other.isFinger
          && size == other.size
          && color.equals(other.color);
    }

    int depth() {
      int most = 0;
      for (TextPart part : parts) {
        most = Math.max(most, part.depth());
      }
      return parts.isEmpty() ? 0 : most + 1;
    }

    private static String rust(Optional<FretDiagram> diagram) {
      return diagram.isPresent() ? diagram.get().rust() : "";
    }

    private boolean isSame(TextPart other) {
      if (!isWords()) {
        return kind.equals(other.kind)
            && size == other.size
            && color.equals(other.color)
            && sign.equals(other.sign)
            && isSameNote(other)
            && rust(diagram).equals(rust(other.diagram))
            && areSame(parts, other.parts);
      }
      return hasSameStyle(other) && words.equals(other.words);
    }

    private boolean isSameNote(TextPart other) {
      if (!note.isPresent()) {
        return true;
      }
      Length length = note.get();
      Length otherLength = other.note.get();
      return length.duration.equals(otherLength.duration)
          && length.dots == otherLength.dots
          && isStemUp == other.isStemUp;
    }

    static boolean areSame(Optional<List<TextPart>> parts, Optional<List<TextPart>> others) {
      if (!parts.isPresent() || !others.isPresent()) {
        return parts.isPresent() == others.isPresent();
      }
      return areSame(parts.get(), others.get());
    }

    static boolean areSame(List<TextPart> parts, List<TextPart> others) {
      if (parts.size() != others.size()) {
        return false;
      }
      for (int i = 0; i < parts.size(); i++) {
        if (!parts.get(i).isSame(others.get(i))) {
          return false;
        }
      }
      return true;
    }
  }

  /** What is written after a note or rest */
  public static class MarkGroup {
    /** Held on into the next note, as far as that one has the same pitches */
    public boolean isTied;

    /** Which of its notes are held on by a ~ of their own, by their places in the chord */
    public final List<Integer> tiedNotes = new ArrayList<Integer>();

    /** Whether a tie starts at it, at all of its notes or only at some */
    public boolean hasTie() {
      return isTied || !tiedNotes.isEmpty();
    }

    /** Whether a ~ at it was left out, which still holds its syllable over the next note */
    boolean hasLostTie;

    /** Whether a slur started at the silence before it, so that it has no syllable of its own */
    boolean isHeldBySlur;

    public boolean slides;

    /** How many steps of the staff it rises after it, below 0 when it falls; 0 without that */
    public int bend;

    /** Has a short tie to nothing after it, to ring on */
    public boolean hasOpenTieAfter;

    /** Has a short tie from nothing before it */
    public boolean hasOpenTieBefore;

    /** The same as {@link #hasTie}, or a short one to or from nothing */
    public boolean hasAnyTie() {
      return hasTie() || hasOpenTieAfter || hasOpenTieBefore;
    }

    /** Which of its notes have open ties of their own, by their places in the chord */
    public final List<Integer> openNotesAfter = new ArrayList<Integer>();

    public final List<Integer> openNotesBefore = new ArrayList<Integer>();

    /** Has a wavy line in front of it, for notes played one after another */
    public boolean hasArpeggio;

    /** Whether an \xNote is for it, or for the { } that it is in */
    public boolean hasCross;

    /** Which of its notes have an \xNote of their own, by their places in the chord */
    public final List<Integer> crosses = new ArrayList<Integer>();

    /** Which of its notes have heads that are not drawn, by their places in the chord */
    public final List<Integer> hiddenHeads = new ArrayList<Integer>();

    public boolean hidesRest;

    /**
     * Those of its notes with a \tweak color, by their places in the chord, such as Color::new(..)
     */
    public final Map<Integer, String> headColors = new TreeMap<Integer, String>();

    public Optional<String> restColor = Optional.empty();

    /** Where slurs start and end at it, phrasing slurs too */
    public final List<SlurPoint> slurs = new ArrayList<SlurPoint>();

    /** A trill with a wavy line goes from here to the next note with endsTrillLine */
    public boolean startsTrillLine;

    /** The second note of that trill, or empty when it is the next one of the scale */
    public Optional<TrillNote> trillNote = Optional.empty();

    public boolean endsTrillLine;

    /** Words such as rit. with a dashed line to the next event with endsWordsLine, if any */
    public Optional<String> wordsWithLine = Optional.empty();

    public boolean endsWordsLine;

    /** One syllable is sung to all notes from here to the next one with endsMelisma */
    public boolean startsMelisma;

    public boolean endsMelisma;

    /** One beam goes from here to the next note with endsBeam */
    public boolean startsBeam;

    /** Whether that beam is over its notes, as in c8^[ d]; empty when nothing says so */
    public Optional<Boolean> isBeamAbove = Optional.empty();

    public boolean endsBeam;

    /** Keeps its flag */
    public boolean hasNoBeam;

    /** How loud it is from here on, or the words that say so, if any */
    Optional<Loudness> dynamic = Optional.empty();

    /** Each \tweak of its signs, as an \override */
    final List<Token> tweaks = new ArrayList<Token>();

    /** Where it starts next to the note, in hundredths; empty when its middle is at the note */
    Optional<Long> dynamicStart = Optional.empty();

    /** What starts here with a \< or \>, a diana_music Hairpin such as Crescendo, if any */
    public Optional<String> hairpin = Optional.empty();

    /** What starts here with a word like \dim, a diana_music HairpinWord such as Diminuendo */
    public Optional<String> hairpinWord = Optional.empty();

    public boolean endsHairpin;

    /** What comes while it goes on, in order */
    public final List<LaterMark> laters = new ArrayList<LaterMark>();

    /** The pedals that go down here, each a diana_music Pedal; one that is in both goes up first */
    public final List<String> pressedPedals = new ArrayList<String>();

    public final List<String> liftedPedals = new ArrayList<String>();

    /** How long it is held, a diana_music Fermata such as Normal, if any */
    public Optional<String> fermata = Optional.empty();

    /** Struck again and again, each time for a diana_music Duration such as Sixteenth, if any */
    public Optional<String> tremolo = Optional.empty();

    /**
     * "Start" or "End" for the first or second of two notes that the tremolo goes between: each is
     * written as long as both of them last
     */
    public Optional<String> tremoloPlace = Optional.empty();

    /** A diana_music Bow, Down or Up, if any */
    public Optional<String> bow = Optional.empty();

    /** From 0 to 5, for all of the note or chord, in the order they are written */
    public final List<Integer> fingers = new ArrayList<Integer>();

    /** The words of ^"pizz.", in the order they are written */
    public final List<List<TextPart>> textsOver = new ArrayList<List<TextPart>>();

    public final List<List<TextPart>> textsUnder = new ArrayList<List<TextPart>>();

    /** The name of the chord or N.C., in a line of chord names; empty for anything else */
    public Optional<ChordName> chordName = Optional.empty();

    /** Where its fingers go, in a \new FretBoards; empty in all else */
    Optional<FretDiagram> diagram = Optional.empty();

    /**
     * What a chord of a \chordmode is named after, where a line of chord names has it: its notes
     * from the root up, however they are played, and the note after a /; empty for other notes
     */
    Optional<List<Pitch>> namedNotes = Optional.empty();

    Optional<Pitch> namedBass = Optional.empty();

    /** Only for signs with a ^ or _ in front of them */
    public final List<SignSide> sides = new ArrayList<SignSide>();

    /** Each is a diana_music Technique such as Trill */
    public final List<String> techniques = new ArrayList<String>();

    /** Those that a chord has inside its < >, each for one note */
    public final List<NoteTechnique> noteTechniques = new ArrayList<NoteTechnique>();

    public boolean isInParentheses;

    /** Which of its notes have a pair of their own, by their places in the chord */
    public final List<Integer> notesInParentheses = new ArrayList<Integer>();

    /** Which of its notes have the head of a harmonic, by their places in the chord */
    public final List<Integer> harmonics = new ArrayList<Integer>();

    /** Those that a chord has inside its < > */
    public final List<NoteFinger> noteFingers = new ArrayList<NoteFinger>();

    /** Those of a chord's notes, or the one of a single note */
    public final List<NoteString> noteStrings = new ArrayList<NoteString>();

    /** One for each note on a \new TabStaff; none on all others */
    public final List<NoteFret> noteFrets = new ArrayList<NoteFret>();

    public final List<NotePluck> notePlucks = new ArrayList<NotePluck>();

    public final List<ShownAccidental> shownAccidentals = new ArrayList<ShownAccidental>();

    /** Each a diana_music Articulation such as Staccato, in the order they are written */
    public final List<String> articulations = new ArrayList<String>();

    /** Those that a chord has inside its < >, each for one note */
    public final List<NoteArticulation> noteArticulations = new ArrayList<NoteArticulation>();
  }

  /** The dynamic or hairpin of an \after, which comes while a note goes on */
  public static class LaterMark {
    /** How long after the start of the note it comes */
    public final Length wait;

    public final MarkGroup marks;

    LaterMark(Length wait, MarkGroup marks) {
      this.wait = wait;
      this.marks = marks;
    }
  }
}
