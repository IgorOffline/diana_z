package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import luna.Marking.MarkGroup;
import luna.Music.Interval;
import luna.Music.Pitch;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Reads the notes, rests and settings of the music in a staff or music block, one after the other
 */
final class ItemReader {
  static final int MAX_VOICES = 4;

  /**
   * \relative without a start pitch starts from f (F3), so its first note means what it does in
   * absolute octaves
   */
  private static final Pitch RELATIVE_DEFAULT_START =
      new Pitch("F", "Natural", SymbolReader.OCTAVE_WITHOUT_MARKS);

  /** How many notes a tuplet may have, from 2 on */
  static final int MAX_IN_TUPLET = 64;

  /** And in the time of how many */
  static final int MAX_NORMAL = 64;

  /** How many times longer or shorter a \scaleDurations may make its notes */
  static final int MAX_SCALE = 999;

  /**
   * A note or rest without a length repeats the previous one, dots included; null at the start of a
   * staff or music block, until a length is written
   */
  String duration = null;

  int dots = 0;

  /** The 2 and 3 of a c4*2/3, which are repeated too; 1 and 1 without a * */
  int times = 1;

  int parts = 1;

  /** Whether the previous length was that of an R or s with a * after it, which is not repeated */
  boolean isMultiplied = false;

  /** What a q repeats: the pitches of the last chord, or null when the staff has had none yet */
  List<Pitch> lastChord = null;

  /** What a length alone repeats: the pitches of the last note or chord, or null as above */
  List<Pitch> lastNotes = null;

  /** The words of the last \tempo that has only words, or null */
  Token lastTempoWords = null;

  /** Inside \relative: the {@link Pitch#steps} of the note before, as written; otherwise null */
  Integer previous = null;

  /** The same for the last note inside the < > of the chord before, or null after anything else */
  Integer lastInChord = null;

  /** The octave of a note without ' or , marks; \relative does not use it */
  int octaveWithoutMarks = SymbolReader.OCTAVE_WITHOUT_MARKS;

  /** How far every \transpose around the music moves it, all together */
  Interval transposed = Interval.NONE;

  int tupletsAround = 0;

  /** The \scaleDurations or \featherDurations that the music is in, or null */
  Token scaling;

  /** The length after which each \tuplet starts a new one, by a \tupletSpan before it; or null */
  LunaParser.LengthContext tupletSpan;

  /** Whether each R from here on is one bar, however many it rests for */
  boolean isCompressed = false;

  /** How many repeats the music that is read now is in, and how many << >> of voices */
  int repeatsAround = 0;

  /** Whether an unfoldRepeats writes out all repeats here */
  boolean isUnfolding = false;

  int voicesAround = 0;

  /** The \volta 2 \fine and \volta 1 { ... } at the ends of segno repeats, which may be read */
  final Set<LunaParser.InPassesContext> fineParts = new HashSet<LunaParser.InPassesContext>();

  boolean isInGrace = false;

  /** The marks of the last <...> or q, as a q has the same parentheses, x heads and empty places */
  MarkGroup lastChordMarks;

  /** The same for a length alone, which may repeat the chord of a \skip */
  MarkGroup lastNotesMarks;

  /** Whether one of several \new Voice is read now */
  boolean isInNewVoice = false;

  boolean isInAfterGrace = false;

  /** Whether names are those of drums here, in a \drummode { } */
  boolean isInDrumMode = false;

  /** The staff that is read now; null in a music block, which may be for any kind of staff */
  LunaParser.StaffContext staff = null;

  /** Every music block of the file by its name, for the places that use it, such as \melody */
  private final Map<String, LunaParser.MusicContext> music;

  final ChordModeReader chordModeReader = new ChordModeReader(this);
  final VoiceItemReader voiceItemReader = new VoiceItemReader(this);

  final RepeatItemReader repeatItemReader = new RepeatItemReader(this);
  final ScaledReader scaledReader = new ScaledReader(this);
  final PrefixReader prefixReader = new PrefixReader(this);
  final NoteReader noteReader = new NoteReader(this);
  final PitchReader pitchReader = new PitchReader(this);

  /** Whether this is a line of chord names, which has only chords */
  boolean isInChordNames;

  ItemReader(Map<String, LunaParser.MusicContext> music) {
    this.music = music;
  }

  /** What is in a staff after its settings */
  List<Item> items(LunaParser.StaffContext ctx) {
    staff = ctx;
    tupletSpan = null;
    isInDrumMode = ctx.DRUMS() != null;
    forgetLast();

    // These may also be before, between or after the settings
    List<Item> items = new ArrayList<Item>();
    for (StaffLook look : StaffLook.read(ctx.with())) {
      items.add(Item.staffLook(look));
    }
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      if (start.timeStyle() != null) {
        items.add(Item.timeStyle(start.timeStyle()));
      } else if (start.accidentalStyle() != null) {
        items.add(Item.accidentalStyle(start.accidentalStyle()));
      } else if (start.staffLook() != null) {
        items.add(Item.staffLook(StaffLook.read(start.staffLook())));
      } else if (start.instrument() != null) {
        items.add(Item.instrument(start.instrument()));
      } else if (start.transposition() != null) {
        items.add(Item.transposition(start.transposition()));
      } else if (start.nameChange() != null) {
        items.add(Item.nameChange(start.nameChange()));
      } else if (start.beamChange() != null) {
        items.add(Item.beamChange(start.beamChange()));
      } else if (start.tempo() != null) {
        items.add(pitchReader.tempo(start.tempo()));
      } else if (start.rehearsalMark() != null) {
        items.add(Item.rehearsalMark(start.rehearsalMark()));
      } else if (start.startWords() != null) {
        items.add(Item.startWords(start.startWords()));
      }
    }
    if (ctx.drumMode() != null) {
      items.addAll(drumMode(ctx.drumMode()));
    } else if (ctx.chordMode() != null) {
      items.addAll(chordModeReader.chordMode(ctx.chordMode()));
    } else if (ctx.voice().isEmpty()) {
      items.addAll(items(ctx.event(), ctx.named()));
    } else if (ctx.voice().size() == 1) {
      voiceItemReader.checkVoiceKind(ctx.voice(0));
      items.addAll(items(ctx.voice(0).body()));
    } else {
      items.addAll(voiceItemReader.newVoices(ctx.voice()));
    }
    return items;
  }

  /** \drummode { bd4 sn }, where names are those of drums; all else is read as around it */
  private List<Item> drumMode(LunaParser.DrumModeContext ctx) {
    boolean wasInDrumMode = isInDrumMode;
    isInDrumMode = true;
    List<Item> items = items(ctx.event());
    isInDrumMode = wasInDrumMode;
    return items;
  }

  /** Each staff starts without a length, note or chord to repeat, even after another staff */
  private void forgetLast() {
    duration = null;
    lastChord = null;
    lastNotes = null;
    dots = 0;
    times = 1;
    parts = 1;
    isMultiplied = false;
  }

  /** The chords of a \new ChordNames { } or \chords { } */
  List<Item> chordNames(LunaParser.ChordNamesContext ctx) {
    staff = null;
    tupletSpan = null;
    isInDrumMode = false;
    forgetLast();
    isInChordNames = true;
    List<Item> items =
        ctx.CHORDS() != null ? chordModeReader.chords(ctx.chordEvent()) : items(ctx.body());
    isInChordNames = false;
    return items;
  }

  static Item breath(LunaParser.BreathContext ctx) {
    if (!ctx.mark().isEmpty()) {
      LunaParser.MarkContext mark = ctx.mark(0);
      throw CompileError.at(
          mark,
          "a "
              + ctx.kind.getText()
              + " cannot have a "
              + mark.getText()
              + ": write it at the note before, like c4"
              + mark.getText()
              + " "
              + ctx.kind.getText());
    }
    return Item.breath(ctx.kind);
  }

  /** Every event in the order it is written, with what \repeat unfold repeats written out */
  List<Item> items(List<LunaParser.EventContext> events) {
    VoiceReader.checkOneVoice(events, voicesAround > 0);
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.EventContext event : events) {
      if (isInChordNames && event.LANGUAGE() == null) {
        ChordModeReader.checkInChordNames(event);
      }
      if (event.note() != null) {
        items.add(noteReader.note(event.note()));
      } else if (event.sameNote() != null) {
        items.add(noteReader.sameNote(event.sameNote()));
      } else if (event.chord() != null) {
        items.add(noteReader.chord(event.chord()));
      } else if (event.sameChord() != null) {
        items.add(noteReader.sameChord(event.sameChord()));
      } else if (event.rest() != null) {
        items.add(noteReader.rest(event.rest()));
      } else if (event.skipRest() != null) {
        items.addAll(noteReader.skips(event.skipRest()));
      } else if (event.skipLength() != null) {
        items.addAll(noteReader.skipLength(event.skipLength()));
      } else if (event.barRest() != null) {
        items.add(noteReader.barRest(event.barRest()));
      } else if (event.parenthesized() != null) {
        items.add(prefixReader.parenthesized(event.parenthesized()));
      } else if (event.pitchedTrill() != null) {
        items.add(prefixReader.pitchedTrill(event.pitchedTrill()));
      } else if (event.crossed() != null) {
        items.addAll(prefixReader.crossed(event.crossed()));
      } else if (event.hidden() != null) {
        items.add(prefixReader.hidden(event.hidden()));
      } else if (event.after() != null) {
        items.addAll(prefixReader.after(event.after()));
      } else if (event.compressed() != null) {
        items.addAll(compressed(event.compressed()));
      } else if (event.drumMode() != null) {
        items.addAll(drumMode(event.drumMode()));
      } else if (event.chordMode() != null) {
        items.addAll(chordModeReader.chordMode(event.chordMode()));
      } else if (event.emptyBars() != null) {
        isCompressed = event.emptyBars().getText().startsWith("\\compress");
      } else if (event.repeat() != null) {
        items.addAll(repeatItemReader.repeat(event.repeat()));
      } else if (event.endings() != null) {
        if (RepeatReader.repeatOf(event.endings()) == null) {
          throw CompileError.at(
              event,
              "an \\alternative must be right after a \\repeat, or the last thing in its { }");
        }
      } else if (event.relative() != null) {
        items.addAll(relative(event.relative()));
      } else if (event.fixed() != null) {
        items.addAll(fixed(event.fixed()));
      } else if (event.transpose() != null) {
        items.addAll(transpose(event.transpose()));
      } else if (event.tuplet() != null) {
        items.addAll(scaledReader.tuplet(event.tuplet()));
      } else if (event.scaled() != null) {
        items.addAll(scaledReader.scaled(event.scaled()));
      } else if (event.feathered() != null) {
        items.addAll(scaledReader.feathered(event.feathered()));
      } else if (event.beamChange() != null) {
        items.add(Item.beamChange(event.beamChange()));
      } else if (event.voices() != null) {
        items.addAll(voiceItemReader.voices(event.voices()));
      } else if (event.grace() != null) {
        items.add(prefixReader.grace(event.grace()));
      } else if (event.afterGrace() != null) {
        items.addAll(prefixReader.afterGrace(event.afterGrace()));
      } else if (event.barCheck() != null) {
        items.add(Item.barCheck(event.barCheck().BAR_CHECK().getSymbol()));
      } else if (event.ottava() != null) {
        items.add(Item.ottava(event.ottava()));
      } else if (event.timeStyle() != null) {
        items.add(Item.timeStyle(event.timeStyle()));
      } else if (event.accidentalStyle() != null) {
        items.add(Item.accidentalStyle(event.accidentalStyle()));
      } else if (event.staffLook() != null) {
        items.add(Item.staffLook(StaffLook.read(event.staffLook())));
      } else if (event.instrument() != null) {
        items.add(Item.instrument(event.instrument()));
      } else if (event.transposition() != null) {
        items.add(Item.transposition(event.transposition()));
      } else if (event.nameChange() != null) {
        items.add(Item.nameChange(event.nameChange()));
      } else if (event.cadenza() != null) {
        items.add(Item.cadenza(event.cadenza().start));
      } else if (event.lineBreak() != null) {
        items.add(Item.lineBreak(event.lineBreak().start));
      } else if (event.breath() != null) {
        items.add(breath(event.breath()));
      } else if (event.barline() != null) {
        items.add(Item.barline(event.barline()));
      } else if (event.tempo() != null) {
        items.add(pitchReader.tempo(event.tempo()));
      } else if (event.rehearsalMark() != null) {
        items.add(Item.rehearsalMark(event.rehearsalMark()));
      } else if (event.chordStyle() != null) {
        if (!isInChordNames) {
          throw ChordModeReader.noChordNames(event.start);
        }
        items.add(Item.chordStyle(event.start));
      } else if (event.jumpSign() != null) {
        items.add(Item.jumpSign(event.jumpSign()));
      } else if (event.startWords() != null) {
        items.add(Item.startWords(event.startWords()));
      } else if (event.endWords() != null) {
        items.add(Item.endWords(event.endWords()));
      } else if (event.keySignature() != null) {
        items.add(Item.key(pitchReader.transposedKey(event.keySignature())));
      } else if (event.clef() != null) {
        items.add(Item.clef(event.clef()));
      } else if (event.staffChange() != null) {
        items.add(Item.staffChange(event.staffChange()));
      } else if (event.voiceNumber() != null) {
        if (isInNewVoice) {
          items.add(Item.voiceNumber(event.start));
        } else if (voicesAround > 0) {
          throw VoiceReader.notAtStart(event.start);
        } else {
          items.add(Item.direction(event.start));
        }
      } else if (event.oneVoice() != null) {
        items.add(Item.direction(event.start));
      } else if (event.tupletSpan() != null) {
        if (repeatsAround > 0 || tupletsAround > 0) {
          throw CompileError.at(
              event,
              "write this \\tupletSpan before the "
                  + (tupletsAround > 0 ? "tuplet" : "repeat")
                  + " that it is in: it holds from there on");
        }
        tupletSpan = event.tupletSpan().length();
      } else if (event.direction() != null) {
        items.add(Item.direction(event.direction().start));
      } else if (event.timeSignature() != null) {
        items.add(Item.time(event.timeSignature()));
      } else if (event.pickup() != null) {
        items.add(Item.pickup(event.pickup()));
      } else if (event.named() != null) {
        items.addAll(named(event.named()));
      } else if (event.fine() != null) {
        if (voicesAround > 0) {
          throw CompileError.at(event, "a \\fine is for all voices: write it after their >>");
        }
        if (repeatsAround > 0) {
          throw CompileError.at(
              event,
              "a \\fine in a repeat is for its last pass: write it \\volta 2 \\fine, at the end of"
                  + " a \\repeat segno");
        }
        items.add(Item.fine(event.start, false));
      } else if (event.inPasses() != null) {
        items.addAll(repeatItemReader.inPasses(event.inPasses()));
      } else if (event.jump() != null) {
        items.add(Item.jump(event.jump()));
      } else if (event.unfolded() != null) {
        items.addAll(repeatItemReader.unfolded(event.unfolded()));
      }
    }
    return items;
  }

  /** What is in some braces, or in the music that is named in their place */
  List<Item> items(List<LunaParser.EventContext> events, LunaParser.NamedContext named) {
    return named == null ? items(events) : named(named);
  }

  /**
   * \melody -> what is in music melody { ... }, read as if it were written here: inside \relative
   * its notes are near the ones before them. Only the lengths are apart: the first one in the music
   * is its own, and a note after the \melody repeats the last length before it
   */
  private List<Item> named(LunaParser.NamedContext ctx) {
    String name = ctx.MUSIC_NAME().getText();
    if (!ctx.mark().isEmpty()) {
      LunaParser.MarkContext mark = ctx.mark(0);
      throw CompileError.at(
          mark, "a " + mark.start.getText() + " belongs to a note: write it inside of " + name);
    }
    String durationAround = duration;
    int dotsAround = dots;
    int timesAround = times;
    int partsAround = parts;
    boolean wasMultiplied = isMultiplied;
    boolean wasInDrumMode = isInDrumMode;
    isInDrumMode = false;
    duration = null;
    dots = 0;
    times = 1;
    parts = 1;
    isMultiplied = false;
    List<Item> items = items(eventsOf(ctx));
    // Here already, as music in music in music could soon be too much for the memory
    MusicReader.checkTotal(items, ctx.start);
    duration = durationAround;
    dots = dotsAround;
    times = timesAround;
    parts = partsAround;
    isMultiplied = wasMultiplied;
    isInDrumMode = wasInDrumMode;
    return items;
  }

  /** LunaError has checked that there is music with this name */
  List<LunaParser.EventContext> eventsOf(LunaParser.NamedContext ctx) {
    return music.get(ctx.MUSIC_NAME().getText().substring(1)).event();
  }

  /**
   * \relative c' { ... }: each note is put in the octave nearest the previous one (at most a fourth
   * away), then moved by its own ' and , marks; the start pitch is written in absolute octaves, f
   * (F3) when none is given
   */
  private List<Item> relative(LunaParser.RelativeContext ctx) {
    checkNotForDrums(ctx);
    Pitch start = ctx.pitch() == null ? RELATIVE_DEFAULT_START : SymbolReader.absolute(ctx.pitch());
    // A \transpose in it is not \relative, and does not go by a \fixed around it either
    return items(ctx.body(), start.steps(), SymbolReader.OCTAVE_WITHOUT_MARKS);
  }

  /** \fixed c' { ... }: only the octave of this pitch counts, so fis' would do the same */
  private List<Item> fixed(LunaParser.FixedContext ctx) {
    checkNotForDrums(ctx);
    return items(ctx.body(), null, SymbolReader.absolute(ctx.pitch()).octave);
  }

  /** \transpose c d { c4 e } -> D3 and F#3 */
  private List<Item> transpose(LunaParser.TransposeContext ctx) {
    checkNotForDrums(ctx);
    Interval around = transposed;
    transposed =
        around.plus(
            Interval.between(SymbolReader.absolute(ctx.from), SymbolReader.absolute(ctx.to)));
    List<Item> items = items(ctx.body(), null, octaveWithoutMarks);
    transposed = around;
    return items;
  }

  /**
   * What a \relative, \fixed or \transpose holds for, where octaves are read in another way than
   * around it
   *
   * @param start what the first note is near to, for \relative, otherwise null
   * @param octave that of a note without marks
   */
  List<Item> items(LunaParser.BodyContext body, Integer start, int octave) {
    Integer previousAround = previous;
    int octaveAround = octaveWithoutMarks;
    previous = start;
    octaveWithoutMarks = octave;
    List<Item> items = items(body);
    previous = previousAround;
    octaveWithoutMarks = octaveAround;
    return items;
  }

  /** { c4 d }, or another \relative, \fixed or \transpose without braces around it */
  List<Item> items(LunaParser.BodyContext body) {
    if (body.relative() != null) {
      return relative(body.relative());
    }
    if (body.fixed() != null) {
      return fixed(body.fixed());
    }
    if (body.transpose() != null) {
      return transpose(body.transpose());
    }
    if (body.compressed() != null) {
      return compressed(body.compressed());
    }
    if (body.drumMode() != null) {
      return drumMode(body.drumMode());
    }
    if (body.chordMode() != null) {
      return chordModeReader.chordMode(body.chordMode());
    }
    return items(body.event(), body.named());
  }

  /** \compressMMRests { R1*4 c1 } */
  private List<Item> compressed(LunaParser.CompressedContext ctx) {
    boolean wasCompressed = isCompressed;
    isCompressed = true;
    List<Item> items = new ArrayList<Item>();
    if (ctx.barRest() != null) {
      items.add(noteReader.barRest(ctx.barRest()));
    } else {
      items.addAll(items(ctx.body()));
    }
    isCompressed = wasCompressed;
    return items;
  }

  /** Refuses what needs a pitch after it, as a \drummode has none */
  void checkNotForDrums(ParserRuleContext ctx) {
    if (isInDrumMode) {
      throw CompileError.at(
          ctx, "a \\drummode has no pitches, so it cannot have a " + ctx.start.getText());
    }
  }
}
