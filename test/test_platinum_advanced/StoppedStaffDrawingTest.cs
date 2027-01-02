using NUnit.Framework;

/// <summary>Staves whose lines stop and start again</summary>
[TestFixture]
public class StoppedStaffDrawingTest : DrawingTest
{
    // Without lines a staff has no barlines either, but the one where they stop or start is there
    [TestCase("b'4 b' b' b' b'1", "(x x x x | |)")]
    [TestCase(@"b'4 b' \stopStaff b' b' b' b' \startStaff b' b'", "(x x) x x x x (x x |)")]
    [TestCase(@"b'4 b' b' b' \stopStaff b' b' b' b'", "(x x x x |) x x x x")]
    [TestCase(@"\stopStaff b'4 b' b' b' \startStaff b' b' b' b'", "x x x x (| x x x x |)")]
    [TestCase(@"b'4 \stopStaff b' b' b' \bar ""||"" \startStaff b'1", "(x) x x x (| | |)")]
    [TestCase(@"b'4 b' \stopStaff \bar ""||"" b' b'", "(x x | |) x x")]
    [TestCase(@"b'4 \stopStaff b' \startStaff \bar ""||"" b' b'", "(x) x (| | x x |)")]
    // A clef is on the lines that start with it, and still on those that stop there
    [TestCase(@"\stopStaff b'4 b' \startStaff \clef bass d d", "x x (clef x x |)")]
    [TestCase(@"b'4 b' \stopStaff \clef bass d d", "(x x clef) x x")]
    [TestCase(@"b'4 b' b' b' \stopStaff \clef bass d1", "(x x x x clef |)")]
    [TestCase(@"\stopStaff b'4 b' b' b' \startStaff \clef bass d1", "x x x x (clef | |)")]
    // At the same place the lines go on; the notes of an upper voice have stems up, and are not
    // counted here
    [TestCase(@"b'4 b' \startStaff \stopStaff b' b'", "(x x x x |)")]
    [TestCase(@"b'4 \startStaff b' \stopStaff \stopStaff b' b'", "(x x) x x")]
    [TestCase(@"<< { b'4 \stopStaff b' } \\ { s4 \startStaff s } >> b' b'", "(x x |)")]
    [TestCase(
        @"b'4 b' \stopStaff b' b' \break b' b' \startStaff b' b'",
        "(x x) x x, x x (x x |)")]
    [TestCase(@"\stopStaff b'4 b' b' b' \break \startStaff b'1", "(|)")]
    public void LinesStopAndStart(string music, string expected)
    {
        Assert.That(
            DrawScore(new StaffLineReader(), @"\new Staff { \clef treble " + music + " }"),
            Is.EqualTo(expected));
    }

    // Barlines go through a staff without lines from the one over it to the one under it
    [TestCase("StaffGroup", "| (| x x x x |) x x x x | x x x x (| x)")]
    [TestCase("ChoirStaff", "| (| x x x x |) x x x x x x x x (| x)")]
    public void OtherStavesKeepTheirLines(string group, string expected)
    {
        const string Bar = " b'4 b' b' b'";
        const string All = @"\new Staff { \clef treble" + Bar + Bar + Bar + " b' }";
        const string Stopped = @"\new Staff { \clef treble" + Bar + @" \stopStaff" + Bar + Bar
            + @" \startStaff b' }";
        // The first two are the bracket and the line at the start
        const string Other = "| (| x x x x | x x x x | x x x x | x)";
        string score = @"\new " + group + " << " + All + Stopped + All + " >>";
        Assert.That(
            DrawScore(new StaffLineReader(), score),
            Is.EqualTo(Other + ", " + expected + ", " + Other));
    }

    [TestCase("r1", "r1", "start 22; brace 22; end 22; apart 9 9")]
    [TestCase(@"\stopStaff r1", "r1", "start 13; brace 13; end 13; apart 9 9")]
    [TestCase("r1", @"\stopStaff r1", "start 13; brace 13; end 13; apart 9 9")]
    [TestCase(@"\stopStaff r1", @"\stopStaff r1", "start ; brace ; end 4; apart 9 9")]
    public void SignsInFrontAreAroundStavesWithLines(string upper, string lower, string expected)
    {
        Assert.That(
            JoinScore(
                @"\new PianoStaff << \new Staff { \clef bass " + upper
                    + @" } {} \new Staff { \clef bass " + lower + " } >>"),
            Is.EqualTo(expected));
    }

    // Another staff is only there for as long as its own music, with a clef in front of the barline
    [TestCase(
        @"b'4 b' b' b' << { b'4 b' b' b' } \new Staff { b'4 b' b' b' } >> b'4 b' b' b'",
        "(x x x x | x x x x | x x x x |), (clef | x x x x |)")]
    [TestCase(
        @"b'4 << { b'4 b' } \new Staff { b'4 b' } >> b'", "(x x x x |), (clef x x)")]
    // It may end before the notes that it is played with
    [TestCase(
        @"b'4 << { b'4. b'8 b'4 } \new Staff { b'4 } >>", "(x x x |), (clef x)")]
    // It has a large clef when it is there from the start of a system on, and none before that
    [TestCase(
        @"b'4 b' b' b' \break << { b'1 } \new Staff { b'4 b' b' b' } >> b'1",
        "(x x x x |), (| | |), (| x x x x |)")]
    [TestCase(@"<< { b'1 } \new Staff { b'4 } >> b'1", "(| | |), (| x)")]
    // Without a clef, as an ossia has it
    [TestCase(
        @"b'1 << { b'4 b' } \new Staff \with { \omit Clef } { b'4 b' } >> b' b'",
        "(| x x x x |), (| x x)")]
    // Over the staff that it starts in
    [TestCase(
        @"b'1 << { b'1 } \new Staff \with { alignAboveContext = ""it"" } { b'4 b' b' b' } >>",
        "(clef | x x x x |), (| |)")]
    public void StavesComeAndGo(string music, string expected)
    {
        Assert.That(
            DrawScore(
                new StaffLineReader(), @"\new Staff = ""it"" { \clef treble " + music + " }"),
            Is.EqualTo(expected));
    }

    // A staff ends with its own music, also inside a bar, and is not in the lines after that
    [TestCase(@"\new Staff { b'1 } \new Staff { b'1 b' }", "(| |), (| | |)")]
    [TestCase(@"\new Staff { b'4 b' } \new Staff { b'4 b' b' b' }", "(| x x), (| x x x x |)")]
    [TestCase(
        @"\new Staff { b'1 b' } \new Staff { b'1 \break b' \break b' }",
        "(| |), (| |), (| |), (| |), (|)")]
    [TestCase(
        @"\new PianoStaff << \new Staff { b'1 } \new Staff { b'1 \break b' } >>",
        "(| |), (| |), (|)")]
    // Its lines are there from its start on, which a pickup has inside a bar
    [TestCase(
        @"\new Staff { \partial 4 b'4 b'1 } \new Staff { \partial 4 b'4 b'1 b' }",
        "(| x | |), (| x | | |)")]
    // Chord names that go on after it do not keep it
    [TestCase(
        @"\chords { c2 d e1 } \new Staff { b'4 b' } \new Staff { b'1 \break b' }",
        "(| x x), (| |), (|)")]
    // Silence is music too, and so are the notes of another staff that are on it
    [TestCase(@"\new Staff { b'1 s } \new Staff { b'1 \break b' }", "(| |), (| |), (| |), (| |)")]
    [TestCase(
        @"\new Staff = ""up"" { b'1 } \new Staff { b'1 \break \change Staff = ""up"" b'1 }",
        "(| |), (| |), (| |), (| |)")]
    public void StaffEndsWithItsMusic(string staves, string expected)
    {
        Assert.That(DrawScore(new StaffLineReader(), staves), Is.EqualTo(expected));
    }

    // It has the time signature of the others, and a key of its own
    [TestCase("3/4", "g \\major", "2 digit 3, 1 sharp, 1 G clef, 1 small G clef")]
    [TestCase("4/4", "c \\major", "2 common time, 0 sharp, 1 G clef, 1 small G clef")]
    public void StaffThatComesHasSignsOfItsOwn(string meter, string key, string expected)
    {
        string bar = meter == "3/4" ? "2." : "1";
        string others = @"\new Staff { \time " + meter + " c''" + bar + " << { c''" + bar
            + @" } \new Staff { \key " + key + " c''" + bar + " } >> c''" + bar + " }";
        Assert.That(DrawScore(new CountReader(expected), others), Is.EqualTo(expected));
    }
}
