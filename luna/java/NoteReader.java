package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;
import luna.Marking.MarkGroup;
import luna.Marking.NoteFinger;
import luna.Marking.NotePluck;
import luna.Marking.NoteString;
import luna.Marking.ShownAccidental;
import luna.Marking.SignSide;
import luna.Music.BarRest;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.Rest;
import luna.Music.Skip;
import luna.Timing.Length;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.tree.TerminalNode;

/**
 * Reads notes, chords, rests and skips for ItemReader, with their marks; PitchReader reads their
 * pitches and lengths
 */
final class NoteReader {

  private final ItemReader reader;

  NoteReader(ItemReader reader) {
    this.reader = reader;
  }

  /** Gives a q, or a length alone after a chord, the parentheses and heads of that chord */
  private static void addLastHeads(Item item, MarkGroup last) {
    item.event.get().marks.isInParentheses = last.isInParentheses;
    item.event.get().marks.notesInParentheses.addAll(last.notesInParentheses);
    item.event.get().marks.crosses.addAll(last.crosses);
    item.event.get().marks.hiddenHeads.addAll(last.hiddenHeads);
    item.event.get().marks.headColors.putAll(last.headColors);
  }

  /** fis'4. -> F#4, a dotted quarter */
  Item note(LunaParser.NoteContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    pitches.add(reader.pitchReader.pitch(ctx.pitch(), Optional.ofNullable(ctx.octaveEquals())));
    if (DrumReader.areDrums(pitches)) {
      DrumReader.checkShown(ctx.shown());
    }
    Length length = reader.pitchReader.length(ctx.noteLength(), ctx.pitch(), ctx.pitch().getText());
    if (!ctx.mark().isEmpty() && Tree.has(ctx.mark(0).PLACED_REST())) {
      if (DrumReader.areDrums(pitches)) {
        DrumReader.checkMarks(pitches, ctx.mark());
      }
      return placedRest(ctx, pitches.get(0), length);
    }
    Item item = note(pitches, length, reader.emptyChord.with(ctx.mark()));
    item.marks.start = Optional.of(ctx.start);
    addShown(item.event.get().marks.shownAccidentals, 0, ctx.shown());
    return item;
  }

  Item note(List<Pitch> pitches, Length length, List<LunaParser.MarkContext> ctx) {
    for (LunaParser.MarkContext mark : ctx) {
      if (reader.isInGrace && !isForGraceNotes(mark)) {
        throw noGraceMark(mark.start, mark.getText());
      }
    }
    if (DrumReader.areDrums(pitches)) {
      DrumReader.checkMarks(pitches, ctx);
    }
    reader.lastNotes = Optional.of(pitches);
    MarkTokenGroup tokens = MarkTokenReader.marksAfter(ctx, "note");
    MarkGroup marks = MarkReader.marks(tokens);
    for (LunaParser.MarkContext mark : ctx) {
      if (Tree.has(mark.tremolo())) {
        if (reader.isInGrace && length.ticks() >= Music.TICKS.get("Whole")) {
          throw CompileError.at(
              mark.tremolo(), "a grace note needs a stem for a tremolo, like \\grace d8:32 e4");
        }
        marks.tremolo = Optional.of(MarkReader.tremolo(mark.tremolo(), length));
      }
    }
    return Item.event(new Note(pitches, length, marks), tokens);
  }

  /** a'4\rest\p -> a quarter rest as high as that A, with the same marks as other rests */
  private Item placedRest(LunaParser.NoteContext ctx, Pitch pitch, Length length) {
    if (reader.isInGrace) {
      throw noGraceMark(ctx.mark(0).start, ctx.mark(0).getText());
    }
    if (!ctx.shown().isEmpty()) {
      throw CompileError.at(
          ctx.shown(0), "a rest has no accidental, so leave out this " + ctx.shown(0).getText());
    }
    MarkTokenGroup tokens =
        MarkTokenReader.marksAfterRest(
            reader.emptyChord.with(ctx.mark().subList(1, ctx.mark().size())), true);
    tokens.start = Optional.of(ctx.start);
    return Item.event(new Rest(length, Optional.of(pitch), MarkReader.marks(tokens)), tokens);
  }

  /** The ! or ? after a note, of which there is at most one */
  static void addShown(List<ShownAccidental> shown, int note, List<LunaParser.ShownContext> ctx) {
    if (ctx.size() > 1) {
      throw CompileError.at(ctx.get(1), "a note has at most one ! or ?");
    }
    if (!ctx.isEmpty()) {
      shown.add(new ShownAccidental(note, !Tree.has(ctx.get(0).SHOWN())));
    }
  }

  /**
   * <c e g>4 -> C3, E3 and G3, a quarter; inside \relative each one is near the one before it, and
   * what comes after the chord is near its first one
   */
  Item chord(LunaParser.ChordContext ctx) {
    List<Pitch> pitches = new ArrayList<Pitch>();
    List<String> written = new ArrayList<String>();
    Optional<Integer> first = Optional.empty();
    List<NoteFinger> fingers = new ArrayList<NoteFinger>();
    List<NoteString> strings = new ArrayList<NoteString>();
    List<NotePluck> plucks = new ArrayList<NotePluck>();
    List<SignSide> sides = new ArrayList<SignSide>();
    List<ShownAccidental> shown = new ArrayList<ShownAccidental>();
    List<Integer> harmonics = new ArrayList<Integer>();
    List<Integer> inParentheses = new ArrayList<Integer>();
    List<Integer> crosses = new ArrayList<Integer>();
    List<Integer> hidden = new ArrayList<Integer>();
    Map<Integer, String> colors = new TreeMap<Integer, String>();
    List<Integer> tied = new ArrayList<Integer>();
    List<Token> ties = new ArrayList<Token>();
    for (LunaParser.ChordNoteContext note : ctx.chordNote()) {
      LunaParser.PitchContext one = note.pitch();
      Pitch pitch = reader.pitchReader.pitch(one, Optional.ofNullable(note.octaveEquals()));
      if (SpanCheck.isIn(pitches, pitch)) {
        throw CompileError.at(one, pitch + " is already in this chord");
      }
      if (pitch.drum.isPresent()) {
        DrumReader.checkPlace(one, pitches, pitch, reader.staff);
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
        fingers.add(
            new NoteFinger.Builder()
                .note(pitches.size())
                .finger(MarkReader.finger(finger))
                .build());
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
        if (reader.isInGrace) {
          throw noGraceMark(note.HARMONIC(0).getSymbol(), note.HARMONIC(0).getText());
        }
        harmonics.add(pitches.size());
      }
      SignTweak.refuseInChord(note);
      checkOnlyOne(note.PARENTHESIZE());
      checkOnlyOne(note.CROSS());
      checkOnlyOne(note.HIDE_HEAD());
      checkOnlyOne(note.TWEAK_COLOR());
      if (!note.TWEAK_COLOR().isEmpty()) {
        colors.put(pitches.size(), ColorName.rust(note.TWEAK_COLOR(0).getSymbol()));
      }
      if (!note.PARENTHESIZE().isEmpty()) {
        inParentheses.add(pitches.size());
      }
      if (!note.CROSS().isEmpty()) {
        if (!note.HARMONIC().isEmpty()) {
          Token cross = note.CROSS(0).getSymbol();
          throw CompileError.at(note.HARMONIC(0).getSymbol(), PrefixReader.bothHeads(cross));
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
      if (!note.chordSign().isEmpty() && Tree.has(note.chordSign(0).SLUR_LABEL())) {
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
      written.add(TokenCheck.written(note));
      if (!first.isPresent()) {
        first = reader.previous;
      }
    }
    reader.lastInChord = reader.previous;
    reader.previous = first;
    reader.lastChord = Optional.of(pitches);
    if (DrumReader.areDrums(pitches)) {
      for (LunaParser.ChordNoteContext note : ctx.chordNote()) {
        DrumReader.checkChordNote(note, pitches);
      }
    }
    List<LunaParser.MarkContext> marks = reader.emptyChord.with(ctx.mark());
    refuseNoteMarks(marks);
    Length length =
        reader.pitchReader.length(ctx.noteLength(), ctx, "<" + String.join(" ", written) + ">");
    Item item = note(pitches, length, marks);
    item.isChord = true;
    item.marks.start = Optional.of(ctx.start);
    reader.lastChordMarks = item.event.get().marks;
    reader.lastNotesMarks = reader.lastChordMarks;
    item.event.get().marks.crosses.addAll(crosses);
    item.event.get().marks.hiddenHeads.addAll(hidden);
    item.event.get().marks.headColors.putAll(colors);
    item.event.get().marks.notesInParentheses.addAll(inParentheses);
    item.event.get().marks.harmonics.addAll(harmonics);
    item.event.get().marks.tiedNotes.addAll(tied);
    item.marks.noteTies.addAll(ties);
    addTieSide(item);
    item.event.get().marks.noteFingers.addAll(fingers);
    item.event.get().marks.noteStrings.addAll(strings);
    item.event.get().marks.notePlucks.addAll(plucks);
    item.event.get().marks.shownAccidentals.addAll(shown);
    item.event.get().marks.sides.addAll(sides);
    for (int i = 0; i < ctx.chordNote().size(); i++) {
      MarkReader.addNoteSlurs(item.marks, item.event.get().marks, i, ctx.chordNote(i).slurSign());
      MarkReader.addNoteSigns(item.marks, item.event.get().marks, i, ctx.chordNote(i).noteSign());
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
    Optional<Token> after = openTie(ctx.OPEN_TIE_AFTER());
    if (after.isPresent()) {
      if (item.marks.bend.isPresent()) {
        throw MarkReader.twoLinesAfter(item.marks.bend.get(), after.get());
      }
      item.event.get().marks.openNotesAfter.add(note);
      item.marks.noteOpenTiesAfter.add(after.get());
    }
    Optional<Token> before = openTie(ctx.OPEN_TIE_BEFORE());
    if (before.isPresent()) {
      item.event.get().marks.openNotesBefore.add(note);
      item.marks.noteOpenTiesBefore.add(before.get());
    }
  }

  /** In <c^~ e^~> both ties are over the notes; one side counts for all ties of a chord */
  private static void addTieSide(Item item) {
    List<Token> ties = new ArrayList<Token>(item.marks.noteTies);
    if (item.marks.tie.isPresent()) {
      ties.add(item.marks.tie.get());
    }
    for (Token tie : ties) {
      if (!MarkReader.isAbove(tie).equals(MarkReader.isAbove(ties.get(0)))) {
        throw CompileError.at(
            tie, "the ties of a chord are on one side: write the same ^ or _ before each ~");
      }
    }
    if (!ties.isEmpty() && !item.marks.tie.isPresent()) {
      MarkReader.addSide(item.event.get().marks.sides, "Tie", MarkReader.isAbove(ties.get(0)));
    }
  }

  /** The only one of these; empty without any */
  private Optional<Token> openTie(List<TerminalNode> ties) {
    if (ties.isEmpty()) {
      return Optional.empty();
    }
    Token tie = ties.get(0).getSymbol();
    if (reader.isInGrace) {
      throw noGraceMark(tie, tie.getText());
    }
    if (ties.size() > 1) {
      throw CompileError.at(
          ties.get(1).getSymbol(), "a note in a chord has at most one " + tie.getText());
    }
    return Optional.of(tie);
  }

  private String inRetrograde() {
    return reader.retrogradesAround > 0 ? " in this \\retrograde" : "";
  }

  /** c4-. 8 -> the same note as an eighth, without the dot; after a chord it is the same chord */
  Item sameNote(LunaParser.SameNoteContext ctx) {
    if (reader.lastTempoWords.isPresent()
        && ctx.start.getTokenIndex() == reader.lastTempoWords.get().getTokenIndex() + 1) {
      throw CompileError.at(
          ctx,
          "a length right after the words of a \\tempo is for its speed, as in \\tempo"
              + " \"Allegro\" 4 = 90: write out the note, like c4");
    }
    if (!reader.lastNotes.isPresent()) {
      throw CompileError.at(
          ctx,
          "a length alone repeats the last note or chord, as in c4 8, but there is none before it"
              + inRetrograde());
    }
    Length length = reader.pitchReader.length(ctx.noteLength(), ctx, ctx.getText());
    List<LunaParser.MarkContext> marks = reader.emptyChord.with(ctx.mark());
    if (reader.lastNotes.get().size() > 1) {
      refuseNoteMarks(marks);
    }
    boolean isChord = reader.lastNotes.get().size() > 1;
    Item item = note(new ArrayList<Pitch>(reader.lastNotes.get()), length, marks);
    if (isChord) {
      addLastHeads(item, reader.lastNotesMarks);
    }
    item.repeat = Optional.of(ctx.start);
    item.marks.start = Optional.of(ctx.start);
    return item;
  }

  /** <c e g>4-. q8 -> the same three notes as an eighth, without the dot */
  Item sameChord(LunaParser.SameChordContext ctx) {
    if (!reader.lastChord.isPresent()) {
      throw CompileError.at(
          ctx,
          "a q repeats the last chord, as in <c e g>4 q, but there is none before it"
              + inRetrograde());
    }
    Length length = reader.pitchReader.length(ctx.noteLength(), ctx, ctx.SAME_CHORD().getText());
    List<LunaParser.MarkContext> marks = reader.emptyChord.with(ctx.mark());
    refuseNoteMarks(marks);
    Item item = note(new ArrayList<Pitch>(reader.lastChord.get()), length, marks);
    addLastHeads(item, reader.lastChordMarks);
    item.event.get().marks.namedNotes = reader.lastChordMarks.namedNotes;
    item.event.get().marks.namedBass = reader.lastChordMarks.namedBass;
    reader.lastChordMarks = item.event.get().marks;
    reader.lastNotesMarks = reader.lastChordMarks;
    item.isChord = true;
    item.repeat = Optional.of(ctx.start);
    item.marks.start = Optional.of(ctx.start);
    return item;
  }

  private static void refuseNoteMarks(List<LunaParser.MarkContext> marks) {
    for (LunaParser.MarkContext mark : marks) {
      if (Tree.has(mark.HARMONIC())) {
        throw CompileError.at(
            mark,
            "in a chord a \\harmonic is for one note, so write it after that one, as in <c"
                + " f\\harmonic>4");
      }
      if (Tree.has(mark.PLUCK())) {
        throw CompileError.at(
            mark,
            "in a chord a \\rightHandFinger is for one note, so write it after that one, as in"
                + " <c\\rightHandFinger 1 e>4");
      }
      if (Tree.has(mark.STRING_NUMBER())) {
        throw CompileError.at(
            mark,
            "in a chord a string is for one note, so write it after that one, as in <c\\5"
                + " e\\4>4");
      }
    }
  }

  private boolean isForGraceNotes(LunaParser.MarkContext mark) {
    if (Tree.has(mark.text()) || Tree.has(mark.tremolo()) || Tree.has(mark.slurSign())) {
      return true;
    }
    if (Tree.has(mark.BEAM_START()) && MarkReader.isAbove(mark.start).isPresent()) {
      return false;
    }
    return isForGraceNotes(!Tree.has(mark.sided()) ? mark.start : mark.sided().stop);
  }

  private static boolean isForGraceNotes(Token sign) {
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
      case LunaLexer.TRILL_END:
        return true;
      default:
        return false;
    }
  }

  private CompileError noGraceMark(Token mark, String text) {
    return CompileError.at(
        mark,
        (reader.isInAfterGrace ? "a small note of an \\afterGrace" : "a grace note")
            + " cannot have a "
            + text
            + ", only signs like d16-. or d16\\p, slurs like d16( e) or beams like d16[ e]");
  }

  /** r4 -> a quarter rest; r4\p -> the same, and what follows it is soft */
  Item rest(LunaParser.RestContext ctx) {
    Length length = reader.pitchReader.length(ctx.noteLength(), ctx, ctx.REST().getText());
    MarkTokenGroup tokens =
        MarkTokenReader.marksAfterRest(reader.emptyChord.with(ctx.mark()), true);
    tokens.start = Optional.of(ctx.start);
    return Item.event(new Rest(length, Optional.<Pitch>empty(), MarkReader.marks(tokens)), tokens);
  }

  /** s1*4\p -> four silent whole notes without a rest, the first of which has the \p */
  List<Item> skips(LunaParser.SkipRestContext ctx) {
    Length length = reader.pitchReader.length(ctx.length(), ctx, ctx.SKIP_REST().getText());
    if (Tree.has(ctx.factor)) {
      reader.isMultiplied = true;
      if (ctx.factor.getText().matches("0+")) {
        // It lasts no time, as a <> does
        reader.emptyChord.readSkip(ctx, reader.retrogradesAround > 0);
        return new ArrayList<Item>();
      }
    }
    return skips(length, ctx.factor, skipMarks(ctx.mark()), ctx.start);
  }

  /** Those of an s, after the ones of a <> before it */
  private MarkTokenGroup skipMarks(List<LunaParser.MarkContext> ctx) {
    List<LunaParser.MarkContext> all = reader.emptyChord.with(ctx);
    if (reader.isInGrace && !all.isEmpty()) {
      throw CompileError.at(
          all.get(0), "an s among grace notes cannot have signs: write them at a note");
    }
    MarkTokenGroup marks = MarkTokenReader.marksAfterRest(all, false);
    marks.areTextsItalic = reader.staff.isPresent() && StaffReader.isDynamics(reader.staff.get());
    return marks;
  }

  /**
   * As many as the factor says; 1*3/4 is a half and a quarter, and 4*2/3 a short quarter
   *
   * @param factor the token of a factor such as *4, which the parser leaves out for only one
   */
  static List<Item> skips(Length length, Token factor, MarkTokenGroup tokens, Token start) {
    List<Length> lengths = new ArrayList<Length>();
    if (!Tree.has(factor)) {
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
      marks.start = Optional.of(start);
      skips.add(Item.event(new Skip(each, MarkReader.marks(marks)), marks));
    }
    return skips;
  }

  /**
   * \skip 4 -> a silent quarter; \skip c4 -> the same, but its length and pitch count for what
   * follows as those of any note do, and only a q does not repeat a chord in it
   */
  List<Item> skipLength(LunaParser.SkipLengthContext ctx) {
    MarkTokenGroup waiting = skipMarks(new ArrayList<LunaParser.MarkContext>());
    if (Tree.has(ctx.length())) {
      Length length = SymbolReader.written(ctx.length());
      return skips(length, ctx.factor, waiting, ctx.start);
    }
    List<Item> items = new ArrayList<Item>();
    List<LunaParser.MarkContext> marks;
    if (Tree.has(ctx.skipRest())) {
      marks = ctx.skipRest().mark();
      items.addAll(skips(ctx.skipRest()));
    } else if (Tree.has(ctx.rest())) {
      marks = ctx.rest().mark();
      items.add(rest(ctx.rest()));
    } else if (Tree.has(ctx.note())) {
      marks = ctx.note().mark();
      refuseSigns(ctx.note().shown());
      items.add(note(ctx.note()));
    } else if (Tree.has(ctx.sameChord())) {
      marks = ctx.sameChord().mark();
      items.add(sameChord(ctx.sameChord()));
    } else {
      marks = ctx.chord().mark();
      for (LunaParser.ChordNoteContext note : ctx.chord().chordNote()) {
        if (note.getChildCount() > 1) {
          throw noSkipSign((ParserRuleContext) note);
        }
      }
      Optional<List<Pitch>> chordBefore = reader.lastChord;
      MarkGroup marksBefore = reader.lastChordMarks;
      items.add(chord(ctx.chord()));
      reader.lastChord = chordBefore;
      reader.lastChordMarks = marksBefore;
    }
    refuseSigns(marks);
    List<Item> skips = new ArrayList<Item>();
    for (Item item : items) {
      MarkTokenGroup tokens = skips.isEmpty() ? waiting : new MarkTokenGroup();
      tokens.start = Optional.of(ctx.start);
      Skip skip = new Skip(item.event.get().length, MarkReader.marks(tokens));
      skips.add(Item.event(skip, tokens));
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
  Item barRest(LunaParser.BarRestContext ctx) {
    Token rest = ctx.BAR_REST().getSymbol();
    if (reader.scaling.isPresent()) {
      throw CompileError.at(
          rest,
          "a "
              + reader.scaling.get().getText()
              + " cannot have an R, which rests for whole bars: use r");
    }
    if (reader.tupletsAround > 0) {
      throw CompileError.at(rest, "a tuplet cannot have an R, which rests for whole bars: use r");
    }
    int ticks = reader.pitchReader.length(ctx.length(), ctx, rest.getText()).ticks();
    if (Tree.has(ctx.factor)) {
      ticks = SymbolReader.multiplied(ticks, ctx.factor);
      if (ticks < 0) {
        throw CompileError.at(ctx.factor, "an R rests for whole bars, and no bar is this long");
      }
      reader.isMultiplied = true;
    }
    MarkTokenGroup tokens =
        MarkTokenReader.marksAfterRest(reader.emptyChord.with(ctx.mark()), false);
    tokens.barRest = Optional.of(rest);
    return Item.event(new BarRest(ticks, reader.isCompressed, MarkReader.marks(tokens)), tokens);
  }
}
