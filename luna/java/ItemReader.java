package luna;

import compiler.CompileError;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import luna.Music.BarRest;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Interval;
import luna.Music.Key;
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
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.ParseTree;

/**
 * Reads the notes, rests and settings of the music in a staff or music block, one after the other
 */
final class ItemReader {
  private static final int MAX_VOICES = 4;

  private static final int MAX_SHARPS = 2;

  /**
   * \relative without a start pitch starts from f (F3), so its first note means what it does in
   * absolute octaves
   */
  private static final Pitch RELATIVE_DEFAULT_START =
      new Pitch("F", "Natural", SymbolReader.OCTAVE_WITHOUT_MARKS);

  /** How many notes a tuplet may have: those that a 64th can be divided by, but for some dots */
  private static final List<Integer> TUPLETS =
      Arrays.asList(2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 14, 15, 16);

  /** And in the time of how many */
  private static final int MAX_NORMAL = 16;

  private static final String TRIPLET = "3/2";

  /**
   * A note or rest without a length repeats the previous one, dots included; null at the start of a
   * staff or music block, until a length is written
   */
  private String duration = null;

  private int dots = 0;

  /** Whether the previous length had a * after it, which is not repeated */
  private boolean isMultiplied = false;

  /** What a q repeats: the pitches of the last chord, or null when the staff has had none yet */
  private List<Pitch> lastChord = null;

  /** What a length alone repeats: the pitches of the last note or chord, or null as above */
  private List<Pitch> lastNotes = null;

  /** The words of the last \tempo that has only words, or null */
  private Token lastTempoWords = null;

  /** Inside \relative: the {@link Pitch#steps} of the note before, as it is written, else null */
  private Integer previous = null;

  /** The octave of a note without ' or , marks; \relative does not use it */
  private int octaveWithoutMarks = SymbolReader.OCTAVE_WITHOUT_MARKS;

  /** How far every \transpose around the music moves it, all together */
  private Interval transposed = Interval.NONE;

  private int tupletsAround = 0;

  /** Whether each R from here on is one bar, however many it rests for */
  private boolean isCompressed = false;

  /** How many repeats the music that is read now is in, and how many << >> of voices */
  private int repeatsAround = 0;

  private int voicesAround = 0;

  /** The \volta 2 \fine and \volta 1 { ... } at the ends of segno repeats, which may be read */
  private final Set<LunaParser.InPassesContext> fineParts =
      new HashSet<LunaParser.InPassesContext>();

  private boolean isInGrace = false;

  /** The marks of the last <...>, as a q has the same parentheses */
  private MarkGroup lastChordMarks;

  /** Whether one of several \new Voice is read now */
  private boolean isInNewVoice = false;

  private boolean isInAfterGrace = false;

  /** Every music block of the file by its name, for the places that use it, such as \melody */
  private final Map<String, LunaParser.MusicContext> music;

  ItemReader(Map<String, LunaParser.MusicContext> music) {
    this.music = music;
  }

  /** What is in a staff after its settings */
  List<Item> items(LunaParser.StaffContext ctx) {
    // Each staff starts without a length, note or chord to repeat, even after another staff
    duration = null;
    lastChord = null;
    lastNotes = null;
    dots = 0;
    isMultiplied = false;

    // These may also be before, between or after the settings
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.StaffStartContext start : ctx.staffStart()) {
      if (start.timeStyle() != null) {
        items.add(Item.timeStyle(start.timeStyle()));
      } else if (start.accidentalStyle() != null) {
        items.add(Item.accidentalStyle(start.accidentalStyle()));
      } else if (start.tempo() != null) {
        items.add(tempo(start.tempo()));
      } else if (start.rehearsalMark() != null) {
        items.add(Item.rehearsalMark(start.rehearsalMark()));
      } else if (start.startWords() != null) {
        items.add(Item.startWords(start.startWords()));
      }
    }
    if (ctx.voice().isEmpty()) {
      items.addAll(items(ctx.event(), ctx.named()));
    } else if (ctx.voice().size() == 1) {
      items.addAll(items(ctx.voice(0).body()));
    } else {
      items.addAll(newVoices(ctx.voice()));
    }
    return items;
  }

  /** \new Voice { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f }, the same as << >> with \\ */
  private List<Item> newVoices(List<LunaParser.VoiceContext> written) {
    List<List<Item>> voices = new ArrayList<List<Item>>();
    for (LunaParser.VoiceContext ctx : written) {
      addNumbered(ctx.body(), ctx, voices);
    }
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
    for (LunaParser.VoiceContext voice : ctx.voice()) {
      addNumbered(voice.body(), voice, voices);
    }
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
    VoiceReader.checkOneVoice(events);
    List<Item> items = new ArrayList<Item>();
    for (LunaParser.EventContext event : events) {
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
        LunaParser.SkipLengthContext skip = event.skipLength();
        items.addAll(skips(SymbolReader.written(skip.length()), skip.factor, new MarkTokenGroup()));
      } else if (event.barRest() != null) {
        items.add(barRest(event.barRest()));
      } else if (event.parenthesized() != null) {
        items.add(parenthesized(event.parenthesized()));
      } else if (event.compressed() != null) {
        items.addAll(compressed(event.compressed()));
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
        if (!isInNewVoice) {
          throw VoiceReader.notAtStart(event.start);
        }
        items.add(Item.voiceNumber(event.start));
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
    boolean wasMultiplied = isMultiplied;
    duration = null;
    dots = 0;
    isMultiplied = false;
    List<Item> items = items(eventsOf(ctx));
    // Here already, as music in music in music could soon be too much for the memory
    MusicReader.checkTotal(items, ctx.start);
    duration = durationAround;
    dots = dotsAround;
    isMultiplied = wasMultiplied;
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
    if (RepeatReader.hasSigns(ctx)) {
      return volta(ctx);
    }
    if (RepeatReader.isTremolo(ctx)) {
      return tremolo(ctx);
    }
    if (RepeatReader.isPercent(ctx)) {
      return percent(ctx);
    }
    int times = RepeatReader.passes(ctx);
    LunaParser.EndingsContext alternative = RepeatReader.endings(ctx);
    repeatsAround++;
    List<Item> once = items(ctx.event(), ctx.named());
    List<List<Item>> endings = new ArrayList<List<Item>>();
    if (alternative != null) {
      endings = endingItems(alternative);
    }
    repeatsAround--;
    List<Item> all = new ArrayList<Item>();
    for (int pass = 1; pass <= times; pass++) {
      all.addAll(once);
      for (int i = 0; i < endings.size(); i++) {
        Ending ending = RepeatReader.ending(i, endings.size(), times);
        if (pass >= ending.first && pass <= ending.last) {
          all.addAll(endings.get(i));
        }
      }
    }
    return all;
  }

  /** \repeat tremolo 4 { c16 e } -> the two notes, each written as a half note */
  private List<Item> tremolo(LunaParser.RepeatContext ctx) {
    if (isInGrace) {
      throw CompileError.at(ctx, "grace notes cannot have a \\repeat tremolo");
    }
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat tremolo inside \\tuplet is not supported");
    }
    LunaParser.EndingsContext alternative = RepeatReader.endings(ctx);
    if (alternative != null) {
      throw CompileError.at(alternative, "a \\repeat tremolo has no \\alternative");
    }
    List<Item> items = new ArrayList<Item>();
    if (ctx.note() != null) {
      items.add(note(ctx.note()));
    } else if (ctx.chord() != null) {
      items.add(chord(ctx.chord()));
    } else {
      items = items(ctx.event(), ctx.named());
    }
    return TremoloReader.tremolo(ctx, items);
  }

  /** \repeat percent 3 { d e } -> d e, and then a sign for each pass after the first one */
  private List<Item> percent(LunaParser.RepeatContext ctx) {
    int passes = RepeatReader.passes(ctx);
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, "\\repeat percent inside \\tuplet is not supported");
    }
    LunaParser.EndingsContext alternative = RepeatReader.endings(ctx);
    if (alternative != null) {
      throw CompileError.at(alternative, "a \\repeat percent has no \\alternative");
    }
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
   * after it, and there is a repeat sign after each of them but the last
   *
   * <p>\repeat segno is read the same way, and MusicReader writes its signs
   */
  private List<Item> volta(LunaParser.RepeatContext ctx) {
    int passes = RepeatReader.passes(ctx);
    String name = RepeatReader.name(ctx);
    if (tupletsAround > 0) {
      throw CompileError.at(ctx, name + " inside \\tuplet is not supported");
    }
    LunaParser.EndingsContext alternative = RepeatReader.endings(ctx);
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
      boolean isLast = i == endings.size() - 1;
      if (!isLast) {
        RepeatReader.checkNoTempoAtEnd(
            endings.get(i), "a \\tempo at the end of an ending is only for the last one");
        RepeatReader.checkNoTime(endings.get(i));
      }
      items.add(Item.endingStart(alternative, RepeatReader.ending(i, endings.size(), passes)));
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
   * \tuplet 3/2 4 { c8 d e f g a } -> two such triplets, each as long as the 4
   */
  private List<Item> tuplet(LunaParser.TupletContext ctx) {
    Token tuplet = ctx.TUPLET().getSymbol();
    Token fraction = ctx.FRACTION().getSymbol();
    if (tupletsAround == 2) {
      throw CompileError.at(
          tuplet, "this \\tuplet is inside two others: only one around it is supported");
    }
    String[] parts = fraction.getText().split("/");
    int notes = SymbolReader.factor(parts[0]);
    int normal = SymbolReader.factor(parts[1]);
    if (!TUPLETS.contains(notes) || normal < 1 || normal > MAX_NORMAL) {
      throw CompileError.at(
          fraction,
          "\\tuplet "
              + fraction.getText()
              + " is not supported: use 2 to 10, 12, 14, 15 or 16 notes in the time of 1 to "
              + MAX_NORMAL
              + ", like \\tuplet 3/2 or \\tuplet 5/4");
    }
    tupletsAround++;
    List<Item> plain = items(ctx.event(), ctx.named());
    tupletsAround--;

    checkFitTuplet(plain, fraction, notes, normal);
    long written = Item.ticks(plain);
    // Then it lasts a whole number of 128ths, so what follows it can be written without a tuplet
    if (written == 0 || written * normal % ((long) notes * SymbolReader.TICKS_PER_128TH) != 0) {
      throw CompileError.at(
          tuplet,
          fraction.getText().equals(TRIPLET)
              ? "a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }"
              : "\\tuplet "
                  + fraction.getText()
                  + " must fill "
                  + notes
                  + " equal parts, such as "
                  + notes
                  + " eighths");
    }
    return new TupletReader(ctx, notes, normal, written * normal / notes).inTuplet(plain, 0);
  }

  /** Every note must still last a whole number of ticks in the tuplet, in all voices */
  private static void checkFitTuplet(List<Item> items, Token fraction, int notes, int normal) {
    for (Item item : items) {
      if (item.pickup != null) {
        throw CompileError.at(item.pickup, "a \\partial goes before the \\tuplet");
      }
      for (List<Item> voice : item.otherVoices) {
        checkFitTuplet(voice, fraction, notes, normal);
      }
      if (item.event == null) {
        continue;
      }
      Length length = item.event.length;
      if ((long) length.inTuplets(SymbolReader.TICKS_PER_WHOLE) * normal % notes != 0) {
        throw CompileError.at(
            item.tuplet, "this \\tuplet is not supported inside \\tuplet " + fraction.getText());
      }
      String tremolo = item.event.marks.tremolo;
      int shortest = tremolo == null ? length.ticks() : length.inTuplets(Music.TICKS.get(tremolo));
      if ((long) shortest * normal % notes != 0) {
        throw CompileError.at(
            fraction,
            "a note in this tuplet is too short: use longer ones, or fewer dots, in \\tuplet "
                + fraction.getText());
      }
    }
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
    for (LunaParser.BodyContext body : ctx.body()) {
      voices.add(nextVoice(body, voices));
    }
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
      Token slur = item.marks.slurEnd != null ? item.marks.slurEnd : item.marks.slurStart;
      if (hasSlur && slur != null) {
        throw CompileError.at(slur, name + " has a slur already: leave out this " + slur.getText());
      }
    }
    Grace grace = new Grace(notes, isSlashed, hasSlur);
    return Item.grace(new GraceMark(grace, kind, items.get(0).marks.slurStart), items);
  }

  /** The notes and chords after a \grace, for example, of which there is at least one */
  private List<Item> graceNotes(Token kind, LunaParser.GraceNotesContext ctx) {
    boolean wasInGrace = isInGrace;
    isInGrace = true;
    List<Item> items = new ArrayList<Item>();
    if (ctx.parenthesized() != null) {
      items.add(parenthesized(ctx.parenthesized()));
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
    if (ctx.parenthesized() != null) {
      main = parenthesized(ctx.parenthesized());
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
    Pitch start = ctx.pitch() == null ? RELATIVE_DEFAULT_START : SymbolReader.absolute(ctx.pitch());
    // A \transpose in it is not \relative, and does not go by a \fixed around it either
    return items(ctx.body(), start.steps(), SymbolReader.OCTAVE_WITHOUT_MARKS);
  }

  /** \fixed c' { ... }: only the octave of this pitch counts, so fis' would do the same */
  private List<Item> fixed(LunaParser.FixedContext ctx) {
    return items(ctx.body(), null, SymbolReader.absolute(ctx.pitch()).octave);
  }

  /** \transpose c d { c4 e } -> D3 and F#3 */
  private List<Item> transpose(LunaParser.TransposeContext ctx) {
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
   * @param start what the first note is near to, for \relative, else null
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
    if (ctx.note() != null) {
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

  /** Gives a q, or a length alone after a chord, the parentheses of that chord */
  private void addLastParentheses(Item item) {
    item.event.marks.isInParentheses = lastChordMarks.isInParentheses;
    item.event.marks.notesInParentheses.addAll(lastChordMarks.notesInParentheses);
  }

  /** fis'4. -> F#4, a dotted quarter */
  private Item note(LunaParser.NoteContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    pitches.add(pitch(ctx.pitch()));
    Length length = length(ctx.length(), ctx.pitch(), ctx.pitch().getText());
    if (!ctx.mark().isEmpty() && ctx.mark(0).PLACED_REST() != null) {
      return placedRest(ctx, pitches.get(0), length);
    }
    Item item = note(pitches, length, ctx.mark());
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
    for (LunaParser.ChordNoteContext note : ctx.chordNote()) {
      LunaParser.PitchContext one = note.pitch();
      Pitch pitch = pitch(one);
      if (LineCheck.isIn(pitches, pitch)) {
        throw CompileError.at(one, pitch + " is already in this chord");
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
      if (note.PARENTHESIZE() != null) {
        inParentheses.add(pitches.size());
      }
      addShown(shown, pitches.size(), note.shown());
      pitches.add(pitch);
      written.add(note.getText());
      if (first == null) {
        first = previous;
      }
    }
    previous = first;
    lastChord = pitches;
    refuseNoteMarks(ctx.mark());
    Length length = length(ctx.length(), ctx, "<" + String.join(" ", written) + ">");
    Item item = note(pitches, length, ctx.mark());
    item.isChord = true;
    lastChordMarks = item.event.marks;
    item.event.marks.notesInParentheses.addAll(inParentheses);
    item.event.marks.harmonics.addAll(harmonics);
    item.event.marks.noteFingers.addAll(fingers);
    item.event.marks.noteStrings.addAll(strings);
    item.event.marks.notePlucks.addAll(plucks);
    item.event.marks.shownAccidentals.addAll(shown);
    item.event.marks.sides.addAll(sides);
    return item;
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
    Length length = length(ctx.length(), ctx, ctx.getText());
    if (lastNotes.size() > 1) {
      refuseNoteMarks(ctx.mark());
    }
    boolean isChord = lastNotes.size() > 1;
    Item item = note(new ArrayList<Pitch>(lastNotes), length, ctx.mark());
    if (isChord) {
      addLastParentheses(item);
    }
    item.repeat = ctx.start;
    return item;
  }

  /** <c e g>4-. q8 -> the same three notes as an eighth, without the dot */
  private Item sameChord(LunaParser.SameChordContext ctx) {
    if (lastChord == null) {
      throw CompileError.at(
          ctx, "a q repeats the last chord, as in <c e g>4 q, but there is none before it");
    }
    Length length = length(ctx.length(), ctx, ctx.SAME_CHORD().getText());
    refuseNoteMarks(ctx.mark());
    Item item = note(new ArrayList<Pitch>(lastChord), length, ctx.mark());
    addLastParentheses(item);
    item.isChord = true;
    item.repeat = ctx.start;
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
    if (mark.text() != null || mark.tremolo() != null) {
      return true;
    }
    Token sign = mark.sided() == null ? mark.start : mark.sided().stop;
    switch (sign.getType()) {
      case LunaLexer.SLUR_START:
      case LunaLexer.SLUR_END:
      case LunaLexer.TIE:
      case LunaLexer.GLISSANDO:
      case LunaLexer.PHRASE_START:
      case LunaLexer.PHRASE_END:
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
    Length length = length(ctx.length(), ctx, ctx.REST().getText());
    MarkTokenGroup tokens = MarkReader.marksAfterRest(ctx.mark());
    return Item.event(new Rest(length, null, MarkReader.marks(tokens)), tokens);
  }

  /** s1*4\p -> four silent whole notes without a rest, the first of which has the \p */
  private List<Item> skips(LunaParser.SkipRestContext ctx) {
    Length length = length(ctx.length(), ctx, ctx.SKIP_REST().getText());
    if (ctx.factor != null) {
      isMultiplied = true;
    }
    return skips(length, ctx.factor, MarkReader.marksAfterRest(ctx.mark()));
  }

  /**
   * As many as the factor says; 1*3/4 is a half and a quarter
   *
   * @param factor null for only one
   */
  private static List<Item> skips(Length length, Token factor, MarkTokenGroup tokens) {
    List<Length> lengths = new ArrayList<Length>();
    if (factor == null) {
      lengths.add(length);
    } else if (factor.getType() == LunaLexer.NUMBER) {
      int times = SymbolReader.multiplied(1, factor);
      for (int i = 0; i < times; i++) {
        lengths.add(length);
      }
    } else {
      lengths = SymbolReader.lengths(SymbolReader.multiplied(length.ticks(), factor), factor);
    }
    List<Item> skips = new ArrayList<Item>();
    for (Length each : lengths) {
      // Only the first one has the marks
      MarkTokenGroup marks = skips.isEmpty() ? tokens : new MarkTokenGroup();
      skips.add(Item.event(new Skip(each, MarkReader.marks(marks)), marks));
    }
    return skips;
  }

  /** R1*4 -> a rest as long as four whole ones; BarCheck finds its bars */
  private Item barRest(LunaParser.BarRestContext ctx) {
    Token rest = ctx.BAR_REST().getSymbol();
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
   * moved by the \transpose around it
   */
  Pitch pitch(LunaParser.PitchContext ctx) {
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

  /** The pitch written there, moved by every \transpose around it */
  private Pitch transposed(Pitch written, Token name) {
    int sharps = written.sharpsAfter(transposed);
    if (Math.abs(sharps) > MAX_SHARPS) {
      throw CompileError.at(
          name,
          "\\transpose gives this "
              + name.getText()
              + " "
              + Math.abs(sharps)
              + (sharps > 0 ? " sharps" : " flats")
              + ", but a note has at most "
              + MAX_SHARPS
              + ": transpose to the same pitch by another name, such as des for cis");
    }
    return written.movedBy(transposed);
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
    }
    return new Length(duration, dots);
  }

  /** \tempo "Allegro" 4. = 60 -> the words, and 60 dotted quarters a minute */
  Item tempo(LunaParser.TempoContext ctx) {
    lastTempoWords = ctx.speed() == null ? ctx.words : null;
    String words = ctx.words == null ? null : SymbolReader.words(ctx.words);
    Tempo tempo =
        ctx.speed() == null ? new Tempo(words, null, 0, 0) : SymbolReader.tempo(words, ctx.speed());
    return Item.tempo(new TempoMark(tempo, ctx.start));
  }

  /** \key d \major inside \transpose c d -> E major */
  private KeyMark transposedKey(LunaParser.KeySignatureContext ctx) {
    Key key = SymbolReader.key(ctx);
    Pitch tonic = new Pitch(key.letter, key.accidental, 0);
    Pitch moved = transposed(tonic, ctx.NOTE_NAME().getSymbol());
    return new KeyMark(new Key(moved.letter, moved.accidental, key.mode), ctx);
  }
}
