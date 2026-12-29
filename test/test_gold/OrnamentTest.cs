using NUnit.Framework;

/// <summary>The notes of trills, mordents and turns</summary>
[TestFixture]
public class OrnamentTest : MusicTest
{
    [Test]
    public void SignsThatAreNotOrnamentsAreOnlyDrawn()
    {
        Assert.That(
            Play(@"d4\open e4\stopped"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    [Test]
    public void EachNoteOfAnOrnamentEndsWhenTheNextOneStarts_Play()
    {
        Assert.That(
            Play(@"d4\mordent e"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 48, off 48, on 50, off 50, on 52, off 52;"
                    + " waits for 0.1, 0.2, 1, 2"));
    }

    [TestCase(@"d4\bachschleifer", "47 at 0, 48 at 0.1, 50 at 0.2")]
    [TestCase(@"d4\prall", "50 at 0, 52 at 0.1, 50 at 0.2")]
    [TestCase(@"d4\turn", "52 at 0, 50 at 0.1, 48 at 0.2, 50 at 0.3")]
    [TestCase(@"d4\haydnturn", "52 at 0, 50 at 0.1, 48 at 0.2, 50 at 0.3")]
    [TestCase(@"d4\reverseturn", "48 at 0, 50 at 0.1, 52 at 0.2, 50 at 0.3")]
    [TestCase(@"d4\slashturn", "48 at 0, 50 at 0.1, 52 at 0.2, 50 at 0.3")]
    [TestCase(@"d4\prallprall", "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4")]
    [TestCase(
        @"d4\prallmordent",
        "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4, 48 at 0.5, 50 at 0.6")]
    [TestCase(@"d4\upprall", "48 at 0, 50 at 0.1, 52 at 0.2, 50 at 0.3, 52 at 0.4, 50 at 0.5")]
    [TestCase(
        @"d4\downprall",
        "52 at 0, 50 at 0.1, 48 at 0.2, 50 at 0.3, 52 at 0.4, 50 at 0.5, 52 at 0.6, 50 at 0.7")]
    [TestCase(
        @"d2\upmordent",
        "48 at 0, 50 at 0.1, 52 at 0.2, 50 at 0.3, 52 at 0.4, 50 at 0.5, 48 at 0.6, 50 at 0.7")]
    [TestCase(
        @"d2\downmordent",
        "52 at 0, 50 at 0.1, 48 at 0.2, 50 at 0.3, 52 at 0.4, 50 at 0.5, 52 at 0.6, 50 at 0.7,"
            + " 48 at 0.8, 50 at 0.9")]
    [TestCase(@"d4\prallup", "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4, 52 at 0.9")]
    [TestCase(@"d4\pralldown", "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4, 48 at 0.9")]
    public void EachNoteOfAnOrnamentEndsWhenTheNextOneStarts_StruckNotes(
        string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    [TestCase(@"d4~\pralldown d", "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4")]
    [TestCase(@"d4\lineprall", "52 at 0, 50 at 0.3, 52 at 0.4, 50 at 0.5, 52 at 0.6, 50 at 0.7")]
    public void NothingComesAtTheEndOfANoteThatATieHoldsOn(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\tempo 4 = 120 d4\prall", "50 at 0, 52 at 0.1, 50 at 0.2")]
    [TestCase(@"d16\turn", "52 at 0, 50 at 0.0625, 48 at 0.125, 50 at 0.1875")]
    [TestCase(@"d8\staccato\turn", "52 at 0, 50 at 0.0625, 48 at 0.125, 50 at 0.1875")]
    public void OrnamentsAreAsFastInAnyTempo(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    // A trill fills its note, up to the grace notes at its end, and ends with the note itself
    [TestCase(@"d8\trill", "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4")]
    [TestCase(@"d16\trill", "50 at 0, 52 at 0.08333, 50 at 0.16667")]
    [TestCase(@"\tempo 4 = 480 d8\trill", "50 at 0, 52 at 0.02083, 50 at 0.04167")]
    [TestCase(
        @"\afterGrace d8\trill { c16 }", "50 at 0, 52 at 0.14792, 50 at 0.29583, 48 at 0.44375")]
    public void TrillFillsItsNote(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"d16~\trill d16 e",
        "50 at 0, 52 at 0.08333, 50 at 0.16667, 52 at 0.33333, 50 at 0.41667, 52 at 0.5")]
    [TestCase(
        @"d16\startTrillSpan e f\stopTrillSpan",
        "50 at 0, 52 at 0.08333, 50 at 0.16667, 52 at 0.25, 53 at 0.33333, 52 at 0.41667,"
            + " 53 at 0.5")]
    public void TrillGoesOnThroughATie(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    // The one that the music gives it, also a lower one, but only for the note that it starts on
    [TestCase(
        @"\pitchedTrill d16\startTrillSpan ees c\stopTrillSpan",
        "50 at 0, 51 at 0.08333, 50 at 0.16667, 48 at 0.25")]
    [TestCase(
        @"\pitchedTrill d16\startTrillSpan b, c\stopTrillSpan",
        "50 at 0, 47 at 0.08333, 50 at 0.16667, 48 at 0.25")]
    [TestCase(
        @"\pitchedTrill d16\startTrillSpan g d e\stopTrillSpan",
        "50 at 0, 55 at 0.08333, 50 at 0.16667, 50 at 0.25, 55 at 0.33333, 50 at 0.41667,"
            + " 52 at 0.5")]
    [TestCase(
        @"\pitchedTrill d16\startTrillSpan ees c d e\stopTrillSpan",
        "50 at 0, 51 at 0.08333, 50 at 0.16667, 48 at 0.25, 50 at 0.33333, 48 at 0.41667,"
            + " 50 at 0.5, 51 at 0.58333, 50 at 0.66667, 52 at 0.75")]
    [TestCase(
        @"\pitchedTrill d16~\startTrillSpan ees d\stopTrillSpan c",
        "50 at 0, 51 at 0.08333, 50 at 0.16667, 51 at 0.33333, 50 at 0.41667, 48 at 0.5")]
    [TestCase(
        @"\pitchedTrill <c d>16\startTrillSpan ees c\stopTrillSpan",
        "48 at 0, 50 at 0, 51 at 0.08333, 50 at 0.16667, 48 at 0.25")]
    [TestCase(
        @"\pitchedTrill d16\startTrillSpan ees d\stopTrillSpan\trill c",
        "50 at 0, 51 at 0.08333, 50 at 0.16667, 50 at 0.25, 51 at 0.33333, 50 at 0.41667,"
            + " 48 at 0.5")]
    [TestCase(
        @"\pitchedTrill d16\startTrillSpan ees d\stopTrillSpan d8\prall",
        "50 at 0, 51 at 0.08333, 50 at 0.16667, 50 at 0.25, 50 at 0.5, 51 at 0.6, 50 at 0.7")]
    public void TrillPlaysItsSecondNote(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    // The notes next to it are those of the key, unless the bar has had them otherwise
    [TestCase(@"\key d \major e4\prall", "52 at 0, 54 at 0.1, 52 at 0.2")]
    [TestCase(@"\key c \minor d4\prall", "50 at 0, 51 at 0.1, 50 at 0.2")]
    [TestCase(@"c4 \key d \major e\prall", "48 at 0, 52 at 1, 54 at 1.1, 52 at 1.2")]
    [TestCase(@"fis4 e\prall", "54 at 0, 52 at 1, 54 at 1.1, 52 at 1.2")]
    [TestCase(@"fis1 e4\prall", "54 at 0, 52 at 4, 53 at 4.1, 52 at 4.2")]
    [TestCase(@"b4\prall", "59 at 0, 60 at 0.1, 59 at 0.2")]
    [TestCase(@"c'4\mordent", "60 at 0, 59 at 0.1, 60 at 0.2")]
    public void NotesNextToAnOrnamentAreThoseOfTheKey(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"<d a>4\prall",
        "1 seconds: on 50, on 57, off 57, on 59, off 59, on 57, off 50, off 57; waits for 0.1,"
            + " 0.2, 1")]
    [TestCase(
        @"<c d>4\mordent",
        "1 seconds: on 48, on 50, off 50, on 50, off 48, off 50; waits for 0.1, 0.2, 1")]
    public void OnlyTheHighestNoteOfAChordHasTheOrnament(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void TurnOverANoteThatATieHoldsOnStartsWithTheNoteAboveItAnyway()
    {
        Assert.That(
            Play(@"d4~ d\turn"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 48, off 48, on 50,"
                    + " off 50; waits for 1, 1.1, 1.2, 1.3, 2"));
    }

    [Test]
    public void MusicianStoppedInTheMiddleOfAnOrnamentEndsItsNote()
    {
        Assert.That(
            PlayUntilStopped(@"d4\mordent"),
            Is.EqualTo("1 seconds: on 50, off 50; waits for 0.1"));
    }

    // On the note of a chord that it is written after, also next to a note that it plays too
    [TestCase(
        @"<c\prall e>4",
        "1 seconds: on 48, on 52, off 48, on 50, off 50, on 48, off 52, off 48;"
            + " waits for 0.1, 0.2, 1")]
    [TestCase(
        @"<c\prall d>4",
        "1 seconds: on 48, on 50, off 48, on 48, off 50, off 48; waits for 0.1, 0.2, 1")]
    [TestCase(
        @"<c-. e\prall>4",
        "1 seconds: on 48, on 52, off 52, on 53, off 53, on 52, off 48, off 52;"
            + " waits for 0.1, 0.2, 0.5, 1")]
    [TestCase(
        @"<d g\bachschleifer>4",
        "1 seconds: on 50, on 52, off 52, on 53, off 53, on 55, off 50, off 55;"
            + " waits for 0.1, 0.2, 1")]
    // The first one is played, on its own note
    [TestCase(
        @"<d\bachschleifer g>4\prall",
        "1 seconds: on 50, on 55, off 55, on 57, off 57, on 55, off 50, off 55;"
            + " waits for 0.1, 0.2, 1")]
    [TestCase(@"<c\fermata e\open>4", "1 seconds: on 48, on 52, off 48, off 52; waits for 1")]
    public void OrnamentInsideAChordIsOnItsNote(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // Up to the lowest note of a chord, as it is drawn
    [Test]
    public void ASlideIsOnTheLowestNote()
    {
        Assert.That(
            Play(@"<d g>4\bachschleifer"),
            Is.EqualTo(
                "1 seconds: on 55, on 47, off 47, on 48, off 48, on 50, off 55, off 50;"
                    + " waits for 0.1, 0.2, 1"));
    }
}
