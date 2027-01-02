using NUnit.Framework;

/// <summary>Lyrics: syllables for the notes of a staff, or with lengths of their own</summary>
[TestFixture]
public class LunaLyricsTest : LunaTranslatorTest
{
    private const string NoNoteLeft =
        "the staff has no note left for this syllable: each one is sung to a note, but not to a"
        + " rest, nor to a note that a tie or slur holds on";

    private const string RightAfterStaff =
        @"\addlyrics comes right after the } of a staff, as in \new Staff { c'4 d' }"
        + @" \addlyrics { Hel -- lo }";

    private const string OnlySyllables =
        @"lyrics have only syllables such as la or \markup \italic la, --, __, _, |, \skip 1,"
        + @" \repeat unfold 2 { la lo }, \tag ""part"" la, \keepWithTag ""part"" { la } and"
        + @" \set stanza = ""1."": other commands are not supported there";

    private const string NoLength =
        @"a syllable is as long as its note, and has a length only in \new Lyrics \lyricmode { la4"
        + @" lo }; a number that is sung needs quotes, as in ""3""";

    // One syllable a note, with a hyphen between those of a word
    [TestCase(
        @"\new Staff { c'4 d' e' f' } \addlyrics { Twin -- kle twin -- kle }",
        InC + "C4 Quarter sings 'Twin' --, D4 Quarter sings 'kle', E4 Quarter sings 'twin' --,"
            + " F4 Quarter sings 'kle'")]
    // A slur or tie holds a syllable on, and __ draws a line under the notes it is held for, or a
    // short one after a syllable that is held for none
    [TestCase(
        @"\new Staff { c4( d) e~ e f } \addlyrics { a __ b c }",
        InC + "C3 Quarter( sings 'a' __, D3 Quarter) holds, E3 Quarter~ sings 'b', E3 Quarter,"
            + " F3 Quarter sings 'c'")]
    // A ~ inside a chord holds a syllable on too
    [TestCase(
        @"\new Staff { <c~ e>4 <c f> g a } \addlyrics { a b c }",
        InC + "<C3~ E3> Quarter sings 'a', <C3 F3> Quarter, G3 Quarter sings 'b',"
            + " A3 Quarter sings 'c'")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a __ b c d }",
        InC + "C3 Quarter sings 'a' __, D3 Quarter sings 'b', E3 Quarter sings 'c',"
            + " F3 Quarter sings 'd'")]
    [TestCase(
        @"\new Staff { c4( d) e f } \addlyrics { x __ _ y }",
        InC + "C3 Quarter( sings 'x' __, D3 Quarter) holds, E3 Quarter holds,"
            + " F3 Quarter sings 'y'")]
    // It is held on as long as any of several slurs is open
    [TestCase(
        @"\new Staff { c4\=1( d\=2( e\=1) f\=2) | g4\( a\) b2 } \addlyrics { a b c d }",
        InC + "C3 Quarter \\=1( sings 'a', D3 Quarter \\=2(, E3 Quarter \\=1),"
            + " F3 Quarter \\=2), G3 Quarter\\( sings 'b', A3 Quarter\\) sings 'c',"
            + " B3 Half sings 'd'")]
    // So does a ~ that goes to another note, and a slur that starts at a rest or an s
    [TestCase(
        @"\new Staff { c4~ d e~ r } \addlyrics { a b }",
        InC + "C3 Quarter sings 'a', D3 Quarter, E3 Quarter sings 'b', - Quarter")]
    [TestCase(
        @"\new Staff { r4( c d) e } \addlyrics { a }",
        InC + "- Quarter(, C3 Quarter, D3 Quarter), E3 Quarter sings 'a'")]
    [TestCase(
        @"\new Staff { s4( c d) e } \addlyrics { a }",
        InC + "s Quarter, C3 Quarter(, D3 Quarter), E3 Quarter sings 'a'")]
    [TestCase(
        @"\new Staff { c4( d r) e } \addlyrics { a b }",
        InC + "C3 Quarter( sings 'a', D3 Quarter, - Quarter), E3 Quarter sings 'b'")]
    // Rests and grace notes get none, and a chord gets one
    [TestCase(
        @"\new Staff { c4 r \grace d8 e4 <f a> } \addlyrics { a b c }",
        InC + "C3 Quarter sings 'a', - Quarter, {D3 Eighth} E3 Quarter sings 'b',"
            + " <F3 A3> Quarter sings 'c'")]
    // A slur that ends at a grace note holds none of the notes after it, and one that starts there
    // holds those after the first one
    [TestCase(
        @"\new Staff { c4( \grace { d16 e) } f4 \afterGrace g4( { a16) } b4 } \addlyrics { a b c d }",
        InC + "C3 Quarter( sings 'a', {D3 Sixteenth, E3 Sixteenth)} F3 Quarter sings 'b',"
            + " G3 Quarter( sings 'c' ends with {A3 Sixteenth)}, B3 Quarter sings 'd'")]
    [TestCase(
        @"\new Staff { \grace c8( d4 e) \grace { f16( g) } a4 b } \addlyrics { a b c }",
        InC + "{C3 Eighth(} D3 Quarter sings 'a', E3 Quarter), {F3 Sixteenth(, G3 Sixteenth)}"
            + " A3 Quarter sings 'b', B3 Quarter sings 'c'")]
    // Each \addlyrics is a verse
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a b c d } \addlyrics { e -- f }",
        InC + "C3 Quarter sings 'a' sings 2 'e' --, D3 Quarter sings 'b' sings 2 'f',"
            + " E3 Quarter sings 'c', F3 Quarter sings 'd'")]
    // a_b and "c d" are one syllable each, and _ skips a note
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a_b ""c d"" _ e }",
        InC + "C3 Quarter sings 'a b', D3 Quarter sings 'c d', E3 Quarter, F3 Quarter sings 'e'")]
    // The number of a verse is in front of the syllable or _ after it
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set stanza = ""1."" a b } \addlyrics { \set stanza ="
            + @" ""2."" e \set stanza=""Bob"" _ g }",
        InC + "C3 Quarter number '1.' number 2 '2.' sings 'a' sings 2 'e',"
            + " D3 Quarter number 2 'Bob' sings 'b', E3 Quarter sings 2 'g', F3 Quarter")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c4( d) e f } \new Lyrics \lyricsto ""a"" { a __"
            + @" \set stanza = ""3"" \set stanza = ""4"" b }",
        InC + "C3 Quarter( sings 'a' __, D3 Quarter) holds, E3 Quarter number '4' sings 'b',"
            + " F3 Quarter")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set stanza = 1. a }",
        @"1:63: the number of a verse is between quotes, as in \set stanza = ""1.""")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a \set stanza = ""2."" }",
        "1:51: the number of a verse goes in front of a syllable, as in"
            + @" \set stanza = ""1."" Twin")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set stanza = """" a }",
        @"1:63: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { \set x = ""1"" a }", "1:49: " + OnlySyllables)]
    // The voices of << >> get none
    [TestCase(
        @"\new Staff { << { c4 d e f } \\ { a,4 b, c d } >> g1 } \addlyrics { a }",
        InC + "C3 Quarter with {A2 Quarter, B2 Quarter, C3 Quarter, D3 Quarter}, D3 Quarter,"
            + " E3 Quarter, F3 Quarter, G3 Whole sings 'a'")]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a b c d e }", "1:57: " + NoNoteLeft)]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { -- a }",
        "1:49: a -- comes after a syllable, as in Twin -- kle or Ah __")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- __ b }",
        "1:54: a __ comes after a syllable, as in Twin -- kle or Ah __")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- }",
        "1:51: a -- goes between two syllables: one must come after it")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- _ b }",
        InC + "C3 Quarter sings 'a' --, D3 Quarter, E3 Quarter sings 'b', F3 Quarter")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a -- _ }",
        "1:51: a -- goes between two syllables: one must come after it")]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a \bold b }", "1:51: " + OnlySyllables)]
    [TestCase(@"\new Staff { c4 d e f } \addlyrics { a4 b }", "1:50: " + NoLength)]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a 3 b }", "1:51: " + NoLength)]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { ""a"" """" }",
        InC + "C3 Quarter sings 'a', D3 Quarter, E3 Quarter, F3 Quarter")]
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics { a ""b }",
        @"1:51: these words never end: close them with "" on the same line")]
    // \addlyrics comes after a staff, also one of a piano, and has braces
    [TestCase(
        @"\new Staff { c4 d e f } \addlyrics a",
        @"1:36: \addlyrics has its syllables in braces, as in \addlyrics { Hel -- lo }")]
    [TestCase(@"\new Staff { c4 d e f \addlyrics { a } }", "1:34: " + RightAfterStaff)]
    [TestCase(@"\new Staff { c4 d << { e f } \addlyrics { a } >> }", "1:41: " + RightAfterStaff)]
    [TestCase(
        @"\new Staff = ""up"" { c'1 \change Staff = ""up"" d'1 } \addlyrics { a b }",
        InC + "C4 Whole sings 'a', to staff 0 D4 Whole sings 'b'")]
    [TestCase(
        @"\new PianoStaff << \new Staff { c'1 } \addlyrics { a } \new Staff { c1 } >>",
        InC + "C4 Whole sings 'a'\n" + InC + "C3 Whole\npiano from 0 to 1")]
    // Each pass that is written out has syllables of its own
    [TestCase(
        @"\new Staff { \repeat unfold 2 { c4 d( e) f } } \addlyrics { a b __ c d e f }",
        InC + "C3 Quarter sings 'a', D3 Quarter( sings 'b' __, E3 Quarter) holds,"
            + " F3 Quarter sings 'c', C3 Quarter sings 'd', D3 Quarter( sings 'e', E3 Quarter),"
            + " F3 Quarter sings 'f'")]
    public void Lyrics(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // A \repeat unfold and a \skip, which is the same as _
    [TestCase(
        @"{ \repeat unfold 2 { a -- b } }",
        "C3 Quarter sings 'a' --, D3 Quarter sings 'b', E3 Quarter sings 'a' --,"
            + " F3 Quarter sings 'b'")]
    [TestCase(
        @"{ a \repeat unfold 2 \skip 1 b }",
        "C3 Quarter sings 'a', D3 Quarter, E3 Quarter, F3 Quarter sings 'b'")]
    [TestCase(
        @"{ \repeat unfold 2 { a { \skip 4. } } }",
        "C3 Quarter sings 'a', D3 Quarter, E3 Quarter sings 'a', F3 Quarter")]
    // A | is where the next note that is sung starts a bar, and at the end it checks nothing
    [TestCase(
        @"{ | a b -- c d | }",
        "C3 Quarter sings 'a', D3 Quarter sings 'b' --, E3 Quarter sings 'c', F3 Quarter sings 'd'")]
    [TestCase(@"{ a b | c d }", "1:53: bar check failed: this | comes 2/4 into a 4/4 bar")]
    [TestCase(@"{ a| b|c ""|"" }",
        "C3 Quarter sings 'a|', D3 Quarter sings 'b|c', E3 Quarter sings '|', F3 Quarter")]
    // A \markup is one syllable
    [TestCase(
        @"{ \markup \italic a -- b \markup { \bold c d } __ \markup b }",
        "C3 Quarter sings 'a.italic' --, D3 Quarter sings 'b', E3 Quarter sings 'c.bold | d'"
            + " __, F3 Quarter sings 'b'")]
    [TestCase(
        @"{ \repeat volta 2 { a } }", "1:49: " + OnlySyllables)]
    [TestCase(@"{ \repeat unfold 0 a }", "1:49: a \\repeat unfold needs a count of 1 or more")]
    [TestCase(
        @"{ \repeat unfold 99999 { a b } }",
        "1:49: these are too many syllables: at most 20000, with all repeats")]
    [TestCase(
        @"{ a { -- b } }",
        "1:53: a -- comes right after its syllable, in the same braces, as in Twin -- kle or Ah"
            + " __")]
    [TestCase(@"{ \skip a }", @"1:49: a \skip needs a length, as in \skip 1")]
    [TestCase(@"{ a \skip 1 -- b }", "1:59: a -- comes after a syllable, as in Twin -- kle or Ah __")]
    public void RepeatsSkipsAndStyles(string syllables, string expected)
    {
        string staff = @"\new Staff { c4 d e f } \addlyrics ";
        string found = TranslateScore(staff + syllables);
        Assert.That(found, Is.EqualTo(expected.StartsWith("1:") ? expected : InC + expected));
    }

    private const string Melisma = @", like d4\melisma e f\melismaEnd";

    // One syllable for all notes from \melisma to \melismaEnd, with a rest or a slur among them
    [TestCase(
        @"c4\melisma d e\melismaEnd f",
        "C3 Quarter sings 'a' __, D3 Quarter holds, E3 Quarter holds, F3 Quarter sings 'b'")]
    [TestCase(
        @"c4\melisma r e\melismaEnd f",
        "C3 Quarter sings 'a' __, - Quarter holds, E3 Quarter holds, F3 Quarter sings 'b'")]
    [TestCase(
        @"c4\melisma d r\melismaEnd f",
        "C3 Quarter sings 'a' __, D3 Quarter holds, - Quarter, F3 Quarter sings 'b'")]
    [TestCase(
        @"c4\melisma d( e\melismaEnd f) g1",
        "C3 Quarter sings 'a' __, D3 Quarter( holds, E3 Quarter holds, F3 Quarter) holds,"
            + " G3 Whole sings 'b'")]
    // A line goes on under a rest in a slur too
    [TestCase(
        "c4( r e) f",
        "C3 Quarter( sings 'a' __, - Quarter holds, E3 Quarter) holds, F3 Quarter sings 'b'")]
    [TestCase(@"c4\melisma d e f", @"1:27: this \melisma never ends: a later note needs a"
        + @" \melismaEnd" + Melisma)]
    [TestCase(@"c4 d\melismaEnd e f", @"1:29: this \melismaEnd ends nothing: an earlier note needs"
        + @" a \melisma" + Melisma)]
    [TestCase(@"c4\melisma d\melisma e f", @"1:37: a \melisma from line 1 is still open here: end it"
        + @" first with a \melismaEnd" + Melisma)]
    [TestCase(@"c4\melisma\melismaEnd d e f", @"1:35: a note has a \melisma or a \melismaEnd, not"
        + " both: one syllable is sung to all notes from the first to the last one" + Melisma)]
    [TestCase(@"\grace c8\melisma d4 e\melismaEnd f",
        @"1:34: a grace note cannot have a \melisma" + GraceNoteMarks)]
    public void Melismas(string notes, string expected)
    {
        string found = TranslateScore(@"\new Staff { " + notes + @" } \addlyrics { a __ b }");
        Assert.That(found, Is.EqualTo(expected.StartsWith("1:") ? expected : InC + expected));
    }

    private const string TooLong = "these lyrics last longer than the music of their staff";

    // Each syllable of a \lyricmode comes when its length says, also while a note goes on
    [TestCase("c4 d e f", "a4 b2 c4",
        "C3 Quarter sings 'a', D3 Quarter sings 'b', E3 Quarter, F3 Quarter sings 'c'")]
    [TestCase("c1", @"a4. b8 -- \skip 4 c __", "C3 Whole sings 'a' +1.5 sings 'b' -- +3 sings 'c'")]
    [TestCase("c2 r", @"a4 _ \repeat unfold 2 { b }",
        "C3 Half sings 'a', - Half sings 'b' +1 sings 'b'")]
    [TestCase("c1", @"\set stanza = ""1."" a2 \set stanza = ""2."" b",
        "C3 Whole number '1.' sings 'a' +2 number '2.' sings 'b'")]
    [TestCase("c1", @"a2 \markup { \bold b }4*2/3 c d", "C3 Whole sings 'a' +2 sings 'b.bold'"
        + " +2.6666666666666665 sings 'c' +3.3333333333333335 sings 'd'")]
    [TestCase("c1 d2. e4", "| a2 b | c1 | ", "C3 Whole sings 'a' +2 sings 'b',"
        + " D3 Half. sings 'c', E3 Quarter")]
    [TestCase("c1", "a2. | b4", "1:59: bar check failed: this | comes 3/4 into a 4/4 bar")]
    [TestCase("c1", "a1 | -- b", "1:60: a -- comes after a syllable, as in Twin -- kle or Ah __")]
    // Under a sign that repeats a bar as well
    [TestCase(@"\repeat percent 2 { c1 }", "a1 b2 c",
        "C3 Whole sings 'a', - Bar_4of4 sings 'b' +2 sings 'c'")]
    [TestCase("c1", "a b4", "1:55: the first syllable needs a length, as in la4")]
    [TestCase("c1", "a1 b", "1:58: the staff ends before this syllable: these lyrics last longer than"
        + " its music")]
    [TestCase("c1", "a2 b1", "1:30: " + TooLong)]
    [TestCase("c1", "a4 -- _ _ _", "1:58: a -- goes between two syllables: one must come after it")]
    [TestCase("c1", "a4... b", "1:56: at most 2 dots, like d4..")]
    public void SyllablesWithLengths(string notes, string syllables, string expected)
    {
        string found = TranslateScore(
            @"\new Staff { " + notes + @" } \new Lyrics \lyricmode { " + syllables + " }");
        Assert.That(found, Is.EqualTo(expected.StartsWith("1:") ? expected : InC + expected));
    }

    private const string ForLater =
        @", as in \new Lyrics = ""top"" \new Staff \new Voice = ""alto"" { e'4 } \context Lyrics ="
        + @" ""top"" \lyricsto ""alto"" { la }";

    private const string OneOver = "verses_over: 1, ";

    private const string TopAndStaff =
        @"\new Lyrics = ""top"" \new Staff \new Voice = ""a"" { c1 }";

    // Over a staff are the verses in front of it, first of all
    [TestCase(
        TopAndStaff + @" \addlyrics { b } \context Lyrics = ""top"" \lyricsto ""a"" { a }",
        InC + OneOver + "C3 Whole sings 'a' sings 2 'b'")]
    [TestCase(
        @"\new Lyrics = ""top"" { s1 } \new Staff { c1 } \context Lyrics = ""top"" \lyricmode { a1 }",
        InC + OneOver + "C3 Whole sings 'a'")]
    [TestCase(
        @"\new Lyrics \lyricmode { a1 } \new Lyrics \lyricmode { b1 } \new Staff { c1 } \new Lyrics"
            + @" \lyricmode { c1 }",
        InC + "verses_over: 2, C3 Whole sings 'a' sings 2 'b' sings 3 'c'")]
    // Between two staves they are for the one with their voice, and without one for the upper one
    [TestCase(
        @"\new Staff { d1 } \new Lyrics \lyricmode { b1 } \new Lyrics = ""top"" \new Staff"
            + @" \new Voice = ""a"" { c1 } \context Lyrics = ""top"" \lyricsto ""a"" { a }",
        InC + "D3 Whole sings 'b'\n" + InC + OneOver + "C3 Whole sings 'a'")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { d1 } \new Lyrics = ""under"" \new Staff { c1 }"
            + @" \context Lyrics = ""under"" \lyricsto ""a"" { a }",
        InC + "D3 Whole sings 'a'\n" + InC + "C3 Whole")]
    [TestCase(
        @"\new Lyrics = ""top"" \new Staff { c1 }",
        @"1:12: this \new Lyrics has no syllables: a \context Lyrics = ""top"" must come later"
            + ForLater)]
    [TestCase(
        @"\new Lyrics \new Staff { c1 }",
        @"1:12: this \new Lyrics has no syllables: give it a name for those that come later"
            + ForLater)]
    [TestCase(
        @"\new Staff { c1 } \context Lyrics = ""top"" \lyricmode { a1 }",
        InC + "C3 Whole sings 'a'")]
    [TestCase(TopAndStaff + @" \context Lyrics = ""top""",
        @"1:67: a \context Lyrics needs its syllables" + ForLater)]
    [TestCase(
        TopAndStaff + @" \context Lyrics = ""top"" \lyricsto ""b"" { a }",
        @"1:91: there is no \new Voice = ""b"" in the staves before this")]
    [TestCase(
        TopAndStaff + @" \new Lyrics = ""top"" \lyricmode { a1 }",
        @"1:81: the lyrics on line 1 are ""top"" already: each needs a name of its own")]
    [TestCase(
        @"\new Lyrics = ""top"" \lyricmode { a1 } \new Staff { c1 } \context Lyrics = ""top"""
            + @" \lyricmode { a1 }",
        @"1:68: the \new Lyrics = ""top"" has its syllables already, on line 1")]
    [TestCase(
        @"\new Lyrics = ""top"" { c1 } \new Staff { c1 }",
        @"1:34: this place for lyrics can only have skips, as in \new Lyrics = ""top"" { s1 }")]
    [TestCase(
        @"\new Lyrics \with { alignAboveContext = ""up"" } \lyricmode { a1 } \new Staff { c1 }",
        @"1:32: the \with of a \new Lyrics can only have an \override"
            + " VerticalAxisGroup.staff-affinity = #CENTER: for lyrics over a staff, write them"
            + " before that staff" + ForLater)]
    [TestCase(
        @"\new Lyrics \lyricmode { a1 } \new ChordNames \chordmode { c1 } \new Staff { c1 }",
        "1:12: lyrics over a staff are between its chord names and the staff: write them after the"
            + " chord names")]
    [TestCase(
        @"\new Staff { c1 } \new ChordNames \chordmode { c1 } \new Lyrics \lyricmode { a1 }"
            + @" \new Staff { c1 }",
        "1:64: these lyrics are under the staff before the chord names: write them right after that"
            + " staff")]
    [TestCase(
        @"\new Staff { c1 } \new Lyrics = ""top"" \new Lyrics \lyricmode { b1 } \new Staff"
            + @" \new Voice = ""a"" { c1 } \context Lyrics = ""top"" \lyricsto ""a"" { a }",
        "1:50: these lyrics are under the staff before them, but those on line 1 are over the next"
            + " one: write these first")]
    [TestCase(
        @"\new Lyrics \lyricmode { a1 }",
        @"1:12: lyrics need a \new Staff { } that they are over or under")]
    [TestCase(
        @"\new Staff { c1 } \new Lyrics \lyricmode a",
        @"1:42: \lyricmode has its syllables in braces, each with a length, as in \new Lyrics"
            + @" \lyricmode { la4 lo2 }")]
    [TestCase(
        @"\new Staff { c1 } \context Staff { c1 }",
        @"1:39: a \context Staff goes on with what started on line 1: write all of its music there,"
            + @" or \new Staff for another one")]
    public void LyricsOverAStaff(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string TwoVoices =
        @"\new Staff << \new Voice = ""a"" { \voiceOne c'4 d' e'2 } \new Voice = ""b"" { \voiceTwo"
        + " c2 d } >>";

    private const string OnlyAtStart =
        @" in several voices is only for a \new Voice, as in \new Staff <<"
        + @" \new Voice { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>";

    private const string AfterItsStaff =
        @"\new Lyrics comes right after the staff with its voice, as in \new Staff { \new Voice ="
        + @" ""alto"" { e'4 f' } } \new Lyrics \lyricsto ""alto"" { Hel -- lo }";

    // Several \new Voice are the same as << { } \\ { } >>, and each can have lyrics
    [TestCase(
        TwoVoices,
        InC + "C4 Quarter with {C3 Half, D3 Half}, D4 Quarter, E4 Half")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""a"" { x y z } \new Lyrics \lyricsto ""b"" { u v }",
        InC + "C4 Quarter sings 'x' with {C3 Half sings 2 'u', D3 Half sings 2 'v'},"
            + " D4 Quarter sings 'y', E4 Half sings 'z'")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""b"" { u v } \new Lyrics \lyricsto ""b"" { x }",
        InC + "C4 Quarter with {C3 Half sings 'u' sings 2 'x', D3 Half sings 'v'}, D4 Quarter,"
            + " E4 Half")]
    // Also when a repeat sign cuts them, with a syllable held over it
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c'2 \repeat volta 2 { d'2 } } \new Voice = ""b"" {"
            + @" \voiceTwo c4( d) e f } >> \new Lyrics \lyricsto ""b"" { u __ _ v }",
        InC + "C4 Half with {C3 Quarter( sings 'u' __, D3 Quarter) holds},"
            + " |: D4 Half :| 2 with {E3 Quarter holds, F3 Quarter sings 'v'}")]
    // One \new Voice is only a name, and may have the settings of the staff
    [TestCase(
        @"\new Staff { \new Voice = ""a"" { c4 d e f } } \new Lyrics \lyricsto ""a"" { x y }",
        InC + "C3 Quarter sings 'x', D3 Quarter sings 'y', E3 Quarter, F3 Quarter")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" \relative { c4 d e f } \addlyrics { x } \new Lyrics"
            + @" \lyricsto ""a"" { y }",
        InC + "C3 Quarter sings 'x' sings 2 'y', D3 Quarter, E3 Quarter, F3 Quarter")]
    // The two staves that lyrics are for each have their own
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c1 } \new Lyrics \lyricsto ""a"" { x } \new Staff"
            + @" \new Voice = ""b"" { d1 } \new Lyrics \lyricsto ""b"" { y }",
        InC + "C3 Whole sings 'x'\n" + InC + "D3 Whole sings 'y'")]
    // After \autoBeamOff only [ and ] make beams, which hold a syllable on; not before it
    [TestCase(
        @"\new Staff { \autoBeamOff c8 d e[ f] g4 \autoBeamOn c8[ d] } \addlyrics { a b c d e f }",
        InC + "C3 Eighth no beam sings 'a', D3 Eighth no beam sings 'b', E3 Eighth [ sings 'c',"
            + " F3 Eighth ], G3 Quarter sings 'd', C3 Eighth [ sings 'e', D3 Eighth ] sings 'f'")]
    [TestCase(
        @"\new Staff { \repeat unfold 2 { c8 d \autoBeamOff e4 } }",
        InC + "C3 Eighth, D3 Eighth, E3 Quarter, C3 Eighth no beam, D3 Eighth no beam, E3 Quarter")]
    [TestCase(
        @"\new Staff { \autoBeamOff \grace { c16 d } e2 << { c'8 d' } \\ { \autoBeamOff c d } >>"
            + " e e }",
        InC + "{C3 Sixteenth no beam, D3 Sixteenth no beam} E3 Half,"
            + " C4 Eighth with {C3 Eighth no beam, D3 Eighth no beam}, D4 Eighth,"
            + " E3 Eighth no beam, E3 Eighth no beam")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceTwo c1 } \new Voice { \voiceTwo c1 } >>",
        InC + "C3 Whole voice (below) shift 0 with {C3 Whole}")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c1 } \new Voice { c1 } >>",
        InC + "C3 Whole with {C3 Whole}")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c2 \voiceTwo c2 } \new Voice { \voiceTwo c1 } >>",
        InC + "C3 Half with {C3 Whole}, C3 Half voice (below) shift 0")]
    [TestCase(@"\new Staff { \voiceOne c1 }", InC + "C3 Whole voice (above)")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne c1 } \new Voice { \voiceTwo c2 } >>",
        InC + "C3 Whole with {C3 Half, s Half}")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c1 } \new Staff \new Voice = ""a"" { c1 }"
            + @" \new Lyrics \lyricsto ""a"" { la }",
        @"1:71: the voice on line 1 is ""a"" already: each needs a name of its own")]
    [TestCase(
        @"\new Staff \new Voice = 1 { c1 }",
        @"1:36: the name of a voice is between quotes, as in \new Voice = ""alto""")]
    [TestCase(
        TwoVoices + @" \addlyrics { x }",
        @"1:107: it is not clear which voice sings this \addlyrics: give one a name, as in"
            + @" \new Voice = ""alto"" { }, and use \new Lyrics \lyricsto ""alto"" { }")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""c"" { x }",
        @"1:119: there is no \new Voice = ""c"" in the staves before this")]
    [TestCase(
        TwoVoices + @" \new Lyrics \lyricsto ""b"" { x y z }", "1:139: " + NoNoteLeft)]
    [TestCase(
        @"\new Lyrics \lyricsto ""a"" { x } \new Staff \new Voice = ""a"" { c1 }",
        "1:12: " + AfterItsStaff)]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c1 } \new Lyrics \lyricsto a1 { x }",
        @"1:59: \lyricsto has the name of a voice, in quotes when it is not only letters, and"
            + @" then syllables in braces, as in \new Lyrics \lyricsto ""alto"" { Hel -- lo }")]
    public void NamedVoices(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    private const string Second = @" \new Voice { \voiceTwo c4 c } >> \oneVoice";

    // In << { } \new Voice { } >> \oneVoice the voice from before goes on in the first braces: it
    // has the same lyrics, ties and slurs, but its \stemDown ends there for the stems
    [TestCase(
        @"\new Staff { c4 d << { \voiceOne e f }" + Second + @" g1 } \addlyrics { a b c d e }",
        InC + "C3 Quarter sings 'a', D3 Quarter sings 'b',"
            + " E3 Quarter sings 'c' with {C3 Quarter, C3 Quarter}, F3 Quarter sings 'd',"
            + " G3 Whole sings 'e'")]
    [TestCase(
        @"\new Staff { c4 d~ << { \voiceOne d e( }" + Second + @" g1) } \addlyrics { a b c }",
        InC + "C3 Quarter sings 'a', D3 Quarter~ sings 'b', D3 Quarter with {C3 Quarter,"
            + " C3 Quarter}, E3 Quarter( sings 'c', G3 Whole)")]
    [TestCase(
        @"\new Staff { \autoBeamOff c8 d << { \voiceOne e f \autoBeamOn g4 }" + Second + " g8 a }",
        InC + "C3 Eighth no beam, D3 Eighth no beam, E3 Eighth no beam with {C3 Quarter,"
            + " C3 Quarter}, F3 Eighth no beam, G3 Quarter, G3 Eighth, A3 Eighth")]
    [TestCase(
        @"\new Staff { \stemDown c4 << { \voiceOne e f }" + Second + " g }",
        InC + "C3 Quarter stem (below), E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter,"
            + " G3 Quarter")]
    // With \new Voice for the first one too, it is another voice, which sings nothing
    [TestCase(
        @"\new Staff { c2 << \new Voice { \voiceOne e4 f } \new Voice { \voiceTwo c c } >> g1 }"
            + @" \addlyrics { a b }",
        InC + "C3 Half sings 'a', E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter,"
            + " G3 Whole sings 'b'")]
    [TestCase(
        @"\new Staff { c2 << { \voiceOne e4 f } \new Voice { \voiceTwo c c } >> g1 }",
        InC + "C3 Half, E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter,"
            + " G3 Whole voice (above)")]
    [TestCase(
        @"\new Staff { c2 << { e4 f } \\ { c c } >> \oneVoice g1 }",
        InC + "C3 Half, E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter, G3 Whole")]
    [TestCase(
        @"\new Staff { c2 << { e4 f }" + Second + " }",
        InC + "C3 Half, E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter")]
    [TestCase(
        @"\new Staff { c2 << { \voiceOne e4 f } \new Voice = ""x"" { \voiceTwo c c } >>"
            + @" \oneVoice }",
        InC + "C3 Half, E3 Quarter with {C3 Quarter, C3 Quarter}, F3 Quarter")]
    [TestCase(
        @"\new Staff { c8[ << { \voiceOne e8] e4. }" + Second + " }",
        InC + "C3 Eighth [, E3 Eighth ] with {C3 Quarter, C3 Quarter}, E3 Quarter.")]
    public void PassingVoices(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
