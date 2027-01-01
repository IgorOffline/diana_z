using NUnit.Framework;

/// <summary>
/// How far notes are from each other, from their accidentals and from barlines
/// </summary>
public partial class NoteDrawingTest
{
    // The first quarter and the next one: farther apart where most bars have shorter notes
    [TestCase("d4 d d2", "2.9 spaces", Description = "only long notes")]
    [TestCase("d4 d d8 d d4", "3.6 spaces", Description = "eighths")]
    [TestCase("d4 d d16 d d d d4", "4.8 spaces", Description = "sixteenths")]
    public void ShortNotesMoveLongOnesApart(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each step is as much wider, and the shortest notes have this many of them
    [TestCase("shortest-duration-space = #3 d4 d d8 d d4", "4.8 spaces")]
    [TestCase("spacing-increment = #4 d4 d d2", "6.86 spaces")]
    [TestCase("spacing-increment = #1.2 d4 d d2", "2.9 spaces")]
    public void ScoreHasASpacingOfItsOwn(string music, string expected)
    {
        string staff = @"\new Staff { \clef bass \override Score.SpacingSpanner." + music + " }";
        Assert.That(DrawScore(new DistanceReader(), staff), Is.EqualTo(expected));
    }

    // It stands in the room that is there anyway, and only where there is too little it moves the
    // note
    [TestCase("d4 d d8 d d4", "3.6 spaces", Description = "no accidental")]
    [TestCase("d4 dis d8 d d4", "3.6 spaces", Description = "a sharp among eighths")]
    [TestCase("d4 dis d2", "3.2 spaces", Description = "a sharp among quarters")]
    [TestCase("d4 d d16 d d d d4", "4.8 spaces", Description = "no accidental among sixteenths")]
    [TestCase("d4 dis d16 d d d d4", "4.8 spaces", Description = "a sharp among sixteenths")]
    public void AccidentalStandsInTheRoomBeforeItsNote(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Quarters under shorter notes are as far apart as these need
    [TestCase("<< { b8 b b b b2 } \\\\ { d4 d d2 } >>", "4.8 spaces", Description = "eighths")]
    [TestCase("<< { b2 b } \\\\ { d4 d d2 } >>", "2.9 spaces", Description = "halves")]
    public void VoicesShareTheRoom(string notes, string expected)
    {
        Assert.That(Draw(new DistanceReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A note that fills its bar is farther from the barline before it
    [TestCase("d1 d1", "7.48")]
    [TestCase("d1 r2 d2", "9.2")]
    [TestCase("d1 d2 d2", "9.2")]
    public void LastBarIsAsWideAsItsNotesNeed(string notes, string expected)
    {
        Assert.That(Draw(new LastBarReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A new clef of one staff stands under the notes of the other one, which stay where they are
    [TestCase("g2 g", Description = "no clef")]
    [TestCase(@"g2 \clef treble g'", Description = "a clef inside the bar")]
    public void ClefMovesNoNotesOfAnotherStaff(string left)
    {
        Assert.That(
            DrawScore(new NoteRoomReader("quarter stem down"), TwoStaves("d''4 d'' d'' d''", left)),
            Is.EqualTo("2174"));
    }

    // It is right in front of its own note, a little farther away where there is less room
    [TestCase("d''4 d'' d'' d''", @"b2 \clef treble a'2", "half stem up", "1.9")]
    [TestCase("d''2 d''", @"b2 \clef treble a'2", "half stem up", "2.2")]
    public void ClefIsNextToItsNote(string right, string left, string note, string expected)
    {
        Assert.That(
            DrawScore(new SmallClefReader(note), TwoStaves(right, left)), Is.EqualTo(expected));
    }

    // Two bars of rest in one column stay in one line when only one of them has a clef after it
    [TestCase("R1 R1", "R1 R1")]
    [TestCase("R1 R1", @"R1 \clef treble R1")]
    public void RestsOfTwoStavesAreInOneLine(string right, string left)
    {
        Assert.That(
            DrawScore(new RestColumnReader(), TwoStaves(right, left)), Is.EqualTo("2 columns"));
    }

    private static string TwoStaves(string right, string left)
    {
        return @"\new Staff { " + right + @" } \new Staff { \clef bass " + left + " }";
    }
}
