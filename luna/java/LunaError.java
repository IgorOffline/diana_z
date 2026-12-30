package luna;

import static compiler.CompileError.charAt;
import static compiler.CompileError.show;

import compiler.CompileError;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import org.antlr.v4.runtime.CharStream;
import org.antlr.v4.runtime.CommonTokenStream;
import org.antlr.v4.runtime.Lexer;
import org.antlr.v4.runtime.ParserRuleContext;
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
  private static final List<String> OMITTED_SIGNS =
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

  private static final String OMISSIONS =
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
          + " \\improvisationOn, \\hideNotes, \\tiny, \\normalsize, \\omit Stem, \\time 3/4, \\time"
          + " 2,2,3 7/8, \\partial 4, \\numericTimeSignature, \\accidentalStyle modern, \\set"
          + " Staff.midiInstrument = \"violin\", \\set Staff.shortInstrumentName = \"Vln.\", \\set"
          + " Timing.beatStructure = 3,2,2, \\set subdivideBeams = ##t, \\transposition bes,"
          + " \\cadenzaOn, \\repeat unfold 2 { }, \\repeat volta 2 { } \\alternative { { } { } },"
          + " \\repeat percent 2 { }, \\repeat tremolo 4 { c16 e }, \\repeat segno 2 { c d \\volta"
          + " 2 \\fine \\volta 1 { e } }, \\unfoldRepeats { }, \\chordmode { c4 g:7 }, \\fine,"
          + " \\section, \\sectionLabel \"Trio\", \\tuplet 3/2 { }, \\scaleDurations 2/3 { },"
          + " \\grace d8 c4, \\afterGrace c2 { d16 e }, \\after 4 \\f c2, << { c'4 } \\\\ { e4 }"
          + " >>, \\relative { }, \\fixed c' { }, \\transpose c d { }, \\change Staff = \"left\","
          + " \\drummode { bd4 sn hh } for drums on a \\new DrumStaff, or \\melody for what is in"
          + " music melody { }, and close with }";

  /**
   * Stops at the first word that Luna does not know, or at a comment that never ends, before the
   * parser stumbles over what follows
   */
  static void refuseUnusable(CommonTokenStream tokens) {
    tokens.fill();
    // A ^, _ or - that has nothing after it yet
    Token side = null;
    Token lastMarkup = null;
    Token before = null;
    Token beforeThat = null;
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
      checkBeamChange(beforeThat, before, token);
      boolean isScale =
          before != null
              && (before.getType() == LunaLexer.SCALED || before.getType() == LunaLexer.FEATHERED);
      boolean isFactor =
          token.getType() == LunaLexer.NUMBER || token.getType() == LunaLexer.FRACTION;
      if (isScale && !isFactor) {
        throw CompileError.at(
            token,
            "a "
                + before.getText()
                + " needs a number or a fraction before its notes, as in "
                + (before.getType() == LunaLexer.SCALED
                    ? "\\scaleDurations 2/3 { c4 d }"
                    : "\\featherDurations 2/1 { c16[ d e f] }"));
      }
      if (isAfterVerseNumber && token.getType() != LunaLexer.STRING) {
        throw CompileError.at(
            token, "the number of a verse is between quotes, as in \\set stanza = \"1.\"");
      }
      if (isAfterParenthesize && !canBeInParentheses(token)) {
        throw CompileError.at(
            token,
            "a \\parenthesize goes in front of a note, chord or rest, as in \\parenthesize c4, or"
                + " of one note in a chord, as in <c \\parenthesize e>4");
      }
      isAfterParenthesize = token.getType() == LunaLexer.PARENTHESIZE;
      if (isAfterHide && !canBeHidden(token)) {
        throw CompileError.at(
            token,
            "a \\hide goes in front of one note, chord or rest, as in \\hide c4, or of one note in"
                + " a chord, as in <c \\hide e>4; \\hideNotes hides all from there on, and \\omit"
                + " Stem only the stems");
      }
      isAfterHide = token.getType() == LunaLexer.HIDE_HEAD;
      checkOmission(token);
      boolean isRest = token.getType() == LunaLexer.REST;
      if (isAfterCross && (isRest || token.getType() == LunaLexer.SKIP_REST)) {
        throw CompileError.at(
            token,
            "this " + before.getText() + " goes in front of a note, a chord or { }, not a rest");
      }
      isAfterCross = token.getType() == LunaLexer.CROSS;
      if (token.getType() == LunaLexer.MULTIPLY && !isLengthEnd(before)) {
        throw CompileError.at(
            token, "a * is only right after a length, and only once, as in c4*2/3");
      }
      boolean isCross = token.getType() == LunaLexer.CROSS;
      boolean canHaveTrill = canBeInParentheses(token) && !isRest && !isCross;
      if (isAfterPitchedTrill && !isAfterParenthesize && !canHaveTrill) {
        throw CompileError.at(
            token, "a \\pitchedTrill goes in front of a note or chord" + PITCHED_TRILL_EXAMPLE);
      }
      isAfterPitchedTrill = token.getType() == LunaLexer.PITCHED_TRILL;
      // In e->>4 the two > would be the end of a << >>, and not an accent and the end of a chord
      if (before != null
          && before.getType() == LunaLexer.ACCENT
          && !before.getText().startsWith("\\")
          && before.getStopIndex() + 1 == token.getStartIndex()
          && token.getText().startsWith(">")) {
        throw CompileError.at(
            token,
            "a > right after the accent "
                + before.getText()
                + " needs a space in front of it, as in <c e"
                + before.getText()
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
      boolean isInstrument = before != null && before.getType() == LunaLexer.SET_INSTRUMENT;
      if (isAfterInstrumentEquals && token.getType() != LunaLexer.STRING
          || isInstrument && token.getType() != LunaLexer.EQUALS) {
        throw CompileError.at(token, SET_EXAMPLE);
      }
      isAfterInstrumentEquals = isInstrument;
      boolean isName = before != null && before.getType() == LunaLexer.SET_NAME;
      boolean isWords = token.getType() == LunaLexer.STRING || token.getType() == LunaLexer.MARKUP;
      if (isAfterNameEquals && !isWords || isName && token.getType() != LunaLexer.EQUALS) {
        throw CompileError.at(token, SET_NAME_EXAMPLE);
      }
      isAfterNameEquals = isName;
      boolean isPitch =
          token.getType() == LunaLexer.NOTE_NAME || token.getType() == LunaLexer.DRUM_NAME;
      if (before != null && before.getType() == LunaLexer.TRANSPOSITION && !isPitch) {
        throw CompileError.at(
            token,
            "a \\transposition needs the note that a written c' sounds like, as in \\transposition"
                + " bes for a clarinet in B flat");
      }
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
      boolean isAfterContext = before != null && before.getType() == LunaLexer.CONTEXT;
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
      boolean isStaff = isStaff(token);
      if (token.getType() == LunaLexer.DRUMS
          || isStaff && before != null && before.getType() == LunaLexer.NEW) {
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
      depth += depthChange(token);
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
      boolean isAfterClef = before != null && before.getType() == LunaLexer.CLEF;
      if (isAfterClef && !canBeClef(token)) {
        throw CompileError.at(token, "clef '" + token.getText() + "'" + UNKNOWN_CLEF);
      }
      if (isAfterTonic && token.getType() != LunaLexer.SCALE) {
        throw CompileError.at(
            token,
            "a \\key needs its mode after the "
                + before.getText()
                + ": \\major, \\minor, \\ionian, \\dorian, \\phrygian, \\lydian, \\mixolydian,"
                + " \\aeolian or \\locrian, not '"
                + token.getText()
                + "'");
      }
      boolean isAfterKey = before != null && before.getType() == LunaLexer.KEY;
      isAfterTonic = isAfterKey && token.getType() == LunaLexer.NOTE_NAME;
      if (token.getType() == LunaLexer.MARKUP) {
        lastMarkup = token;
      }
      if (token.getType() == LunaLexer.NO_MARKUP) {
        throw CompileError.at(
            lastMarkup, "a \\markup needs words after it, as in c4^\\markup \\italic \"dolce\"");
      }
      names.check(token);
      boolean isMarkup = token.getType() == LunaLexer.MARKUP;
      boolean isAfterMark =
          before != null
              && (before.getType() == LunaLexer.MARK
                  || before.getType() == LunaLexer.TEMPO
                  || before.getType() == LunaLexer.START_WORDS
                  || before.getType() == LunaLexer.SECTION_LABEL
                  || before.getType() == LunaLexer.END_WORDS);
      // The name of an instrument, or a field that says itself what it needs
      boolean isAfterEquals = before != null && before.getType() == LunaLexer.EQUALS;
      if (isMarkup && side == null && !isAfterMark && !isAfterEquals && lyricsDepth < 0) {
        throw CompileError.at(
            token,
            "a \\markup is only for the words of a \\mark, \\textMark or \\tempo, and for those"
                + " over or under a note, right after a ^ or _, as in c4^\\markup \\italic"
                + " \"dolce\"");
      }
      if (side != null && !canHaveSide(token)) {
        String sign = side.getText();
        throw CompileError.at(
            side,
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
      checkShown(before, token);
      boolean isEquals = token.getType() == LunaLexer.EQUALS;
      boolean isStaffName = isAfterStaffEquals;
      boolean isVoiceName = isAfterVoiceEquals;
      isAfterVoiceEquals =
          isEquals
              && before != null
              && (before.getType() == LunaLexer.VOICE || before.getType() == LunaLexer.DRUM_VOICE);
      isAfterStaffEquals = isEquals && before != null && isStaff(before);
      boolean isAfterNew = before != null && before.getType() == LunaLexer.NEW;
      boolean isAfterChordNames = before != null && before.getType() == LunaLexer.CHORD_NAMES;
      if (isAfterRangeDash && token.getType() != LunaLexer.NUMBER) {
        throw CompileError.at(
            token, "a range of tempos goes from one number to another, as in \\tempo 4 = 72 - 80");
      }
      isAfterRangeDash = isAfterSpeed && token.getText().equals("-");
      isAfterSpeed =
          token.getType() == LunaLexer.NUMBER
              && before != null
              && before.getType() == LunaLexer.EQUALS;
      beforeThat = before;
      before = token;
      boolean isSide =
          !isAfterRangeDash
              && (token.getType() == LunaLexer.OVER || token.getType() == LunaLexer.UNDER);
      side = isSide ? token : null;
      if (token.getType() == LunaLexer.WORD && isAfterNew) {
        throw CompileError.at(
            token,
            "\\new "
                + token.getText()
                + " is not supported: use \\new Staff { }, \\new DrumStaff \\drummode { } for"
                + " drums, \\new RhythmicStaff { } where only the rhythm counts, \\new PianoStaff"
                + " << >> with the staves of a piano, \\new ChoirStaff << >> or \\new StaffGroup <<"
                + " >> with those of singers or other players, \\new ChordNames \\chordmode { }"
                + " over a staff, or \\new Dynamics { } between two staves");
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
      if (isAfterChordNames && !startsBody(token)) {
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

  private static boolean isLengthEnd(Token token) {
    if (token == null) {
      return false;
    }
    int type = token.getType();
    return type == LunaLexer.NUMBER
        || type == LunaLexer.BREVE
        || type == LunaLexer.LONGA
        || type == LunaLexer.DOT;
  }

  /** Stops where the = or the value after a \set for beams is not what it can be */
  private static void checkBeamChange(Token beforeThat, Token before, Token token) {
    if (before == null) {
      return;
    }
    boolean isAfterEquals =
        beforeThat != null
            && isBeamChange(beforeThat.getType())
            && before.getType() == LunaLexer.EQUALS;
    if (!isAfterEquals && !isBeamChange(before.getType())) {
      return;
    }
    int set = isAfterEquals ? beforeThat.getType() : before.getType();
    int value = LunaLexer.NUMBER;
    String example = BeamReader.EXAMPLE;
    if (set == LunaLexer.SET_DIVIDED) {
      value = LunaLexer.ON_OR_OFF;
      example = "write ##t or ##f after it, as in \\set subdivideBeams = ##t";
    } else if (set == LunaLexer.SET_ONLY_BY_BEAT) {
      value = LunaLexer.NO_EXCEPTIONS;
      example =
          "only \\set Timing.beamExceptions = #'() is supported, which has all beams go by the"
              + " beat";
    }
    if (token.getType() != (isAfterEquals ? value : LunaLexer.EQUALS)) {
      throw CompileError.at(token, example);
    }
  }

  private static boolean isBeamChange(int type) {
    return type == LunaLexer.SET_BEATS
        || type == LunaLexer.SET_DIVIDED
        || type == LunaLexer.SET_ONLY_BY_BEAT;
  }

  /** Stops at an \omit of a sign that is always drawn, and at a \once without an \omit or a size */
  private static void checkOmission(Token token) {
    String text = token.getText();
    if (text.equals("\\omit")) {
      throw CompileError.at(token, "an \\omit needs the name of a sign: " + OMISSIONS);
    }
    if (text.equals("\\undo")) {
      throw CompileError.at(
          token, "an \\undo is only for an \\omit or a \\hide, as in \\undo \\omit Stem");
    }
    if (text.equals("\\once")) {
      throw CompileError.at(
          token,
          "a \\once is only for a size, an \\omit or a \\hide, as in \\once \\tiny c4 or \\once"
              + " \\omit Stem c4");
    }
    if (token.getType() != LunaLexer.OMIT) {
      return;
    }
    String[] words = text.split("\\s+");
    String sign = words[words.length - 1];
    if (!OMITTED_SIGNS.contains(sign)) {
      String name = words[words.length - 2];
      String ofStaff = StaffLook.ofStaff(sign);
      if (ofStaff != null) {
        throw CompileError.at(token, sign + " is not for one voice: write " + name + " " + ofStaff);
      }
      String ofVoice = sign.replaceFirst("^(Voice|Staff|Score)\\.", "");
      if (OMITTED_SIGNS.contains(ofVoice)) {
        throw CompileError.at(
            token, sign + " is only supported for one voice: write " + name + " " + ofVoice);
      }
      throw CompileError.at(
          token,
          (name.equals("\\hide") ? "a " : "an ")
              + name
              + " "
              + sign
              + " is not supported: "
              + OMISSIONS);
    }
  }

  private static boolean canBeHidden(Token token) {
    int type = token.getType();
    boolean isBefore = type == LunaLexer.PARENTHESIZE || type == LunaLexer.PITCHED_TRILL;
    return isBefore || type != LunaLexer.HIDE_HEAD && canBeInParentheses(token);
  }

  private static boolean canBeInParentheses(Token token) {
    int type = token.getType();
    return type == LunaLexer.NOTE_NAME
        || type == LunaLexer.DRUM_NAME
        || type == LunaLexer.NUMBER
        || type == LunaLexer.BREVE
        || type == LunaLexer.LONGA
        || type == LunaLexer.CROSS
        || type == LunaLexer.HIDE_HEAD
        || type == LunaLexer.CHORD_START
        || type == LunaLexer.SAME_CHORD
        || type == LunaLexer.REST;
  }

  private static boolean isStaff(Token token) {
    return token.getType() == LunaLexer.STAFF
        || token.getType() == LunaLexer.DRUM_STAFF
        || token.getType() == LunaLexer.RHYTHMIC_STAFF
        || token.getType() == LunaLexer.DYNAMICS;
  }

  private static boolean canBeClef(Token token) {
    int type = token.getType();
    return type == LunaLexer.CLEF_NAME
        || type == LunaLexer.STRING
        || type == LunaLexer.UNCLOSED_STRING;
  }

  /** Whether the music of a \new ChordNames can start with it */
  private static boolean startsBody(Token token) {
    switch (token.getType()) {
      case LunaLexer.MUSIC_LBRACE:
      case LunaLexer.CHORD_MODE:
      case LunaLexer.MUSIC_NAME:
      case LunaLexer.RELATIVE:
      case LunaLexer.FIXED:
      case LunaLexer.TRANSPOSE:
        return true;
      default:
        return false;
    }
  }

  /** 1 for what opens braces or <<, -1 for what closes them, and 0 for anything else */
  private static int depthChange(Token token) {
    switch (token.getType()) {
      case LunaLexer.LBRACE:
      case LunaLexer.MUSIC_LBRACE:
      case LunaLexer.SIM_START:
      case LunaLexer.HEADER:
      case LunaLexer.WITH:
      case LunaLexer.MARKUP_LBRACE:
      case LunaLexer.ADD_LYRICS:
      case LunaLexer.LYRICS_TO:
      case LunaLexer.LYRIC_MODE:
      case LunaLexer.CHORD_MODE:
      case LunaLexer.DRUM_MODE:
      case LunaLexer.DRUMS:
      case LunaLexer.CHORDS:
        return 1;
      case LunaLexer.RBRACE:
      case LunaLexer.SIM_END:
        return -1;
      default:
        return token.getText().equals("{") ? 1 : 0;
    }
  }

  /** The names of the blocks in a file, to check each use of one, such as \melody */
  private static class NameIndex {

    /** The line that each music block starts on, by its name */
    private final Map<String, Integer> musicLines = new HashMap<String, Integer>();

    private final Set<String> scores = new HashSet<String>();

    /** The music blocks before the one that the last token was in */
    private final Set<String> finished = new HashSet<String>();

    /** The name of the block that the last token was in, or null before the first one */
    private String current = null;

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
        finished.add(current);
        current = token.getText();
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
      if (name.equals(current)) {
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

  /** What the user wrote there, with its spaces, as in \hide e */
  static String written(ParserRuleContext ctx) {
    CharStream in = ctx.start.getInputStream();
    Interval all = Interval.of(ctx.start.getStartIndex(), ctx.stop.getStopIndex());
    return in.getText(all).replaceAll("\\s+", " ");
  }

  /** A ! or ? is between a note's name with its octave and its length, as in cis'!4 */
  private static void checkShown(Token before, Token token) {
    boolean isMisplaced;
    if (isShown(token)) {
      isMisplaced = before == null || !(isName(before) || isShown(before));
    } else {
      isMisplaced = isOctave(token) && isShown(before);
    }
    if (isMisplaced) {
      throw CompileError.at(
          token,
          "a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
              + " like cis'!4");
    }
  }

  private static boolean isShown(Token token) {
    return token != null
        && (token.getType() == LunaLexer.SHOWN
            || token.getType() == LunaLexer.SHOWN_IN_PARENTHESES);
  }

  private static boolean isName(Token token) {
    int type = token.getType();
    return type == LunaLexer.NOTE_NAME || type == LunaLexer.DRUM_NAME || isOctave(token);
  }

  private static boolean isOctave(Token token) {
    return token.getType() == LunaLexer.OCTAVE_UP || token.getType() == LunaLexer.OCTAVE_DOWN;
  }

  /**
   * Whether it can follow a ^, _ or -; short signs such as ^. are one token, so those here are
   * words, a slur, a line, or have a long name; a word that Luna does not know has an error of its
   * own
   */
  private static boolean canHaveSide(Token token) {
    switch (token.getType()) {
      case LunaLexer.STRING:
      case LunaLexer.MARKUP:
      case LunaLexer.UNCLOSED_STRING:
      case LunaLexer.SLUR_LABEL:
      case LunaLexer.SLUR_START:
      case LunaLexer.PHRASE_START:
      case LunaLexer.TRILL_START:
      case LunaLexer.LINE_WORDS:
      case LunaLexer.LINE_START:
      case LunaLexer.WORD:
      case LunaLexer.FERMATA:
      case LunaLexer.DOWN_BOW:
      case LunaLexer.UP_BOW:
      case LunaLexer.TECHNIQUE:
      case LunaLexer.DYNAMIC:
      case LunaLexer.CRESCENDO:
      case LunaLexer.DECRESCENDO:
      case LunaLexer.HAIRPIN_WORD:
        return true;
      case LunaLexer.STACCATO:
      case LunaLexer.STACCATISSIMO:
      case LunaLexer.TENUTO:
      case LunaLexer.PORTATO:
      case LunaLexer.ACCENT:
      case LunaLexer.MARCATO:
        return token.getText().startsWith("\\");
      default:
        return false;
    }
  }

  /** Explains which character the lexer could not use, pointing at that exact character */
  @Override
  public CompileError explain(Lexer lexer, int line, int col) {
    CharStream in = lexer.getInputStream();
    int start = lexer._tokenStartCharIndex;
    if (lexer._mode != Lexer.DEFAULT_MODE) {
      String c = start < in.size() ? show(charAt(in, start)) : "the end of the file";
      return new CompileError(line, col, c + NOT_IN_MUSIC);
    }
    return new CompileError(
        line,
        col,
        "character "
            + show(charAt(in, start))
            + " is not allowed: a .luna file holds music name { ... } and score name << ... >>,"
            + " with names in lowercase a-z, digits 0-9 and '_'");
  }
}
