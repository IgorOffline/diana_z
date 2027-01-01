using NUnit.Framework;

/// <summary>Several staves, such as those of a piano, and notes that go from one to another
/// </summary>
[TestFixture]
public class StaffDrawingTest : DrawingTest
{
    [TestCase("d1", "9 spaces", Description = "staves")]
    [TestCase(@"d1\p", "9 spaces", Description = "staves with a p")]
    public void StavesMoveApartToMakeRoomForWhatIsBetweenThem(string upper, string expected)
    {
        Assert.That(
            Draw(new StaffDistanceReader(), CMajor, "4/4", upper, "d1"),
            Is.EqualTo(expected));
    }

    [TestCase("", 2, "start 13; brace ; end 4 4; apart 9")]
    [TestCase("(0, 1)", 2, "start 13; brace 13; end 13; apart 9")]
    [TestCase("(1, 2)", 3, "start 22; brace 13; end 4 13; apart 9 9")]
    [TestCase("(0, 1)", 3, "start 23.5; brace 13; end 13 4; apart 9 10.5")]
    [TestCase("(0, 1), (2, 4)", 5, "start 41.5; brace 13 22; end 13 22; apart 9 10.5 9 9")]
    [TestCase("(0, 0)", 2, "start 14.5; brace ; end 4 4; apart 10.5")]
    public void OnlyTheLineAtTheStartJoinsAllStaves(string pianos, int staves, string expected)
    {
        Assert.That(JoinStaves(pianos, staves), Is.EqualTo(expected));
    }

    // A choir has a bracket, but no lines between its staves; other groups have both
    [TestCase(
        @"\new StaffGroup << {} {} >>", "start 13; brace ; bracket 13; end 13; apart 9")]
    [TestCase(
        @"\new ChoirStaff << {} {} >>", "start 13; brace ; bracket 13; end 4 4; apart 9")]
    // One staff needs neither, and there is more room after a group
    [TestCase(@"\new StaffGroup << {} >> {}", "start 14.5; brace ; end 4 4; apart 10.5")]
    [TestCase(
        @"{} \new StaffGroup << {} {} >> {}",
        "start 32.5; brace ; bracket 13; end 4 13 4; apart 9 9 10.5")]
    [TestCase(
        @"\new ChoirStaff << {} {} >> \new PianoStaff << {} {} >>",
        "start 32.5; brace 13; bracket 13; end 4 4 13; apart 9 10.5 9")]
    // The brace of a piano in a group goes in front of the bracket
    [TestCase(
        @"\new StaffGroup << {} \new PianoStaff << {} {} >> {} >>",
        "start 34; brace 13 outside of a bracket; bracket 34; end 34; apart 10.5 9 10.5")]
    [TestCase(
        @"\new ChoirStaff << {} \new PianoStaff << {} {} >> >>",
        "start 23.5; brace 13 outside of a bracket; bracket 23.5; end 4 13; apart 10.5 9")]
    public void BracketsJoinTheStavesOfAGroup(string staves, string expected)
    {
        Assert.That(JoinScore(staves), Is.EqualTo(expected));
    }

    // It makes no difference whether settings are beside the notes or among them; one of the
    // naturals is that of the c' in D major
    [TestCase(@"\new Staff { \key d \major c'1 \key f \major d' }")]
    [TestCase(@"\new Staff << { \key d \major s1 \key f \major s1 } { c'1 d' } >>")]
    [TestCase(
        @"\context Staff = up << { \key d \major s1 \key f \major } \new Voice { c'1 d' } >>")]
    public void SettingsBesideTheNotesAreDrawnAsUsual(string staves)
    {
        string expected = "2 sharp, 3 natural, 1 flat, 2 whole";
        Assert.That(DrawScore(new CountReader(expected), staves), Is.EqualTo(expected));
    }

    [TestCase(1, 2, "start 32.5; brace 13 outside of a bracket; bracket 13; end 4 13 4;"
        + " apart 9 9 10.5")]
    [TestCase(0, 1, "nothing is drawn", Description = "only a part of the piano")]
    [TestCase(2, 3, "nothing is drawn", Description = "only a part of the piano")]
    [TestCase(3, 4, "nothing is drawn", Description = "a staff that is not there")]
    [TestCase(3, 0, "nothing is drawn", Description = "from the bottom up")]
    public void GroupsWithWrongStavesAreNotDrawn(int first, int last, string expected)
    {
        Assert.That(JoinGroup(first, last), Is.EqualTo(expected));
    }

    // Where only the rhythm counts, all notes are on the one line, and nothing says how high they
    // are
    [TestCase("c4 e g b", "4 quarter stem up, 0 quarter stem down, 0 G clef")]
    [TestCase(@"\key d \major cis'2 bes", "0 sharp, 0 flat, 0 natural, 2 half stem up")]
    [TestCase(@"\clef bass c4 \clef alto c2.", "0 F clef, 0 C clef")]
    [TestCase("c8 c c c c2", "1 beam")]
    [TestCase(@"\stemDown c4 \stemNeutral c2.", "1 quarter stem down, 1 half stem up")]
    public void RhythmicStaffShowsNoPitches(string music, string expected)
    {
        Assert.That(DrawRhythm(new CountReader(expected), music), Is.EqualTo(expected));
    }

    [TestCase("c''1 c, g'", "whole", "whole: 0 0 0")]
    [TestCase("<c e g>1", "whole head", "whole head: 0 0 0")]
    [TestCase("r1 c", "whole rest", "whole rest: 0")]
    // A rest is as high as its note would be in the treble clef, whatever the clef is
    [TestCase(@"\clef bass a'4\rest c2.", "quarter rest", "quarter rest: -1")]
    public void RhythmicStaffHasOneLine(string music, string glyph, string expected)
    {
        Assert.That(DrawRhythm(new StepReader(glyph), music), Is.EqualTo(expected));
    }

    // On one or two lines a barline goes a space over and under them; between staves that are
    // joined it is as long as both and what is between them; the thickness of a line comes with it,
    // and at the end are the line at the start and the bracket
    [TestCase(@"\new RhythmicStaff { c1 c }", "2.09, 2.09, 2.09")]
    [TestCase(
        @"\new RhythmicStaff \with { \override StaffSymbol.line-count = #2 } { c1 }", "3.09, 3.09")]
    [TestCase(
        @"\new RhythmicStaff \with { \override StaffSymbol.line-count = #3 } { c1 }", "2.09, 2.09")]
    [TestCase(
        @"\new StaffGroup << \new RhythmicStaff { c1 } \new RhythmicStaff { c1 } >>",
        "11.09, 11.09, 9.09, 9.4")]
    [TestCase(@"\new RhythmicStaff { c1 } \new Staff { c'1 }", "2.09, 4.09, 2.09, 4.09, 11.09")]
    public void BarlinesOnFewLines(string staves, string expected)
    {
        Assert.That(DrawScore(new BarlineLengthReader(), staves), Is.EqualTo(expected));
    }

    private string DrawRhythm(IDrawingReader reader, string music)
    {
        return DrawScore(reader, @"\new RhythmicStaff { " + music + " }");
    }

    // Notes on the other staff go by its clef, 18 steps down, and so do rests, also after a barline
    // and after a new system starts
    [TestCase(
        @"c''4 \left c d \right e'",
        "s1",
        "quarter stem up: -15 0, quarter stem down: 5 -14",
        Description = "notes")]
    [TestCase(
        @"c''2. \left c4 | \break c4 r2.",
        "s1 s1",
        "quarter stem up: -15 -55, quarter stem down:",
        Description = "over a new system")]
    [TestCase(
        @"<< { c''4 \left e } \\ { c'4 c' } >> r2",
        "s1",
        "quarter stem up: 5 -17.6, quarter stem down: -2 -2",
        Description = "two voices")]
    public void NotesOnTheOtherStaff_StepQuarterStemUpAndQuarterStemDown(
        string rightHand, string leftHand, string expected)
    {
        Assert.That(
            DrawPiano(new StepReader("quarter stem up", "quarter stem down"), rightHand, leftHand),
            Is.EqualTo(expected));
    }

    [Test]
    public void NotesOnTheOtherStaff_OverABarline()
    {
        Assert.That(
            DrawPiano(
                new StepReader("half stem up", "half stem down"), @"c''2. \left c2 c'2.", "s1 s1"),
            Is.EqualTo("half stem up:, half stem down: 5 -8"));
    }

    [Test]
    public void EveryStaffHasAccidentalsOfItsOwn_TheSameNoteTwice()
    {
        Assert.That(
            DrawPiano(new CountReader("2 sharp"), @"fis'4 \left fis' fis' \right fis'", "s1"),
            Is.EqualTo("2 sharp"));
    }

    [Test]
    public void EveryStaffHasAccidentalsOfItsOwn_AfterTheOtherHand()
    {
        Assert.That(
            DrawPiano(new CountReader("1 sharp, 1 natural"), @"r2 \left f4 f4", "fis2 s2"),
            Is.EqualTo("1 sharp, 1 natural"));
    }

    [TestCase(@"\left gis1", "two columns", Description = "beside the other hand")]
    [TestCase(@"\left gis'1", "one column", Description = "far from the other hand")]
    public void EveryStaffHasAccidentalsOfItsOwn_CrossingSign(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingSignReader(), rightHand, "eis1"), Is.EqualTo(expected));
    }

    // Beams go between the staves when there is room for them, and otherwise on one side
    [TestCase(
        @"c''8 \left c \right c'' \left c r2",
        "down up down up with 1 of 1 beams between",
        Description = "far apart")]
    [TestCase(
        @"c''16 \left c c c r2.",
        "down up up up with 2 of 2 beams between",
        Description = "sixteenths")]
    [TestCase(
        @"e'8 \left d \right e' \left d r2",
        "down up down up with 1 of 1 beams between",
        Description = "just far enough")]
    [TestCase(
        @"e'8 \left e \right e' \left e r2",
        "up up up up with 0 of 1 beams between",
        Description = "too near")]
    [TestCase(
        @"b'8 \left b \right b' \left b r2",
        "down down down down with 0 of 1 beams between",
        Description = "too near, but higher")]
    [TestCase(
        @"<< { c'''4 c''' } \\ { c''8 \left c \right c'' \left c } >> r2",
        "down down down down with 0 of 1 beams between",
        Description = "one of two voices")]
    public void BeamsBetweenStaves(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingBeamReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    [TestCase(@"c''8 \left c \right c'' \left c r2", "9 spaces", Description = "room for a beam")]
    [TestCase(@"c''2( \left c)", "9 spaces", Description = "room for a slur")]
    [TestCase(@"\left c'''1", "more than 9 spaces", Description = "room for a high note")]
    public void StavesDoNotMoveApartForBeams(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new StaffDistanceReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    // Marks are around the staff that their note is on, and a hairpin under the lower one of two
    [TestCase(@"c''2 \left c\fermata\p", "fermata between, p under", Description = "marks")]
    [TestCase(
        @"c''2\fermata\p \left c",
        "fermata over, p between",
        Description = "marks on the right staff")]
    [TestCase(@"c''2\p\< \left c\!", "p under", Description = "a hairpin")]
    [TestCase(@"\tuplet 3/2 { c''8 \left c c } r2.", "triplet between", Description = "a triplet")]
    [TestCase(
        @"\tupletUp \tuplet 3/2 { c''8 \left c c } r2.",
        "triplet over",
        Description = "a triplet over both staves")]
    [TestCase(
        @"\tupletDown \tuplet 3/2 { c''8 \left c c } r2.",
        "triplet under",
        Description = "a triplet under both staves")]
    public void MarksOfNotesOnTheOtherStaff(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingMarkReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    [TestCase(1, "start 13; brace ; end 4 4; apart 9")]
    [TestCase(2, "nothing is drawn")]
    public void ScoreHasToHaveTheStaffThatANoteGoesTo(int staff, string expected)
    {
        Assert.That(DrawNoteOnStaff(staff), Is.EqualTo(expected));
    }

    // A stem that points away from the other staff keeps the whole beam on one side
    [TestCase(
        @"c''8 \left \stemUp c \right \stemNeutral c'' \left c r2",
        "down up down up with 1 of 1 beams between",
        Description = "stem into the gap")]
    [TestCase(
        @"c''8 \left \stemDown c \right \stemNeutral c'' \left c r2",
        "down down down down with 0 of 1 beams between",
        Description = "stem away from the gap")]
    public void StemThatPointsAwayFromTheOtherStaff(string rightHand, string expected)
    {
        Assert.That(DrawPiano(new CrossingBeamReader(), rightHand, "s1"), Is.EqualTo(expected));
    }

    // Pianos that are not in order, or have staves that are not there
    [TestCase("(2, 3), (0, 1)", 4, "nothing is drawn")]
    [TestCase("(0, 1), (1, 2)", 3, "nothing is drawn")]
    [TestCase("(1, 0)", 2, "nothing is drawn")]
    [TestCase("(1, 2)", 2, "nothing is drawn")]
    public void PianosWithWrongStavesAreNotDrawn_JoinStaves(
        string pianos, int staves, string expected)
    {
        Assert.That(JoinStaves(pianos, staves), Is.EqualTo(expected));
    }

    [Test]
    public void PianosWithWrongStavesAreNotDrawn_StavesFarApart()
    {
        Assert.That(
            Draw(new StaffDistanceReader(), CMajor, "4/4", @"c,1\p", "a'1"),
            Is.EqualTo("more than 9 spaces"));
    }
}
