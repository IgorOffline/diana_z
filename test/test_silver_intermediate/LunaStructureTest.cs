using NUnit.Framework;

/// <summary>How the parts of a score are put together: braces in braces, settings beside the notes,
/// and names without quotes</summary>
[TestFixture]
public class LunaStructureTest : LunaTranslatorTest
{
    private const string AnotherVoice =
        "nothing in this staff is before these << >>, so the notes after them would be in another"
        + " voice: write those in the last { } of the << >> too";

    private const string OneVoiceOnly =
        @"these << >> have notes already: write \\ between two voices, as in << { c'4 } \\ { e4 }"
        + " >>";

    // Braces in braces change nothing, not even the last length or the octave of a \relative
    [TestCase("{ c'4 d' } e'2", "C4 Quarter, D4 Quarter, E4 Half")]
    [TestCase("c'4 { { d' } { e' } } f'", "C4 Quarter, D4 Quarter, E4 Quarter, F4 Quarter")]
    [TestCase(@"\relative c' { { c4 g' } { d' } }", "C4 Quarter, G4 Quarter, D5 Quarter")]
    [TestCase(@"\repeat volta 2 { { c'1 } { d'1 } }", "|: C4 Whole, D4 Whole :| 2")]
    [TestCase(@"\tuplet 3/2 { { c'8 d' } e' } { }", "C4 Eighth/3, D4 Eighth/3, E4 Eighth/3!")]
    // What is right after a repeat is not in it, and an \alternative cannot be in other braces
    [TestCase(@"\repeat volta 2 { c'1 } { d'1 }", "|: C4 Whole :| 2, D4 Whole")]
    [TestCase(
        @"{ \repeat volta 2 { c'1 } } \alternative { { d'1 } { e'1 } }",
        @"1:39: an \alternative must be right after a \repeat, or the last thing in" + " its { }")]
    public void BracesInBraces(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // What has only skips has settings for all, at the same time as there
    [TestCase(
        @"\new Staff << { \key d \major s1 \key g \major s1 } { c'1 d' } >>",
        InC + "C4 Whole in D major, D4 Whole in G major")]
    [TestCase(
        @"\new Staff << { c'1 d' } { s1 \bar ""||"" s1 \bar ""|."" } >>",
        InC + "C4 Whole then Double, D4 Whole then Final")]
    [TestCase(
        @"\new Staff << \clef bass \key d \major { c1 } >>",
        "clef: Clef::BASS, key: Key { letter: Letter::D, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
            + " Duration::Quarter, groups: &[] }, pickup: None, C3 Whole")]
    [TestCase(
        @"\new Staff << { \time 3/4 \partial 4 } \relative c' { c4 d2. } >>",
        "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 3, beat:"
            + " Duration::Quarter, groups: &[] }, pickup:"
            + " Some(Length::new(Duration::Quarter, 0)), C4 Quarter in 3/4, D4 Half.")]
    [TestCase(
        @"\new Staff << { s1 \key d \major s1 } { << { c'1 } \\ { a1 } >> d'1 } >>",
        InC + "C4 Whole with {A3 Whole}, D4 Whole in D major")]
    [TestCase(
        @"\new Staff << { \repeat volta 2 { s1 } s1 } { c'1 d' } >>",
        InC + "|: C4 Whole :| 2, D4 Whole")]
    [TestCase(
        @"\new Staff << { \repeat volta 2 { s1 } } { \repeat volta 2 { c'1 } } >>",
        InC + "|: C4 Whole :| 2")]
    [TestCase(
        @"\new Staff << { s2 \key d \major s2 } { c'1 } >>",
        "1:31: no note or rest of the staff starts here, so this cannot be here"
            + " either: move it, or tie two notes, as in d'2~ d'")]
    [TestCase(
        @"\new Staff << { \key d \major s1*2 } { c'1 } >>",
        "1:26: this lasts longer than the notes in the same << >>: fill these up with"
            + " rests, or with s for silence")]
    [TestCase(
        @"\new Staff << { \stemUp s1 } { c'1 } >>",
        @"1:28: \stemUp is not for a part with only skips, which has settings for the"
            + @" whole staff, such as \key, \time, \tempo or \bar: write it with the notes")]
    [TestCase(@"\new Staff << { \key d \major s1 } >>", InC + "s Whole in D major")]
    [TestCase(
        @"\new Staff << c'4 e' >>",
        "1:26: what is between << and >> is all at the same time: write music in"
            + @" braces there, as in \new Staff << { \key d \major s1 } { d'2 e' } >>")]
    public void SettingsBesideTheNotes(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff << { \key d \major s2 \key g \major s2 } \new Voice { \voiceOne c''1 }"
            + @" \new Voice { \voiceTwo d'2 e' } >>",
        InC + "C5 Whole in D major with {D4 Half, E4 Half in G major}")]
    [TestCase(
        @"\new Staff << { \voiceOne c''1 } \new Voice { \voiceTwo e'1 } >>",
        InC + "C5 Whole with {E4 Whole}")]
    [TestCase(
        @"\new Staff << { \voiceOne c''1 } { \voiceTwo e'1 } >>",
        "1:45: this starts with something for the voice that is there already, and not with a note,"
            + @" so it would go on in that voice: write a \new Voice here, as in \new Staff <<"
            + @" { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >>")]
    [TestCase(@"\new Staff << { c''1 } \\ { e'1 } >>", InC + "C5 Whole with {E4 Whole}")]
    [TestCase(
        @"\new Staff << \key d \major { c''1 } \\ { e'1 } { g'1 } >>",
        @"1:68: each side of a \\ has one voice, as in << { c'4 } \\ { e4 } >>, but"
            + " there is more than one before this")]
    [TestCase(
        @"\new Staff << { c''1 } \\ \new Voice { e'1 } >>",
        @"1:38: a \\ makes voices by itself: leave out the \new Voice, or the \\")]
    // The lyrics of a voice also find it after one that has no name
    [TestCase(
        @"\new Staff << { \voiceOne c''1 } \new Voice = ""alto"" { \voiceTwo e'1 } >>"
            + @" \new Lyrics \lyricsto ""alto"" { la }",
        InC + "C5 Whole with {E4 Whole sings 'la'}")]
    [TestCase(
        @"\new Staff << { \key d \major s1 } { c'1 } >> \addlyrics { la }",
        InC + "C4 Whole in D major sings 'la'")]
    public void SettingsBesideSeveralVoices(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // The same in the middle of music, where the notes go on in the voice that is there
    [TestCase(
        @"\new Staff { c'1 << { \key d \major s1 } { e'1 } >> d'1 }",
        InC + "C4 Whole, E4 Whole in D major, D4 Whole")]
    [TestCase(
        @"\new Staff \relative c' << { \key d \major } { e1 d } >>",
        InC + "E4 Whole in D major, D4 Whole")]
    [TestCase(
        @"\new Staff \new Voice << { \key d \major } { e'1 d' } >>",
        InC + "E4 Whole in D major, D4 Whole")]
    [TestCase(@"\new Staff \relative c' << { e1 } \\ { c1 } >>", InC + "E4 Whole with {C4 Whole}")]
    [TestCase(
        @"\new Staff { << { \key d \major s1 } { e'1 } >> d'1 }", "1:25: " + AnotherVoice)]
    [TestCase(
        @"\new Staff { \repeat unfold 2 { << { \key d \major } { e'1 } >> } }",
        "1:44: " + AnotherVoice)]
    [TestCase(@"\new Staff { c'1 << { c'1 } { e'1 } >> }", "1:40: " + OneVoiceOnly)]
    [TestCase(
        @"\new Staff { << { c'1 } \\ { e'1 } { g'1 } >> }",
        @"1:39: each \\ is between two voices, as in << { c'4 } \\ { e4 } \\ { g4 } >>")]
    public void SettingsBesideNotesInTheMiddle(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(@"\new Staff \relative c' { c4 g' }", InC + "C4 Quarter, G4 Quarter")]
    [TestCase(@"\new Staff \transpose c d \relative c' { c2 g' }", InC + "D4 Half, A4 Half")]
    [TestCase(@"\new Staff \partCombine { c''1 } { a'1 }", InC + "<A4 C5> Whole")]
    // A \partial and an \accidentalStyle in both parts are for the staff
    [TestCase(
        @"\new Staff \partCombine { \accidentalStyle modern \partial 4 c''4 }"
            + @" { \accidentalStyle modern \partial 4 a'4 }",
        "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental:"
            + " Accidental::Natural, mode: Mode::Major }, time: Time { beats: 4, beat:"
            + " Duration::Quarter, groups: &[] }, pickup:"
            + " Some(Length::new(Duration::Quarter, 0)), accidentals Modern <A4 C5> Quarter")]
    public void MusicOfAStaffWithoutBraces(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // The first \context of its kind, or one with a name of its own, is the same as a \new
    [TestCase(@"\context Staff { c'1 } \new Staff { e'1 }", InC + "C4 Whole\n" + InC + "E4 Whole")]
    [TestCase(
        @"\context PianoStaff << \context Staff = ""up"" { c'1 } \context Staff = ""down"" { a1 }"
            + " >>",
        InC + "C4 Whole\n" + InC + "A3 Whole\n" + "piano from 0 to 1")]
    // A group only goes on with one of its own kind
    [TestCase(
        @"\context ChoirStaff << \new Staff { c'1 } >> \context PianoStaff <<"
            + @" \new Staff { e'1 } >>",
        InC + "C4 Whole\n" + InC + "E4 Whole\n" + "piano from 1 to 1\n" + "choir from 0 to 0")]
    [TestCase(
        @"\new PianoStaff << \new Staff { c'1 } >> \context GrandStaff << \new Staff { e'1 } >>",
        @"1:62: a \context GrandStaff goes on with what started on line 1: write all of its"
            + @" music there, or \new GrandStaff for another one")]
    [TestCase(
        @"\new Staff { c'1 } \context Staff = ""b"" { e'1 }",
        InC + "C4 Whole\n" + InC + "E4 Whole")]
    [TestCase(
        @"\new Staff = ""a"" { c'1 } \context Staff { e'1 }",
        @"1:46: a \context Staff goes on with what started on line 1: write all of its"
            + @" music there, or \new Staff for another one")]
    [TestCase(
        @"\new Staff = ""a"" { c'1 } \context Staff = ""a"" \with { fontSize = #-2 } { e'1 }",
        @"1:46: a \context Staff = ""a"" goes on with what started on line 1: write"
            + " all of its music there, or give this one a name of its own")]
    [TestCase(
        @"\drums { bd1 } \context Staff { e'1 }",
        @"1:36: a \context Staff goes on with what started on line 1: write all of its"
            + @" music there, or \new Staff for another one")]
    [TestCase(
        @"\new Staff { c'1 } \new Lyrics \lyricmode { la1 } \context Lyrics \lyricmode { lo1 }",
        @"1:71: a \context Lyrics goes on with what started on line 1: write all of"
            + @" its music there, or \new Lyrics for another one")]
    [TestCase(
        @"\new Staff \context Voice { c'1 } \new Staff \context Voice { e'1 }",
        InC + "C4 Whole\n" + InC + "E4 Whole")]
    [TestCase(
        @"\new Staff { c'1 << { \voiceOne e'1 } \context Voice { \voiceTwo c'1 } >> \oneVoice }",
        @"1:50: a \context Voice here goes on with the voice before it: write \new" + " Voice")]
    public void ContextInPlaceOfNew(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // Names of letters need no quotes, but one that is a note does
    [TestCase(
        @"\new Staff = up { c'2 \change Staff = low_er e }"
        + @" \new Staff = ""low_er"" { s1 }",
        InC + "C4 Half, to staff 1 E3 Half\n" + InC + "s Whole")]
    [TestCase(
        @"\new Staff \new Voice = sop { c'1 } \new Lyrics = one \lyricsto sop { la }",
        InC + "C4 Whole sings 'la'")]
    [TestCase(
        @"\new PianoStaff = both << \new Staff = treble { c'1 } >>",
        InC + "C4 Whole\n" + "piano from 0 to 0")]
    [TestCase(
        @"\new Staff = c { c'1 }",
        @"1:25: 'c' is a note or rest here: write this name in quotes, as in ""c""")]
    [TestCase(
        @"\new Staff =   r { c'1 }",
        @"1:27: 'r' is a note or rest here: write this name in quotes, as in ""r""")]
    [TestCase(
        @"\new Staff = la { c'1 }",
        @"1:25: 'la' is a note or rest here: write this name in quotes, as in ""la""")]
    [TestCase(
        @"\new Staff \new Voice = ""c"" { c'1 } \new Lyrics \lyricsto c { la }",
        @"1:60: 'c' is a note or rest here: write this name in quotes, as in ""c""")]
    [TestCase(@"\new Staff { c'1 \tempo 4 = fast d' }", "1:40: 'fast'" + NotInMusic)]
    public void NamesWithoutQuotes(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
