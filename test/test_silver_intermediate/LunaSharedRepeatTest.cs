using NUnit.Framework;

namespace Diana.Test;

/// Repeats that are written in only one staff, and are for all of them
[TestFixture]
public class LunaSharedRepeatTest : LunaTranslatorTest
{
    private const string Repeated = @"\repeat volta 2 { c''1 d'' } e''";
    private const string WithEndings =
        @"c''1 \repeat volta 2 { d'' } \alternative { { e'' } { f'' } }";

    static readonly TestCaseData[] pairs = new TestCaseData[]
    {
        // Each pair looks the same: the second one has the repeat written in both staves
        new TestCaseData(Repeated, "c'1 d' e'", @"\repeat volta 2 { c'1 d' } e'"),
        new TestCaseData(Repeated, "c'1 d'", @"\repeat volta 2 { c'1 d' }"),
        new TestCaseData(
            Repeated, @"\clef bass c'1 | d' | \key d \major e'",
            @"\clef bass \repeat volta 2 { c'1 | d' | } \key d \major e'"),
        new TestCaseData(Repeated, @"\grace d'8 c'1 d' \grace d'8 e'1",
            @"\repeat volta 2 { \grace d'8 c'1 d' } \grace d'8 e'1"),
        // Only R and s are cut
        new TestCaseData(Repeated, "R1*3", @"\repeat volta 2 { R1*2 } R1"),
        new TestCaseData(Repeated, "s1*3", @"\repeat volta 2 { s1*2 } s1"),
        new TestCaseData(WithEndings, "R1*4", @"R1 \repeat volta 2 { R1 } \alternative { { R1 } { R1 } }"),
        new TestCaseData(Repeated, @"<< { c''1 d'' e'' } \\ { c'1~ c' R } >>",
            @"\repeat volta 2 { << { c''1 d'' } \\ { c'1~ c' } >> } << { e''1 } \\ { R1 } >>"),
        new TestCaseData(Repeated, @"<< { \stemUp c''1( d'' e'') } \\ { c'1 d' e' } >>",
            @"<< { \repeat volta 2 { \stemUp c''1( d'' } e'') } \\ { c'1 d' e' } >>"),
        new TestCaseData(
            Repeated,
            @"<< { \voiceOne c''1 d'' e'' } \new Voice { \voiceTwo c' d' e' } >> \oneVoice",
            @"<< { \voiceOne \repeat volta 2 { c''1 d'' } e'' } \new Voice { \voiceTwo c' d' e' } >>"
                + @" \oneVoice"),
        new TestCaseData(WithEndings, @"c'1 << { d''1 e'' f'' } \\ { d' e' f' } >>",
            @"c'1 << { \repeat volta 2 { d''1 } \alternative { { e'' } { f'' } } } \\ { d' e' f' } >>"),
        new TestCaseData(WithEndings, @"c'1 d'\( e' f'\)",
            @"c'1 \repeat volta 2 { d'\( } \alternative { { e' } { f'\) } }"),
        new TestCaseData(@"\repeat segno 2 { c''1 d'' } e''", "c'1 d' e'", @"\repeat segno 2 { c'1 d' } e'"),
    };

    [TestCaseSource(nameof(pairs))]
    public void RepeatInTheFirstStaff(string withRepeat, string without, string same)
    {
        string first = @"\new Staff { " + withRepeat + @" } \new Staff { ";
        CheckSame(first + without + " }", first + same + " }");
    }

    [TestCaseSource(nameof(pairs))]
    public void RepeatInTheLastStaff(string withRepeat, string without, string same)
    {
        string last = @" } \new Staff { " + withRepeat + " }";
        CheckSame(@"\new Staff { " + without + last, @"\new Staff { " + same + last);
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase("c'2 d'1 e'2 f'1",
        @"\repeat volta 2 { c''1 } d'' e''",
        "1:56: a note, rest or tuplet of another voice or staff goes on over a repeat sign of this"
            + @" \repeat: it must end there")]
    [TestCase("c'1", Repeated,
        "1:44: staff 1 ends in the middle of this repeat, which is for all staves: fill it up with"
            + " rests, or with s for silence")]
    [TestCase(@"c'1 << { d'1 } \new Staff { g'1 } >> e'1", Repeated,
        "1:40: another staff has a repeat at the same time, which is for all staves, and a staff"
            + " cannot start in the middle of one")]
    [TestCase(@"c'1 d' \time 3/4 e'2. s4 f'1", WithEndings,
        @"1:32: among the endings only the one of just the last pass can have a \time")]
    public void RepeatThatDoesNotFit(string without, string withRepeat, string expected)
    {
        string score = @"\new Staff { " + without + @" } \new Staff { " + withRepeat + " }";
        Assert.That(TranslateScore(score), Is.EqualTo(expected));
    }
}
