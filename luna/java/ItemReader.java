package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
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
      new Pitch.Builder()
          .letter("F")
          .accidental("Natural")
          .octave(SymbolReader.OCTAVE_WITHOUT_MARKS)
          .build();

  /** How many notes a tuplet may have, from 2 on */
  static final int MAX_IN_TUPLET = 64;

  /** And in the time of how many */
  static final int MAX_NORMAL = 64;

  /** How many times longer or shorter a \scaleDurations may make its notes */
  static final int MAX_SCALE = 999;

  /**
   * A note or rest without a length repeats the previous one, dots included; empty at the start of
   * a staff or music block, until a length is written
   */
  Optional<String> duration = Optional.empty();

  int dots = 0;

  /** The 2 and 3 of a c4*2/3, which are repeated too; 1 and 1 without a * */
  int times = 1;

  int parts = 1;

  /** Whether the previous length was that of an R or s with a * after it, which is not repeated */
  boolean isMultiplied = false;

  /** What a q repeats: the pitches of the last chord, or empty when the staff has had none yet */
  Optional<List<Pitch>> lastChord = Optional.empty();

  /** What a length alone repeats: the pitches of the last note or chord, or empty as above */
  Optional<List<Pitch>> lastNotes = Optional.empty();

  /** The words of the last \tempo that has only words, if any */
  Optional<Token> lastTempoWords = Optional.empty();

  /** Inside \relative: the {@link Pitch#steps} of the note before, as written; otherwise empty */
  Optional<Integer> previous = Optional.empty();

  /** The same for the last note inside the < > of the chord before, or empty after anything else */
  Optional<Integer> lastInChord = Optional.empty();

  /** The octave of a note without ' or , marks; \relative does not use it */
  int octaveWithoutMarks = SymbolReader.OCTAVE_WITHOUT_MARKS;

  /** How far every \transpose around the music moves it, all together, up to the turn around it */
  Interval transposed = Interval.NONE;

  /**
   * The \inversion, \modalTranspose or \modalInversion inside those that the music is in, if any
   */
  Optional<PitchTurn> turn = Optional.empty();

  /** Each \keepWithTag and \removeWithTag around the music, the outer ones first */
  final List<TagFilter> filters = new ArrayList<TagFilter>();

  /** How many \relative and \fixed the music is in, which say what the octaves in it mean */
  int octavesAround = 0;

  /** How many \retrograde it is in */
  int retrogradesAround = 0;

  int tupletsAround = 0;

  /** The \scaleDurations or \featherDurations that the music is in, if any */
  Optional<Token> scaling = Optional.empty();

  /** The length after which each \tuplet starts a new one, by a \tupletSpan before it, if any */
  Optional<LunaParser.LengthContext> tupletSpan = Optional.empty();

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

  /** The staff that is read now; empty in a music block, which may be for any kind of staff */
  Optional<LunaParser.StaffContext> staff = Optional.empty();

  /** Every music block of the file by its name, for the places that use it, such as \melody */
  private final Map<String, LunaParser.MusicContext> music;

  final FigureReader figureReader = new FigureReader(this);
  final ChordModeReader chordModeReader = new ChordModeReader(this);
  final VoiceItemReader voiceItemReader = new VoiceItemReader(this);

  final RepeatItemReader repeatItemReader = new RepeatItemReader(this);
  final ScaledReader scaledReader = new ScaledReader(this);
  final PrefixReader prefixReader = new PrefixReader(this);
  final NoteReader noteReader = new NoteReader(this);
  final PitchReader pitchReader = new PitchReader(this);
  final TagReader tagReader = new TagReader(this);
  private final AutoChangeReader autoChangeReader = new AutoChangeReader(this);
  private final PartCombineReader partCombineReader = new PartCombineReader(this);
  final TurnReader turnReader = new TurnReader(this);
  final RetrogradeReader retrogradeReader = new RetrogradeReader(this);

  /** Whether this is a line of chord names, which has only chords */
  boolean isInChordNames;

  /** Whether its chords are shown as grids */
  boolean isInFretBoards;

  ItemReader(Map<String, LunaParser.MusicContext> music) {
    this.music = music;
  }

  /** What is in a staff after its settings */
  List<Item> items(LunaParser.StaffContext ctx) {
    staff = Optional.of(ctx);
    tupletSpan = Optional.empty();
    isInDrumMode = Tree.has(ctx.DRUMS());
    forgetLast();
    return itemsOf(ctx);
  }

  /** The same, but the last length and so on are as before */
  List<Item> itemsOf(LunaParser.StaffContext ctx) {
    // These may also be before, between or after the settings
    List<Item> items = new ArrayList<Item>();
    for (StaffLook look : StaffLook.read(Optional.ofNullable(ctx.with()))) {
      items.add(Item.staffLook(look));
    }
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      if (Tree.has(start.timeStyle())) {
        items.add(Item.timeStyle(start.timeStyle()));
      } else if (Tree.has(start.accidentalStyle())) {
        items.add(Item.accidentalStyle(start.accidentalStyle()));
      } else if (Tree.has(start.staffLook())) {
        items.add(Item.staffLook(StaffLook.read(start.staffLook())));
      } else if (Tree.has(start.headMerge())) {
        items.add(Item.headMerge(start.headMerge()));
      } else if (Tree.has(start.instrument())) {
        items.add(Item.instrument(start.instrument()));
      } else if (Tree.has(start.transposition())) {
        items.add(Item.transposition(start.transposition()));
      } else if (Tree.has(start.nameChange())) {
        items.add(Item.nameChange(start.nameChange()));
      } else if (Tree.has(start.beamChange())) {
        items.add(Item.beamChange(start.beamChange()));
      } else if (Tree.has(start.tabChange())) {
        items.add(Item.tabChange(start.tabChange()));
      } else if (Tree.has(start.tempo())) {
        items.add(pitchReader.tempo(start.tempo()));
      } else if (Tree.has(start.rehearsalMark())) {
        items.add(Item.rehearsalMark(start.rehearsalMark()));
      } else if (Tree.has(start.startWords())) {
        items.add(Item.startWords(start.startWords()));
      }
    }
    if (Tree.has(ctx.drumMode())) {
      items.addAll(drumMode(ctx.drumMode()));
    } else if (Tree.has(ctx.chordMode())) {
      items.addAll(chordModeReader.chordMode(ctx.chordMode()));
    } else if (ctx.voice().isEmpty()) {
      items.addAll(items(ctx.event(), ctx.named()));
    } else if (ctx.voice().size() == 1) {
      voiceItemReader.checkVoiceKind(ctx.voice(0));
      items.addAll(items(ctx.voice(0).body()));
    } else {
      items.addAll(voiceItemReader.newVoices(ctx.voice()));
    }
    if (ctx.staffStart().isEmpty()) {
      markFirst(items);
    }
    return items;
  }

  /** What the \with of a staff has does not come before its music */
  private static void markFirst(List<Item> items) {
    for (Item item : items) {
      boolean isOfWith = item.staffLook.isPresent() && item.staffLook.get().isOfWith();
      if (!isOfWith && !item.isVoicesEdge) {
        item.isFirstOfStaff = true;
        return;
      }
    }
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
  void forgetLast() {
    duration = Optional.empty();
    lastChord = Optional.empty();
    lastNotes = Optional.empty();
    dots = 0;
    times = 1;
    parts = 1;
    isMultiplied = false;
  }

  /** The chords of a \new ChordNames { } or \chords { } */
  List<Item> chordNames(LunaParser.ChordNamesContext ctx) {
    staff = Optional.empty();
    tupletSpan = Optional.empty();
    isInDrumMode = false;
    forgetLast();
    isInChordNames = true;
    isInFretBoards = Tree.has(ctx.FRET_BOARDS());
    List<Item> items =
        Tree.has(ctx.CHORDS()) ? chordModeReader.chords(ctx.chordEvent()) : items(ctx.body());
    isInChordNames = false;
    isInFretBoards = false;
    return items;
  }

  /** Every event in the order it is written, with what \repeat unfold repeats written out */
  List<Item> items(List<LunaParser.EventContext> events) {
    VoiceReader.checkOneVoice(events, voicesAround > 0);
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.EventContext event : events) {
      int count = items.size();
      if (isInChordNames && !Tree.has(event.LANGUAGE())) {
        ChordModeReader.checkInChordNames(event, isInFretBoards);
      }
      if (Tree.has(event.note())) {
        items.add(noteReader.note(event.note()));
      } else if (Tree.has(event.sameNote())) {
        items.add(noteReader.sameNote(event.sameNote()));
      } else if (Tree.has(event.chord())) {
        items.add(noteReader.chord(event.chord()));
      } else if (Tree.has(event.sameChord())) {
        items.add(noteReader.sameChord(event.sameChord()));
      } else if (Tree.has(event.rest())) {
        items.add(noteReader.rest(event.rest()));
      } else if (Tree.has(event.skipRest())) {
        items.addAll(noteReader.skips(event.skipRest()));
      } else if (Tree.has(event.skipLength())) {
        items.addAll(noteReader.skipLength(event.skipLength()));
      } else if (Tree.has(event.barRest())) {
        items.add(noteReader.barRest(event.barRest()));
      } else if (Tree.has(event.parenthesized())) {
        items.add(prefixReader.parenthesized(event.parenthesized()));
      } else if (Tree.has(event.pitchedTrill())) {
        items.add(prefixReader.pitchedTrill(event.pitchedTrill()));
      } else if (Tree.has(event.crossed())) {
        items.addAll(prefixReader.crossed(event.crossed()));
      } else if (Tree.has(event.headLook())) {
        items.add(prefixReader.headLook(event.headLook()));
      } else if (Tree.has(event.after())) {
        items.addAll(prefixReader.after(event.after()));
      } else if (Tree.has(event.compressed())) {
        items.addAll(compressed(event.compressed()));
      } else if (Tree.has(event.drumMode())) {
        items.addAll(drumMode(event.drumMode()));
      } else if (Tree.has(event.chordMode())) {
        items.addAll(chordModeReader.chordMode(event.chordMode()));
      } else if (Tree.has(event.emptyBars())) {
        isCompressed = event.emptyBars().getText().startsWith("\\compress");
      } else if (Tree.has(event.repeat())) {
        items.addAll(repeatItemReader.repeat(event.repeat()));
      } else if (Tree.has(event.endings())) {
        if (!RepeatReader.repeatOf(event.endings()).isPresent()) {
          throw CompileError.at(
              event,
              "an \\alternative must be right after a \\repeat, or the last thing in its { }");
        }
      } else if (Tree.has(event.relative())) {
        items.addAll(relative(event.relative()));
      } else if (Tree.has(event.fixed())) {
        items.addAll(fixed(event.fixed()));
      } else if (Tree.has(event.transpose())) {
        items.addAll(transpose(event.transpose()));
      } else if (Tree.has(event.tagged())) {
        items.addAll(tagReader.tagged(event.tagged()));
      } else if (Tree.has(event.filtered())) {
        items.addAll(tagReader.filtered(event.filtered()));
      } else if (Tree.has(event.retrograde())) {
        items.addAll(retrogradeReader.retrograde(event.retrograde()));
      } else if (Tree.has(event.inversion())) {
        items.addAll(turnReader.inversion(event.inversion()));
      } else if (Tree.has(event.modal())) {
        items.addAll(turnReader.modal(event.modal()));
      } else if (Tree.has(event.octaveCheck())) {
        pitchReader.checkOctave(event.octaveCheck());
      } else if (Tree.has(event.tuplet())) {
        items.addAll(scaledReader.tuplet(event.tuplet()));
      } else if (Tree.has(event.scaled())) {
        items.addAll(scaledReader.scaled(event.scaled()));
      } else if (Tree.has(event.feathered())) {
        items.addAll(scaledReader.feathered(event.feathered()));
      } else if (Tree.has(event.beamChange())) {
        items.add(Item.beamChange(event.beamChange()));
      } else if (Tree.has(event.tabChange())) {
        items.add(Item.tabChange(event.tabChange()));
      } else if (Tree.has(event.figureEvent())) {
        items.add(figureReader.item(event.figureEvent()));
      } else if (Tree.has(event.voices())) {
        items.addAll(voiceItemReader.voices(event.voices()));
      } else if (Tree.has(event.grace())) {
        items.add(prefixReader.grace(event.grace()));
      } else if (Tree.has(event.afterGrace())) {
        items.addAll(prefixReader.afterGrace(event.afterGrace()));
      } else if (Tree.has(event.barCheck())) {
        items.add(Item.barCheck(event.barCheck().BAR_CHECK().getSymbol()));
      } else if (Tree.has(event.ottava())) {
        items.add(Item.ottava(event.ottava()));
      } else if (Tree.has(event.timeStyle())) {
        items.add(Item.timeStyle(event.timeStyle()));
      } else if (Tree.has(event.accidentalStyle())) {
        items.add(Item.accidentalStyle(event.accidentalStyle()));
      } else if (Tree.has(event.staffLook())) {
        items.add(Item.staffLook(StaffLook.read(event.staffLook())));
      } else if (Tree.has(event.headMerge())) {
        items.add(Item.headMerge(event.headMerge()));
      } else if (Tree.has(event.autoChange())) {
        items.addAll(autoChangeReader.autoChange(event.autoChange()));
      } else if (Tree.has(event.partCombine())) {
        items.addAll(partCombineReader.partCombine(event.partCombine()));
      } else if (Tree.has(event.instrument())) {
        items.add(Item.instrument(event.instrument()));
      } else if (Tree.has(event.transposition())) {
        items.add(Item.transposition(event.transposition()));
      } else if (Tree.has(event.nameChange())) {
        items.add(Item.nameChange(event.nameChange()));
      } else if (Tree.has(event.cadenza())) {
        items.add(Item.cadenza(event.cadenza().start));
      } else if (Tree.has(event.lineBreak())) {
        items.add(Item.lineBreak(event.lineBreak().start));
      } else if (Tree.has(event.breath())) {
        items.add(PrefixReader.breath(event.breath()));
      } else if (Tree.has(event.barline())) {
        items.add(Item.barline(event.barline()));
      } else if (Tree.has(event.tempo())) {
        items.add(pitchReader.tempo(event.tempo()));
      } else if (Tree.has(event.rehearsalMark())) {
        items.add(Item.rehearsalMark(event.rehearsalMark()));
      } else if (Tree.has(event.chordStyle())) {
        if (!isInChordNames) {
          throw ChordModeReader.noChordNames(event.start);
        }
        items.add(Item.chordStyle(event.start));
      } else if (Tree.has(event.jumpSign())) {
        items.add(Item.jumpSign(event.jumpSign()));
      } else if (Tree.has(event.startWords())) {
        items.add(Item.startWords(event.startWords()));
      } else if (Tree.has(event.endWords())) {
        items.add(Item.endWords(event.endWords()));
      } else if (Tree.has(event.keySignature())) {
        items.add(Item.key(pitchReader.transposedKey(event.keySignature())));
      } else if (Tree.has(event.clef())) {
        items.add(Item.clef(event.clef()));
      } else if (Tree.has(event.staffChange())) {
        items.add(Item.staffChange(StaffMove.read(event.staffChange())));
      } else if (Tree.has(event.voiceNumber())) {
        if (isInNewVoice) {
          items.add(Item.voiceNumber(event.start));
        } else if (voicesAround > 0) {
          throw VoiceReader.notAtStart(event.start);
        } else {
          items.add(Item.direction(event.start));
        }
      } else if (Tree.has(event.oneVoice())) {
        items.add(Item.direction(event.start));
      } else if (Tree.has(event.tupletSpan())) {
        if (repeatsAround > 0 || tupletsAround > 0) {
          throw CompileError.at(
              event,
              "write this \\tupletSpan before the "
                  + (tupletsAround > 0 ? "tuplet" : "repeat")
                  + " that it is in: it holds from there on");
        }
        // \tupletSpan \default has no length, and ends the one before
        tupletSpan = Optional.ofNullable(event.tupletSpan().length());
      } else if (Tree.has(event.direction())) {
        items.add(Item.direction(event.direction().start));
      } else if (Tree.has(event.timeSignature())) {
        items.add(Item.time(event.timeSignature()));
      } else if (Tree.has(event.pickup())) {
        items.add(Item.pickup(event.pickup()));
      } else if (Tree.has(event.named())) {
        items.addAll(named(event.named()));
      } else if (Tree.has(event.fine())) {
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
      } else if (Tree.has(event.inPasses())) {
        items.addAll(repeatItemReader.inPasses(event.inPasses()));
      } else if (Tree.has(event.jump())) {
        items.add(Item.jump(event.jump()));
      } else if (Tree.has(event.unfolded())) {
        items.addAll(repeatItemReader.unfolded(event.unfolded()));
      }
      if (items.size() == count + 1 && !items.get(count).written.isPresent()) {
        items.get(count).written = Optional.of(event);
      }
    }
    return items;
  }

  /** What is in some braces, or in the music that is named in their place */
  List<Item> items(List<LunaParser.EventContext> events, LunaParser.NamedContext named) {
    return Tree.has(named) ? named(named) : items(events);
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
    Optional<String> durationAround = duration;
    int dotsAround = dots;
    int timesAround = times;
    int partsAround = parts;
    boolean wasMultiplied = isMultiplied;
    boolean wasInDrumMode = isInDrumMode;
    isInDrumMode = false;
    duration = Optional.empty();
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
    retrogradeReader.checkOctaves(ctx);
    Pitch start =
        !Tree.has(ctx.pitch()) ? RELATIVE_DEFAULT_START : SymbolReader.absolute(ctx.pitch());
    // A \transpose in it is not \relative, and does not go by a \fixed around it either
    octavesAround++;
    List<Item> items =
        items(ctx.body(), Optional.of(start.steps()), SymbolReader.OCTAVE_WITHOUT_MARKS);
    octavesAround--;
    return items;
  }

  /** \fixed c' { ... }: only the octave of this pitch counts, so fis' would do the same */
  private List<Item> fixed(LunaParser.FixedContext ctx) {
    checkNotForDrums(ctx);
    retrogradeReader.checkOctaves(ctx);
    octavesAround++;
    List<Item> items =
        items(ctx.body(), Optional.<Integer>empty(), SymbolReader.absolute(ctx.pitch()).octave);
    octavesAround--;
    return items;
  }

  /** \transpose c d { c4 e } -> D3 and F#3 */
  private List<Item> transpose(LunaParser.TransposeContext ctx) {
    checkNotForDrums(ctx);
    Interval around = transposed;
    transposed =
        around.plus(
            Interval.between(SymbolReader.absolute(ctx.from), SymbolReader.absolute(ctx.to)));
    List<Item> items = items(ctx.body(), Optional.<Integer>empty(), octaveWithoutMarks);
    transposed = around;
    return items;
  }

  /**
   * What a \relative, \fixed or \transpose holds for, where octaves are read in another way than
   * around it
   *
   * @param start what the first note is near to, for \relative, otherwise empty
   * @param octave that of a note without marks
   */
  List<Item> items(LunaParser.BodyContext body, Optional<Integer> start, int octave) {
    Optional<Integer> previousAround = previous;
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
    if (Tree.has(body.relative())) {
      return relative(body.relative());
    }
    if (Tree.has(body.fixed())) {
      return fixed(body.fixed());
    }
    if (Tree.has(body.transpose())) {
      return transpose(body.transpose());
    }
    if (Tree.has(body.filtered())) {
      return tagReader.filtered(body.filtered());
    }
    if (Tree.has(body.retrograde())) {
      return retrogradeReader.retrograde(body.retrograde());
    }
    if (Tree.has(body.inversion())) {
      return turnReader.inversion(body.inversion());
    }
    if (Tree.has(body.modal())) {
      return turnReader.modal(body.modal());
    }
    if (Tree.has(body.compressed())) {
      return compressed(body.compressed());
    }
    if (Tree.has(body.drumMode())) {
      return drumMode(body.drumMode());
    }
    if (Tree.has(body.chordMode())) {
      return chordModeReader.chordMode(body.chordMode());
    }
    return items(body.event(), body.named());
  }

  /** \compressMMRests { R1*4 c1 } */
  private List<Item> compressed(LunaParser.CompressedContext ctx) {
    boolean wasCompressed = isCompressed;
    isCompressed = true;
    List<Item> items = new ArrayList<Item>();
    if (Tree.has(ctx.barRest())) {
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
