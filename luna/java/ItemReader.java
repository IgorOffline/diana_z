package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.TreeMap;
import luna.Music.BarRest;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Interval;
import luna.Music.Key;
import luna.Music.LaterMark;
import luna.Music.Length;
import luna.Music.MarkGroup;
import luna.Music.Note;
import luna.Music.NoteFinger;
import luna.Music.NotePluck;
import luna.Music.NoteString;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.ShownAccidental;
import luna.Music.SignSide;
import luna.Music.Skip;
import luna.Music.Tempo;
import luna.Music.TextPart;
import luna.Music.TrillNote;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;
import org.antlr.v4.runtime.tree.TerminalNode;

/**
 * Reads the notes, rests and settings of the music in a staff or music block, one after the other
 */
final class ItemReader {
  private static final int MAX_VOICES = 4;

  /**
   * \relative without a start pitch starts from f (F3), so its first note means what it does in
   * absolute octaves
   */
  private static final Pitch RELATIVE_DEFAULT_START =
      new Pitch("F", "Natural", SymbolReader.OCTAVE_WITHOUT_MARKS);

  /** How many notes a tuplet may have, from 2 on */
  private static final int MAX_IN_TUPLET = 64;

  /** And in the time of how many */
  private static final int MAX_NORMAL = 64;

  /** How many times longer or shorter a \scaleDurations may make its notes */
  private static final int MAX_SCALE = 999;

  /**
   * A note or rest without a length repeats the previous one, dots included; null at the start of a
   * staff or music block, until a length is written
   */
  private String duration = null;

  private int dots = 0;

  /** The 2 and 3 of a c4*2/3, which are repeated too; 1 and 1 without a * */
  private int times = 1;

  private int parts = 1;

  /** Whether the previous length was that of an R or s with a * after it, which is not repeated */
  private boolean isMultiplied = false;

  /** What a q repeats: the pitches of the last chord, or null when the staff has had none yet */
  private List<Pitch> lastChord = null;

  /** What a length alone repeats: the pitches of the last note or chord, or null as above */
  private List<Pitch> lastNotes = null;

  /** The words of the last \tempo that has only words, or null */
  private Token lastTempoWords = null;

  /** Inside \relative: the {@link Pitch#steps} of the note before, as written; otherwise null */
  private Integer previous = null;

  /** The same for the last note inside the < > of the chord before, or null after anything else */
  private Integer lastInChord = null;

  /** The octave of a note without ' or , marks; \relative does not use it */
  private int octaveWithoutMarks = SymbolReader.OCTAVE_WITHOUT_MARKS;

  /** How far every \transpose around the music moves it, all together */
  private Interval transposed = Interval.NONE;

  private int tupletsAround = 0;

  /** The \scaleDurations or \featherDurations that the music is in, or null */
  private Token scaling;

  /** The length after which each \tuplet starts a new one, by a \tupletSpan before it; or null */
  private LunaParser.LengthContext tupletSpan;

  /** Whether each R from here on is one bar, however many it rests for */
  private boolean isCompressed = false;

  /** How many repeats the music that is read now is in, and how many << >> of voices */
  private int repeatsAround = 0;

  /** Whether an unfoldRepeats writes out all repeats here */
  private boolean isUnfolding = false;

  private int voicesAround = 0;

  /** The \volta 2 \fine and \volta 1 { ... } at the ends of segno repeats, which may be read */
  private final Set<LunaParser.InPassesContext> fineParts =
      new HashSet<LunaParser.InPassesContext>();

  private boolean isInGrace = false;

  /** The marks of the last <...> or q, as a q has the same parentheses, x heads and empty places */
  private MarkGroup lastChordMarks;

  /** The same for a length alone, which may repeat the chord of a \skip */
  private MarkGroup lastNotesMarks;

  /** Whether one of several \new Voice is read now */
  private boolean isInNewVoice = false;

  private boolean isInAfterGrace = false;

  /** Whether names are those of drums here, in a \drummode { } */
  private boolean isInDrumMode = false;

  /** The staff that is read now; null in a music block, which may be for any kind of staff */
  private LunaParser.StaffContext staff = null;

  /** Every music block of the file by its name, for the places that use it, such as \melody */
  private final Map<String, LunaParser.MusicContext> music;

  /** Whether this is a line of chord names, which has only chords */
  private boolean isInChordNames;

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
        items.add(tempo(start.tempo()));
      } else if (start.rehearsalMark() != null) {
        items.add(Item.rehearsalMark(start.rehearsalMark()));
      } else if (start.startWords() != null) {
        items.add(Item.startWords(start.startWords()));
      }
    }
    if (ctx.drumMode() != null) {
      items.addAll(drumMode(ctx.drumMode()));
    } else if (ctx.chordMode() != null) {
      items.addAll(chordMode(ctx.chordMode()));
    } else if (ctx.voice().isEmpty()) {
      items.addAll(items(ctx.event(), ctx.named()));
    } else if (ctx.voice().size() == 1) {
      checkVoiceKind(ctx.voice(0));
      items.addAll(items(ctx.voice(0).body()));
    } else {
      items.addAll(newVoices(ctx.voice()));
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

  /**
   * \chordmode { c2 g:7 } -> the notes of each chord. A \relative or \fixed around it does not
   * change them, and goes on after it as if they were not there
   */
  private List<Item> chordMode(LunaParser.ChordModeContext ctx) {
    if (isInDrumMode || staff != null && StaffReader.isForDrums(staff)) {
      throw CompileError.at(ctx, "drums have no chords, so there is no \\chordmode for them");
    }
    return chords(ctx.chordEvent());
  }

  private List<Item> chords(List<LunaParser.ChordEventContext> written) {
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.ChordEventContext chord : written) {
      if (chord.BAR_CHECK() != null) {
        items.add(Item.barCheck(chord.BAR_CHECK().getSymbol()));
        continue;
      }
      if (chord.chordStyle() != null) {
        if (!isInChordNames) {
          throw noChordNames(chord.start);
        }
        items.add(Item.chordStyle(chord.start));
        continue;
      }
      ParserRuleContext root = chord.pitch() == null ? chord : chord.pitch();
      Length length = length(chord.length(), root, root.start.getText());
      MarkTokenGroup tokens = new MarkTokenGroup();
      tokens.start = chord.start;
      if (chord.REST() != null) {
        items.add(Item.event(new Rest(length, null, new MarkGroup()), tokens));
      } else if (chord.SKIP_REST() != null) {
        items.add(Item.event(new Skip(length, new MarkGroup()), tokens));
      } else {
        items.add(chordOf(chord, length, tokens));
      }
    }
    return items;
  }

  private Item chordOf(LunaParser.ChordEventContext ctx, Length length, MarkTokenGroup tokens) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    for (Pitch pitch : ChordReader.pitches(ctx)) {
      pitches.add(transposed(pitch, ctx.pitch().NOTE_NAME().getSymbol()));
    }
    lastChord = pitches;
    lastNotes = pitches;
    lastChordMarks = new MarkGroup();
    lastNotesMarks = lastChordMarks;
    MarkGroup marks = lastChordMarks;
    marks.namedNotes = new ArrayList<Pitch>();
    for (Pitch pitch : ChordReader.named(ctx)) {
      marks.namedNotes.add(transposed(pitch, ctx.pitch().start));
    }
    Pitch bass = ChordReader.namedBass(ctx);
    marks.namedBass = bass == null ? null : transposed(bass, ctx.pitch().start);
    Item item = Item.event(new Note(pitches, length, marks), tokens);
    item.isChord = true;
    return item;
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
    List<Item> items = ctx.CHORDS() != null ? chords(ctx.chordEvent()) : items(ctx.body());
    isInChordNames = false;
    return items;
  }

  /** What has a place among the names of chords, in which a repeat is only written out */
  private static void checkInChordNames(LunaParser.EventContext event) {
    ParserRuleContext what = (ParserRuleContext) event.getChild(0);
    List<LunaParser.MarkContext> marks = what.getRuleContexts(LunaParser.MarkContext.class);
    if (!marks.isEmpty()) {
      throw CompileError.at(
          marks.get(0), "the names of chords have no signs: write this one at a note of a staff");
    }
    if (event.repeat() != null && event.repeat().UNFOLD() == null) {
      throw CompileError.at(
          event,
          "the names of chords follow the repeats of the staves: write them once here, or use"
              + " \\repeat unfold");
    }
    boolean isChord =
        event.note() != null
            || event.sameNote() != null
            || event.chord() != null
            || event.sameChord() != null
            || event.rest() != null
            || event.skipRest() != null
            || event.skipLength() != null
            || event.chordMode() != null;
    boolean isAround =
        event.repeat() != null
            || event.relative() != null
            || event.fixed() != null
            || event.transpose() != null
            || event.tuplet() != null
            || event.scaled() != null
            || event.named() != null;
    if (!isChord && !isAround && event.barCheck() == null && event.chordStyle() == null) {
      throw CompileError.at(
          event,
          "a \\new ChordNames has only chords such as <c e g>1 or \\chordmode { c1 g:7 }, notes, r"
              + " for no chord, s for nothing, and bar checks |: write anything else in a staff");
    }
  }

  private static CompileError noChordNames(Token style) {
    return CompileError.at(
        style,
        "a "
            + style.getText()
            + " is for the names of chords: write it in a \\new ChordNames { } or \\chords { }");
  }

  /** Drums are only in a \new DrumVoice, and other notes only in a \new Voice */
  private void checkVoiceKind(LunaParser.VoiceContext ctx) {
    if (staff == null) {
      return;
    }
    if (StaffReader.isDynamics(staff)) {
      throw CompileError.at(ctx, StaffCheck.NO_VOICES_IN_DYNAMICS);
    }
    boolean isForDrums = StaffReader.isForDrums(staff);
    if (isForDrums != (ctx.kind.getType() == LunaLexer.DRUM_VOICE)) {
      throw CompileError.at(
          ctx.kind,
          isForDrums
              ? "a voice on a drum staff is a \\new DrumVoice, not a \\new Voice"
              : "a \\new DrumVoice is only for a \\new DrumStaff: here it is a \\new Voice");
    }
  }

  /** \new Voice { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f }, the same as << >> with \\ */
  private List<Item> newVoices(List<LunaParser.VoiceContext> written) {
    List<List<Item>> voices = new ArrayList<List<Item>>();
    LunaParser.LengthContext spanBefore = tupletSpan;
    for (LunaParser.VoiceContext ctx : written) {
      checkVoiceKind(ctx);
      tupletSpan = null;
      addNumbered(ctx.body(), ctx, voices);
    }
    tupletSpan = spanBefore;
    return together(voices);
  }

  /** Reads one more voice, which starts with its \voiceOne, \voiceTwo and so on */
  private void addNumbered(
      LunaParser.BodyContext body, ParserRuleContext ctx, List<List<Item>> voices) {
    if (voices.size() == MAX_VOICES) {
      throw CompileError.at(ctx, "a staff can have only four voices at the same time");
    }
    isInNewVoice = true;
    List<Item> voice = nextVoice(body, voices);
    isInNewVoice = false;
    VoiceReader.takeNumber(voice, ctx, voices.size());
    voices.add(voice);
  }

  /**
   * << { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f } >>, where the first voice is the one from
   * before; or with \new Voice for the first one too, and then it is another one
   */
  private List<Item> passingVoices(LunaParser.VoicesContext ctx) {
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      if (voice.name != null) {
        throw CompileError.at(
            voice.name,
            "only a \\new Voice that lasts as long as its staff can have a name, for its lyrics:"
                + " leave this one out");
      }
    }
    if (ctx.body().isEmpty()) {
      return newVoices(ctx.voice());
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    addNumbered(ctx.body(0), ctx.body(0), voices);
    LunaParser.LengthContext spanOfFirst = tupletSpan;
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      checkVoiceKind(voice);
      tupletSpan = null;
      addNumbered(voice.body(), voice, voices);
    }
    tupletSpan = spanOfFirst;
    List<Item> items = together(voices);
    for (Item item : items) {
      item.isSameVoice = item.isVoicesEdge;
    }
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
        checkInChordNames(event);
      }
      if (event.note() != null) {
        items.add(note(event.note()));
      } else if (event.sameNote() != null) {
        items.add(sameNote(event.sameNote()));
      } else if (event.chord() != null) {
        items.add(chord(event.chord()));
      } else if (event.sameChord() != null) {
        items.add(sameChord(event.sameChord()));
      } else if (event.rest() != null) {
        items.add(rest(event.rest()));
      } else if (event.skipRest() != null) {
        items.addAll(skips(event.skipRest()));
      } else if (event.skipLength() != null) {
        items.addAll(skipLength(event.skipLength()));
      } else if (event.barRest() != null) {
        items.add(barRest(event.barRest()));
      } else if (event.parenthesized() != null) {
        items.add(parenthesized(event.parenthesized()));
      } else if (event.pitchedTrill() != null) {
        items.add(pitchedTrill(event.pitchedTrill()));
      } else if (event.crossed() != null) {
        items.addAll(crossed(event.crossed()));
      } else if (event.hidden() != null) {
        items.add(hidden(event.hidden()));
      } else if (event.after() != null) {
        items.addAll(after(event.after()));
      } else if (event.compressed() != null) {
        items.addAll(compressed(event.compressed()));
      } else if (event.drumMode() != null) {
        items.addAll(drumMode(event.drumMode()));
      } else if (event.chordMode() != null) {
        items.addAll(chordMode(event.chordMode()));
      } else if (event.emptyBars() != null) {
        isCompressed = event.emptyBars().getText().startsWith("\\compress");
      } else if (event.repeat() != null) {
        items.addAll(repeat(event.repeat()));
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
        items.addAll(tuplet(event.tuplet()));
      } else if (event.scaled() != null) {
        items.addAll(scaled(event.scaled()));
      } else if (event.feathered() != null) {
        items.addAll(feathered(event.feathered()));
      } else if (event.beamChange() != null) {
        items.add(Item.beamChange(event.beamChange()));
      } else if (event.voices() != null) {
        items.addAll(voices(event.voices()));
      } else if (event.grace() != null) {
        items.add(grace(event.grace()));
      } else if (event.afterGrace() != null) {
        items.addAll(afterGrace(event.afterGrace()));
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
        items.add(tempo(event.tempo()));
      } else if (event.rehearsalMark() != null) {
        items.add(Item.rehearsalMark(event.rehearsalMark()));
      } else if (event.chordStyle() != null) {
        if (!isInChordNames) {
          throw noChordNames(event.start);
        }
        items.add(Item.chordStyle(event.start));
      } else if (event.jumpSign() != null) {
        items.add(Item.jumpSign(event.jumpSign()));
      } else if (event.startWords() != null) {
        items.add(Item.startWords(event.startWords()));
      } else if (event.endWords() != null) {
        items.add(Item.endWords(event.endWords()));
      } else if (event.keySignature() != null) {
        items.add(Item.key(transposedKey(event.keySignature())));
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
        items.addAll(inPasses(event.inPasses()));
      } else if (event.jump() != null) {
        items.add(Item.jump(event.jump()));
      } else if (event.unfolded() != null) {
        items.addAll(unfolded(event.unfolded()));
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
  private List<LunaParser.EventContext> eventsOf(LunaParser.NamedContext ctx) {
    return music.get(ctx.MUSIC_NAME().getText().substring(1)).event();
  }

  /**
   * \repeat unfold 3 { d e } -> d e d e d e: the inner events are read once, so a duration carried
   * into them is the same in every pass; with an \alternative each pass ends in its own ending
   */
  private List<Item> repeat(LunaParser.RepeatContext ctx) {
    if (!isUnfolding && RepeatReader.hasSigns(ctx)) {
      return volta(ctx);
    }
    if (!isUnfolding && RepeatReader.isTremolo(ctx)) {
      return tremolo(ctx);
    }
    if (!isUnfolding && RepeatReader.isPercent(ctx)) {
      return percent(ctx);
    }
    int times = RepeatReader.passes(ctx);
    LunaParser.EndingsContext alternative = RepeatReader.endings(ctx);
    List<Ending> endingPasses = RepeatReader.endingPasses(ctx);
    checkAlternative(ctx, alternative);
    fineParts.addAll(RepeatReader.fineParts(ctx));
    repeatsAround++;
    List<Item> once = repeated(ctx);
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }
    repeatsAround--;
    // Before they are written out, as repeats in repeats could soon be too much for the memory
    MusicReader.checkTotal(once, times, ctx.start);
    List<Item> all = new ArrayList<Item>();
    for (int pass = 1; pass <= times; pass++) {
      addPass(all, once, pass == times);
      for (int i = 0; i < endings.size(); i++) {
        if (endingPasses.get(i).plays(pass)) {
          all.addAll(endings.get(i));
        }
      }
    }
    return all;
  }

  /** What a \repeat has once: the events in its braces, or those of its music or its only note */
  private List<Item> repeated(LunaParser.RepeatContext ctx) {
    if (ctx.note() == null && ctx.chord() == null) {
      return items(ctx.event(), ctx.named());
    }
    List<Item> items = new ArrayList<Item>();
    items.add(ctx.note() == null ? chord(ctx.chord()) : note(ctx.note()));
    return items;
  }

  /**
   * Adds these items once more; the last time they end at their \volta 2 \fine, if they have one
   */
  private static void addPass(List<Item> all, List<Item> once, boolean isLast) {
    for (Item item : once) {
      if (item.fine == null || !item.isPassFine) {
        all.add(item);
      } else if (isLast) {
        all.add(Item.fine(item.fine, false));
        return;
      }
    }
  }

  private static void checkAlternative(
      LunaParser.RepeatContext ctx, LunaParser.EndingsContext alternative) {
    boolean hasNone = RepeatReader.isTremolo(ctx) || RepeatReader.isPercent(ctx);
    if (hasNone && alternative != null) {
      throw CompileError.at(alternative, "a " + RepeatReader.name(ctx) + " has no \\alternative");
    }
  }

  /** unfoldRepeats { ... } -> what is in it, with all repeats as if they were a \repeat unfold */
  private List<Item> unfolded(LunaParser.UnfoldedContext ctx) {
    if (ctx.kind != null) {
      throw CompileError.at(
          ctx.kind,
          "an \\unfoldRepeats is for repeats of every kind: leave out this " + ctx.kind.getText());
    }
    boolean wasUnfolding = isUnfolding;
    isUnfolding = true;
    List<Item> items = items(ctx.event());
    isUnfolding = wasUnfolding;
    return items;
  }

  /** \repeat tremolo 4 { c16 e } -> the two notes, each written as a half note */
  private List<Item> tremolo(LunaParser.RepeatContext ctx) {
    if (isInGrace) {
      throw CompileError.at(ctx, "grace notes cannot have a \\repeat tremolo");
    }
    if (scaling != null) {
      throw CompileError.at(
          ctx, "\\repeat tremolo inside " + scaling.getText() + " is not supported");
    }
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat tremolo inside \\tuplet is not supported");
    }
    checkAlternative(ctx, RepeatReader.endings(ctx));
    return TremoloReader.tremolo(ctx, repeated(ctx));
  }

  /** \repeat percent 3 { d e } -> d e, and then a sign for each pass after the first one */
  private List<Item> percent(LunaParser.RepeatContext ctx) {
    int passes = RepeatReader.passes(ctx);
    if (scaling != null) {
      throw CompileError.at(
          ctx, "\\repeat percent inside " + scaling.getText() + " is not supported");
    }
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat percent inside \\tuplet is not supported");
    }
    checkAlternative(ctx, RepeatReader.endings(ctx));
    repeatsAround++;
    List<Item> items = items(ctx.event(), ctx.named());
    repeatsAround--;
    PercentReader.check(ctx, items);
    Item sign = PercentReader.sign(ctx, items);
    for (int pass = 2; pass <= passes; pass++) {
      items.add(sign);
    }
    return items;
  }

  private List<List<Item>> endingItems(LunaParser.EndingsContext ctx) {
    List<List<Item>> endings = new ArrayList<List<Item>>();
    for (LunaParser.EndingContext ending : ctx.ending()) {
      List<Item> items = items(ending.event(), ending.named());
      if (!Item.hasEvent(items)) {
        throw CompileError.at(ending, "this ending has nothing to play: it needs a note or rest");
      }
      endings.add(items);
    }
    return endings;
  }

  /**
   * \repeat volta 2 { d e } -> d e, between two repeat signs; with an \alternative the endings are
   * after it, and there is a repeat sign after each of them but the one of just the last pass
   *
   * <p>\repeat segno is read the same way, and MusicReader writes its signs
   */
  private List<Item> volta(LunaParser.RepeatContext ctx) {
    // Before anything else, this refuses a number of passes that no repeat can have
    RepeatReader.passes(ctx);
    String name = RepeatReader.name(ctx);
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, name + " inside \\tuplet is not supported");
    }
    LunaParser.EndingsContext alternative = RepeatReader.endings(ctx);
    List<Ending> endingPasses = RepeatReader.endingPasses(ctx);
    fineParts.addAll(RepeatReader.fineParts(ctx));
    repeatsAround++;
    List<Item> body = items(ctx.event(), ctx.named());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }
    repeatsAround--;

    if (!Item.hasEvent(body)) {
      throw CompileError.at(
          ctx, "this " + name + " has nothing to repeat: it needs a note or rest");
    }
    checkNoSegnoAround(ctx, body);
    for (List<Item> ending : endings) {
      checkNoSegnoAround(ctx, ending);
    }
    RepeatReader.checkNoTempoAtEnd(
        body,
        alternative == null
            ? "a \\tempo at the end of a " + name + " goes after its }"
            : "a \\tempo right before the endings goes into each of them");
    List<Item> items = new ArrayList<Item>();
    items.add(Item.repeatStart(ctx));
    items.addAll(body);
    for (int i = 0; i < endings.size(); i++) {
      if (endingPasses.get(i).goesBack()) {
        RepeatReader.checkNoTempoAtEnd(
            endings.get(i),
            "a \\tempo at the end of an ending is only for the one of just the last pass");
        RepeatReader.checkNoTime(endings.get(i));
      }
      items.add(Item.endingStart(alternative, endingPasses.get(i)));
      items.addAll(endings.get(i));
      items.add(Item.endingEnd());
    }
    items.add(Item.repeatEnd(ctx));
    return items;
  }

  /**
   * \volta 2 \fine -> where the music ends in the last pass; \volta 1 { e4 } -> e4, which the last
   * pass does not get to
   */
  private List<Item> inPasses(LunaParser.InPassesContext ctx) {
    if (!fineParts.contains(ctx)) {
      throw RepeatReader.onlyForFine(ctx);
    }
    List<Item> items = new ArrayList<Item>();
    if (RepeatReader.isFine(ctx)) {
      items.add(Item.fine(ctx.event(0).start, true));
      return items;
    }
    items.addAll(items(ctx.event()));
    if (!Item.hasEvent(items)) {
      throw CompileError.at(ctx, "this \\volta has nothing to play: it needs a note or rest");
    }
    return items;
  }

  /** A \repeat segno has no repeat with signs inside it, and is inside none */
  private static void checkNoSegnoAround(LunaParser.RepeatContext outer, List<Item> inside) {
    for (Item item : inside) {
      LunaParser.RepeatContext inner = item.repeatStart;
      if (inner == null) {
        continue;
      }
      if (RepeatReader.isSegno(outer)) {
        throw CompileError.at(
            inner, "a \\repeat segno has no " + RepeatReader.name(inner) + " inside it");
      }
      if (RepeatReader.isSegno(inner)) {
        throw CompileError.at(inner, "a \\repeat segno cannot be inside a \\repeat volta");
      }
    }
  }

  /**
   * \tuplet 3/2 { c8 d e } -> three eighths in the time of two; what follows them is plain again.
   * \tuplet 3/2 4 { c8 d e f g a } -> two such triplets, each as long as the 4; and \times 2/3 is
   * the same as \tuplet 3/2
   */
  private List<Item> tuplet(LunaParser.TupletContext ctx) {
    Token tuplet = ctx.start;
    boolean isTimes = ctx.TIMES() != null;
    if (isTimes && ctx.span != null) {
      throw CompileError.at(
          ctx.span,
          "a \\times has no length after its fraction: use \\tuplet, as in \\tuplet 3/2 4"
              + " { c8 d e f g a }");
    }
    Token fraction = ctx.FRACTION().getSymbol();
    if (tupletsAround == 2) {
      throw CompileError.at(
          tuplet,
          "this " + tuplet.getText() + " is inside two others: only one around it is supported");
    }
    String[] parts = fraction.getText().split("/");
    int notes = SymbolReader.factor(parts[isTimes ? 1 : 0]);
    int normal = SymbolReader.factor(parts[isTimes ? 0 : 1]);
    if (notes < 2 || notes > MAX_IN_TUPLET || normal < 1 || normal > MAX_NORMAL) {
      throw CompileError.at(
          fraction,
          tuplet.getText()
              + " "
              + fraction.getText()
              + " is not supported: use 2 to "
              + MAX_IN_TUPLET
              + " notes in the time of 1 to "
              + MAX_NORMAL
              + (isTimes
                  ? ", like \\times 2/3 or \\times 4/5"
                  : ", like \\tuplet 3/2 or \\tuplet 5/4"));
    }
    tupletsAround++;
    List<Item> plain = items(ctx.event(), ctx.named());
    tupletsAround--;

    checkFitTuplet(plain, tuplet.getText() + " " + fraction.getText(), fraction, notes, normal);
    long written = Item.ticks(plain);
    // Then it lasts a whole number of 256ths, so what follows it can be written without a tuplet
    if (written == 0 || written * normal % ((long) notes * SymbolReader.TICKS_PER_256TH) != 0) {
      throw CompileError.at(
          tuplet,
          notes == 3 && normal == 2
              ? "a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }"
              : tuplet.getText()
                  + " "
                  + fraction.getText()
                  + " must fill "
                  + notes
                  + " equal parts, such as "
                  + notes
                  + " eighths");
    }
    LunaParser.LengthContext span = ctx.span == null ? tupletSpan : ctx.span;
    return new TupletReader(ctx, notes, normal, written * normal / notes, span).inTuplet(plain, 0);
  }

  /**
   * Every note must still last at least one tick in the tuplet, in all voices, and the strokes of a
   * tremolo a whole number of them
   *
   * @param name \tuplet 3/2 or \times 2/3, as it is written
   */
  private static void checkFitTuplet(
      List<Item> items, String name, Token fraction, int notes, int normal) {
    for (Item item : items) {
      if (item.pickup != null) {
        throw CompileError.at(item.pickup, "a \\partial goes before the " + name.split(" ")[0]);
      }
      for (List<Item> voice : item.otherVoices) {
        checkFitTuplet(voice, name, fraction, notes, normal);
      }
      if (item.event == null) {
        continue;
      }
      Length length = item.event.length;
      if ((long) length.ticks() * normal < notes) {
        throw CompileError.at(
            fraction, "a note in this tuplet is too short: use longer ones in " + name);
      }
      String tremolo = item.event.marks.tremolo;
      long stroke = tremolo == null ? 0 : length.inTuplets(Music.TICKS.get(tremolo));
      if (length.exactTicks > 0 && tremolo != null || stroke * normal % notes != 0) {
        throw CompileError.at(
            fraction,
            "the strokes of a tremolo do not come out even in "
                + name
                + ": write it on notes without this tuplet");
      }
    }
  }

  /** \scaleDurations 2/3 { c4 d } -> notes that last two thirds of what is written */
  private List<Item> scaled(LunaParser.ScaledContext ctx) {
    int[] factor = factor(ctx.factor);
    List<Item> plain = insideOf(ctx.start, ctx.body());
    long total = (long) Item.ticks(plain) * factor[0];
    if (total == 0 || total % factor[1] != 0) {
      throw CompileError.at(
          ctx.factor,
          total == 0
              ? "nothing in this \\scaleDurations is played: it needs a note or a rest"
              : ctx.factor.getText()
                  + " of all these notes does not come out even: write more or fewer of them");
    }
    return scaled(plain, 0, factor, ctx.start);
  }

  /** 2/3 -> 2 and 3, and 2 -> 2 and 1 */
  private static int[] factor(Token written) {
    String[] parts = written.getText().split("/");
    int times = SymbolReader.factor(parts[0]);
    int part = parts.length == 1 ? 1 : SymbolReader.factor(parts[1]);
    if (times < 1 || times > MAX_SCALE || part < 1 || part > MAX_SCALE) {
      throw CompileError.at(
          written,
          "this goes from 1/" + MAX_SCALE + " to " + MAX_SCALE + ", not " + written.getText());
    }
    return new int[] {times, part};
  }

  /** The music in a \scaleDurations or \featherDurations */
  private List<Item> insideOf(Token command, LunaParser.BodyContext body) {
    Token before = scaling;
    scaling = command;
    List<Item> items = items(body);
    scaling = before;
    return items;
  }

  /**
   * @param start where they start in all of it, as it is written
   */
  private static List<Item> scaled(List<Item> plain, long start, int[] factor, Token command) {
    List<Item> items = new ArrayList<Item>();
    long position = start;
    for (Item item : plain) {
      checkScaled(item, command);
      for (List<Item> voice : item.otherVoices) {
        List<Item> inside = scaled(voice, position, factor, command);
        voice.clear();
        voice.addAll(inside);
      }
      if (item.event == null) {
        items.add(item);
        continue;
      }
      long end = position + item.ticks();
      int ticks = (int) (end * factor[0] / factor[1] - position * factor[0] / factor[1]);
      Length length = item.event.length;
      int times = length.times * factor[0];
      int parts = length.parts * factor[1];
      int common = SymbolReader.commonDivisor(times, parts);
      if (ticks < 1 || times / common > MAX_SCALE || parts / common > MAX_SCALE) {
        throw CompileError.at(
            item.marks.start == null ? command : item.marks.start,
            "with the " + command.getText() + " around it this is too short or too long");
      }
      items.add(item.withLength(length.multiplied(times / common, parts / common).lasting(ticks)));
      position = end;
    }
    return items;
  }

  private static void checkScaled(Item item, Token command) {
    if (item.pickup != null) {
      throw CompileError.at(item.pickup, "a \\partial goes before the " + command.getText());
    }
    if (item.grace != null || item.afterGrace != null) {
      throw CompileError.at(
          command, "grace notes in a " + command.getText() + " are not supported yet");
    }
    if (item.event != null && !item.event.marks.laters.isEmpty()) {
      throw CompileError.at(
          command, "an \\after in a " + command.getText() + " is not supported yet");
    }
  }

  /**
   * \featherDurations 2/1 { c16[ d e f] } -> notes that last twice as long as the one before each,
   * and together as long as they are written
   */
  private List<Item> feathered(LunaParser.FeatheredContext ctx) {
    int[] factor = factor(ctx.factor);
    List<Item> plain = insideOf(ctx.start, ctx.body());
    double each = 1;
    double sum = 0;
    for (Item item : plain) {
      checkScaled(item, ctx.start);
      boolean isEvent = item.event != null;
      if (!item.otherVoices.isEmpty()
          || item.repeatStart != null
          || isEvent && (item.tuplet != null || item.event.length.isMultiplied())) {
        throw CompileError.at(
            ctx,
            "a \\featherDurations can have only plain notes and rests: c16[ d e f], for example");
      }
      if (isEvent) {
        sum += item.ticks() * each;
        each = each * factor[0] / factor[1];
      }
    }
    int total = Item.ticks(plain);
    List<Item> items = new ArrayList<Item>();
    double reached = 0;
    long position = 0;
    each = 1;
    for (Item item : plain) {
      if (item.event == null) {
        items.add(item);
        continue;
      }
      reached += item.ticks() * each;
      each = each * factor[0] / factor[1];
      long end = Math.round(total * reached / sum);
      if (end <= position) {
        throw CompileError.at(
            ctx.factor, "with this some of the notes are too short: use a number nearer to 1");
      }
      items.add(item.withLength(item.event.length.lasting((int) (end - position))));
      position = end;
    }
    return items;
  }

  /**
   * << { c'4 d' } \\\\ { e4 f } >> -> the notes of the first voice, with those of the others at
   * their start; they are read one voice after the other, so a length or octave carries over
   */
  private List<Item> voices(LunaParser.VoicesContext ctx) {
    if (!ctx.voice().isEmpty()) {
      return passingVoices(ctx);
    }
    if (ctx.body().size() < 2 || ctx.body().size() > MAX_VOICES) {
      throw CompileError.at(
          ctx,
          "a staff can have two, three or four voices here, like << { c'4 } \\\\ { e4 } >>,"
              + " no more and no fewer");
    }
    List<List<Item>> voices = new ArrayList<List<Item>>();
    LunaParser.LengthContext spanBefore = tupletSpan;
    for (LunaParser.BodyContext body : ctx.body()) {
      tupletSpan = null;
      voices.add(nextVoice(body, voices));
    }
    tupletSpan = spanBefore;
    return together(voices);
  }

  /** A voice that is as long as the first of those before it, if there are any */
  private List<Item> nextVoice(LunaParser.BodyContext body, List<List<Item>> before) {
    voicesAround++;
    List<Item> voice = voice(body);
    voicesAround--;
    int ticks = before.isEmpty() ? Item.ticks(voice) : Item.ticks(before.get(0));
    int otherTicks = Item.ticks(voice);
    if (ticks != otherTicks) {
      throw CompileError.at(
          body,
          "all voices must be equally long, but this one is "
              + (otherTicks < ticks ? "shorter" : "longer")
              + " than the first: fill the shorter one with rests, or with s for silence");
    }
    return voice;
  }

  private static List<Item> together(List<List<Item>> voices) {
    int repeated = VoiceReader.voiceWithRepeats(voices);
    return repeated < 0 ? VoiceReader.together(voices) : VoiceReader.cutAtRepeats(voices, repeated);
  }

  private List<Item> voice(LunaParser.BodyContext ctx) {
    checkVoice(ctx);
    List<Item> items = items(ctx);
    if (!Item.hasEvent(items)) {
      throw CompileError.at(ctx, "nothing is played in this voice: write s1, for example");
    }
    return items;
  }

  private void checkVoice(ParseTree tree) {
    if (tree instanceof LunaParser.VoicesContext) {
      throw CompileError.at(
          (LunaParser.VoicesContext) tree, "voices inside one of several voices are not supported");
    }
    if (tree instanceof LunaParser.CadenzaContext) {
      LunaParser.CadenzaContext cadenza = (LunaParser.CadenzaContext) tree;
      throw CompileError.at(
          cadenza,
          "a " + cadenza.getText() + " goes before or after the << >> of the voices, not inside");
    }
    if (tree instanceof LunaParser.PickupContext) {
      throw CompileError.at(
          (LunaParser.PickupContext) tree, "a \\partial goes before the << of the voices");
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : eventsOf((LunaParser.NamedContext) tree)) {
        checkVoice(event);
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      checkVoice(tree.getChild(i));
    }
  }

  /** \grace { d16 e } c4 -> the two that belong to c */
  Item grace(LunaParser.GraceContext ctx) {
    Token kind = ctx.GRACE().getSymbol();
    String name = kind.getText();
    List<Item> items = graceNotes(kind, ctx.graceNotes());
    RepeatReader.checkGraceRepeats(items);
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event);
    }
    boolean isSlashed = name.equals("\\slashedGrace") || name.equals("\\acciaccatura");
    boolean hasSlur = name.equals("\\acciaccatura") || name.equals("\\appoggiatura");
    for (Item item : items) {
      for (SlurToken slur : item.marks.slurs) {
        if (hasSlur && !slur.point.isPhrase) {
          throw CompileError.at(
              slur.token, name + " has a slur already: leave out this " + slur.text());
        }
      }
    }
    Grace grace = new Grace(notes, isSlashed, hasSlur);
    return Item.grace(new GraceMark(grace, kind, items.get(0).marks.onlySlurStart()), items);
  }

  /** The notes and chords after a \grace, for example, of which there is at least one */
  private List<Item> graceNotes(Token kind, LunaParser.GraceNotesContext ctx) {
    boolean wasInGrace = isInGrace;
    isInGrace = true;
    List<Item> items = new ArrayList<Item>();
    if (ctx.parenthesized() != null) {
      items.add(parenthesized(ctx.parenthesized()));
    } else if (ctx.pitchedTrill() != null) {
      // Its \startTrillSpan gets a clear error
      items.add(pitchedTrill(ctx.pitchedTrill()));
    } else if (ctx.crossed() != null) {
      items.addAll(crossed(ctx.crossed()));
    } else if (ctx.hidden() != null) {
      items.add(hidden(ctx.hidden()));
    } else if (ctx.note() != null) {
      items.add(note(ctx.note()));
    } else if (ctx.sameNote() != null) {
      items.add(sameNote(ctx.sameNote()));
    } else if (ctx.chord() != null) {
      items.add(chord(ctx.chord()));
    } else if (ctx.sameChord() != null) {
      items.add(sameChord(ctx.sameChord()));
    } else {
      items.addAll(items(ctx.event(), ctx.named()));
    }
    isInGrace = wasInGrace;
    if (items.isEmpty()) {
      throw CompileError.at(kind, "this " + kind.getText() + " has no notes in its { }");
    }
    for (Item item : items) {
      if (!(item.event instanceof Note) || item.tuplet != null) {
        throw CompileError.at(
            kind, kind.getText() + " can only have plain notes and chords in its { }");
      }
    }
    LineCheck.checkBeams(items, null, 0);
    return items;
  }

  /** \after 8 \f c4 -> the same note, with an \f that comes an eighth after it starts */
  private List<Item> after(LunaParser.AfterContext ctx) {
    if (isInGrace) {
      throw CompileError.at(ctx, "a grace note cannot have an \\after: write its signs after it");
    }
    // By how long after the start of the note they come: those at one time are together
    Map<Integer, Length> waits = new TreeMap<Integer, Length>();
    Map<Integer, List<LunaParser.MarkContext>> signs =
        new TreeMap<Integer, List<LunaParser.MarkContext>>();
    LunaParser.AfterContext last = ctx;
    for (LunaParser.AfterContext each = ctx; each != null; each = each.after()) {
      MarkReader.checkAfter(each);
      Length wait = waitOf(each);
      if (!waits.containsKey(wait.ticks())) {
        waits.put(wait.ticks(), wait);
        signs.put(wait.ticks(), new ArrayList<LunaParser.MarkContext>());
      }
      signs.get(wait.ticks()).add(each.mark(0));
      last = each;
    }
    List<Item> items = noteAfter(last);
    Item main = items.get(0);
    if (!main.marks.laters.isEmpty()) {
      throw CompileError.at(
          ctx,
          "this note has an \\after on both sides of its \\afterGrace: write them all on one, as in"
              + " \\afterGrace \\after 8 \\p \\after 4 \\f c2 { d16 }");
    }
    for (LunaParser.AfterContext each = ctx; each != null; each = each.after()) {
      checkWait(each, main);
    }
    for (Map.Entry<Integer, Length> wait : waits.entrySet()) {
      MarkTokenGroup tokens =
          MarkReader.marksAfter(signs.get(wait.getKey()), "moment after the start of a note");
      tokens.start = main.marks.start;
      main.marks.laters.add(tokens);
      main.event.marks.laters.add(new LaterMark(wait.getValue(), MarkReader.marks(tokens)));
    }
    return items;
  }

  /** The note, chord or rest that an \after is for, with its small notes in an \afterGrace */
  private List<Item> noteAfter(LunaParser.AfterContext ctx) {
    List<Item> items = new ArrayList<Item>();
    if (ctx.afterGrace() != null) {
      items.addAll(afterGrace(ctx.afterGrace()));
    } else if (ctx.crossed() != null) {
      items.add(oneCrossed(ctx.crossed()));
    } else if (ctx.hidden() != null) {
      items.add(hidden(ctx.hidden()));
    } else if (ctx.parenthesized() != null) {
      items.add(parenthesized(ctx.parenthesized()));
    } else if (ctx.pitchedTrill() != null) {
      items.add(pitchedTrill(ctx.pitchedTrill()));
    } else if (ctx.note() != null) {
      items.add(note(ctx.note()));
    } else if (ctx.sameNote() != null) {
      items.add(sameNote(ctx.sameNote()));
    } else if (ctx.chord() != null) {
      items.add(chord(ctx.chord()));
    } else if (ctx.sameChord() != null) {
      items.add(sameChord(ctx.sameChord()));
    } else if (ctx.rest() != null) {
      items.add(rest(ctx.rest()));
    } else if (ctx.skipRest() != null) {
      items.addAll(skips(ctx.skipRest()));
    } else {
      throw MarkReader.noNoteAfter(ctx);
    }
    return items;
  }

  /** The wait of an \after: unlike the length of a note, the notes after it do not repeat it */
  private static Length waitOf(LunaParser.AfterContext ctx) {
    Length wait = SymbolReader.written(ctx.noteLength().length());
    Token factor = ctx.noteLength().factor;
    return factor == null ? wait : SymbolReader.multiplied(wait, factor);
  }

  /** Refuses a wait as long as the note or longer: what comes then belongs to the next note */
  private static void checkWait(LunaParser.AfterContext ctx, Item main) {
    if (waitOf(ctx).ticks() >= main.event.length.ticks()) {
      String sign = ctx.mark(0).getText();
      throw CompileError.at(
          ctx.noteLength(),
          "this "
              + sign
              + " comes when its note is over: write a length after the \\after that is shorter"
              + " than the note, or the "
              + sign
              + " at the next note");
    }
  }

  /**
   * \afterGrace c2 { d16 e } -> c, and then the two that belong to it; they are read in this order,
   * so a length or octave carries over from c to d, and from e to what follows
   */
  List<Item> afterGrace(LunaParser.AfterGraceContext ctx) {
    Token kind = ctx.AFTER_GRACE().getSymbol();
    if (ctx.FRACTION() != null) {
      throw CompileError.at(
          ctx.FRACTION().getSymbol(),
          "leave out this "
              + ctx.FRACTION().getText()
              + ": the small notes of an \\afterGrace always come right before what follows them");
    }
    if (ctx.graceNotes().sameNote() != null) {
      throw CompileError.at(
          ctx.graceNotes(),
          "an \\afterGrace needs small notes after its note, like \\afterGrace c2 { d16 e }; a"
              + " length alone can only be inside the { }");
    }
    Item main;
    if (ctx.after() != null) {
      List<Item> items = after(ctx.after());
      if (items.size() > 1) {
        throw CompileError.at(kind, "write only one \\afterGrace for a note");
      }
      main = items.get(0);
    } else if (ctx.parenthesized() != null) {
      main = parenthesized(ctx.parenthesized());
    } else if (ctx.pitchedTrill() != null) {
      main = pitchedTrill(ctx.pitchedTrill());
    } else if (ctx.crossed() != null) {
      main = oneCrossed(ctx.crossed());
    } else if (ctx.hidden() != null) {
      main = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      main = note(ctx.note());
    } else if (ctx.chord() != null) {
      main = chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      main = sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          kind,
          "an \\afterGrace starts with the note or chord that its small notes belong to, like"
              + " \\afterGrace c2 { d16 e }");
    }
    if (!(main.event instanceof Note)) {
      throw CompileError.at(kind, "an \\afterGrace starts with a note or chord, not a rest");
    }
    isInAfterGrace = true;
    List<Item> items = graceNotes(kind, ctx.graceNotes());
    isInAfterGrace = false;
    List<Event> notes = new ArrayList<Event>();
    for (Item item : items) {
      notes.add(item.event);
    }
    return Arrays.asList(main, Item.afterGrace(new Grace(notes, false, false), items));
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
      return chordMode(body.chordMode());
    }
    return items(body.event(), body.named());
  }

  /** \compressMMRests { R1*4 c1 } */
  private List<Item> compressed(LunaParser.CompressedContext ctx) {
    boolean wasCompressed = isCompressed;
    isCompressed = true;
    List<Item> items = new ArrayList<Item>();
    if (ctx.barRest() != null) {
      items.add(barRest(ctx.barRest()));
    } else {
      items.addAll(items(ctx.body()));
    }
    isCompressed = wasCompressed;
    return items;
  }

  /** \parenthesize c4 -> the same note, in parentheses */
  private Item parenthesized(LunaParser.ParenthesizedContext ctx) {
    Item item;
    if (ctx.crossed() != null) {
      item = oneCrossed(ctx.crossed());
    } else if (ctx.hidden() != null) {
      item = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      item = note(ctx.note());
    } else if (ctx.sameNote() != null) {
      item = sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      item = sameChord(ctx.sameChord());
    } else {
      item = rest(ctx.rest());
    }
    item.event.marks.isInParentheses = true;
    return item;
  }

  /** \xNote { c4 d } -> the same notes, each with an x as its head */
  private List<Item> crossed(LunaParser.CrossedContext ctx) {
    Token cross = ctx.CROSS().getSymbol();
    List<Item> items = new ArrayList<Item>();
    if (ctx.body() != null) {
      checkCrossed(ctx.body(), cross);
      items.addAll(items(ctx.body()));
    } else if (ctx.tuplet() != null) {
      checkCrossed(ctx.tuplet(), cross);
      items.addAll(tuplet(ctx.tuplet()));
    } else {
      items.add(oneCrossed(ctx));
    }
    for (Item item : items) {
      if (item.event instanceof Note) {
        item.event.marks.hasCross = true;
      }
      Grace grace = item.grace == null ? item.afterGrace : item.grace.grace;
      if (grace != null) {
        for (Event note : grace.notes) {
          note.marks.hasCross = true;
        }
      }
    }
    return items;
  }

  /** \xNote c4, where a { } would be too much */
  private Item oneCrossed(LunaParser.CrossedContext ctx) {
    Token cross = ctx.CROSS().getSymbol();
    Item item;
    if (ctx.parenthesized() != null) {
      item = parenthesized(ctx.parenthesized());
    } else if (ctx.pitchedTrill() != null) {
      item = pitchedTrill(ctx.pitchedTrill());
    } else if (ctx.hidden() != null) {
      item = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      item = note(ctx.note());
    } else if (ctx.sameNote() != null) {
      if (lastNotes != null && lastNotes.size() > 1) {
        throw noChordAfter(cross, ctx.sameNote());
      }
      item = sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      item = sameChord(ctx.sameChord());
    } else {
      throw CompileError.at(
          cross,
          "only one note or chord can be here after this " + cross.getText() + ", without { }");
    }
    if (!(item.event instanceof Note)) {
      throw CompileError.at(
          cross, "this " + cross.getText() + " goes in front of a note, not a rest");
    }
    if (item.marks.harmonic != null) {
      throw CompileError.at(item.marks.harmonic, bothHeads(cross));
    }
    item.event.marks.hasCross = true;
    return item;
  }

  private static CompileError noChordAfter(Token sign, LunaParser.SameNoteContext length) {
    return CompileError.at(
        length,
        "a length alone after this " + sign.getText() + " cannot repeat a chord: write a q");
  }

  /** \hide c4 -> the same note, with an empty place for its head; all heads of a chord or a rest */
  private Item hidden(LunaParser.HiddenContext ctx) {
    Token hide = ctx.HIDE_HEAD().getSymbol();
    Item item;
    if (ctx.parenthesized() != null) {
      item = parenthesized(ctx.parenthesized());
    } else if (ctx.pitchedTrill() != null) {
      item = pitchedTrill(ctx.pitchedTrill());
    } else if (ctx.crossed() != null) {
      item = oneCrossed(ctx.crossed());
    } else if (ctx.note() != null) {
      item = note(ctx.note());
    } else if (ctx.sameNote() != null) {
      if (lastNotes != null && lastNotes.size() > 1) {
        throw noChordAfter(hide, ctx.sameNote());
      }
      item = sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = chord(ctx.chord());
    } else if (ctx.sameChord() != null) {
      item = sameChord(ctx.sameChord());
    } else {
      item = rest(ctx.rest());
    }
    MarkGroup marks = item.event.marks;
    if (!(item.event instanceof Note)) {
      marks.hidesRest = true;
      return item;
    }
    // Each one only once, as \hide <\hide c e>4 is the same as \hide <c e>4
    marks.hiddenHeads.clear();
    for (int note = 0; note < ((Note) item.event).pitches.size(); note++) {
      marks.hiddenHeads.add(note);
    }
    return item;
  }

  private static String bothHeads(Token cross) {
    return "a note is an x or a diamond, not both: leave out this \\harmonic, or its "
        + cross.getText();
  }

  /** What holds for the notes after it has no clear end in an \xNote { } */
  private void checkCrossed(ParseTree tree, Token cross) {
    if (tree instanceof LunaParser.VoicesContext) {
      throw CompileError.at(
          (LunaParser.VoicesContext) tree,
          "this " + cross.getText() + " { } cannot have several voices: write one in each of them");
    }
    if (tree instanceof LunaParser.DirectionContext
        && ((LunaParser.DirectionContext) tree).HEAD_SHAPE() != null) {
      LunaParser.DirectionContext direction = (LunaParser.DirectionContext) tree;
      throw CompileError.at(
          direction,
          "a "
              + direction.getText()
              + " cannot be in the { } of this "
              + cross.getText()
              + ": write it before or after them");
    }
    if (tree instanceof LunaParser.NamedContext) {
      for (LunaParser.EventContext event : eventsOf((LunaParser.NamedContext) tree)) {
        checkCrossed(event, cross);
      }
    }
    for (int i = 0; i < tree.getChildCount(); i++) {
      checkCrossed(tree.getChild(i), cross);
    }
  }

  /**
   * \pitchedTrill c4\startTrillSpan es -> the c, whose trill has an E flat as its second note;
   * inside \relative both that one and what comes after it are near the c; after a chord it is near
   * the last note written in it
   */
  private Item pitchedTrill(LunaParser.PitchedTrillContext ctx) {
    checkNotForDrums(ctx);
    if (staff != null && StaffReader.isRhythmic(staff)) {
      throw CompileError.at(
          ctx, "a \\new RhythmicStaff shows no pitches, so it cannot have a \\pitchedTrill");
    }
    lastInChord = null;
    Item item;
    if (ctx.parenthesized() != null) {
      item = parenthesized(ctx.parenthesized());
    } else if (ctx.hidden() != null) {
      item = hidden(ctx.hidden());
    } else if (ctx.note() != null) {
      item = note(ctx.note());
    } else if (ctx.sameNote() != null) {
      item = sameNote(ctx.sameNote());
    } else if (ctx.chord() != null) {
      item = chord(ctx.chord());
    } else {
      item = sameChord(ctx.sameChord());
    }
    if (!(item.event instanceof Note) || !item.event.marks.startsTrillLine) {
      throw CompileError.at(
          ctx,
          "a \\pitchedTrill needs a note with a \\startTrillSpan"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    if (ctx.trillNote() == null) {
      throw CompileError.at(
          ctx,
          "a \\pitchedTrill needs the second note of its trill after the first one"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    LunaParser.NoteContext second = ctx.trillNote().note();
    if (second == null || second.noteLength() != null || !second.mark().isEmpty()) {
      throw CompileError.at(
          ctx.trillNote(),
          "the second note of a \\pitchedTrill is only a pitch, without a length or signs"
              + LunaError.PITCHED_TRILL_EXAMPLE);
    }
    List<ShownAccidental> shown = new ArrayList<ShownAccidental>();
    addShown(shown, 0, second.shown());
    if (previous != null && item.event.marks.endsTrillLine && !second.pitch().octave().isEmpty()) {
      throw CompileError.at(
          second,
          "inside \\relative this second note cannot have a ' or ,, as its trill starts where"
              + " another one ends: write these notes in absolute octaves, after the }");
    }
    Integer main = previous;
    if (lastInChord != null) {
      previous = lastInChord;
    }
    item.event.marks.trillNote = new TrillNote(pitch(second.pitch()), !shown.isEmpty());
    previous = main;
    return item;
  }

  /** Gives a q, or a length alone after a chord, the parentheses and heads of that chord */
  private static void addLastHeads(Item item, MarkGroup last) {
    item.event.marks.isInParentheses = last.isInParentheses;
    item.event.marks.notesInParentheses.addAll(last.notesInParentheses);
    item.event.marks.crosses.addAll(last.crosses);
    item.event.marks.hiddenHeads.addAll(last.hiddenHeads);
  }

  /** fis'4. -> F#4, a dotted quarter */
  private Item note(LunaParser.NoteContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    pitches.add(pitch(ctx.pitch()));
    if (DrumReader.areDrums(pitches)) {
      DrumReader.checkShown(ctx.shown());
    }
    Length length = length(ctx.noteLength(), ctx.pitch(), ctx.pitch().getText());
    if (!ctx.mark().isEmpty() && ctx.mark(0).PLACED_REST() != null) {
      if (DrumReader.areDrums(pitches)) {
        DrumReader.checkMarks(pitches, ctx.mark());
      }
      return placedRest(ctx, pitches.get(0), length);
    }
    Item item = note(pitches, length, ctx.mark());
    item.marks.start = ctx.start;
    addShown(item.event.marks.shownAccidentals, 0, ctx.shown());
    return item;
  }

  /** a'4\rest\p -> a quarter rest as high as that A, with the same marks as other rests */
  private Item placedRest(LunaParser.NoteContext ctx, Pitch pitch, Length length) {
    if (isInGrace) {
      throw noGraceMark(ctx.mark(0).start, ctx.mark(0).getText());
    }
    if (!ctx.shown().isEmpty()) {
      throw CompileError.at(
          ctx.shown(0), "a rest has no accidental, so leave out this " + ctx.shown(0).getText());
    }
    MarkTokenGroup tokens = MarkReader.marksAfterRest(ctx.mark().subList(1, ctx.mark().size()));
    tokens.start = ctx.start;
    return Item.event(new Rest(length, pitch, MarkReader.marks(tokens)), tokens);
  }

  /** The ! or ? after a note, of which there is at most one */
  private static void addShown(
      List<ShownAccidental> shown, int note, List<LunaParser.ShownContext> ctx) {
    if (ctx.size() > 1) {
      throw CompileError.at(ctx.get(1), "a note has at most one ! or ?");
    }
    if (!ctx.isEmpty()) {
      shown.add(new ShownAccidental(note, ctx.get(0).SHOWN() == null));
    }
  }

  /**
   * <c e g>4 -> C3, E3 and G3, a quarter; inside \relative each one is near the one before it, and
   * what comes after the chord is near its first one
   */
  private Item chord(LunaParser.ChordContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    List<String> written = new ArrayList<String>();
    Integer first = null;
    List<NoteFinger> fingers = new ArrayList<NoteFinger>();
    List<NoteString> strings = new ArrayList<NoteString>();
    List<NotePluck> plucks = new ArrayList<NotePluck>();
    List<SignSide> sides = new ArrayList<SignSide>();
    List<ShownAccidental> shown = new ArrayList<ShownAccidental>();
    List<Integer> harmonics = new ArrayList<Integer>();
    List<Integer> inParentheses = new ArrayList<Integer>();
    List<Integer> crosses = new ArrayList<Integer>();
    List<Integer> hidden = new ArrayList<Integer>();
    List<Integer> tied = new ArrayList<Integer>();
    List<Token> ties = new ArrayList<Token>();
    for (LunaParser.ChordNoteContext note : ctx.chordNote()) {
      LunaParser.PitchContext one = note.pitch();
      Pitch pitch = pitch(one);
      if (LineCheck.isIn(pitches, pitch)) {
        throw CompileError.at(one, pitch + " is already in this chord");
      }
      if (pitch.drum != null) {
        DrumReader.checkPlace(one, pitches, pitch, staff);
      }
      if (note.finger().size() > 1) {
        throw CompileError.at(
            note.finger(1).start,
            "a note in a chord has at most one finger: write more after the chord, like <c"
                + " e>4-1-3");
      }
      if (!note.finger().isEmpty()) {
        Token finger = note.finger(0).start;
        MarkReader.addSide(sides, "NoteFinger(" + pitches.size() + ")", MarkReader.isAbove(finger));
        fingers.add(new NoteFinger(pitches.size(), MarkReader.finger(finger)));
      }
      if (note.STRING_NUMBER().size() > 1) {
        throw CompileError.at(
            note.STRING_NUMBER(1).getSymbol(), "a note in a chord has at most one string");
      }
      if (!note.STRING_NUMBER().isEmpty()) {
        Token string = note.STRING_NUMBER(0).getSymbol();
        MarkReader.addString(strings, sides, pitches.size(), string);
      }
      if (note.PLUCK().size() > 1) {
        throw CompileError.at(
            note.PLUCK(1).getSymbol(), "a note in a chord has at most one \\rightHandFinger");
      }
      if (!note.PLUCK().isEmpty()) {
        Token pluck = note.PLUCK(0).getSymbol();
        MarkReader.addPluck(plucks, sides, pitches.size(), pluck);
      }
      if (note.HARMONIC().size() > 1) {
        throw CompileError.at(
            note.HARMONIC(1).getSymbol(), "a note in a chord has at most one \\harmonic");
      }
      if (!note.HARMONIC().isEmpty()) {
        if (isInGrace) {
          throw noGraceMark(note.HARMONIC(0).getSymbol(), note.HARMONIC(0).getText());
        }
        harmonics.add(pitches.size());
      }
      checkOnlyOne(note.PARENTHESIZE());
      checkOnlyOne(note.CROSS());
      checkOnlyOne(note.HIDE_HEAD());
      if (!note.PARENTHESIZE().isEmpty()) {
        inParentheses.add(pitches.size());
      }
      if (!note.CROSS().isEmpty()) {
        if (!note.HARMONIC().isEmpty()) {
          Token cross = note.CROSS(0).getSymbol();
          throw CompileError.at(note.HARMONIC(0).getSymbol(), bothHeads(cross));
        }
        crosses.add(pitches.size());
      }
      if (!note.HIDE_HEAD().isEmpty()) {
        hidden.add(pitches.size());
      }
      if (note.TIE().size() > 1) {
        throw CompileError.at(note.TIE(1).getSymbol(), "a note in a chord has at most one ~");
      }
      if (!note.TIE().isEmpty()) {
        tied.add(pitches.size());
        ties.add(note.TIE(0).getSymbol());
      }
      if (!note.chordSign().isEmpty() && note.chordSign(0).SLUR_LABEL() != null) {
        throw CompileError.at(note.chordSign(0), MarkReader.NO_SLUR_AFTER_LABEL);
      }
      if (!note.chordSign().isEmpty()) {
        String sign = note.chordSign(0).getText();
        throw CompileError.at(
            note.chordSign(0),
            "a " + sign + " is for the whole chord: write it after the chord, like <c e>4" + sign);
      }
      addShown(shown, pitches.size(), note.shown());
      pitches.add(pitch);
      written.add(LunaError.written(note));
      if (first == null) {
        first = previous;
      }
    }
    lastInChord = previous;
    previous = first;
    lastChord = pitches;
    if (DrumReader.areDrums(pitches)) {
      for (LunaParser.ChordNoteContext note : ctx.chordNote()) {
        DrumReader.checkChordNote(note, pitches);
      }
    }
    refuseNoteMarks(ctx.mark());
    Length length = length(ctx.noteLength(), ctx, "<" + String.join(" ", written) + ">");
    Item item = note(pitches, length, ctx.mark());
    item.isChord = true;
    item.marks.start = ctx.start;
    lastChordMarks = item.event.marks;
    lastNotesMarks = lastChordMarks;
    item.event.marks.crosses.addAll(crosses);
    item.event.marks.hiddenHeads.addAll(hidden);
    item.event.marks.notesInParentheses.addAll(inParentheses);
    item.event.marks.harmonics.addAll(harmonics);
    item.event.marks.tiedNotes.addAll(tied);
    item.marks.noteTies.addAll(ties);
    item.event.marks.noteFingers.addAll(fingers);
    item.event.marks.noteStrings.addAll(strings);
    item.event.marks.notePlucks.addAll(plucks);
    item.event.marks.shownAccidentals.addAll(shown);
    item.event.marks.sides.addAll(sides);
    for (int i = 0; i < ctx.chordNote().size(); i++) {
      MarkReader.addNoteSlurs(item.marks, item.event.marks, i, ctx.chordNote(i).slurSign());
      MarkReader.addNoteSigns(item.marks, item.event.marks, i, ctx.chordNote(i).noteSign());
      addOpenTies(item, i, ctx.chordNote(i));
    }
    return item;
  }

  private static void checkOnlyOne(List<TerminalNode> signs) {
    if (signs.size() > 1) {
      Token second = signs.get(1).getSymbol();
      throw CompileError.at(second, "a note in a chord has at most one " + second.getText());
    }
  }

  /** Adds the \laissezVibrer and \repeatTie of the note at this place in the chord */
  private void addOpenTies(Item item, int note, LunaParser.ChordNoteContext ctx) {
    Token after = openTie(ctx.OPEN_TIE_AFTER());
    if (after != null) {
      if (item.marks.bend != null) {
        throw MarkReader.twoLinesAfter(item.marks.bend, after);
      }
      item.event.marks.openNotesAfter.add(note);
      item.marks.noteOpenTiesAfter.add(after);
    }
    Token before = openTie(ctx.OPEN_TIE_BEFORE());
    if (before != null) {
      item.event.marks.openNotesBefore.add(note);
      item.marks.noteOpenTiesBefore.add(before);
    }
  }

  /** The only one of these; null without any */
  private Token openTie(List<TerminalNode> ties) {
    if (ties.isEmpty()) {
      return null;
    }
    Token tie = ties.get(0).getSymbol();
    if (isInGrace) {
      throw noGraceMark(tie, tie.getText());
    }
    if (ties.size() > 1) {
      throw CompileError.at(
          ties.get(1).getSymbol(), "a note in a chord has at most one " + tie.getText());
    }
    return tie;
  }

  /** c4-. 8 -> the same note as an eighth, without the dot; after a chord it is the same chord */
  private Item sameNote(LunaParser.SameNoteContext ctx) {
    if (lastTempoWords != null && ctx.start.getTokenIndex() == lastTempoWords.getTokenIndex() + 1) {
      throw CompileError.at(
          ctx,
          "a length right after the words of a \\tempo is for its speed, as in \\tempo"
              + " \"Allegro\" 4 = 90: write out the note, like c4");
    }
    if (lastNotes == null) {
      throw CompileError.at(
          ctx,
          "a length alone repeats the last note or chord, as in c4 8, but there is none before it");
    }
    Length length = length(ctx.noteLength(), ctx, ctx.getText());
    if (lastNotes.size() > 1) {
      refuseNoteMarks(ctx.mark());
    }
    boolean isChord = lastNotes.size() > 1;
    Item item = note(new ArrayList<Pitch>(lastNotes), length, ctx.mark());
    if (isChord) {
      addLastHeads(item, lastNotesMarks);
    }
    item.repeat = ctx.start;
    item.marks.start = ctx.start;
    return item;
  }

  /** <c e g>4-. q8 -> the same three notes as an eighth, without the dot */
  private Item sameChord(LunaParser.SameChordContext ctx) {
    if (lastChord == null) {
      throw CompileError.at(
          ctx, "a q repeats the last chord, as in <c e g>4 q, but there is none before it");
    }
    Length length = length(ctx.noteLength(), ctx, ctx.SAME_CHORD().getText());
    refuseNoteMarks(ctx.mark());
    Item item = note(new ArrayList<Pitch>(lastChord), length, ctx.mark());
    addLastHeads(item, lastChordMarks);
    item.event.marks.namedNotes = lastChordMarks.namedNotes;
    item.event.marks.namedBass = lastChordMarks.namedBass;
    lastChordMarks = item.event.marks;
    lastNotesMarks = lastChordMarks;
    item.isChord = true;
    item.repeat = ctx.start;
    item.marks.start = ctx.start;
    return item;
  }

  private static void refuseNoteMarks(List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      if (mark.HARMONIC() != null) {
        throw CompileError.at(
            mark,
            "in a chord a \\harmonic is for one note, so write it after that one, as in <c"
                + " f\\harmonic>4");
      }
      if (mark.PLUCK() != null) {
        throw CompileError.at(
            mark,
            "in a chord a \\rightHandFinger is for one note, so write it after that one, as in"
                + " <c\\rightHandFinger 1 e>4");
      }
      if (mark.STRING_NUMBER() != null) {
        throw CompileError.at(
            mark,
            "in a chord a string is for one note, so write it after that one, as in <c\\5"
                + " e\\4>4");
      }
    }
  }

  private Item note(List<Pitch> pitches, Length length, List<LunaParser.MarkContext> ctx) {
    for (LunaParser.MarkContext mark : ctx) {
      if (isInGrace && !isForGraceNotes(mark)) {
        throw noGraceMark(mark.start, mark.getText());
      }
    }
    if (DrumReader.areDrums(pitches)) {
      DrumReader.checkMarks(pitches, ctx);
    }
    lastNotes = pitches;
    MarkTokenGroup tokens = MarkReader.marksAfter(ctx, "note");
    MarkGroup marks = MarkReader.marks(tokens);
    for (LunaParser.MarkContext mark : ctx) {
      if (mark.tremolo() != null) {
        if (isInGrace && length.ticks() >= Music.TICKS.get("Whole")) {
          throw CompileError.at(
              mark.tremolo(), "a grace note needs a stem for a tremolo, like \\grace d8:32 e4");
        }
        marks.tremolo = MarkReader.tremolo(mark.tremolo(), length);
      }
    }
    return Item.event(new Note(pitches, length, marks), tokens);
  }

  private boolean isForGraceNotes(LunaParser.MarkContext mark) {
    if (mark.text() != null || mark.tremolo() != null || mark.slurSign() != null) {
      return true;
    }
    Token sign = mark.sided() == null ? mark.start : mark.sided().stop;
    switch (sign.getType()) {
      case LunaLexer.SLUR_LABEL:
      case LunaLexer.TIE:
      case LunaLexer.GLISSANDO:
      case LunaLexer.BEAM_START:
      case LunaLexer.BEAM_END:
      case LunaLexer.NO_BEAM:
      case LunaLexer.FINGER:
      case LunaLexer.THUMB:
      case LunaLexer.STRING_NUMBER:
      case LunaLexer.PLUCK:
      case LunaLexer.STACCATO:
      case LunaLexer.STACCATISSIMO:
      case LunaLexer.TENUTO:
      case LunaLexer.PORTATO:
      case LunaLexer.ACCENT:
      case LunaLexer.MARCATO:
      case LunaLexer.FERMATA:
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
      case LunaLexer.DYNAMIC:
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
      case LunaLexer.HAIRPIN_END:
      case LunaLexer.TECHNIQUE:
      case LunaLexer.ARPEGGIO:
        return true;
      default:
        return false;
    }
  }

  private CompileError noGraceMark(Token mark, String text) {
    return CompileError.at(
        mark,
        (isInAfterGrace ? "a small note of an \\afterGrace" : "a grace note")
            + " cannot have a "
            + text
            + ", only signs like d16-. or d16\\p, slurs like d16( e) or beams like d16[ e]");
  }

  /** r4 -> a quarter rest; r4\p -> the same, and what follows it is soft */
  private Item rest(LunaParser.RestContext ctx) {
    Length length = length(ctx.noteLength(), ctx, ctx.REST().getText());
    MarkTokenGroup tokens = MarkReader.marksAfterRest(ctx.mark());
    tokens.start = ctx.start;
    return Item.event(new Rest(length, null, MarkReader.marks(tokens)), tokens);
  }

  /** s1*4\p -> four silent whole notes without a rest, the first of which has the \p */
  private List<Item> skips(LunaParser.SkipRestContext ctx) {
    Length length = length(ctx.length(), ctx, ctx.SKIP_REST().getText());
    if (ctx.factor != null) {
      isMultiplied = true;
    }
    MarkTokenGroup marks = MarkReader.marksAfterRest(ctx.mark());
    marks.areTextsItalic = staff != null && StaffReader.isDynamics(staff);
    return skips(length, ctx.factor, marks, ctx.start);
  }

  /**
   * As many as the factor says; 1*3/4 is a half and a quarter, and 4*2/3 a short quarter
   *
   * @param factor null for only one
   */
  private static List<Item> skips(Length length, Token factor, MarkTokenGroup tokens, Token start) {
    List<Length> lengths = new ArrayList<Length>();
    if (factor == null) {
      lengths.add(length);
    } else if (factor.getType() == LunaLexer.NUMBER) {
      int times = SymbolReader.multiplied(1, factor);
      for (int i = 0; i < times; i++) {
        lengths.add(length);
      }
    } else {
      int ticks = SymbolReader.multiplied(length.ticks(), factor);
      if (ticks > 0 && ticks % SymbolReader.TICKS_PER_256TH == 0) {
        lengths = SymbolReader.lengths(ticks);
      } else {
        lengths.add(SymbolReader.multiplied(length, factor));
      }
    }
    List<Item> skips = new ArrayList<Item>();
    for (Length each : lengths) {
      // Only the first one has the marks
      MarkTokenGroup marks = skips.isEmpty() ? tokens : new MarkTokenGroup();
      marks.start = start;
      skips.add(Item.event(new Skip(each, MarkReader.marks(marks)), marks));
    }
    return skips;
  }

  /**
   * \skip 4 -> a silent quarter; \skip c4 -> the same, but its length and pitch count for what
   * follows as those of any note do, and only a q does not repeat a chord in it
   */
  private List<Item> skipLength(LunaParser.SkipLengthContext ctx) {
    if (ctx.length() != null) {
      Length length = SymbolReader.written(ctx.length());
      return skips(length, ctx.factor, new MarkTokenGroup(), ctx.start);
    }
    List<Item> items = new ArrayList<Item>();
    List<LunaParser.MarkContext> marks;
    if (ctx.skipRest() != null) {
      marks = ctx.skipRest().mark();
      items.addAll(skips(ctx.skipRest()));
    } else if (ctx.rest() != null) {
      marks = ctx.rest().mark();
      items.add(rest(ctx.rest()));
    } else if (ctx.note() != null) {
      marks = ctx.note().mark();
      refuseSigns(ctx.note().shown());
      items.add(note(ctx.note()));
    } else if (ctx.sameChord() != null) {
      marks = ctx.sameChord().mark();
      items.add(sameChord(ctx.sameChord()));
    } else {
      marks = ctx.chord().mark();
      for (LunaParser.ChordNoteContext note : ctx.chord().chordNote()) {
        if (note.getChildCount() > 1) {
          throw noSkipSign((ParserRuleContext) note);
        }
      }
      List<Pitch> chordBefore = lastChord;
      MarkGroup marksBefore = lastChordMarks;
      items.add(chord(ctx.chord()));
      lastChord = chordBefore;
      lastChordMarks = marksBefore;
    }
    refuseSigns(marks);
    List<Item> skips = new ArrayList<Item>();
    for (Item item : items) {
      MarkTokenGroup tokens = new MarkTokenGroup();
      tokens.start = ctx.start;
      skips.add(Item.event(new Skip(item.event.length, new MarkGroup()), tokens));
    }
    return skips;
  }

  private static void refuseSigns(List<? extends ParserRuleContext> signs) {
    if (!signs.isEmpty()) {
      throw noSkipSign(signs.get(0));
    }
  }

  private static CompileError noSkipSign(ParserRuleContext sign) {
    return CompileError.at(
        sign, "nothing is played or drawn for a \\skip, so its note has only a pitch and a length");
  }

  /** R1*4 -> a rest as long as four whole ones; BarCheck finds its bars */
  private Item barRest(LunaParser.BarRestContext ctx) {
    Token rest = ctx.BAR_REST().getSymbol();
    if (scaling != null) {
      throw CompileError.at(
          rest, "a " + scaling.getText() + " cannot have an R, which rests for whole bars: use r");
    }
    if (tupletsAround > 0) {
      throw CompileError.at(rest, "a tuplet cannot have an R, which rests for whole bars: use r");
    }
    int ticks = length(ctx.length(), ctx, rest.getText()).ticks();
    if (ctx.factor != null) {
      ticks = SymbolReader.multiplied(ticks, ctx.factor);
      if (ticks < 0) {
        throw CompileError.at(ctx.factor, "an R rests for whole bars, and no bar is this long");
      }
      isMultiplied = true;
    }
    MarkTokenGroup tokens = MarkReader.marksAfterRest(ctx.mark());
    tokens.barRest = rest;
    return Item.event(new BarRest(ticks, isCompressed, MarkReader.marks(tokens)), tokens);
  }

  /**
   * fis' -> F#4, or inside \relative the F# nearest the note before it, and an octave up; then
   * moved by the \transpose around it; or sn -> the snare, which nothing around it moves
   */
  Pitch pitch(LunaParser.PitchContext ctx) {
    checkName(ctx);
    if (DrumReader.isDrum(ctx)) {
      return DrumReader.drum(ctx, staff);
    }
    int octave;
    if (previous == null) {
      octave = octaveWithoutMarks + SymbolReader.marks(ctx.octave());
    } else {
      int up = Math.floorMod(SymbolReader.pitch(ctx, 0).steps() - previous, 7);
      if (up > 3) {
        up -= 7;
      }
      int nearest = previous + up;
      previous = nearest + 7 * SymbolReader.marks(ctx.octave());
      octave = Math.floorDiv(previous, 7);
    }
    return transposed(SymbolReader.pitch(ctx, octave), ctx.NOTE_NAME().getSymbol());
  }

  /** The names of drums are only in a \drummode, on a drum staff, and there are no others */
  private void checkName(LunaParser.PitchContext ctx) {
    boolean isDrum = DrumReader.isDrum(ctx);
    boolean isForDrums = staff != null && StaffReader.isForDrums(staff);
    if (!isDrum && (isInDrumMode || isForDrums)) {
      throw CompileError.at(
          ctx,
          ctx.getText() + LunaError.DRUM_NAMES + (isInDrumMode ? "" : ", in a \\drummode { }"));
    }
    if (isDrum && !isInDrumMode) {
      throw CompileError.at(
          ctx,
          ctx.getText()
              + " is the name of a drum, which needs a \\drummode, as in \\new DrumStaff"
              + " \\drummode { bd4 sn }");
    }
    if (isDrum && staff != null && !isForDrums) {
      throw CompileError.at(
          ctx, "drums need a staff of their own, as in \\new DrumStaff \\drummode { bd4 sn }");
    }
  }

  /** The pitch written there, moved by every \transpose around it */
  private Pitch transposed(Pitch written, Token name) {
    int accidental = written.accidentalAfter(transposed);
    if (Math.abs(accidental) > Music.MOST_QUARTER_TONES) {
      throw CompileError.at(
          name,
          "\\transpose gives this "
              + name.getText()
              + " "
              + Pitch.signs(accidental)
              + ", but a note has at most 2: transpose to the same pitch by another name, such as"
              + " des for cis");
    }
    return written.movedBy(transposed);
  }

  /** The same for a note, which may be followed by others that are as long: c4*2/3 d e */
  private Length length(
      LunaParser.NoteLengthContext given, ParserRuleContext noteOrRest, String text) {
    if (given == null) {
      return length((LunaParser.LengthContext) null, noteOrRest, text);
    }
    Length length = length(given.length(), noteOrRest, text);
    if (given.factor != null) {
      length = SymbolReader.multiplied(length, given.factor);
      times = length.times;
      parts = length.parts;
    }
    return length;
  }

  /**
   * 4. -> a dotted quarter; a missing length repeats the one before, or is an error without one
   *
   * @param text the note, chord or rest as it is written, without a length
   */
  private Length length(LunaParser.LengthContext given, ParserRuleContext noteOrRest, String text) {
    if (given == null && duration == null) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: it is the first in its staff or music block, so there is no length to repeat");
    }
    if (given == null && isMultiplied) {
      throw CompileError.at(
          noteOrRest,
          "'"
              + text
              + "' needs a length, like "
              + text
              + "4: the one before it has a *, which is not repeated");
    }
    isMultiplied = false;
    if (given != null) {
      Length length = SymbolReader.written(given);
      duration = length.duration;
      dots = length.dots;
      times = 1;
      parts = 1;
    }
    return new Length(duration, dots).multiplied(times, parts);
  }

  /** \tempo "Allegro" 4. = 60 -> the words, and 60 dotted quarters a minute */
  Item tempo(LunaParser.TempoContext ctx) {
    lastTempoWords = ctx.speed() == null ? ctx.stop : null;
    List<TextPart> words = null;
    if (ctx.words != null) {
      words = MarkupReader.plain(ctx.words, TextStyle.ofTempo());
    } else if (ctx.markup() != null) {
      words = MarkupReader.parts(ctx.markup(), TextStyle.ofTempo());
    }
    Tempo tempo =
        ctx.speed() == null ? new Tempo(words, null, 0, 0) : SymbolReader.tempo(words, ctx.speed());
    return Item.tempo(new TempoMark(tempo, ctx.start));
  }

  /** Refuses what needs a pitch after it, as a \drummode has none */
  private void checkNotForDrums(ParserRuleContext ctx) {
    if (isInDrumMode) {
      throw CompileError.at(
          ctx, "a \\drummode has no pitches, so it cannot have a " + ctx.start.getText());
    }
  }

  /** \key d \major inside \transpose c d -> E major */
  private KeyMark transposedKey(LunaParser.KeySignatureContext ctx) {
    checkNotForDrums(ctx);
    Key key = SymbolReader.key(ctx);
    Pitch tonic = new Pitch(key.letter, key.accidental, 0);
    Pitch moved = transposed(tonic, ctx.NOTE_NAME().getSymbol());
    if (moved.isBetweenKeys()) {
      throw CompileError.at(
          ctx,
          "\\transpose gives this key a quarter tone, which no key signature has: leave the \\key"
              + " out, or transpose by semitones");
    }
    return new KeyMark(new Key(moved.letter, moved.accidental, key.mode), ctx);
  }
}
