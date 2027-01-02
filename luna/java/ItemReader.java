package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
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

  /** How many notes a tuplet may have, from 2 on */
  static final int MAX_IN_TUPLET = 64;

  /** How many notes of the usual length a tuplet may take the time of */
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

  boolean isUnfolding = false;

  int voicesAround = 0;

  /** The place of the voice between \\ that the music is in, from 1; 0 outside of such voices */
  int sideAround = 0;

  /** The \volta 2 \fine and \volta 1 { ... } at the ends of segno repeats, which may be read */
  final Set<LunaParser.InPassesContext> fineParts = new HashSet<LunaParser.InPassesContext>();

  boolean isInGrace = false;

  /** The marks of the last <...> or q, as a q has the same parentheses, x heads and empty places */
  MarkGroup lastChordMarks;

  /** The same for a length alone, which may repeat the chord of a \skip */
  MarkGroup lastNotesMarks;

  boolean isInNewVoice = false;

  /**
   * The << { \voiceOne } \new Voice { } >> whose first voice has its number up to its end, or is
   * another one than that of the notes after them
   */
  final Set<LunaParser.VoicesContext> needOneVoice = new HashSet<LunaParser.VoicesContext>();

  boolean isInAfterGrace = false;

  boolean isInDrumMode = false;

  /** The staff that is read now; empty in a music block, which may be for any kind of staff */
  Optional<LunaParser.StaffContext> staff = Optional.empty();

  private final MusicTable music;

  /** The names whose music is read now, from the outside in */
  final List<LunaParser.NamedContext> uses = new ArrayList<LunaParser.NamedContext>();

  final FigureReader figureReader = new FigureReader(this);
  final ChordModeReader chordModeReader = new ChordModeReader(this);
  final VoiceItemReader voiceItemReader = new VoiceItemReader(this);

  final StaffPartReader staffPartReader = new StaffPartReader(this);

  final RepeatItemReader repeatItemReader = new RepeatItemReader(this);
  final ScaledReader scaledReader = new ScaledReader(this);
  final PrefixReader prefixReader = new PrefixReader(this);
  final NoteReader noteReader = new NoteReader(this);

  final EmptyChord emptyChord = new EmptyChord();
  final NotesTogether notesTogether = new NotesTogether(this);
  final PitchReader pitchReader = new PitchReader(this);
  final TagReader tagReader = new TagReader(this);
  private final AutoChangeReader autoChangeReader = new AutoChangeReader(this);
  final PartCombineReader partCombineReader = new PartCombineReader(this);
  final JoinReader joinReader = new JoinReader(this);
  final PassingVoiceReader passingVoiceReader = new PassingVoiceReader(this);
  final TurnReader turnReader = new TurnReader(this);
  final RetrogradeReader retrogradeReader = new RetrogradeReader(this);

  boolean isInChordNames;

  boolean isInFretBoards;

  final OctaveReader octaveReader = new OctaveReader(this);

  final Meeting meeting = new Meeting();

  ItemReader(MusicTable music) {
    this.music = music;
  }

  /** What is in a staff after its settings */
  List<Item> items(LunaParser.StaffContext ctx) {
    staff = Optional.of(ctx);
    tupletSpan = Optional.empty();
    partCombineReader.hasTexts = true;
    isInDrumMode = Tree.has(ctx.DRUMS());
    forgetLast();
    List<Item> items = itemsOf(ctx);
    emptyChord.checkEnd();
    joinReader.checkAllJoined();
    passingVoiceReader.checkAllPlaced();
    return items;
  }

  /** The notes of a \new NullVoice, which its staff does not have */
  List<Item> items(LunaParser.NullVoiceContext ctx) {
    tupletSpan = Optional.empty();
    forgetLast();
    List<Item> items = items(ctx.body());
    emptyChord.checkEnd();
    return items;
  }

  /** What is in a staff after its settings, but the last length and so on are as before */
  List<Item> itemsOf(LunaParser.StaffContext ctx) {
    // These may also be before, between or after the settings
    List<Item> items = new ArrayList<Item>();
    for (StaffLook look : StaffLook.read(Optional.ofNullable(ctx.with()))) {
      items.add(Item.staffLook(look));
    }
    if (PassingStaff.isOne(ctx) && !PassingStaff.hasFirstClef(ctx)) {
      items.add(Item.staffLook(StaffLook.withoutFirstClef(ctx.with())));
    }
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      staffPartReader.addStart(start, items);
    }
    if (Tree.has(ctx.drumMode())) {
      items.addAll(drumMode(ctx.drumMode()));
    } else if (Tree.has(ctx.chordMode())) {
      items.addAll(chordModeReader.chordMode(ctx.chordMode()));
    } else if (Tree.has(ctx.wrapped())) {
      items.addAll(wrapped(ctx.wrapped()));
    } else if (Tree.has(ctx.unfoldedBody())) {
      items.addAll(repeatItemReader.unfolded(ctx.unfoldedBody()));
    } else if (Tree.has(ctx.partCombine())) {
      items.addAll(partCombineReader.partCombine(ctx.partCombine()));
    } else if (Tree.has(ctx.autoChange())) {
      items.addAll(autoChangeReader.autoChange(ctx.autoChange()));
    } else if (Tree.has(ctx.SIM_START())) {
      items.addAll(staffPartReader.items(ctx));
    } else if (Tree.has(ctx.VOICE_TURNS())) {
      items.addAll(new VoiceTurnReader(this, ctx.voiceTurn()).items(ctx));
    } else if (ctx.voice().isEmpty()) {
      items.addAll(items(ctx.event(), ctx.named()));
    } else {
      voiceItemReader.checkVoiceKind(ctx.voice(0));
      items.addAll(items(ctx.voice(0).body()));
    }
    meeting.take(items, 0);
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
    boolean isInVoices = voicesAround > 0 && !isInNewVoice;
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.EventContext event : events) {
      int count = items.size();
      Optional<LunaParser.MarkContext> waiting = emptyChord.first();
      if (isInChordNames && !Tree.has(event.LANGUAGE())) {
        ChordModeReader.checkInChordNames(event, isInFretBoards);
      }
      if (Tree.has(event.meeting())) {
        items.add(Item.meeting(event.meeting().start));
      } else if (Tree.has(event.block())) {
        items.addAll(items(event.block().event()));
      } else if (Tree.has(event.note())) {
        items.add(noteReader.note(event.note()));
      } else if (Tree.has(event.sameNote())) {
        items.add(noteReader.sameNote(event.sameNote()));
      } else if (Tree.has(event.chord())) {
        items.add(noteReader.chord(event.chord()));
      } else if (Tree.has(event.emptyChord())) {
        emptyChord.read(event.emptyChord(), retrogradesAround > 0);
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
        items.addAll(octaveReader.relative(event.relative()));
      } else if (Tree.has(event.fixed())) {
        items.addAll(octaveReader.fixed(event.fixed()));
      } else if (Tree.has(event.transpose())) {
        items.addAll(octaveReader.transpose(event.transpose()));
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
      } else if (Tree.has(event.arpeggioChange())) {
        items.add(ArpeggioReader.item(event.arpeggioChange()));
      } else if (Tree.has(event.tabChange())) {
        items.add(Item.tabChange(event.tabChange()));
      } else if (Tree.has(event.figureEvent())) {
        items.add(figureReader.item(event.figureEvent()));
      } else if (Tree.has(event.voices())) {
        items.addAll(voiceItemReader.voices(event.voices()));
      } else if (Tree.has(event.grace())) {
        items.addAll(prefixReader.grace(event.grace()));
      } else if (Tree.has(event.afterGrace())) {
        items.addAll(prefixReader.afterGrace(event.afterGrace()));
      } else if (Tree.has(event.barCheck())) {
        // The | itself, or the number of a \barNumberCheck
        items.add(Item.barCheck(event.barCheck().stop));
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
      } else if (Tree.has(event.joined())) {
        items.addAll(joinReader.joined(event.joined()));
      } else if (Tree.has(event.passing())) {
        items.addAll(passingVoiceReader.inTurn(event.passing()));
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
      } else if (Tree.has(event.markLook())) {
        items.add(Item.markLook(event.markLook().start));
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
        items.add(voiceNumber(event.start));
      } else if (Tree.has(event.oneVoice())) {
        items.add(voiceNumber(event.start));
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
      } else if (Tree.has(event.partTexts())) {
        partCombineReader.readTexts(event.partTexts());
      } else if (Tree.has(event.direction())) {
        items.add(Item.direction(event.direction().start));
      } else if (Tree.has(event.hairpinText())) {
        items.add(Item.direction(HairpinText.read(event.hairpinText())));
      } else if (Tree.has(event.lineText())) {
        items.add(Item.direction(TextLine.read(event.lineText())));
      } else if (Tree.has(event.chordLook())) {
        throw ChordLook.misplaced(event.start);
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
      emptyChord.checkTaken(waiting, items.subList(count, items.size()));
    }
    VoiceReader.checkOneVoice(events, needOneVoice);
    return items;
  }

  /** A \voiceOne or \oneVoice, which VoiceNumber.java takes out of several voices */
  private Item voiceNumber(Token number) {
    boolean isInVoices = isInNewVoice || voicesAround > 0;
    return isInVoices ? Item.voiceNumber(number) : Item.direction(number);
  }

  /** What is in some braces, or in the music that is named in their place */
  List<Item> items(List<LunaParser.EventContext> events, LunaParser.NamedContext named) {
    return Tree.has(named) ? named(named) : items(events);
  }

  /**
   * \melody -> what is in melody = { ... } or music melody { ... }, read as if it were written
   * here: inside \relative its notes are near the ones before them. Only the lengths are apart: the
   * first one in the music is its own, and a note after the \melody repeats the last length before
   * it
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
    uses.add(ctx);
    List<Item> items = items(eventsOf(ctx));
    uses.remove(uses.size() - 1);
    // Checked here already, as music nested in music could soon use too much memory
    MusicReader.checkTotal(items, ctx.start);
    duration = durationAround;
    dots = dotsAround;
    times = timesAround;
    parts = partsAround;
    isMultiplied = wasMultiplied;
    isInDrumMode = wasInDrumMode;
    return items;
  }

  List<LunaParser.EventContext> eventsOf(LunaParser.NamedContext ctx) {
    return music.eventsOf(ctx);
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
    if (Tree.has(body.wrapped())) {
      return wrapped(body.wrapped());
    }
    if (Tree.has(body.voiceTurns())) {
      return new VoiceTurnReader(this, body.voiceTurns().voiceTurn()).items(body.voiceTurns());
    }
    if (Tree.has(body.unfoldedBody())) {
      return repeatItemReader.unfolded(body.unfoldedBody());
    }
    if (Tree.has(body.voices())) {
      return voiceItemReader.voices(body.voices());
    }
    if (Tree.has(body.drumMode())) {
      return drumMode(body.drumMode());
    }
    if (Tree.has(body.chordMode())) {
      return chordModeReader.chordMode(body.chordMode());
    }
    return items(body.event(), body.named());
  }

  private List<Item> wrapped(LunaParser.WrappedContext ctx) {
    if (Tree.has(ctx.relative())) {
      return octaveReader.relative(ctx.relative());
    }
    if (Tree.has(ctx.fixed())) {
      return octaveReader.fixed(ctx.fixed());
    }
    if (Tree.has(ctx.transpose())) {
      return octaveReader.transpose(ctx.transpose());
    }
    if (Tree.has(ctx.filtered())) {
      return tagReader.filtered(ctx.filtered());
    }
    if (Tree.has(ctx.retrograde())) {
      return retrogradeReader.retrograde(ctx.retrograde());
    }
    if (Tree.has(ctx.inversion())) {
      return turnReader.inversion(ctx.inversion());
    }
    if (Tree.has(ctx.modal())) {
      return turnReader.modal(ctx.modal());
    }
    return compressed(ctx.compressed());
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
