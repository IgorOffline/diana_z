using NUnit.Framework;

namespace Diana.Test;

/// A \context Staff or \context Voice that comes after another one of the same name, and the first
/// of several voices, which goes on after them
[TestFixture]
public class LunaContextAgainTest : LunaTranslatorTest
{
    private const string First = @"\new Staff { c''2 << { c''4 } { \context Voice = ""a"" ";

    private const string Again = @" << { c''4 } { \context Voice = ""a"" ";

    private const string GoesOn =
        @"a \context Voice = ""a"" goes on with what started on line 1: write all of its music"
        + " there, or give this one a name of its own";

    private const string NeedsOneVoice =
        @"write \oneVoice after this >>, as the voice in the first { } goes on: <<"
        + @" { \voiceOne c''4 } \new Voice { \voiceTwo e'4 } >> \oneVoice";

    [TestCase(
        @"\new Staff { \clef bass \context Staff << \new Voice { c1 } \new Voice { e,1 } >> }",
        "clef: Clef::BASS, " + CMajor + " " + FourFour + " C3 Whole with {E2 Whole}")]
    [TestCase(
        @"\new Staff { \time 4/4 \context Staff { g'1 } }",
        InC + "G4 Whole")]
    [TestCase(
        @"\new Staff { g'1 \set Staff.midiInstrument = ""flute"" }",
        InC + "G4 Whole")]
    [TestCase(
        @"\new Staff << { \time 4/4 } \context Staff \relative c'' { g1 } >>",
        InC + "G4 Whole in 4/4")]
    [TestCase(
        @"\new Staff = ""up"" << \context Staff = ""up"" { c'1 } >>", InC + "C4 Whole")]
    public void StaffInItself(string staff, string expected)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(expected));
    }

    // In each of these a voice is there already, or there are notes after it, which would not be in
    // the same voice
    [TestCase(@"\new Staff { c'2 \context Staff { e'2 } }", "1:38")]
    [TestCase(@"\new Staff { \stemUp \context Staff { e'2 } }", "1:42")]
    [TestCase(@"\new Staff { \context Staff { e'2 } e'2 }", "1:34")]
    [TestCase(@"\new Staff { \context Staff << { e'2 } { c'2 } >> }", "1:34")]
    [TestCase(@"\new Staff << \new Voice { e'2 } \context Staff { c'2 } >>", "1:54")]
    public void StaffThatGoesOn(string staff, string place)
    {
        Assert.That(TranslateScore(staff), Is.EqualTo(
            place + @": a \context Staff goes on with what started on line 1: write all of its"
            + @" music there, or \new Staff for another one"));
    }

    // After a note, a rest or a silence the first "a" is over
    [TestCase("c''4", "C5 Quarter")]
    [TestCase("r4", "- Quarter")]
    [TestCase("s4", "s Quarter")]
    [TestCase(@"\skip 4", "s Quarter")]
    [TestCase("<< { c''4 } { \\new Voice { a'4 } } >>", "C5 Quarter with {A4 Quarter}")]
    public void VoiceThatHasEnded(string between, string expected)
    {
        string staff =
            First + @"{ \stemUp e'4 } } >> " + between + Again + "{ e'4 } } >> }";
        Assert.That(
            TranslateScore(staff),
            Is.EqualTo(
                InC + "C5 Half, C5 Quarter with {E4 Quarter stem (above)}, " + expected
                    + ", C5 Quarter with {E4 Quarter}"));
    }

    // Right after a barline its own \stemDown is all that it needs
    [Test]
    public void VoiceAfterABarline()
    {
        string staff =
            First + @"{ \stemDown e'4( f') } } >> |" + Again + @"{ \stemDown e'4 } } >> }";
        Assert.That(
            TranslateScore(staff),
            Is.EqualTo(
                InC + "C5 Half, C5 Quarter with {E4 Quarter stem (below)(,"
                    + " F4 Quarter) stem (below)}, s Quarter,"
                    + " C5 Quarter with {E4 Quarter stem (below)}"));
    }

    [TestCase(@"{ \stemUp e'4 e' } } >> |" + Again + "{ e'4 } } >> }", "1:114: " + GoesOn)]
    [TestCase(@"{ \slurUp e'4 e' } } >> |" + Again + @"{ \stemUp e'4 } } >> }", "1:114: " + GoesOn)]
    [TestCase(@"{ e'4 } } >>" + Again + @"{ \stemUp e'4 } } >> }", "1:101: " + GoesOn)]
    [TestCase(
        @"{ \stemUp e'4 } } >> \grace d''8" + Again + "{ e'4 } } >> }", "1:121: " + GoesOn)]
    [TestCase(
        @"{ e'4 } } >> c''4" + Again + @"{ e'4 } } >> } \new Lyrics \lyricsto ""a"" { la }",
        "1:106: " + GoesOn)]
    public void VoiceThatGoesOn(string music, string expected)
    {
        Assert.That(TranslateScore(First + music), Is.EqualTo(expected));
    }

    // The first voice goes on with its \stemUp, for example, and needs no \oneVoice
    [TestCase(
        @"c''4 << { c''4( } \new Voice { f'4 } >> b') c''",
        "C5 Quarter, C5 Quarter( with {F4 Quarter}, B4 Quarter), C5 Quarter")]
    [TestCase(
        @"c''4 << { \stemUp c''4 } \new Voice { f'4 } >> c'' \stemNeutral c''",
        "C5 Quarter, C5 Quarter stem (above) with {F4 Quarter}, C5 Quarter stem (above),"
            + " C5 Quarter")]
    [TestCase(
        @"c''4 << { \stemUp c''4 } \new Voice { f'4 } >> \oneVoice c'' c''",
        "C5 Quarter, C5 Quarter stem (above) with {F4 Quarter}, C5 Quarter, C5 Quarter")]
    [TestCase(
        @"c''4 << { \stemUp c''4 \once \stemDown } \new Voice { f'4 } >> c'' c''",
        "C5 Quarter, C5 Quarter stem (above) with {F4 Quarter}, C5 Quarter stem (below),"
            + " C5 Quarter stem (above)")]
    public void FirstVoiceGoesOn(string music, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(InC + expected));
    }

    // The voice around them goes on in the one with its name, and the others are as between \\
    [TestCase(
        @"c''4( << \context Voice = ""x"" { \voiceOne d''4) } \\ { e'4 } >> \oneVoice c''2",
        "C5 Quarter(, D5 Quarter) with {E4 Quarter}, C5 Half")]
    [TestCase(
        @"c''4 << \context Voice = ""x"" { d''4 } \new Voice { \voiceTwo e'4 } >> c''2",
        "C5 Quarter, D5 Quarter with {E4 Quarter}, C5 Half")]
    [TestCase(
        @"c''4 << \context Voice = ""x"" { \voiceOne d''4 } \\ { e' } \\ { b' } >> \oneVoice c''2",
        "C5 Quarter, D5 Quarter with {E4 Quarter} with {B4 Quarter}, C5 Half")]
    [TestCase(
        @"c''4 << \context Voice = ""x"" { \voiceOne d''4 \oneVoice } \\ { e'4~ } >>"
            + @" << \context Voice = ""x"" { \voiceOne d''4 } \\ { e'4 } >> \oneVoice c''",
        "C5 Quarter, D5 Quarter with {E4 Quarter~}, D5 Quarter with {E4 Quarter}, C5 Quarter")]
    public void VoiceThatGoesOnBesideOthers(string music, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff \new Voice = ""x"" { " + music + " }"),
            Is.EqualTo(InC + expected));
    }

    // Those between \\ go on in the next << >> right after them, with their slurs and ties
    [TestCase(@"<< { c''4( } \\ { e'4~ } >> << { d''4) } \\ { e'4 } >>",
        "C5 Quarter( with {E4 Quarter~}, D5 Quarter) with {E4 Quarter}")]
    [TestCase(@"<< { c''4 } \\ { e'4( } >> << { d''4 } \\ { f'4 } >> << { c''4 } \\ { e'4) } >>",
        "C5 Quarter with {E4 Quarter(}, D5 Quarter with {F4 Quarter}, C5 Quarter with"
            + " {E4 Quarter)}")]
    public void VoicesRightAfterOthers(string music, string expected)
    {
        Assert.That(
            TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(InC + expected));
    }

    [TestCase(@"<< { c''4 } \\ { e'4( } >> g'4 << { d''4 } \\ { f'4) } >>",
        "1:45: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase(@"<< { c''4 } \\ { e'4 } \\ { g'4~ } >> << { d''4 } \\ { g'4 } >>",
        "1:56: this ~ ties to nothing: a note of the same pitch must follow")]
    public void VoicesNotRightAfterOthers(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }

    // At the start of a staff the notes after the >> are in another voice
    [TestCase(@"<< { \stemUp c''4 } \new Voice { f'4 } >> c''", "1:64: " + NeedsOneVoice)]
    [TestCase(@"c''4 << { \voiceOne c''4 } \new Voice { f'4 } >> c''", "1:71: " + NeedsOneVoice)]
    public void OneVoiceIsNeeded(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }
}
