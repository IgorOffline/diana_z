package luna;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.Token;
import org.antlr.v4.runtime.misc.Interval;

/** How Luna explains the characters and words it cannot use: inside music, and between blocks */
public final class LunaError implements CompileError.LexerErrorWording {

  /** What comes after the name of a clef that there is not */
  static final String UNKNOWN_CLEF =
      " is not supported: use treble, french, soprano, mezzosoprano, alto, tenor, baritone,"
          + " varbaritone, bass, subbass, percussion, varpercussion, \"GG\" or tenorG, or one of"
          + " them with _8, ^8, _15 or ^15 between quotes, like \\clef \"treble_8\", or with _(8)"
          + " or _[8]";

  private static final String SET_EXAMPLE =
      "write its name in quotes, as in \\set Staff.midiInstrument = \"violin\"";

  private static final String SET_NAME_EXAMPLE =
      "write the name in quotes or as a \\markup, as in \\set Staff.shortInstrumentName ="
          + " \"Vln.\"";

  static final String ACCIDENTAL_STYLES =
      "write \\accidentalStyle default, modern, modern-cautionary, neo-modern,"
          + " neo-modern-cautionary, teaching, piano, piano-cautionary, forget or dodecaphonic";

  static final String PITCHED_TRILL_EXAMPLE =
      ", as in \\pitchedTrill c4\\startTrillSpan es d\\stopTrillSpan";

  /** Each one is a diana_music Omission too */
  static final List<String> OMITTED_SIGNS =
      Arrays.asList(
          "NoteHead",
          "Rest",
          "Stem",
          "Flag",
          "Beam",
          "Dots",
          "Accidental",
          "TupletNumber",
          "TupletBracket",
          "Slur",
          "PhrasingSlur",
          "Tie",
          "Script",
          "Fingering",
          "TextScript",
          "DynamicText",
          "Hairpin",
          "BreathingSign");

  static final String OMISSIONS =
      "write \\omit or \\hide with NoteHead, Rest, Stem, Flag, Beam, Dots, Accidental,"
          + " TupletNumber, TupletBracket, Slur, PhrasingSlur, Tie, Script, Fingering, TextScript,"
          + " DynamicText, Hairpin, BreathingSign, Staff.Clef, Staff.KeySignature,"
          + " Staff.KeyCancellation, Staff.TimeSignature, Staff.BarLine or Score.BarNumber, or"
          + " \\hide c4 for a note without its head";

  /** What comes after a name in a \drummode that is not the name of a drum */
  static final String DRUM_NAMES =
      " is not the name of a drum: use bda or bd for a bass drum, sn, sna, sne, ss or hc for a"
          + " snare, its rim or a clap, tomfl, tomfh, toml, tomml, tommh or tomh for a tom, hh,"
          + " hhc, hho, hhho, hhp or hhs for a hi-hat, cymc, cymca, cymcb, cymr, cymra, cymrb,"
          + " cymch, cyms or rb for a cymbal, cb for a cowbell, vibs for a vibraslap, or on a staff"
          + " for them the names of other drums, such as timh, cgh, boh or tamb";

  /** What comes after something that music cannot have */
  static final String NOT_IN_MUSIC =
      " is not allowed in music: write notes like d4 fis8. bes'2~, accidentals to show in any case"
          + " like cis!4 or cis?4, slurs like d4( e) or d4\\( e\\), overlapping ones like d4\\=1("
          + " e\\=2( f\\=1) g\\=2), open ties like d4\\laissezVibrer or d4\\repeatTie, beams like"
          + " d8[ e], slides like d4\\glissando e, dynamics like d4\\p, d4\\sfz, d4\\< e\\! or"
          + " d4\\cresc e\\!, articulations like d4-. or d4->, fermatas like d4\\fermata or"
          + " d4\\longfermata, bow strokes like d4\\downbow or d4\\upbow, ornaments like d4\\trill,"
          + " d4\\startTrillSpan e\\stopTrillSpan or \\pitchedTrill d4\\startTrillSpan es"
          + " c\\stopTrillSpan, tremolos like d4:16, pedals like d4\\sustainOn e\\sustainOff or"
          + " d4\\unaCorda e\\treCorde, fingers like d4-1 or <c-1 e-3>4, strings like d4\\4 or"
          + " <c\\5 e\\4>4, words like d4^\"pizz.\", d4_\"dolce\" or d4^\\markup \\italic"
          + " \"dolce\", or with a line like d4\\tweak bound-details.left.text \"rit.\""
          + " \\startTextSpan e\\stopTextSpan, chords like <c e g>4, <c e g>4\\arpeggio or <c~ e>4"
          + " <c f>, or with signs for one note like <c-. e>4, q for the last chord again, 8 for"
          + " the last note or chord again, d4*2/3 for a shorter one, \\xNote d4 for an x as its"
          + " head, \\hide d4 for an empty place there, rests like r4, R1 or a'4\\rest, s4 or"
          + " \\skip 4 for silence without a rest, bar checks |, barlines like \\bar \"||\","
          + " \\breathe, \\caesura, \\break, \\pageBreak, \\tempo \"Allegro\" 4 = 90, \\mark"
          + " \\default, \\segnoMark \\default, \\codaMark \\default, \\textMark \"Trio\","
          + " \\textEndMark \"Fine\", \\jump \"D.S.\", \\key d \\major, \\clef bass, \\ottava 1,"
          + " directions like \\stemUp, \\slurDown or \\tieNeutral, \\slurDashed, \\tieDotted,"
          + " \\crescTextCresc, \\autoBeamOff, \\arpeggioArrowDown, \\xNotesOn, \\harmonicsOff,"
          + " \\improvisationOn, \\hideNotes, \\tiny, \\normalsize, \\omit Stem, \\override"
          + " NoteHead.color = \"red\", \\tweak color \"red\" c4, \\time 3/4, \\time"
          + " 2,2,3 7/8, \\partial 4, \\numericTimeSignature, \\accidentalStyle modern, \\set"
          + " Staff.midiInstrument = \"violin\", \\set Staff.shortInstrumentName = \"Vln.\", \\set"
          + " Timing.beatStructure = 3,2,2, \\set subdivideBeams = ##t, \\transposition bes,"
          + " \\cadenzaOn, \\repeat unfold 2 { }, \\repeat volta 2 { } \\alternative { { } { } },"
          + " \\repeat percent 2 { }, \\repeat tremolo 4 { c16 e }, \\repeat segno 2 { c d \\volta"
          + " 2 \\fine \\volta 1 { e } }, \\unfoldRepeats { }, \\chordmode { c4 g:7 }, \\fine,"
          + " \\section, \\sectionLabel \"Trio\", \\tuplet 3/2 { }, \\scaleDurations 2/3 { },"
          + " \\grace d8 c4, \\afterGrace c2 { d16 e }, \\after 4 \\f c2, << { c'4 } \\\\ { e4 }"
          + " >>, \\relative { }, \\fixed c' { }, \\transpose c d { }, \\inversion c' c' { },"
          + " \\modalTranspose c d { c d e f g a b } { }, \\retrograde { }, \\tag \"part\" c4,"
          + " \\keepWithTag \"part\" { }, \\octaveCheck c', \\change Staff = \"left\", \\drummode {"
          + " bd4 sn hh } for drums on a \\new DrumStaff, or \\melody for what is in music melody {"
          + " }, and close with }";

  /** Whether there is a token, and it is of this type */
  private static boolean is(Optional<Token> token, int type) {
    return token.isPresent() && token.get().getType() == type;
  }

  /**
   * Stops at the first word that Luna does not know, or at a comment that never ends, before the
   * parser stumbles over what follows
   */
  static void refuseUnusable(CommonTokenStream tokens) {
    tokens.fill();
    StoredShape.check(tokens.getTokens());
    TabOption.check(tokens.getTokens());
    FigureError.checkBraces(tokens.getTokens());
    // A ^, _ or - that has nothing after it yet
    Optional<Token> side = Optional.empty();
    Optional<Token> lastMarkup = Optional.empty();
    Optional<Token> before = Optional.empty();
    Optional<Token> beforeThat = Optional.empty();
    // The last name in a \header or \with
    String field = "";
    boolean isAfterStaffEquals = false;
    boolean isAfterVoiceEquals = false;
    NameIndex names = new NameIndex(tokens.getTokens());
    boolean isAfterTonic = false;
    // How many braces and << are open, and how many were where the last staff started
    int depth = 0;
    int staffDepth = -1;
    // The same for the \drummode or \drums that is open; -1 outside of them
    int drumDepth = -1;
    // The same for the lyrics that are open
    int lyricsDepth = -1;
    boolean isAfterVerseNumber = false;
    // After the 72 of 4 = 72 - 80, and after its -
    boolean isAfterSpeed = false;
    boolean isAfterRangeDash = false;
    boolean isAfterParenthesize = false;
    boolean isAfterPitchedTrill = false;
    boolean isAfterCross = false;
    boolean isAfterInstrumentEquals = false;
    boolean isAfterNameEquals = false;
    boolean isAfterHide = false;
    for (Token token : tokens.getTokens()) {
      TokenCheck.checkBeamChange(beforeThat, before, token);
      boolean isScale = (is(before, LunaLexer.SCALED) || is(before, LunaLexer.FEATHERED));
      boolean isFactor =
          token.getType() == LunaLexer.NUMBER || token.getType() == LunaLexer.FRACTION;
      if (isScale && !isFactor) {
        throw CompileError.at(
            token,
            "a "
                + before.get().getText()
                + " needs a number or a fraction before its notes, as in "
                + (before.get().getType() == LunaLexer.SCALED
                    ? "\\scaleDurations 2/3 { c4 d }"
                    : "\\featherDurations 2/1 { c16[ d e f] }"));
      }
      if (isAfterVerseNumber && token.getType() != LunaLexer.STRING) {
        throw CompileError.at(
            token, "the number of a verse is between quotes, as in \\set stanza = \"1.\"");
      }
      if (isAfterParenthesize && !TokenCheck.canBeInParentheses(token)) {
        throw CompileError.at(
            token,
            "a \\parenthesize goes in front of a note, chord or rest, as in \\parenthesize c4, or"
                + " of one note in a chord, as in <c \\parenthesize e>4");
      }
      isAfterParenthesize = token.getType() == LunaLexer.PARENTHESIZE;
      if (isAfterHide && !TokenCheck.canBeHidden(token)) {
        if (before.get().getType() == LunaLexer.TWEAK_COLOR) {
          throw CompileError.at(token, SignColor.NOT_BEFORE_NOTE);
        }
        throw CompileError.at(
            token,
            "a \\hide goes in front of one note, chord or rest, as in \\hide c4, or of one note in"
                + " a chord, as in <c \\hide e>4; \\hideNotes hides all from there on, and \\omit"
                + " Stem only the stems");
      }
      isAfterHide = TokenCheck.isHeadLook(token);
      TokenCheck.checkOmission(token);
      SignColor.check(token);
      boolean isRest = token.getType() == LunaLexer.REST;
      if (isAfterCross && (isRest || token.getType() == LunaLexer.SKIP_REST)) {
        throw CompileError.at(
            token,
            "this "
                + before.get().getText()
                + " goes in front of a note, a chord or { }, not a rest");
      }
      isAfterCross = token.getType() == LunaLexer.CROSS;
      if (token.getType() == LunaLexer.MULTIPLY && !TokenCheck.isLengthEnd(before)) {
        throw CompileError.at(
            token, "a * is only right after a length, and only once, as in c4*2/3");
      }
      boolean isCross = token.getType() == LunaLexer.CROSS;
      boolean canHaveTrill = TokenCheck.canBeInParentheses(token) && !isRest && !isCross;
      if (isAfterPitchedTrill && !isAfterParenthesize && !canHaveTrill) {
        throw CompileError.at(
            token, "a \\pitchedTrill goes in front of a note or chord" + PITCHED_TRILL_EXAMPLE);
      }
      isAfterPitchedTrill = token.getType() == LunaLexer.PITCHED_TRILL;
      // In e->>4 the two > would be the end of a << >>, and not an accent and the end of a chord
      if (is(before, LunaLexer.ACCENT)
          && !before.get().getText().startsWith("\\")
          && before.get().getStopIndex() + 1 == token.getStartIndex()
          && token.getText().startsWith(">")) {
        throw CompileError.at(
            token,
            "a > right after the accent "
                + before.get().getText()
                + " needs a space in front of it, as in <c e"
                + before.get().getText()
                + " >4");
      }
      isAfterVerseNumber = token.getType() == LunaLexer.VERSE_NUMBER;
      if (token.getText().equals("\\bendAfter")) {
        throw CompileError.at(
            token,
            "a \\bendAfter needs how far it goes, in steps of the staff: c4\\bendAfter -4 falls and"
                + " c4\\bendAfter 4 rises");
      }
      if (token.getText().equals("\\rightHandFinger")) {
        throw CompileError.at(
            token,
            "a \\rightHandFinger needs its number, 1 to 5 for p, i, m, a and x, like"
                + " c4\\rightHandFinger 1");
      }
      boolean isInstrument = is(before, LunaLexer.SET_INSTRUMENT);
      if (isAfterInstrumentEquals && token.getType() != LunaLexer.STRING
          || isInstrument && token.getType() != LunaLexer.EQUALS) {
        throw CompileError.at(token, SET_EXAMPLE);
      }
      isAfterInstrumentEquals = isInstrument;
      boolean isName = is(before, LunaLexer.SET_NAME);
      boolean isWords = token.getType() == LunaLexer.STRING || token.getType() == LunaLexer.MARKUP;
      if (isAfterNameEquals && !isWords || isName && token.getType() != LunaLexer.EQUALS) {
        throw CompileError.at(token, SET_NAME_EXAMPLE);
      }
      isAfterNameEquals = isName;
      boolean isPitch =
          token.getType() == LunaLexer.NOTE_NAME || token.getType() == LunaLexer.DRUM_NAME;
      if (is(before, LunaLexer.TRANSPOSITION) && !isPitch) {
        throw CompileError.at(
            token,
            "a \\transposition needs the note that a written c' sounds like, as in \\transposition"
                + " bes for a clarinet in B flat");
      }
      TokenCheck.checkTag(before, token);
      if (token.getType() != LunaLexer.LYRICS_OTHER && token.getText().equals("\\set")) {
        throw CompileError.at(
            token,
            "a \\set is only for the instrument of a staff here, for a name or for beams: write"
                + " \\set Staff.midiInstrument = \"violin\","
                + " \\set Staff.shortInstrumentName = \"Vln.\","
                + " \\set Timing.beatStructure = 3,2,2 or \\set subdivideBeams = ##t");
      }
      if (token.getText().equals("\\accidentalStyle")) {
        throw CompileError.at(token, "a \\accidentalStyle needs its name: " + ACCIDENTAL_STYLES);
      }
      if (token.getText().equals("\\addlyrics")) {
        throw CompileError.at(
            token, "\\addlyrics has its syllables in braces, as in \\addlyrics { Hel -- lo }");
      }
      if (token.getText().equals("\\lyricsto")) {
        throw CompileError.at(
            token,
            "\\lyricsto has the name of a voice in quotes, and then syllables in braces, as in"
                + " \\new Lyrics \\lyricsto \"alto\" { Hel -- lo }");
      }
      if (token.getText().equals("\\lyricmode")) {
        throw CompileError.at(
            token,
            "\\lyricmode has its syllables in braces, each with a length, as in \\new Lyrics"
                + " \\lyricmode { la4 lo2 }");
      }
      boolean isAfterContext = is(before, LunaLexer.CONTEXT);
      if (isAfterContext && token.getType() != LunaLexer.LYRICS) {
        throw CompileError.at(
            token,
            "a \\context is only for the lyrics of a \\new Lyrics before it, as in \\context Lyrics"
                + " = \"top\" \\lyricsto \"alto\" { la }");
      }
      if (token.getText().equals("\\chordmode") || token.getText().equals("\\chords")) {
        throw CompileError.at(
            token,
            token.getText()
                + " has its chords in braces, as in "
                + token.getText()
                + " { c1 g:7 }");
      }
      FigureError.check(token, before);
      if (token.getText().equals("\\drummode") || token.getText().equals("\\drums")) {
        throw CompileError.at(
            token,
            token.getText() + " has its drums in braces, as in " + token.getText() + " { bd4 sn }");
      }
      if (token.getType() == LunaLexer.ADD_LYRICS && depth != staffDepth) {
        throw CompileError.at(
            token,
            "\\addlyrics comes right after the } of a staff, as in \\new Staff { c'4 d' }"
                + " \\addlyrics { Hel -- lo }");
      }
      boolean isStaff = TokenCheck.isStaff(token);
      if (token.getType() == LunaLexer.DRUMS || isStaff && is(before, LunaLexer.NEW)) {
        staffDepth = depth;
      }
      if (token.getType() == LunaLexer.DRUM_MODE || token.getType() == LunaLexer.DRUMS) {
        drumDepth = depth;
      }
      int type = token.getType();
      if (type == LunaLexer.ADD_LYRICS
          || type == LunaLexer.LYRICS_TO
          || type == LunaLexer.LYRIC_MODE) {
        lyricsDepth = depth;
      }
      depth += TokenCheck.depthChange(token);
      if (depth == lyricsDepth) {
        lyricsDepth = -1;
      }
      if (depth == drumDepth) {
        drumDepth = -1;
      }
      if (token.getType() == LunaLexer.LANGUAGE) {
        if (drumDepth >= 0) {
          throw CompileError.at(
              token,
              "a \\language cannot be inside drums, which have no note names: write it before"
                  + " the \\drummode");
        }
        NoteName.use(token);
      }
      boolean isAfterClef = is(before, LunaLexer.CLEF);
      if (isAfterClef && !TokenCheck.canBeClef(token)) {
        throw CompileError.at(token, "clef '" + token.getText() + "'" + UNKNOWN_CLEF);
      }
      if (isAfterTonic && token.getType() != LunaLexer.SCALE) {
        throw CompileError.at(
            token,
            "a \\key needs its mode after the "
                + before.get().getText()
                + ": \\major, \\minor, \\ionian, \\dorian, \\phrygian, \\lydian, \\mixolydian,"
                + " \\aeolian or \\locrian, not '"
                + token.getText()
                + "'");
      }
      boolean isAfterKey = is(before, LunaLexer.KEY);
      isAfterTonic = isAfterKey && token.getType() == LunaLexer.NOTE_NAME;
      if (token.getType() == LunaLexer.MARKUP) {
        lastMarkup = Optional.of(token);
      }
      if (token.getType() == LunaLexer.NO_MARKUP) {
        throw CompileError.at(
            lastMarkup.get(),
            "a \\markup needs words after it, as in c4^\\markup \\italic \"dolce\"");
      }
      names.check(token);
      boolean isMarkup = token.getType() == LunaLexer.MARKUP;
      boolean isAfterMark =
          is(before, LunaLexer.MARK)
              || is(before, LunaLexer.TEMPO)
              || is(before, LunaLexer.START_WORDS)
              || is(before, LunaLexer.SECTION_LABEL)
              || is(before, LunaLexer.END_WORDS);
      // The name of an instrument, or a field that says itself what it needs
      boolean isAfterEquals = is(before, LunaLexer.EQUALS);
      if (isMarkup && !side.isPresent() && !isAfterMark && !isAfterEquals && lyricsDepth < 0) {
        throw CompileError.at(
            token,
            "a \\markup is only for the words of a \\mark, \\textMark or \\tempo, and for those"
                + " over or under a note, right after a ^ or _, as in c4^\\markup \\italic"
                + " \"dolce\"");
      }
      if (side.isPresent() && !TokenCheck.canHaveSide(token)) {
        String sign = side.get().getText();
        throw CompileError.at(
            side.get(),
            "a "
                + sign
                + " must be right in front of words or a sign, like c4"
                + sign
                + "\"dolce\", c4"
                + sign
                + "., c4"
                + sign
                + "1, c4"
                + sign
                + "\\fermata or c4"
                + sign
                + "(");
      }
      TokenCheck.checkShown(before, token);
      boolean isEquals = token.getType() == LunaLexer.EQUALS;
      boolean isStaffName = isAfterStaffEquals;
      boolean isVoiceName = isAfterVoiceEquals;
      isAfterVoiceEquals =
          isEquals
              && (is(before, LunaLexer.VOICE)
                  || is(before, LunaLexer.DRUM_VOICE)
                  || is(before, LunaLexer.TAB_VOICE));
      isAfterStaffEquals = isEquals && before.isPresent() && TokenCheck.isStaff(before.get());
      boolean isAfterNew = is(before, LunaLexer.NEW);
      boolean isAfterChordNames = is(before, LunaLexer.CHORD_NAMES);
      if (isAfterRangeDash && token.getType() != LunaLexer.NUMBER) {
        throw CompileError.at(
            token, "a range of tempos goes from one number to another, as in \\tempo 4 = 72 - 80");
      }
      isAfterRangeDash = isAfterSpeed && token.getText().equals("-");
      isAfterSpeed = token.getType() == LunaLexer.NUMBER && is(before, LunaLexer.EQUALS);
      beforeThat = before;
      before = Optional.of(token);
      boolean isSide =
          !isAfterRangeDash
              && (token.getType() == LunaLexer.OVER || token.getType() == LunaLexer.UNDER);
      side = isSide ? Optional.of(token) : Optional.<Token>empty();
      if (token.getType() == LunaLexer.WORD && isAfterNew) {
        throw CompileError.at(
            token,
            "\\new "
                + token.getText()
                + " is not supported: use \\new Staff { }, \\new DrumStaff \\drummode { } for"
                + " drums, \\new RhythmicStaff { } where only the rhythm counts, \\new TabStaff { }"
                + " for the frets of a guitar, \\new PianoStaff"
                + " << >> with the staves of a piano, \\new ChoirStaff << >> or \\new StaffGroup <<"
                + " >> with those of singers or other players, \\new ChordNames \\chordmode { }"
                + " over a staff, \\new FretBoards { } for where the fingers of its chords go,"
                + " \\new FiguredBass \\figuremode { } under one, or \\new Dynamics { } between"
                + " two staves");
      }
      if (isVoiceName && token.getType() != LunaLexer.STRING) {
        throw CompileError.at(
            token, "the name of a voice is between quotes, as in \\new Voice = \"alto\"");
      }
      if (isStaffName && token.getType() != LunaLexer.STRING) {
        throw CompileError.at(
            token, "the name of a staff is between quotes, as in \\change Staff = \"left\"");
      }
      if (token.getType() == LunaLexer.FIELD && isAfterEquals && StaffOption.isName(field)) {
        throw CompileError.at(
            token,
            field + " needs a # after its =, as in #timbales-style or #2, not " + token.getText());
      }
      if (token.getType() == LunaLexer.FIELD) {
        field = token.getText();
      }
      if (token.getType() == LunaLexer.FIELD && isAfterEquals) {
        throw CompileError.at(
            token, "words are between quotes, like \"Little Waltz\" or \"Violin\"");
      }
      if (token.getText().equals("\\header")) {
        throw CompileError.at(
            token,
            "a \\header comes before the << of its score, as in score waltz"
                + " \\header { title = \"Little Waltz\" } << >>");
      }
      if (token.getType() == LunaLexer.WORD
          && drumDepth >= 0
          && !token.getText().startsWith("\\")) {
        throw CompileError.at(token, token.getText() + DRUM_NAMES);
      }
      if (token.getType() == LunaLexer.WORD) {
        throw CompileError.at(token, "'" + token.getText() + "'" + NOT_IN_MUSIC);
      }
      if (token.getType() == LunaLexer.CHORD_OTHER && token.getText().equals("\\language")) {
        throw CompileError.at(
            token, "a \\language cannot be inside a \\chordmode: write it before the \\chordmode");
      }
      if (token.getType() == LunaLexer.CHORD_OTHER) {
        throw CompileError.at(
            token,
            "'"
                + token.getText()
                + "' is not allowed among named chords: write chords like c1, g4:7, a:m/c,"
                + " fis2:m7.5- or c:9^7, r for no chord, s for nothing, bar checks | and the"
                + " \\germanChords, for example, that the names follow");
      }
      if (is(beforeThat, LunaLexer.FRET_BOARDS)
          && !TokenCheck.startsBody(token)
          && token.getType() != LunaLexer.WITH) {
        throw CompileError.at(
            token,
            "the chords are after a \\new FretBoards, as in \\new FretBoards { <c e g c' e'>1 }");
      }
      if (isAfterChordNames && !TokenCheck.startsBody(token)) {
        throw CompileError.at(
            token,
            "the names of chords are after a \\new ChordNames, as in \\new ChordNames \\chordmode {"
                + " c1 g:7 } or \\new ChordNames { <c e g>1 }");
      }
      if (token.getType() == LunaLexer.LYRICS_OTHER) {
        throw CompileError.at(
            token,
            "lyrics have only syllables such as la or \\markup \\italic la, --, __, _, |, \\skip 1,"
                + " \\repeat unfold 2 { la lo } and \\set stanza = \"1.\": other commands are not"
                + " supported there");
      }
      if (token.getType() == LunaLexer.UNCLOSED_STRING) {
        throw CompileError.at(token, "these words never end: close them with \" on the same line");
      }
      if (token.getType() == LunaLexer.UNCLOSED_COMMENT) {
        throw CompileError.at(token, "this %{ comment never ends: close it with %}");
      }
    }
  }

  /** The names of the blocks in a file, to check each use of one, such as \melody */
  private static class NameIndex {

    /** The line that each music block starts on, by its name */
    private final Map<String, Integer> musicLines = new HashMap<String, Integer>();

    private final Set<String> scores = new HashSet<String>();

    /** The music blocks before the one that the last token was in */
    private final Set<String> finished = new HashSet<String>();

    /** The name of the block that the last token was in; empty before the first one */
    private Optional<String> current = Optional.empty();

    NameIndex(List<Token> tokens) {
      for (int i = 1; i < tokens.size(); i++) {
        Token name = tokens.get(i);
        if (name.getType() != LunaLexer.ID) {
          continue;
        }
        int before = tokens.get(i - 1).getType();
        if (before == LunaLexer.MUSIC) {
          musicLines.put(name.getText(), name.getLine());
        } else if (before == LunaLexer.SCORE) {
          scores.add(name.getText());
        }
      }
    }

    void check(Token token) {
      if (token.getType() == LunaLexer.ID) {
        if (current.isPresent()) {
          finished.add(current.get());
        }
        current = Optional.of(token.getText());
      } else if (token.getType() == LunaLexer.MUSIC_NAME) {
        checkUse(token);
      }
    }

    private void checkUse(Token token) {
      String written = writtenName(token);
      String name = token.getText().substring(1);
      if (!written.equals(name) && musicLines.containsKey(written)) {
        throw CompileError.at(
            token,
            "music '"
                + written
                + "' cannot be used by its name, which must be of letters, with single '_'"
                + " between them, like \\slow_part");
      }
      if (name.equals("header")) {
        return;
      }
      if (scores.contains(name)) {
        throw CompileError.at(
            token, "'" + name + "' is a score: only music can be used by its name");
      }
      if (!musicLines.containsKey(name)) {
        throw CompileError.at(token, "'" + token.getText() + "'" + NOT_IN_MUSIC);
      }
      if (current.isPresent() && name.equals(current.get())) {
        throw CompileError.at(token, "music '" + name + "' cannot be used inside itself");
      }
      if (!finished.contains(name)) {
        throw CompileError.at(
            token,
            "music '"
                + name
                + "' is defined only later, on line "
                + musicLines.get(name)
                + ": it must come before what uses it");
      }
    }

    /** \slow_part2 -> slow_part2, where the token is only the \slow_part */
    private static String writtenName(Token token) {
      CharStream in = token.getInputStream();
      int end = token.getStopIndex() + 1;
      while (end < in.size() && charAt(in, end).matches("[a-z0-9_]")) {
        end++;
      }
      return in.getText(Interval.of(token.getStartIndex() + 1, end - 1));
    }
  }

  /** Explains which character the lexer could not use, pointing at that exact character */
  @Override
  public CompileError explain(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (lexer._mode != Lexer.DEFAULT_MODE) {
      String c = start < in.size() ? show(charAt(in, start)) : "the end of the file";
      return new CompileError.Builder().line(line).col(col).message(c + NOT_IN_MUSIC).build();
    }
    return new CompileError.Builder()
        .line(line)
        .col(col)
        .message(
            "character "
                + show(charAt(in, start))
                + " is not allowed: a .luna file holds music name { ... } and score name << ... >>,"
                + " with names in lowercase a-z, digits 0-9 and '_'")
        .build();
  }
}
