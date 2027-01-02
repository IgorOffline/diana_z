using NUnit.Framework;

/// <summary>Single notes as voices or as one chord between the << and >>, and the places where a
/// \new Voice or \context Voice can be</summary>
[TestFixture]
public class LunaVoicePlaceTest : LunaTranslatorTest
{
    private const string OneChord =
        @"write notes of one voice at the same time as a chord, like <c' e'>4, or \\ between two"
        + @" voices, as in << { c'4 } \\ { e4 } >>";

    private const string NoVoice =
        "no voice is here yet, so each note in these << >> would have a voice of its own: write a"
        + @" chord, like <c' e'>4, or \\ between two voices, as in << c'4 \\ e >>";

    // Each pair looks the same
    [TestCase(@"<< a'4. \\ cis' >> c'8", @"<< { a'4. } \\ { cis'4. } >> c'8")]
    [TestCase(@"<< a'4 \\ { cis'8 d' } >> c'", @"<< { a'4 } \\ { cis'8 d' } >> c'")]
    [TestCase(@"<< { a'8 b' } \\ c'4 >> c'", @"<< { a'8 b' } \\ { c'4 } >> c'")]
    [TestCase(@"<< <a' c''>4-. \\ r \\ s >> c'", @"<< { <a' c''>4-. } \\ { r4 } \\ { s4 } >> c'")]
    [TestCase(@"<< e'4 g' \\ c' >> c'", @"<< { <e' g'>4 } \\ { c' } >> c'")]
    [TestCase(@"\relative c' { << c'4 \\ e, >> f }", "<< { c''4 } \\\\ { e' } >> f'")]
    // In the voice that is there they are a chord
    [TestCase("c'4 << e' g' >> d'", "c'4 <e' g'> d'")]
    [TestCase("c'4 << e'8 g' >> d'", "c'4 <e' g'>8 d'")]
    [TestCase(@"c'4 << e'( g'\f >> d')", @"c'4 <e' g'>(\f d')")]
    [TestCase("c'4 << e'-. g'-> >> d'", "c'4 <e' g'>-.-> d'")]
    [TestCase("c'4 << e'~ g'~ >> << e' g' >>", "c'4 <e' g'>~ <e' g'>")]
    [TestCase("c'4 << e'~ g' >> << e' a' >>", "c'4 <e' g'>~ <e' a'>")]
    [TestCase("c'4 << cis'! eis'? >> d'", "c'4 <cis'! eis'?> d'")]
    [TestCase(@"c'4 << s\f d' >> d'", @"c'4 d'\f d'")]
    [TestCase("c'4 << d' >> d'", "c'4 d' d'")]
    [TestCase("c'4 << <c' e'> g' b' >> d'", "c'4 <c' e' g' b'> d'")]
    [TestCase(@"<< c''4 \\ { d'8 << e' g' >> } >>", @"<< { c''4 } \\ { d'8 <e' g'> } >>")]
    [TestCase(
        @"c'8 << c'[ \once \override TextScript.padding = #2 g'_""dolce"" \< >> e'8]\!",
        @"c'8 \once \override TextScript.padding = #2 <c' g'>[_""dolce"" \< e'8]\!")]
    // What comes after them is near the last one, and a q is the last real chord
    [TestCase(@"\relative c' { c4 << e g >> c << c c, >> d }", "c'4 <e' g'> c'' <c'' c'> d'")]
    [TestCase("<c' e'>4 << d' f' >> q", "<c' e'>4 <d' f'> <c' e'>")]
    [TestCase("c'4 << d' f' >> 8", "c'4 <d' f'> f'8")]
    public void SingleNotesAtTheSameTime(string one, string other)
    {
        CheckSame(@"\new Staff { " + one + " }", @"\new Staff { " + other + " }");
    }

    [TestCase(@"\new Staff << a'4. \\ cis' >>", @"\new Staff << { a'4. } \\ { cis'4. } >>")]
    [TestCase(
        @"\new Staff \new Voice { << e'4 g' >> c' }", @"\new Staff \new Voice { <e' g'>4 c' }")]
    [TestCase(
        @"\new Staff << \new Voice { \voiceOne << e''4 c'' >> } \new Voice { \voiceTwo e'4 } >>",
        @"\new Staff << \new Voice { \voiceOne <e'' c''>4 } \new Voice { \voiceTwo e'4 } >>")]
    // A \relative around a voice is the same as one in it
    [TestCase(
        @"\new Staff << \relative c'' \context Voice = ""s"" { \voiceOne c2 d }"
            + @" \relative c' \new Voice = ""t"" { \voiceTwo c2 d } >>",
        @"\new Staff << \context Voice = ""s"" \relative c'' { \voiceOne c2 d }"
            + @" \new Voice = ""t"" \relative c' { \voiceTwo c2 d } >>")]
    [TestCase(
        @"\new Staff \transpose c d \relative c' \context Voice { c4 d }",
        @"\new Staff \new Voice \transpose c d \relative c' { c4 d }")]
    // In itself, or without a name, a \context Voice changes nothing
    [TestCase(
        @"\new Staff \new Voice = ""m"" \relative c' \context Voice = ""m"" { c2 d }",
        @"\new Staff \new Voice = ""m"" \relative c' { c2 d }")]
    [TestCase(
        @"\new Staff \new Voice = ""m"" { c'4( \context Voice = m { d') e' } f' }",
        @"\new Staff \new Voice = ""m"" { c'4( d') e' f' }")]
    [TestCase(
        @"\new Staff { c'4( \context Voice { d') e' } f' }", @"\new Staff { c'4( d') e' f' }")]
    [TestCase(
        @"\new Staff { \context Voice = m { c'4( } \context Voice = m { d') }"
            + @" \context Voice = m \relative c' { e } }",
        @"\new Staff { c'4( d') e' }")]
    // In a score or a piano each one has a staff of its own
    [TestCase(
        @"\new Voice = ""m"" { e''2 } \context Voice = ""n"" { c'2 }",
        @"\new Staff \new Voice = ""m"" { e''2 } \new Staff \new Voice = ""n"" { c'2 }")]
    [TestCase(
        @"\relative c' \context Voice = ""m"" { e2 } \new Lyrics \lyricsto ""m"" { la }",
        @"\new Staff \new Voice = ""m"" \relative c' { e2 } \new Lyrics \lyricsto ""m"" { la }")]
    [TestCase(
        @"\new PianoStaff \with { instrumentName = ""P"" } << \new Voice { e''2 } \new Staff ="
            + @" ""l"" \with { shortInstrumentName = ""L"" } \new Voice { c'2 } >>",
        @"\new PianoStaff \with { instrumentName = ""P"" } << \new Staff { e''2 } \new Staff"
            + @" \with { shortInstrumentName = ""L"" } { c'2 } >>")]
    public void PlacesOfVoices(string one, string other)
    {
        CheckSame(one, other);
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("Event::"));
    }

    [TestCase("c'4 << e' g'8 >>",
        "1:35: notes of one voice at the same time are equally long: write \\\\ between two"
            + @" voices, as in << { c'4 } \\ { e8 f } >>")]
    [TestCase("c'4 << r g' >>", "1:32: " + OneChord)]
    [TestCase(@"c'4 << s\f s\p >>", "1:36: " + OneChord)]
    [TestCase("c'4 << c' c' >>", "1:35: C4 is already in this chord")]
    [TestCase("c'4 << <c'-1 e'> g' >>",
        "1:32: write all notes of this chord in one < >, like <c' e' g'>4")]
    [TestCase(@"\relative c' { c4 << <c e> g' >> }",
        "1:46: write all notes of this chord in one < >, like <c' e' g'>4")]
    // Here each of them would be drawn beside the other one
    [TestCase("<< e'4 g' >>", "1:25: " + NoVoice)]
    [TestCase(@"<< { c''4 } \\ { c' } >> << e' g' >>", "1:50: " + NoVoice)]
    [TestCase(@"<< { a'4 } \\ { c' } { e' } >>",
        @"1:39: each \\ is between two voices, as in << { c'4 } \\ { e4 } \\ { g4 } >>")]
    public void NotesThatAreNoChord(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff << \new Voice = ""a"" { c'2 }"
            + @" \new Voice { << d'2 \context Voice = ""a"" { e'2 } >> } >>",
        @"1:80: a \context Voice = ""a"" goes on with what started on line 1: write all of its"
            + " music there, or give this one a name of its own")]
    [TestCase(
        @"\context Voice = ""a"" { e''2 } \context Voice = ""a"" { c'2 }",
        @"1:59: the voice on line 1 is ""a"" already: each needs a name of its own")]
    public void VoicesThatGoOn(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
