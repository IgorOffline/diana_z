using NUnit.Framework;

/// <summary>Variables: melody = { c'4 d' }, whose music is where \melody is after it, and the same
/// for staves, voices, lyrics, words and single commands</summary>
[TestFixture]
public class LunaVariableTest : LunaTranslatorTest
{
    private const string Examples =
        @"a variable has music here, as in melody = { c'4 d' } or melody = \relative c' { c4 d }, a"
        + @" part of a score, as in upper = \new Staff { c'4 }, lyrics, as in words = \lyricmode {"
        + @" la lo }, words, as in title = ""Waltz"" or loud = \markup \bold ""loud"", or one"
        + @" command, as in low = \clef bass";

    // A variable is the same as its music in its place, but its lengths are apart
    [TestCase(
        "melody = { c'4 d' }",
        @"\new Staff \melody",
        InC + "C4 Quarter, D4 Quarter")]
    [TestCase(
        "Melody = { c'4 d' } up-per_part = { e'2 }",
        @"\new Staff { \Melody \up-per_part }",
        InC + "C4 Quarter, D4 Quarter, E4 Half")]
    [TestCase(
        "mel = { c4 d' }",
        @"\new Staff \relative c' \mel",
        InC + "C4 Quarter, D5 Quarter")]
    [TestCase(
        @"mel = \relative c' { c4 d } both = { \mel e4 }",
        @"\new Staff { \both f8 g }",
        InC + "C4 Quarter, D4 Quarter, E3 Quarter, F3 Eighth, G3 Eighth")]
    [TestCase(
        @"mel = \transpose c d \relative c' { c4 d }",
        @"\new Staff { e'2 \mel f' }",
        InC + "E4 Half, D4 Quarter, E4 Quarter, F4 Half")]
    [TestCase(
        @"mel = \repeat volta 2 { c'1 } \alternative { { d'1 } { e'1 } }",
        @"\new Staff \mel",
        InC + "|: C4 Whole, [1/2 D4 Whole ], [2/2 E4 Whole ]")]
    [TestCase(
        @"mel = << { c'4 } \\ { a4 } >>",
        @"\new Staff \mel",
        InC + "C4 Quarter with {A3 Quarter}")]
    [TestCase(
        @"global = { \key d \major s1 } mel = \relative c' { c4 d e f }",
        @"\new Staff << \global \mel >>",
        InC + "C4 Quarter in D major, D4 Quarter, E4 Quarter, F4 Quarter")]
    [TestCase(
        @"mel = << { \key d \major s1 } { c'1 } >>",
        @"\new Staff { \mel }",
        InC + "C4 Whole in D major")]
    [TestCase(
        @"dr = \drummode { bd4 sn }",
        @"\new DrumStaff \dr",
        "clef: Clef::PERCUSSION, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
            + " Duration::Quarter, groups: &[] }, pickup: None, BassDrum Quarter, Snare"
            + " Quarter")]
    public void MusicOfVariables(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }

    // The last one before its use counts, also in a variable that is used after a later one
    [TestCase(
        "mel = { c'4 d' } mel = { e'2 }",
        @"\new Staff \mel",
        InC + "E4 Half")]
    [TestCase(
        @"mel = { c'4 } mel = { \mel d'4 }",
        @"\new Staff \mel",
        InC + "C4 Quarter, D4 Quarter")]
    [TestCase(
        @"mel = { c'4 } both = { \mel \mel } mel = { e'2 }",
        @"\new Staff { \both \mel }",
        InC + "C4 Quarter, C4 Quarter, E4 Half")]
    [TestCase(
        @"mel = { c'4 } upper = \new Staff { \mel } mel = { d'4 }",
        @"\upper \new Staff { \mel }",
        InC + "C4 Quarter\n" + InC + "D4 Quarter")]
    [TestCase(
        @"\language ""english"" mel = { cs'4 } \language ""nederlands""",
        @"\new Staff { \mel cis'2 }",
        InC + "C#4 Quarter, C#4 Half")]
    public void LaterVariablesWithTheSameName(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"upper = \new Staff { c'4 } lower = \new Staff { a4 }",
        @"\new PianoStaff << \upper \lower >>",
        InC + "C4 Quarter\n" + InC + "A3 Quarter\n" + "piano from 0 to 1")]
    [TestCase(
        @"sop = \new Voice = ""a"" { \voiceOne c'4 } alt = \new Voice { \voiceTwo a4 }",
        @"\new Staff << \sop \alt >> \new Lyrics \lyricsto ""a"" { la }",
        InC + "C4 Quarter sings 'la' with {A3 Quarter}")]
    [TestCase(
        @"tune = \new Staff { c'4 } \addlyrics { la }",
        @"\tune",
        InC + "C4 Quarter sings 'la'")]
    [TestCase(
        @"fig = \figuremode { <6>4 }",
        @"\new Staff { c'4 } \new FiguredBass \fig",
        InC + "C4 Quarter")]
    [TestCase(
        @"up = \new Staff { c'4 }",
        @"\new Staff { \up }",
        @"2:25: \up has a part of a score: write it between the << and >> of one, and"
            + " not in { }")]
    public void PartsOfAScoreInVariables(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"words = \lyricmode { la lo }",
        @"\new Staff \new Voice = ""a"" { c'4 d' } \new Lyrics \lyricsto ""a"" \words",
        InC + "C4 Quarter sings 'la', D4 Quarter sings 'lo'")]
    [TestCase(
        @"words = \lyricmode { la lo }",
        @"\new Staff \new Voice = ""one"" { c'4 d' } \new Lyrics \lyricsto one { \words }",
        InC + "C4 Quarter sings 'la', D4 Quarter sings 'lo'")]
    [TestCase(
        @"words = \lyricmode { la lo }",
        @"\new Staff { c'4 d' } \addlyrics \words",
        InC + "C4 Quarter sings 'la', D4 Quarter sings 'lo'")]
    [TestCase(
        @"one = \lyricmode { la lo } all = \lyricmode { \one li }",
        @"\new Staff { c'4 d' e' } \addlyrics { \all }",
        InC + "C4 Quarter sings 'la', D4 Quarter sings 'lo', E4 Quarter sings 'li'")]
    [TestCase(
        @"words = \lyricmode { la4 lo }",
        @"\new Staff { c'4 d' } \new Lyrics \words",
        InC + "C4 Quarter sings 'la', D4 Quarter sings 'lo'")]
    [TestCase(
        @"words = \lyricmode { la4 lo }",
        @"\new Staff { c'4 d' } \new Lyrics = one { \words }",
        InC + "C4 Quarter sings 'la', D4 Quarter sings 'lo'")]
    [TestCase(
        @"words = \lyricmode { la2 }",
        @"\new Staff { c'4 d' e' f' } \new Lyrics \lyricmode { li4 \words lo4 }",
        InC + "C4 Quarter sings 'li', D4 Quarter sings 'la', E4 Quarter, F4 Quarter sings"
            + " 'lo'")]
    [TestCase(
        @"words = \lyricmode { la2 }",
        @"\new Staff { c'4 d' e' f' } \new Lyrics \lyricmode { li4 \words lo }",
        "2:76: the first syllable in the lyrics of a variable, and the first one"
            + " after them, need a length of their own, as in la4")]
    [TestCase(
        @"words = \lyricmode { la }",
        @"\new Staff { \words }",
        @"2:25: \words has lyrics: write \new Lyrics \lyricsto ""alto"" \words after"
            + @" the staff of that voice, or \addlyrics \words")]
    [TestCase(
        "words = { c'4 }",
        @"\new Staff { c'4 } \addlyrics \words",
        @"2:42: \words has no lyrics: write words = \lyricmode { la lo } before what" + " uses it")]
    public void LyricsInVariables(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }

    // Words need a ^ or _ in front of them, or a \mark or the like, unless the variable has it
    [TestCase(
        @"loc = \markup { \small ""loco."" }",
        @"\new Staff { c'4_\loc d'^\loc }",
        InC + "C4 Quarter under 'loco.'.with_size(-1), D4 Quarter over" + " 'loco.'.with_size(-1)")]
    [TestCase(
        @"loc = \markup \italic ""loco.""",
        @"\new Staff { c'4\loc d'-\loc }",
        @"2:28: \loc has only words: write c4^\loc or c4_\loc for words over or under"
            + @" a note, or \mark \loc or \tempo \loc")]
    [TestCase(
        @"words = ""dolce""",
        @"\new Staff { c'4^\words d'_\words }",
        InC + "C4 Quarter over 'dolce', D4 Quarter under 'dolce'")]
    [TestCase(
        @"words = ""dolce""",
        @"\new Staff { c'4\words d'4 }",
        @"2:28: \words has only words: write c4^\words or c4_\words for words over or"
            + @" under a note, or \mark \words or \tempo \words")]
    [TestCase(
        @"opus = ""Opus 57""",
        @"\new Staff { \mark \opus c'4 \tempo \opus \textMark \opus d'4 }",
        InC + "C4 Quarter mark 'Opus 57', D4 Quarter 'Opus 57' from 'Opus 57'")]
    [TestCase(
        @"opus = ""Opus 57""",
        @"\new Staff { c'4^\markup { \bold \opus x } }",
        InC + "C4 Quarter over 'Opus 57'.bold() 'x'")]
    [TestCase(
        @"opus = \markup { a \italic b }",
        @"\new Staff { c'4^\markup { \bold \opus x } }",
        InC + "C4 Quarter over 'a'.bold() 'b'.bold().italic() 'x'")]
    [TestCase(
        @"opus = ""Opus 57""",
        @"\new Staff { c'4^\markup \bold \opus d'4 }",
        @"2:43: write braces around the \opus here, as in \markup { \bold \opus }")]
    [TestCase(
        @"Pone = ^\markup { ""I"" }",
        @"\new Staff { c'4\Pone d'8(\Pone e') }",
        InC + "C4 Quarter over 'I', D4 Eighth( over 'I', E4 Eighth)")]
    [TestCase(
        @"Pone = ^""I""",
        @"\new Staff { c'4\Pone }",
        InC + "C4 Quarter over 'I'")]
    [TestCase(
        @"Pone = -""I""",
        @"\new Staff { c'4\Pone }",
        InC + "C4 Quarter under 'I'")]
    [TestCase(
        @"la-la = \markup \italic la",
        @"\new Staff { c'4 d' } \addlyrics { \la-la lo }",
        InC + "C4 Quarter sings 'la.italic', D4 Quarter sings 'lo'")]
    [TestCase(
        @"verse = ""1.""",
        @"\new Staff { c'4 d' } \addlyrics { \set stanza = \verse la lo }",
        InC + "C4 Quarter number '1.' sings 'la', D4 Quarter sings 'lo'")]
    [TestCase(
        @"Turn = \markup \italic ""x""",
        @"\new Staff { \Turn c'4 }",
        @"2:25: \Turn has only words: write c4^\Turn or c4_\Turn for words over or"
            + @" under a note, or \mark \Turn or \tempo \Turn")]
    [TestCase(
        @"Copy = \markup \italic ""x"" Other = \Copy",
        @"\new Staff { c'4^\Other }",
        InC + "C4 Quarter over 'x'.italic()")]
    [TestCase(
        @"opus = ""Op. 57""  % a comment ""x"""
            + "\n" + @"low = \clef bass  % another = one",
        @"\new Staff { \low c1^\opus }",
        "clef: Clef::BASS, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
            + " Duration::Quarter, groups: &[] }, pickup: None, C3 Whole over 'Op. 57'")]
    [TestCase(
        @"soft = _\markup { \italic"
            + "\n" + @"  ""soft"" }"
            + "\n" + @"low = "
            + "\n" + @"  \clef bass",
        @"\new Staff { \low c1\soft }",
        "clef: Clef::BASS, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
            + " Duration::Quarter, groups: &[] }, pickup: None, C3 Whole under"
            + " 'soft'.italic()")]
    public void WordsInVariables(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }

    // One command on a line of its own is as if it were written where the variable is
    [TestCase(
        @"Bass = \clef bass Treble = \clef treble",
        @"\new Staff { \Bass c4 \Treble c'4 }",
        "1:19: write each variable with a command on a line of its own: Treble ="
            + " starts another one")]
    [TestCase(
        @"Key = \key f \major"
            + "\n" + @"Fast = \tempo ""Fast"" 4 = 120"
            + "\n" + @"Bar = \bar ""||"""
            + "\n" + @"Up = \stemUp",
        @"\new Staff { \Key \Fast \Up c'4 \Bar d'4 }",
        "clef: Clef::TREBLE, key: Key { letter: Letter::F, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
            + " Duration::Quarter, groups: &[] }, pickup: None, C4 Quarter stem (above) at"
            + " 120 Quarter 'Fast' then Double, D4 Quarter stem (above)")]
    [TestCase(
        @"P = \rightHandFinger #1",
        @"\new Staff { c'4-\P <e'\P>4 g'4\P }",
        InC + "C4 Quarter plucked by 1 for note 0, E4 Quarter plucked by 1 for note 0, G4"
            + " Quarter plucked by 1 for note 0")]
    [TestCase(
        @"Tr = \trill",
        @"\new Staff { c'4\Tr d'^\Tr }",
        InC + "C4 Quarter Trill, D4 Quarter Trill (above)")]
    [TestCase(
        @"Loud = \ff",
        @"\new Staff { c'4\Loud }",
        InC + "C4 Quarter ff")]
    [TestCase(
        @"Small = \once \omit Stem",
        @"\new Staff { \Small c'4 d' }",
        InC + "C4 Quarter without Stem, D4 Quarter")]
    [TestCase(
        @"Tag = \mark \default",
        @"\new Staff { \Tag c'4 }",
        InC + "C4 Quarter mark 1")]
    [TestCase(
        @"Long = \time 3/4",
        @"\new Staff << \Long { c'4 } >>",
        "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 3, beat:"
            + " Duration::Quarter, groups: &[] }, pickup: None, C4 Quarter")]
    [TestCase(
        @"Low = \clef bass \key d \major",
        @"\new Staff { \Low c1 }",
        "1:7: a variable without braces has one whole command, and nothing else on"
            + @" its line, as in low = \clef bass")]
    [TestCase(
        @"Wide = \set Foo.bar = #3",
        @"\new Staff { \Wide c1 }",
        @"1:8: a \set is only for the instrument of a staff here, for a name, for"
            + @" beams, for the places of fingers, for double slurs, for"
            + @" accidentals over the staff, for arpeggios or"
            + @" for the words of a \partCombine: write"
            + @" \set Staff.midiInstrument ="
            + @" ""violin"", \set Staff.shortInstrumentName = ""Vln."", \set"
            + @" Timing.beatStructure = 3,2,2, \set subdivideBeams = ##t, \set autoBeaming ="
            + @" ##f, \set fingeringOrientations = #'(left), \set doubleSlurs = ##t,"
            + @" \set suggestAccidentals = ##t,"
            + @" \set Staff.connectArpeggios = ##t or"
            + @" \set Staff.printPartCombineTexts = ##f")]
    [TestCase(
        @"Wide = \set Foo.bar = #3",
        @"\new Staff { c1 }",
        InC + "C3 Whole")]
    [TestCase(
        @"opus = \clef bass",
        @"\new Staff { c1^\markup { a \opus } }",
        @"2:40: \opus has no words, which is all that a \markup can have")]
    public void CommandsInVariables(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }

    [TestCase(@"name = ""Violin""", @"\new Staff \with { instrumentName = \name } { c'4 }")]
    [TestCase(
        @"name = \markup { ""Violin"" }", @"\new Staff \with { instrumentName = \name } { c'4 }")]
    [TestCase(
        @"name = \set Staff.instrumentName = ""Violin""", @"\new Staff { \name c'4 }")]
    public void NamesOfStavesInVariables(string variables, string staves)
    {
        string rust = TranslateFile(variables + "\nscore s << " + staves + " >>");
        Assert.That(rust, Does.Contain(@"full: vec![TextPart::new(""Violin"")]"));
    }

    [TestCase(
        "mel = c'4",
        @"\new Staff { \mel }",
        "1:7: the notes of a variable are in braces, as in melody = { c'4 d' }")]
    [TestCase("pause = R1", @"\new Staff { \pause }", "1:9: " + Examples)]
    [TestCase("x = 5", @"\new Staff { c'4 }", "1:5: " + Examples)]
    [TestCase(
        "c = { c'4 }",
        @"\new Staff { \c }",
        "1:1: 'c' is a note or rest here: give this variable another name")]
    [TestCase(
        "p = { c'4 }",
        @"\new Staff { \p }",
        @"1:1: \p is something else in music: give this variable another name")]
    [TestCase(
        "mel1 = { c'4 }",
        @"\new Staff { \mel }",
        "1:1: the name of a variable is of letters, with single '_' or '-' between"
            + " them, like melody, partOne or slow_part, not 'mel1'")]
    [TestCase(
        @"mel = { \mel c'4 }",
        @"\new Staff { \mel }",
        "1:9: music 'mel' cannot be used inside itself")]
    [TestCase(
        @"both = { \mel } mel = { c'4 }",
        @"\new Staff { \both }",
        "1:10: music 'mel' is defined only later, on line 1: it must come before what"
            + " uses it")]
    [TestCase(
        "music mel { c'4 } mel = { d'4 }",
        @"\new Staff { \mel }",
        "1:19: 'mel' is also a block, on line 1")]
    [TestCase(
        "mel = { c'4) }",
        @"\new Staff { \mel }",
        "1:12: this ) ends no slur: an earlier note needs a (, like d4( e) (where 's'"
            + @" uses \mel)")]
    public void MistakesInVariables(string variables, string staves, string expected)
    {
        Assert.That(TranslateWith(variables, staves), Is.EqualTo(expected));
    }
}
