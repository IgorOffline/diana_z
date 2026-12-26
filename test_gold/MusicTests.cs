using System.Collections.Generic;
using NUnit.Framework;

/// <summary>How music is counted, cut at the barlines, grouped under beams and played over MIDI
/// </summary>
[TestFixture]
public class MusicTests : BatchedTests
{
    private readonly LunaMusic music = new LunaMusic();

    // How many sharps a key has, or flats when below zero, around the circle of fifths
    [TestCase(@"c \lydian", "1")]
    [TestCase(@"g \mixolydian", "0")]
    [TestCase(@"d \dorian", "0")]
    [TestCase(@"e \phrygian", "0")]
    [TestCase(@"b \locrian", "0")]
    [TestCase(@"bes \dorian", "-4")]
    [TestCase(@"cis \locrian", "2")]
    [TestCase(@"fis \lydian", "7")]
    [TestCase(@"c \major", "0")]
    [TestCase(@"d \major", "2")]
    [TestCase(@"f \major", "-1")]
    [TestCase(@"cis \major", "7")]
    [TestCase(@"a \minor", "0")]
    [TestCase(@"d \minor", "-1")]
    [TestCase(@"fis \minor", "3")]
    [TestCase(@"gis \minor", "5")]
    [TestCase(@"bes \major", "-2")]
    [TestCase(@"ces \major", "-7")]
    [TestCase(@"ees \minor", "-6")]
    [TestCase(@"dis \major", "9")]
    [TestCase(@"bes \minor", "-5")]
    [TestCase(@"feses \major", "-15")]
    public void HowManySharpsAKeyHas(string key, string expected)
    {
        Assert.That(Fifths(key), Is.EqualTo(expected));
    }

    // What the key does to a letter: 1 for a sharp, -1 for a flat, and twice as much for double
    // ones
    [TestCase(@"d \major", "f", "1")]
    [TestCase(@"d \major", "c", "1")]
    [TestCase(@"d \major", "g", "0")]
    [TestCase(@"f \major", "b", "-1")]
    [TestCase(@"f \major", "e", "0")]
    [TestCase(@"ees \major", "b", "-1")]
    [TestCase(@"ees \major", "e", "-1")]
    [TestCase(@"ees \major", "a", "-1")]
    [TestCase(@"ees \major", "d", "0")]
    [TestCase(@"cis \major", "f", "1")]
    [TestCase(@"cis \major", "b", "1")]
    [TestCase(@"dis \major", "f", "2")]
    [TestCase(@"dis \major", "c", "2")]
    [TestCase(@"dis \major", "g", "1")]
    [TestCase(@"dis \major", "b", "1")]
    [TestCase(@"fes \major", "b", "-2")]
    [TestCase(@"fes \major", "e", "-1")]
    [TestCase(@"fes \major", "f", "-1")]
    [TestCase(@"g \dorian", "b", "-1")]
    [TestCase(@"g \dorian", "e", "0")]
    [TestCase(@"cisis \major", "f", "2")]
    [TestCase(@"cisis \major", "b", "2")]
    public void WhatTheKeyDoesToALetter(string key, string letter, string expected)
    {
        Assert.That(Alteration(key, letter), Is.EqualTo(expected));
    }

    // In ticks, 20160 to a quarter: a dot adds half, and a second one a quarter more
    [TestCase("4", "20160")]
    [TestCase("4.", "30240")]
    [TestCase("4..", "35280")]
    [TestCase("16..", "8820")]
    [TestCase("32", "2520")]
    [TestCase("64..", "2205")]
    public void LengthsInTicks_Ticks(string length, string expected)
    {
        Assert.That(Ticks(length), Is.EqualTo(expected));
    }

    [TestCase("7/4", "141120")]
    [TestCase("6/8", "60480")]
    [TestCase("3/64", "3780")]
    public void LengthsInTicks_BarTicks(string time, string expected)
    {
        Assert.That(BarTicks(time), Is.EqualTo(expected));
    }

    // Notes inside their bar are left alone
    [Test]
    public void NotesInsideTheirBarAreLeftAlone()
    {
        Assert.That(Split("4/4", "d4 d4 d4 d4 d4 d4 d4 d4"), Is.EqualTo("d4 d4 d4 d4 d4 d4 d4 d4"));
    }

    // A note across the barline becomes tied notes, in the fewest written lengths
    [TestCase("d2 d1", "d2 d2~ d2")]
    [TestCase("r2 d2. r4 r2", "r2 d2~ d4 r4 r2")]
    public void NoteAcrossTheBarlineBecomesTiedNotes(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // A note longer than a bar is cut at every barline
    [Test]
    public void NoteLongerThanABarIsCutAtEveryBarline()
    {
        Assert.That(Split("2/4", "d1."), Is.EqualTo("d2~ d2~ d2"));
    }

    // A tied note stays tied on, and rests are cut without ties
    [Test]
    public void TiedNoteStaysTiedOn()
    {
        Assert.That(Split("4/4", "r2 d1~ d4 r1"), Is.EqualTo("r2 d2~ d2~ d4 r4 r2."));
    }

    // Pieces may be as short as a 128th
    [TestCase("1/8", "d16.. d16..", "d16.. d64~ d16.")]
    [TestCase("2/8", "d8 d16. d16.", "d8 d16. d32~ d16")]
    [TestCase("1/8", "d16. d32. d32.", "d16. d32~ d64 d32.")]
    [TestCase("1/16", "d32. d32.", "d32. d64~ d32")]
    [TestCase("1/16", "d64. d32. d8", "d64. d32~ d128~ d128 d32..~ d16~ d128")]
    [TestCase("1/8", @"\repeat unfold 5 { d64.. } r8", "d64.. d64.. d64.. d64.. d64~ d128. r8")]
    public void PiecesMayBeAsShortAsA128th(string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    // And as long as a double whole
    [Test]
    public void PiecesMayBeAsLongAsADoubleWhole()
    {
        Assert.That(Split("4/2", @"d1 d\breve. r\breve"), Is.EqualTo(@"d1 d1~ d\breve r\breve"));
    }

    // The last note would need a piece of 5/256, which cannot be written, so it stays whole
    [Test]
    public void LastNoteWouldNeedAPieceOf5256()
    {
        Assert.That(Split("1/16", "d64.. d64.. d64.. r8"), Is.EqualTo("d64.. d64.. d64.. r8"));
    }

    // A slur goes over all the pieces of its notes, but two slurs on one note do not overlap
    [TestCase("r2. d2( e2)", "r2. d4~( d4 e4~ e4)")]
    [TestCase("d2.( d2)( e4)", "d2.( d4~) d4( e4)")]
    public void SlurGoesOverAllThePiecesOfItsNotes(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // So does a longer slur, but a trill with a wavy line ends where its last note starts, and so
    // do words with a dashed one
    [TestCase(@"r2. d2\( e2\)", @"r2. d4~\( d4 e4~ e4\)")]
    [TestCase(@"d2.\( d2\)\( e4\)", @"d2.\( d4~\) d4\( e4\)")]
    [TestCase(
        @"r2. d2\startTrillSpan e2\stopTrillSpan",
        @"r2. d4~\startTrillSpan d4 e4~\stopTrillSpan e4")]
    [TestCase(
        @"r2. d2\tweak bound-details.left.text ""rit."" \startTextSpan e2\stopTextSpan",
        @"r2. d4~'rit.'\startTextSpan d4 e4~\stopTextSpan e4")]
    public void LongerSlurGoesOverAllThePiecesOfItsNotes(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // All pieces of a note have the sides that the music asks for
    [Test]
    public void AllPiecesOfANoteHaveTheSidesThatTheMusicAsksFor()
    {
        Assert.That(Sides(@"\stemUp \tieDown r2. d2"), Is.EqualTo("- Above/Below Above/Below"));
    }

    // The dynamic of a note that is cut is only at its start
    [TestCase(@"r2. d2\p", @"r2. d4~\p d4")]
    [TestCase(@"r2. r2\p", @"r2. r4\p r4")]
    [TestCase(@"r2. d2\< e2\!", @"r2. d4~\< d4 e4~\! e4")]
    [TestCase(@"r2. d2\cresc e2\dim f4\!", @"r2. d4~\cresc d4 e4~\dim e4 f4\!")]
    [TestCase("r2. d2->", "r2. d4~-> d4")]
    public void DynamicOfANoteThatIsCutIsOnlyAtItsStart(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // A fermata is at its end
    [Test]
    public void FermataIsAtTheEndOfANoteThatIsCut()
    {
        Assert.That(
            Split("4/4", @"r2. d2\fermata r2 r2\fermata"),
            Is.EqualTo(@"r2. d4~ d4\fermata r4 r4 r4 r4\fermata"));
    }

    // So are the small notes there
    [Test]
    public void SmallNotesAreAtTheEndOfANoteThatIsCut()
    {
        Assert.That(
            Split("4/4", @"r2. \afterGrace d2 { e16 fis } r2."),
            Is.EqualTo("r2. d4~ d4{e16 fis16} r4 r2"));
    }

    // So are its ornaments
    [Test]
    public void OrnamentsAreAtTheStartOfANoteThatIsCut()
    {
        Assert.That(Split("4/4", @"r2. d2\trill\open"), Is.EqualTo("r2. d4~TrillOpen d4"));
    }

    // A rest that fills its bar stays whole, however long the bar is
    [TestCase("4/4", "R1*2 r1", "rbar4 rbar4 r1")]
    [TestCase("5/4", @"\time 5/4 R1*5/4 d1", @"\time 5/4 rbar5 d1")]
    [TestCase("4/4", @"r2. d2\longfermata r2.", @"r2. d4~ d4\longfermata r4 r2")]
    [TestCase("4/4", @"R1\p\fermata d1", @"rbar4\p\fermata d1")]
    public void RestThatFillsItsBarStaysWhole(string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    // Its fingers are at its start
    [Test]
    public void FingersAreAtTheStartOfANoteThatIsCut()
    {
        Assert.That(
            Split("4/4", "r2. d2-1-2 <c-1 e-3>2"),
            Is.EqualTo("r2. d4~-1-2 d4 <c-1 e-3>4~ <c e>4"));
    }

    // A bow stroke is at its start
    [TestCase("r2. d!2 <c e?>2", "r2. d!4~ d4 <c e?>4~ <c e>4")]
    [TestCase(@"r2. d2\sustainOn e\sustainOff", @"r2. d4~\sustainOn d4 e4~\sustainOff e4")]
    [TestCase(
        @"r2. d2\unaCorda\sostenutoOn e\treCorde\sostenutoOff",
        @"r2. d4~\sostenutoOn\unaCorda d4 e4~\sostenutoOff\treCorde e4")]
    public void BowStrokeIsAtItsStart(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // A mark is only at the start of a note; its letters have no I, and go on with two after the Z
    [TestCase(@"r2. \mark \default d2 \mark 26 e2", @"r2. \mark A d4~ d4 \mark AA e4~ e4")]
    [TestCase(
        @"\mark 8 d4 \mark 9 d \mark 25 d \mark 26 d",
        @"\mark H d4 \mark J d4 \mark Z d4 \mark AA d4")]
    [TestCase(
        @"\mark 50 d4 \mark 51 d \mark 650 d \mark 651 d",
        @"\mark AZ d4 \mark BA d4 \mark ZZ d4 \mark AAA d4")]
    public void MarkIsOnlyAtTheStartOfANote(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // What is at the barline after a note is after its last part
    [TestCase(@"r2. \textMark ""Trio"" d2 e2.", "r2. d4~ from Trio d4 e4~ e2")]
    [TestCase(
        @"r2. d2 \textEndMark ""Fine"" e2. \segnoMark \default",
        "r2. d4~ d4 until Fine e4~ e2 Segno(1)")]
    [TestCase(@"\mark ""Solo"" d1", @"\mark Solo d1")]
    [TestCase(@"r2. d2\downbow d2\upbow", @"r2. d4~\downbow d4 d4~\upbow d4")]
    public void WhatIsAtTheBarlineAfterANoteIsAfterItsLastPart(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // A chord is cut like a note, all of it at once
    [Test]
    public void ChordIsCutLikeANote()
    {
        Assert.That(Split("4/4", "r2. <c e>2"), Is.EqualTo("r2. <c e>4~ <c e>4"));
    }

    // A note across the middle of an even bar is cut there, unless it starts the bar
    [TestCase("4/4", "d4 d2 d4", "d4 d4~ d4 d4")]
    [TestCase("4/4", "d2. r4 d1", "d2. r4 d1")]
    [TestCase("2/4", "d8 d4 d8", "d8 d8~ d8 d8")]
    [TestCase("6/8", "d8 d8 d4 d8 d8", "d8 d8 d8~ d8 d8 d8")]
    public void NoteAcrossTheMiddleOfAnEvenBarIsCutThere(
        string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    // A bar with an odd number of beats has no middle
    [TestCase("3/4", "d4 d2", "d4 d2")]
    [TestCase("7/4", "d4 d4 d1 d4", "d4 d4 d1 d4")]
    public void BarWithAnOddNumberOfBeatsHasNoMiddle(string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    // The first barline comes after the pickup
    [TestCase("d4 d1 d2", "d4 d1 d2")]
    [TestCase("d2 d1", "d4~ d4 d4~ d2~ d4")]
    public void FirstBarlineComesAfterThePickup(string notes, string expected)
    {
        Assert.That(Split(@"4/4 \partial 4", notes), Is.EqualTo(expected));
    }

    // What starts the pickup is not cut at the middle, but what comes after it is
    [TestCase(@"4/4 \partial 2.", "d2. d1", "d2. d1")]
    [TestCase(@"4/4 \partial 2..", "d4 d2 d8", "d4 d8~ d4. d8")]
    public void WhatStartsThePickupIsNotCutAtTheMiddle(string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    // Where the time changes, the bars after it are cut in the new way
    [TestCase(@"d1 \time 3/4 d2 d2", @"d1 \time 3/4 d2 d4~ d4")]
    [TestCase(@"\time 3/4 d2. \time 6/8 d4 d4 d4", @"\time 3/4 d2. \time 6/8 d4 d8~ d8 d4")]
    public void WhereTheTimeChanges(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // Also right after a pickup, which a music block cannot have
    [Test]
    public void NewTimeRightAfterAPickup_Split()
    {
        string split = Answer("split(" + LunaMusic.Meter(@"4/4 \partial 4") + ", "
            + NewTimeAfterPickup() + ")");

        Assert.That(split, Is.EqualTo(@"d4 \time 3/4 e2.~ e4"));
    }

    [Test]
    public void NewTimeRightAfterAPickup_Bars()
    {
        string bars = Answer("bars(" + LunaMusic.Meter(@"4/4 \partial 4") + ", &["
            + NewTimeAfterPickup() + "])");

        Assert.That(
            bars, Is.EqualTo("0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600"));
    }

    private string NewTimeAfterPickup()
    {
        return "&[(" + music.Part("d4") + ")[0].clone(), (" + music.Part("e1")
            + ")[0].clone().with_time(" + LunaMusic.Time("3/4") + ")]";
    }

    // A tempo, a key and a clef start at the first piece
    [TestCase(@"d2. \clef alto e2", @"d2. \clef alto e4~ e4")]
    [TestCase(@"d2. \key g \major e2", @"d2. \key g \major e4~ e4")]
    [TestCase(@"d2. \tempo 4. = 90 e2", @"d2. \tempo 4. = 90 e4~ e4")]
    [TestCase(@"d2. \tempo ""a"" 4. = 90 e2", @"d2. \tempo ""a"" 4. = 90 e4~ e4")]
    [TestCase(@"d2. e2^""a""_""b""", @"d2. e4~^""a""_""b"" e4")]
    [TestCase(@"d2. \tempo ""a"" e2", @"d2. \tempo ""a"" e4~ e4")]
    public void TempoKeyAndClefStartAtTheFirstPiece(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // A triplet stays as it is, even over the middle of a bar, and what follows it is cut as usual
    [TestCase(@"d4 \tuplet 3/2 { d4 d d } d2", "d4 d4t d4t d4T d4~ d4")]
    [TestCase(@"\tuplet 5/4 { d4 d d d d }", "d4t d4t d4t d4t d4T")]
    public void TripletStaysAsItIs(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // So does a note whose pieces would be no longer than the strokes of its tremolo
    [TestCase("d4. d4:16 d4.", "d4. d8~ d8 d4.")]
    [TestCase("d4. d4:8 d4.", "d4. d4 d4.")]
    public void NoteWithATremoloStaysWholeWhenItsPiecesWouldBeTooShort(
        string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // The repeat signs stay around all pieces of a note
    [Test]
    public void RepeatSignsStayAroundAllPiecesOfANote()
    {
        Assert.That(
            Split("4/4", @"\repeat volta 2 { d2. e2 } d2."),
            Is.EqualTo("|: d2. e4~ e4 :| 2 d4~ d2"));
    }

    // Each ending but the first starts a bar; [1-2 is an ending for passes 1 and 2, and ] ends one
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { d2. } { e2. } } e2",
        "|: d1 [1 d2. ] [2 e2. ] e4~ e4")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { { d1. } { e1 } } e2",
        "|: d1 [1-2 d1~ d2 ] [3 e1 ] e2")]
    public void EachEndingButTheFirstStartsABar(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // Repeats that start and end together stay around all pieces too
    [Test]
    public void RepeatsThatStartAndEndTogetherStayAroundAllPiecesToo()
    {
        Assert.That(
            Split("4/4", @"\repeat volta 3 { \repeat volta 2 { d1. } } d2"),
            Is.EqualTo("|: |: d1~ d2 :| 2 :| 3 d2"));
    }

    // What is between repeat signs is played as often as the second one says
    [TestCase("d4 e4 r2", "d4 e4 r2")]
    [TestCase(@"\repeat volta 2 { d4 e4 } r2", "d4 e4 d4 e4 r2")]
    [TestCase(@"d4 \repeat volta 3 { e4 } \repeat volta 2 { fis4 } r4", "d4 e4 e4 e4 fis4 fis4 r4")]
    [TestCase(@"\repeat volta 2 { \tempo ""a"" d4 e4 }", @"\tempo ""a"" d4 e4 \tempo ""a"" d4 e4")]
    [TestCase(
        @"\repeat volta 2 { \tempo 4 = 90 d4\p e4( } d4)",
        @"\tempo 4 = 90 d4\p e4( \tempo 4 = 90 d4\p e4( d4)")]
    public void WhatIsBetweenRepeatSignsIsPlayedAsOftenAsTheSecondOneSays(
        string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    // Every pass has its own ending, and what comes next is played once
    [TestCase(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis4 } } r4", "d1 e4 d1 fis4 r4")]
    [TestCase(
        @"e1 \repeat volta 4 { d1 } \alternative { { e4 } { fis4 } { g4 } } r4",
        "e1 d1 e4 d1 e4 d1 fis4 d1 g4 r4")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { e4 } { fis1 } } \repeat volta 2 { g1 }",
        "d1 e4 d1 fis1 g1 g1")]
    public void EveryPassHasItsOwnEnding(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    // A repeat inside another one is played as often in each pass
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 2 { e4 } fis4 } r4",
        "d4 e4 e4 fis4 d4 e4 e4 fis4 r4")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { d4 } e4 }", "d4 d4 e4 d4 d4 e4")]
    [TestCase(@"\repeat volta 2 { d4 \repeat volta 3 { e4 } } r4", "d4 e4 e4 e4 d4 e4 e4 e4 r4")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { d4 } } r4", "d4 d4 d4 d4 r4")]
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 2 { e4 \repeat volta 2 { fis4 } } } r4",
        "d4 e4 fis4 fis4 e4 fis4 fis4 d4 e4 fis4 fis4 e4 fis4 fis4 r4")]
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 2 { e4 } \repeat volta 2 { fis4 } } r4",
        "d4 e4 e4 fis4 fis4 d4 e4 e4 fis4 fis4 r4")]
    public void RepeatInsideAnotherOneIsPlayedAsOftenInEachPass(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    // Either of the two may have endings, or both
    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { d1 } \alternative { { e1 } { fis1 } } } r1",
        "d1 e1 d1 fis1 d1 e1 d1 fis1 r1")]
    [TestCase(
        @"\repeat volta 2 { d1 \repeat volta 2 { e1 } } \alternative { { fis1 } { g1 } } r1",
        "d1 e1 e1 fis1 d1 e1 e1 g1 r1")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { \repeat volta 2 { e1 } } { fis1 } } r1",
        "d1 e1 e1 d1 fis1 r1")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { e1 } { \repeat volta 2 { fis1 } } } r1",
        "d1 e1 d1 fis1 fis1 r1")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { { \repeat volta 2 { e1 } \alternative { { fis1 }"
            + @" { g1 } } } { a1 } } r1",
        "d1 e1 fis1 e1 g1 d1 e1 fis1 e1 g1 d1 a1 r1")]
    public void RepeatsInsideAnotherOneMayHaveEndings(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    // Eighths in one beat are grouped, and a rest or a lone one is not
    [TestCase("d8 d8 d4 r8 d8 d4", "d8[ d8] d4 r8 d8 d4")]
    [TestCase("<c e>8 d8 <d f>4 r2", "<c e>8[ d8] <d f>4 r2")]
    public void EighthsInOneBeatAreGrouped(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    // Plain eighths share a beam for half a bar of 4/4, and otherwise they go by the beat
    [TestCase("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8] d8[ d8 d8 d8]")]
    [TestCase("4/4", "d4 d8 d8 d8 d8 r8 d8", "d4 d8[ d8] d8[ d8] r8 d8")]
    [TestCase("4/4", "r8 d8 d8 d8 d2", "r8 d8[ d8 d8] d2")]
    [TestCase("2/4", "d8 d8 d8 d8", "d8[ d8] d8[ d8]")]
    public void PlainEighthsShareABeamForHalfABarOf44(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // A partial bar has the beats at the end of a whole one, and no beam goes on from before it
    [TestCase(@"d2 d4 d8 d8 \partial 4. d8 d8 d8 d1", "d2 d4 d8[ d8] d8[ d8 d8] d1")]
    [TestCase(@"d4 \partial 4 d8 d8 d8 d8 d2", "d4 d8[ d8] d8[ d8] d2")]
    public void PartialBarHasTheBeatsAtTheEndOfAWholeOne(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    // Before one, the notes are on the beats where they were
    [Test]
    public void NotesBeforeAPartialBarAreOnTheBeatsWhereTheyWere()
    {
        Assert.That(
            Beams("4/4", @"d16 d8 \partial 4 d8 d16 d16 d1"),
            Is.EqualTo("d16[ d8 d8 d16 d16] d1"));
    }

    // A cadenza only has the beams that it asks for, and the beats after it go on where they were
    [TestCase(
        "4/4", @"\cadenzaOn d8 d8 d8[ d8] \cadenzaOff d8 d8 d4 d2", "d8 d8 d8[ d8] d8[ d8] d4 d2")]
    [TestCase("4/4", @"d4 \cadenzaOn d8 \cadenzaOff d8 d8 d2", "d4 d8 d8[ d8] d2")]
    [TestCase("5/4", "d8 d8 d8 d8 d2.", "d8[ d8] d8[ d8] d2.")]
    public void CadenzaOnlyHasTheBeamsThatItAsksFor(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Where there are sixteenths they go by the beat, also the eighths before them
    [TestCase("d8. d16 d16 d16 d8", "d8.[ d16] d16[ d16 d8]")]
    [TestCase("d8 d8 d16 d16 d8 d2", "d8[ d8] d16[ d16 d8] d2")]
    [TestCase("d8 d8 d8 d8 d16 d16 d4.", "d8[ d8 d8 d8] d16[ d16] d4.")]
    public void WhereThereAreSixteenthsTheyGoByTheBeat(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    // 6/8 goes a dotted quarter at a time; in 3/4 plain eighths share a beam for all of the bar, or
    // for what is left of it after a beat with sixteenths
    [TestCase("6/8", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8]")]
    [TestCase("3/4", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8]")]
    [TestCase("3/4", "d8 d8 d8 d8 d16 d16 d8", "d8[ d8 d8 d8] d16[ d16 d8]")]
    [TestCase("3/4", "d8 d16 d16 d8 d8 d8 d8", "d8[ d16 d16] d8[ d8 d8 d8]")]
    [TestCase("3/8", "d8 d8 d8", "d8[ d8 d8]")]
    public void BeatsOf68And34(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // These have beats of unequal length, and in 7/8 each eighth is one
    [TestCase("5/8", "d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8]")]
    [TestCase("8/8", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8] d8[ d8]")]
    [TestCase("7/8", "d8 d8 d8 d8 d8 d16 d16 d8", "d8 d8 d8 d8 d8 d16[ d16] d8")]
    [TestCase("4/8", "d8 d8 d8 d8", "d8[ d8] d8[ d8]")]
    [TestCase("2/8", "d8 d8", "d8[ d8]")]
    public void BeatsOfUnequalLength(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // A half is a long beat, and sixteenths only stay in it in 2/2 and 3/2
    [TestCase(
        "2/2",
        "d8 d8 d8 d8 d16 d16 d16 d16 d16 d16 d16 d16",
        "d8[ d8 d8 d8] d16[ d16 d16 d16 d16 d16 d16 d16]")]
    [TestCase(
        "4/2",
        "d8 d8 d8 d8 d16 d16 d16 d16 d16 d16 d16 d16 d1",
        "d8[ d8 d8 d8] d16[ d16 d16 d16] d16[ d16 d16 d16] d1")]
    [TestCase(
        "6/4",
        "d8 d8 d8 d8 d8 d8 d16 d16 d16 d16 d8 d8 d4",
        "d8[ d8 d8 d8 d8 d8] d16[ d16 d16 d16] d8[ d8] d4")]
    public void HalfNoteBeats(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Thirty-seconds and 64ths go a quarter at a time, even in 2/2 and 3/2, and in 9/4 and 12/4
    [TestCase(
        "4/4",
        "d32 d32 d32 d32 d64 d64 d64 d64 d16 d2.",
        "d32[ d32 d32 d32 d64 d64 d64 d64 d16] d2.")]
    [TestCase("2/2", "d8 d8 d8 d128 d128 d64 d32 d16 d2", "d8[ d8] d8[ d128 d128 d64 d32 d16] d2")]
    [TestCase("2/2", "d8 d8 d8 d32 d32 d32 d32 d2", "d8[ d8] d8[ d32 d32 d32 d32] d2")]
    [TestCase("3/2", "d8 d8 d8 d64 d64 d32 d16 d1", "d8[ d8] d8[ d64 d64 d32 d16] d1")]
    [TestCase("9/4", "d8 d8 d8 d32 d32 d16 d4 d1.", "d8[ d8] d8[ d32 d32 d16] d4 d1.")]
    [TestCase("9/4", "d8 d8 d8 d16 d16 d4 d1.", "d8[ d8 d8 d16 d16] d4 d1.")]
    [TestCase("3/8", "d8 d16 d32 d32 d8", "d8[ d16 d32 d32 d8]")]
    public void ThirtySecondsAnd64thsGoAQuarterAtATime(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // A repeat sign ends a beam, also in the middle of a bar
    [TestCase("4/4", @"d2 \repeat volta 2 { d8 d8 } d8 d8", "d2 |: d8[ d8 :| 2] d8[ d8]")]
    [TestCase("3/4", @"d8 d8 d8 \repeat volta 2 { d8 d8 d8 }", "d8[ d8 d8] |: d8[ d8 d8 :| 2]")]
    public void RepeatSignEndsABeam(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Where the time changes, so do the beams
    [TestCase(
        @"\time 3/4 d8 d8 d2 \time 4/4 d8 d8 d8 d8 d2",
        @"\time 3/4 d8[ d8] d2 \time 4/4 d8[ d8 d8 d8] d2")]
    [TestCase(@"d1 \time 6/8 d8 d8 d8 d8 d8 d8", @"d1 \time 6/8 d8[ d8 d8] d8[ d8 d8]")]
    [TestCase(
        @"\time 2/4 d4 d8 d8 \time 3/4 d8 d8 d2", @"\time 2/4 d4 d8[ d8] \time 3/4 d8[ d8] d2")]
    public void WhereTheTimeChangesSoDoTheBeams(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    // The dotted eighth goes on over the start of beat 2, where no note starts to end the beam
    [Test]
    public void DottedEighthGoesOnOverTheStartOfBeat2()
    {
        Assert.That(Beams("2/4", "d8 d8. d16 d8"), Is.EqualTo("d8[ d8. d16 d8]"));
    }

    // The pickup is the end of a bar, so it has the beats of that end
    [TestCase(@"4/4 \partial 4.", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8 d8]")]
    [TestCase(@"6/8 \partial 8", "d8 d8 d8 d8", "d8 d8[ d8 d8]")]
    public void PickupIsTheEndOfABar(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Five eighths in the time of four share a beam for half a bar, and seven sixteenths one for a
    // beat
    [TestCase("4/4", @"\tuplet 5/4 { d8 d d d d } d8 d d d", "d8t[ d8t d8t d8t d8T] d8[ d8 d8 d8]")]
    [TestCase(
        "4/4",
        @"\tuplet 7/4 { d16 d d d d d d } d8 d d2",
        "d16t[ d16t d16t d16t d16t d16t d16T] d8[ d8] d2")]
    [TestCase(
        "6/8", @"\tuplet 2/3 { d8 d } \tuplet 4/3 { d8 d d d }", "d8t[ d8T] d8t[ d8t d8t d8T]")]
    public void FiveEighthsInTheTimeOfFourShareABeamForHalfABar(
        string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Ten sixteenths in the time of eight fill two beats, each with a beam of its own
    [Test]
    public void TenSixteenthsInTheTimeOfEightFillTwoBeats()
    {
        Assert.That(
            Beams("4/4", @"\tuplet 10/8 { d16 d d d d d d d d d } d2"),
            Is.EqualTo("d16t[ d16t d16t d16t d16t] d16t[ d16t d16t d16t d16T] d2"));
    }

    // Three eighths of a triplet fill a beat; they do not count as plain eighths
    [TestCase(@"\tuplet 3/2 { d8 d d } d8 d d d", "d8t[ d8t d8T] d8[ d8] d8[ d8]")]
    [TestCase(@"\tuplet 3/2 { d8 r d } \tuplet 3/2 { d4 d8 }", "d8t r8t d8T d4t d8T")]
    public void ThreeEighthsOfATripletFillABeat(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    // A dotted eighth off the beat does not go on over the next beat
    [TestCase("3/4", "r4 d16 d8. d8 r8", "r4 d16[ d8.] d8 r8")]
    [TestCase("3/4", "r4 r16 d8. d8 d8", "r4 r16 d8. d8[ d8]")]
    [TestCase("3/8", "r16 d8. d8", "r16 d8. d8")]
    [TestCase("3/8", "d8. d16 d8", "d8.[ d16 d8]")]
    public void DottedEighthOffTheBeatDoesNotGoOnOverTheNextBeat(
        string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Grace notes are not in the way
    [Test]
    public void GraceNotesDoNotChangeTheBeams()
    {
        Assert.That(Beams("4/4", @"d8 \grace { e16 f } d8 d d d2"), Is.EqualTo("d8[ d8 d8 d8] d2"));
    }

    // Those set by hand, also over rests, and the others go around them
    [TestCase("4/4", "d8[ d] d d d[ d d d]", "d8[ d8] d8[ d8] d8[ d8 d8 d8]")]
    [TestCase("4/4", "d8 d[ d] d d2", "d8 d8[ d8] d8 d2")]
    [TestCase("4/4", "d8 d d[ r d] d d4", "d8[ d8] d8[ r8 d8] d8 d4")]
    [TestCase("3/4", "d8 d d d[ d d]", "d8[ d8 d8] d8[ d8 d8]")]
    [TestCase("4/4", @"d8\noBeam d d d d d\noBeam d d", "d8 d8[ d8 d8] d8 d8 d8[ d8]")]
    [TestCase("4/4", @"\tuplet 3/2 { d16 d d } d8 d2.", "d16t[ d16t d16T d8] d2.")]
    public void BeamsSetByHand(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Dots last longer, ties are held and rests are silent: fis is struck once, and the rest ends
    // it Each moment waited for is in seconds from the start; true lets the musician go on
    [Test]
    public void DotsLastLonger()
    {
        Assert.That(
            Play("d4. e8 fis2~ fis4 r4"),
            Is.EqualTo(
                "6 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1.5, 2, 4, 5,"
                    + " 6"));
    }

    // The shortest notes and rests keep their place in time
    [TestCase(
        "d32 r64 e64 r16 f8",
        "1 seconds: on 50, off 50, on 52, off 52, on 53, off 53; waits for 0.125, 0.1875, 0.25,"
            + " 0.5, 1")]
    [TestCase(
        "d128 e128. r64 d8",
        "0.64063 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.03125,"
            + " 0.07813, 0.14063, 0.64063")]
    public void ShortestNotesAndRestsKeepTheirPlaceInTime(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // And a double whole lasts as long as two whole ones
    [Test]
    public void DoubleWholeLastsAsLongAsTwoWholeOnes()
    {
        Assert.That(
            Play(@"d\breve e1"),
            Is.EqualTo("12 seconds: on 50, off 50, on 52, off 52; waits for 8, 12"));
    }

    // The five kinds of a, and then a c flat and a b sharp on the far side of the octave
    [Test]
    public void PitchesInMidi()
    {
        Assert.That(
            Play("aeses4 aes a ais aisis ces' bis"),
            Is.EqualTo(
                "7 seconds: on 55, off 55, on 56, off 56, on 57, off 57, on 58, off 58, on 59,"
                    + " off 59, on 59, off 59, on 60, off 60; waits for 1, 2, 3, 4, 5, 6, 7"));
    }

    // The notes of a chord start and end together
    [Test]
    public void NotesOfAChordStartAndEndTogether()
    {
        Assert.That(
            Play("<c e g>4 d"),
            Is.EqualTo(
                "2 seconds: on 48, on 52, on 55, off 48, off 52, off 55, on 50, off 50;"
                    + " waits for 1, 2"));
    }

    // A tie holds only what comes again, here c: e ends there, and g starts
    [TestCase(
        "<c e>4~ <c g>", "2 seconds: on 48, on 52, off 52, on 55, off 48, off 55; waits for 1, 2")]
    [TestCase("c4~ <c e>4~ e", "3 seconds: on 48, on 52, off 48, off 52; waits for 1, 2, 3")]
    public void TieHoldsOnlyWhatComesAgain(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // Two names of one key on the piano are struck once
    [Test]
    public void TwoNamesOfOneKeyOnThePianoAreStruckOnce()
    {
        Assert.That(Play("<cis des>4"), Is.EqualTo("1 seconds: on 49, off 49; waits for 1"));
    }

    // Three in the time of two, and then back in time
    [Test]
    public void ThreeInTheTimeOfTwo()
    {
        Assert.That(
            Play(@"\tuplet 3/2 { d8 e d~ } d8"),
            Is.EqualTo(
                "1.5 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.33333,"
                    + " 0.66667, 1, 1.5"));
    }

    // Five in the time of four, and two in the time of three
    [TestCase(
        @"\tuplet 5/4 { d8 e d e d } e4",
        "3 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50,"
            + " on 52, off 52; waits for 0.4, 0.8, 1.2, 1.6, 2, 3")]
    [TestCase(
        @"\tuplet 2/3 { d8 e } d",
        "2 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.75, 1.5, 2")]
    public void FiveInTheTimeOfFour(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // A tremolo strikes a note again and again, also in a triplet and in a chord
    [TestCase(
        "d4:8 e", "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52; waits for 0.5, 1, 2")]
    [TestCase(
        "<d f>4:8",
        "1 seconds: on 50, on 53, off 50, off 53, on 50, on 53, off 50, off 53; waits for 0.5, 1")]
    [TestCase(
        @"\tuplet 3/2 { d4:8 e f }",
        "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52, on 53, off 53;"
            + " waits for 0.33333, 0.66667, 1.33333, 2")]
    public void TremoloStrikesANoteAgainAndAgain(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // The first stroke of it holds a tie on, and the last one is held
    [Test]
    public void FirstStrokeOfATremoloHoldsATieOn()
    {
        Assert.That(
            Play("d4~ d:8~ d"),
            Is.EqualTo("3 seconds: on 50, off 50, on 50, off 50; waits for 1, 1.5, 2, 3"));
    }

    // Each stroke is short in a staccato
    [Test]
    public void EachStrokeOfAStaccatoTremoloIsShort()
    {
        Assert.That(
            Play("d4:8-."),
            Is.EqualTo("1 seconds: on 50, off 50, on 50, off 50; waits for 0.25, 0.5, 0.75, 1"));
    }

    // A slide is only a line: each note keeps its own pitch
    [Test]
    public void SlideIsOnlyALine()
    {
        Assert.That(
            Play(@"d4\glissando e"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    // A slur changes nothing here: notes last until the next one anyway
    [Test]
    public void SlurChangesNothingHere()
    {
        Assert.That(
            Play("d4( e)"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    // Each dynamic is for all the notes struck from there on: louder ones are struck harder
    [TestCase(@"d4 d\ppp d\pp d\p d\mp d\mf d\f d\ff d\fff d", "90 53 62 69 77 86 95 101 107 107")]
    [TestCase(@"<d f>4\f r d d\p", "95 95 95 69")]
    [TestCase(@"d4\ppppp d\pppp d\ffff d\fffff", "31 43 116 120")]
    public void EachDynamicIsForAllTheNotesStruckFromThereOn(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // A sudden one is for its own note: at least as loud as an f, and louder than what is before it
    [Test]
    public void SuddenDynamicIsForItsOwnNote()
    {
        Assert.That(
            Loudness(@"d4\ppp d\sf d d\mf d\sfz d d\f d\fz d d\fff d\rfz d"),
            Is.EqualTo("53 95 53 86 114 86 95 123 95 107 127 107"));
    }

    // After these it is soft
    [Test]
    public void AfterFpAndSfpItIsSoft()
    {
        Assert.That(Loudness(@"d4\f d\fp d d\ff d\sfp d"), Is.EqualTo("95 123 69 101 127 69"));
    }

    // It ends a hairpin, which goes as far as it would without it
    [TestCase(@"d4\p\< d\sfz d d\f", "69 123 95 95")]
    [TestCase(@"d4\p\< d\fp d", "69 127 69")]
    public void SuddenDynamicEndsAHairpin(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // The note that is held on stays as loud as it was struck
    [Test]
    public void NoteThatIsHeldOnStaysAsLoudAsItWasStruck()
    {
        Assert.That(Loudness(@"d4\f~ d\p d"), Is.EqualTo("95 69"));
    }

    // A hairpin leads evenly to the dynamic at its end
    [Test]
    public void HairpinLeadsEvenlyToTheDynamicAtItsEnd()
    {
        Assert.That(Loudness(@"d4\p\< d d d\f d"), Is.EqualTo("69 78 86 95 95"));
    }

    // A longer note gets more of it
    // A word in its place sounds the same
    [TestCase(@"d4\p\cresc d d d\f d", "69 78 86 95 95")]
    [TestCase(@"d4\f\decresc d d d\p", "95 86 78 69")]
    [TestCase(@"d4\f\dim d d d\p", "95 86 78 69")]
    [TestCase(@"d4\p\< d2 d8 d d4\ff", "69 77 93 97 101")]
    public void LongerNoteGetsMoreOfAHairpin(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Without a dynamic at its end, or when that one is the other way, it goes a fixed step
    [TestCase(@"d4\< d d d\! d", "90 99 109 118 118")]
    [TestCase(@"d4\f\< d d d\p", "95 104 114 69")]
    [TestCase(@"d4\p\> d d d\!", "69 60 50 41")]
    public void HairpinWithoutADynamicAtItsEndGoesAFixedStep(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // The dynamic counts too when it comes later, with a rest before it
    [Test]
    public void DynamicAfterARestEndsAHairpinToo()
    {
        Assert.That(Loudness(@"d4\p\< d d d\! r d\f"), Is.EqualTo("69 78 86 95 95"));
    }

    // Back to where it came from, or on to the next dynamic, past the louder one of the two
    [TestCase(@"d4\p\< d d\> d d\! d", "69 84 98 84 69 69")]
    [TestCase(@"d4\f\< d d\> d d\pp", "95 99 103 82 62")]
    public void HairpinsThatGoBothWays(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Two in a row that go the same way share it
    [Test]
    public void TwoHairpinsThatGoTheSameWayShareTheirChange()
    {
        Assert.That(Loudness(@"d4\p\< d d\< d d\f"), Is.EqualTo("69 76 82 88 95"));
    }

    // Those of an \afterGrace sound at the end of their own note, before the grace notes of the
    // next one
    [TestCase(
        @"\afterGrace d2 { e16 fis } g4",
        "3 seconds: on 50, off 50, on 52, off 52, on 54, off 54, on 55, off 55;"
            + " waits for 1.8875, 1.94375, 2, 3")]
    [TestCase(
        @"\afterGrace d4 e16 \grace fis8 g4",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54, on 55, off 55;"
            + " waits for 0.83125, 0.8875, 1, 2")]
    [TestCase(
        @"d4 \afterGrace e4 fis8",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1, 1.8875, 2")]
    [TestCase(
        @"\afterGrace d4~ e8 d4",
        "2 seconds: on 50, on 52, off 52, off 50; waits for 0.8875, 1, 2")]
    [TestCase(
        @"\afterGrace d4-. e8 fis4",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.5, 0.8875, 1, 2")]
    public void AfterGraceNotesSoundAtTheEndOfTheirNote(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // After a tremolo they come once, at the end of its last stroke
    [Test]
    public void AfterGraceNotesFollowTheLastStrokeOfATremolo()
    {
        Assert.That(
            Play(@"\afterGrace d4:8 e8 fis4"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52, on 54, off 54;"
                    + " waits for 0.5, 0.8875, 1, 2"));
    }

    // They are as loud as it is there, also at the very end
    [TestCase(@"\afterGrace d4\p e8 d4\f", "69 69 95")]
    [TestCase(@"\afterGrace d2\p\< e8 d4\f \afterGrace d2-> e8", "69 95 95 115 95")]
    public void AfterGraceNotesAreAsLoudAsTheMusicThere(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Grace notes are as loud as what is before them, without the accent of the note after them
    [Test]
    public void GraceNotesAreAsLoudAsWhatIsBeforeThem()
    {
        Assert.That(Loudness(@"d4\p \grace e8 d4\f \grace e8 d4->"), Is.EqualTo("69 69 95 95 115"));
    }

    // No louder than MIDI can
    [Test]
    public void NoLouderThanMIDICan()
    {
        Assert.That(Loudness(@"d4\fff\< d d d\!"), Is.EqualTo("107 114 120 127"));
    }

    // On a rest they are for what follows it, and a hairpin goes on until the rest it ends at
    [TestCase(@"d4\f r\p d", "95 69")]
    [TestCase(@"d4\< d r\! d", "90 104 118")]
    [TestCase(@"r4\p\< d d\f", "82 95")]
    public void DynamicsOnARestAreForWhatFollowsIt(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Accents are struck harder, and the short ones a little
    [TestCase("d4 d-. d-! d-- d-_ d-> d-^", "90 94 96 90 90 110 127")]
    [TestCase(@"d4\p-> d d\f->-. d\fff->", "89 69 119 127")]
    public void AccentsAreStruckHarder(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Only the first stroke of a tremolo has the accent, and a hairpin goes on over all of them
    [TestCase("d4:8-> d", "110 90 90")]
    [TestCase(@"d2:8\p\< d4\f", "69 76 82 88 95")]
    public void OnlyTheFirstStrokeOfATremoloHasTheAccent(string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // Each of two voices has its own loudness, also in the next two, and is as loud as the staff
    // before that; then the staff goes on as it was
    [Test]
    public void EachOfTwoVoicesHasItsOwnLoudness_Loudness()
    {
        Assert.That(Loudness(@"c4\mf << { d\p e } \\ { g\f a } >> b"), Is.EqualTo("86 69 69 86"));
    }

    [Test]
    public void EachOfTwoVoicesHasItsOwnLoudness_LoudnessOfSecondVoice()
    {
        Assert.That(
            LoudnessOfSecondVoice(@"c4\mf << { d\p e } \\ { g\f a } >> b"),
            Is.EqualTo("95 95"));
    }

    [TestCase(2, @"c4\mf << { d\p e } \\ { g\f a } \\ { b\ff c' } >> b", "101 101")]
    [TestCase(3, @"c4\mf << { d\p } \\ { g\f } \\ { b } \\ { e\pp } >> r2", "62")]
    public void EachOfTwoVoicesHasItsOwnLoudness_LoudnessOfVoice(
        int voice, string notes, string expected)
    {
        Assert.That(LoudnessOfVoice(voice, notes), Is.EqualTo(expected));
    }

    // Over a repeat sign the second voice plays like the same music on its own
    [TestCase(@"\repeat volta 2 { e2\p e\< } e2 e\f", "69 69 82 95")]
    [TestCase(@"\repeat volta 2 { e1\p~ } e", "69")]
    public void SecondVoiceOverARepeatSignPlaysLikeMusicOnItsOwn_LoudnessOfVoice(
        string notes, string expected)
    {
        Assert.That(LoudnessOfVoice(0, notes), Is.EqualTo(expected));
    }

    [TestCase(@"<< { \repeat volta 2 { c'1 } d' } \\ { e2\p e\< e2 e\f } >>", "69 69 82 95")]
    [TestCase(@"<< { \repeat volta 2 { c'1 } d' } \\ { e1\p~ e } >>", "69")]
    [TestCase(@"c4\mf << { d e\p } \\ { g a } >> b", "86 86")]
    [TestCase(@"<< { d4\p } \\ { g\f } >> << { e } \\ { a } >> c << { d } \\ { g } >>", "95 95 90")]
    [TestCase(@"<< { d4\p\< e f g\f } \\ { a4\f\> a a a\p } >>", "95 86 78 69")]
    [TestCase(@"c4\p\< << { d e } \\ { g g\f } >> c\f", "78 95")]
    public void SecondVoiceOverARepeatSignPlaysLikeMusicOnItsOwn_LoudnessOfSecondVoice(
        string notes, string expected)
    {
        Assert.That(LoudnessOfSecondVoice(notes), Is.EqualTo(expected));
    }

    [TestCase(@"c4\mf << { d e\p } \\ { g a } >> b", "86 86 69 86")]
    [TestCase(
        @"<< { d4\p } \\ { g\f } >> << { e } \\ { a } >> c << { d } \\ { g } >>", "69 69 90 90")]
    [TestCase(@"<< { d4\p\< e f g\f } \\ { a4\f\> a a a\p } >>", "69 78 86 95")]
    public void SecondVoiceOverARepeatSignPlaysLikeMusicOnItsOwn_Loudness(
        string notes, string expected)
    {
        Assert.That(Loudness(notes), Is.EqualTo(expected));
    }

    // A staccato lasts half as long, but half a second at most; without a \tempo a quarter is
    // a second long
    [TestCase("d4-. e", "2 seconds: on 50, off 50, on 52, off 52; waits for 0.5, 1, 2")]
    [TestCase("d1-. e4", "5 seconds: on 50, off 50, on 52, off 52; waits for 0.5, 4, 5")]
    public void StaccatoLastsHalfAsLong(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // A staccatissimo is an eighth of a second, a portato three quarters of the note
    [Test]
    public void StaccatissimoIsAnEighthOfASecond()
    {
        Assert.That(
            Play("d4-! e-_"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 0.125, 1, 1.75, 2"));
    }

    // What is tied on is not cut short, but the end of it is
    [TestCase("d4-.~ d-.", "2 seconds: on 50, off 50; waits for 0.5, 1, 1.5, 2")]
    [TestCase(
        "<c e>4-.~ <c g>",
        "2 seconds: on 48, on 52, off 52, on 55, off 48, off 55; waits for 0.5, 1, 2")]
    public void NoteThatIsTiedOnIsNotCutShort_Play(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void NoteThatIsTiedOnIsNotCutShort_PlayUntilStopped()
    {
        Assert.That(
            PlayUntilStopped("d4-. e"),
            Is.EqualTo("2 seconds: on 50, off 50; waits for 0.5"));
    }

    // A bow stroke is only drawn
    [Test]
    public void BowStrokeIsOnlyDrawn()
    {
        Assert.That(
            Play(@"d4\downbow r e\upbow"),
            Is.EqualTo("3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3"));
    }

    // A fermata is only drawn
    [Test]
    public void FermataIsOnlyDrawn()
    {
        Assert.That(
            Play(@"d4\fermata r\fermata e"),
            Is.EqualTo("3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3"));
    }

    // A tempo holds until the next one, and a dot belongs to its beat: here a quarter lasts half a
    // second, then a second, and then two
    [Test]
    public void TempoHoldsUntilTheNextOne()
    {
        Assert.That(
            Play(@"\tempo 4 = 120 d4 r \tempo 4. = 40 e \tempo 8 = 60 r"),
            Is.EqualTo("4 seconds: on 50, off 50, on 52, off 52; waits for 0.5, 1, 2, 4"));
    }

    // The tempo at the start of a note decides how long half a second of it is
    [Test]
    public void TempoAtTheStartOfANoteDecidesHowLongHalfASecondOfItIs()
    {
        Assert.That(
            Play(@"\tempo 4 = 240 d1-. \tempo 4 = 30 d-."),
            Is.EqualTo("9 seconds: on 50, off 50, on 50, off 50; waits for 0.5, 1, 1.5, 9"));
    }

    // One in another staff holds too, also when it starts during a note
    [Test]
    public void TempoInAnotherStaffHoldsToo()
    {
        Assert.That(
            PlayWithOtherStaff("d2 e", @"r4 \tempo 4 = 120 r2."),
            Is.EqualTo("2.5 seconds: on 50, off 50, on 52, off 52; waits for 1.5, 2.5"));
    }

    // So does one in another voice, in every pass
    [TestCase(@"<< { d1 } \\ { s2 \tempo 4 = 120 s2 } >>", "3 seconds: on 50, off 50; waits for 3")]
    [TestCase(
        @"<< { \repeat volta 2 { d1 } e } \\ { s2 \tempo 4 = 120 s2 s1 } >>",
        "7 seconds: on 50, off 50, on 50, off 50, on 52, off 52; waits for 3, 5, 7")]
    public void TempoInAnotherVoiceHoldsInEveryPass(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // A triplet inside a triplet is faster still, also in the strokes of a tremolo
    [TestCase(
        @"\tuplet 3/2 { d2 \tuplet 3/2 { e4 d e } d2 } r1",
        "8 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50;"
            + " waits for 1.33333, 1.77778, 2.22222, 2.66667, 4, 8")]
    [TestCase(
        @"\tuplet 3/2 { \tuplet 3/2 { d2:8 e4 } d2 d }",
        "4 seconds: on 50, off 50, on 50, off 50, on 50, off 50, on 50, off 50, on 52, off 52,"
            + " on 50, off 50, on 50, off 50; waits for 0.22222, 0.44444, 0.66667, 0.88889,"
            + " 1.33333, 2.66667, 4")]
    public void TripletInsideATripletIsFasterStill(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // So are the voices inside a triplet
    [Test]
    public void VoicesInsideATriplet()
    {
        Assert.That(
            Play(@"\tuplet 3/2 { d2 << { e2 d } \\ { c1 } >> }"),
            Is.EqualTo(
                "4 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 1.33333,"
                    + " 2.66667, 4"));
    }

    // A pickup is played right away
    [Test]
    public void PickupIsPlayedRightAway()
    {
        Assert.That(
            PlayInTime(@"4/4 \partial 4", "d4 e1"),
            Is.EqualTo("5 seconds: on 50, off 50, on 52, off 52; waits for 1, 5"));
    }

    // A bar of 4/4 has 80640 ticks, and one of 3/4 has 60480; the last bar may be only begun
    [TestCase("d1 d4", "0: 0 to 80640, 1: 80640 to 161280")]
    [TestCase(@"d1 \time 3/4 d1.", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600")]
    [TestCase(
        @"d1 \time 3/4 d2. \time 2/4 d2",
        "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 181440")]
    [TestCase(@"\time 3/4 d1.", "0: 0 to 60480, 1: 60480 to 120960")]
    public void BarOf44Has80640Ticks(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    // Whichever staff a change is in, also when it is in both, but not when they do not agree
    [TestCase("d1 d2.", "0: 0 to 80640, 1: 80640 to 141120")]
    [TestCase(@"d1 \time 3/4 d2.", "0: 0 to 80640, 1: 80640 to 141120")]
    public void ChangeOfTheTimeInAnyStaff(string upper, string expected)
    {
        Assert.That(Bars("4/4", upper, @"d1 \time 3/4 d2."), Is.EqualTo(expected));
    }

    // An ending may stop inside a bar, but the next one starts a bar, in every staff
    [Test]
    public void EndingMayStopInsideABar_Bars()
    {
        Assert.That(
            Bars("4/4", @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d4 d1"),
            Is.EqualTo(
                "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 221760, 3: 221760 to 302400"));
    }

    [Test]
    public void EndingMayStopInsideABar_Bars_2()
    {
        Assert.That(
            Bars(
                "4/4",
                @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d2.",
                @"\repeat volta 2 { d1 } \alternative { { d2. } { \time 3/4 d2. } } d2."),
            Is.EqualTo(
                "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600, 3: 201600 to 262080"));
    }

    // A bar ends as much later as its \partial says, sooner or later than its time would, in all
    // staves
    [TestCase(@"d1 \partial 4 d4 d1", "0: 0 to 80640, 1: 80640 to 100800, 2: 100800 to 181440")]
    [TestCase(
        @"d2. \partial 2 d2 d1 d", "0: 0 to 100800, 1: 100800 to 181440, 2: 181440 to 262080")]
    [TestCase(
        @"d1 \time 3/4 \partial 4 d4 d2.",
        "0: 0 to 80640, 1: 80640 to 100800, 2: 100800 to 161280")]
    [TestCase(@"d2 \partial 4 d4 \time 3/4 d2.", "0: 0 to 60480, 1: 60480 to 120960")]
    [TestCase(
        @"d2 \partial 4 d4 \partial 4 d4 d1",
        "0: 0 to 60480, 1: 60480 to 80640, 2: 80640 to 161280")]
    [TestCase(
        @"d1 \cadenzaOn d4 \cadenzaOff \partial 4 d4 d1",
        "0: 0 to 80640, 1: 80640 to 120960, 2: 120960 to 201600")]
    public void PartialBarEndsAsMuchLaterAsItSays_Bars(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"d2 \partial 4 d4 d1", "d2. d1", "0: 0 to 60480, 1: 60480 to 141120")]
    [TestCase(@"d1 \partial 4 d4", @"d1 \partial 2 d2", "no meter")]
    public void PartialBarEndsAsMuchLaterAsItSays_Bars_2(
        string upper, string lower, string expected)
    {
        Assert.That(Bars("4/4", upper, lower), Is.EqualTo(expected));
    }

    // The time in a cadenza is not counted, so the bar that it interrupts goes on after it
    [TestCase(
        @"d1 \cadenzaOn d4 d \cadenzaOff d1 d",
        "0: 0 to 80640, 1: 80640 to 201600, 2: 201600 to 282240")]
    [TestCase(@"d2 \cadenzaOn d4 \cadenzaOff d2 d1", "0: 0 to 100800, 1: 100800 to 181440")]
    [TestCase(
        @"\cadenzaOn d4 \cadenzaOff d1 \cadenzaOn d4 \cadenzaOff d1",
        "0: 0 to 100800, 1: 100800 to 201600")]
    [TestCase(
        @"\cadenzaOn d4 \time 3/4 d \cadenzaOff d2. d2.", "0: 0 to 100800, 1: 100800 to 161280")]
    public void TimeInACadenzaIsNotCounted(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    // It is for all staves, but two of them at the same time must be the same
    [TestCase(
        "d1 d4 d1", @"d2 \cadenzaOn d4 \cadenzaOff d2 d1", "0: 0 to 100800, 1: 100800 to 181440")]
    [TestCase(
        @"d2 \cadenzaOn d4 \cadenzaOff d2 d1",
        @"d2 \cadenzaOn d4 \cadenzaOff d2 d1",
        "0: 0 to 100800, 1: 100800 to 181440")]
    [TestCase(@"d2 \cadenzaOn d2 \cadenzaOff d", @"d2 \cadenzaOn d4 \cadenzaOff d2.", "no meter")]
    [TestCase(@"d1 \time 2/4 d2", @"d1 \time 3/4 d2.", "no meter")]
    public void CadenzaIsForAllStaves(string upper, string lower, string expected)
    {
        Assert.That(Bars("4/4", upper, lower), Is.EqualTo(expected));
    }

    // One in the second of two voices is for all of them too, also at the start
    [TestCase(
        @"<< { c'1 d'2. } \\ { e1 \time 3/4 f2. } >> d2.",
        "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600")]
    [TestCase(
        @"<< { c'1 d'2. } \\ { e1 f2. } \\ { g1 \time 3/4 a2. } >> d2.",
        "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600")]
    [TestCase(@"<< { d'2. } \\ { \time 3/4 d2. } >> d2.", "0: 0 to 60480, 1: 60480 to 120960")]
    public void PartialOrCadenzaInTheSecondVoiceIsForAllOfThem(string notes, string expected)
    {
        Assert.That(Bars("4/4", notes), Is.EqualTo(expected));
    }

    // Grace notes sound at the end of what is before them, which is as much shorter, but not by
    // more than half; before the first note they take the time from that one
    [TestCase(
        @"d4 \grace e8 fis4",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.8875, 1, 2")]
    [TestCase(
        @"d8 \grace { e8 e8 e8 e8 } fis4",
        "1.5 seconds: on 50, off 50, on 52, off 52, on 52, off 52, on 52, off 52, on 52, off 52,"
            + " on 54, off 54; waits for 0.25, 0.3125, 0.375, 0.4375, 0.5, 1.5")]
    [TestCase(@"\grace e8 fis4", "1 seconds: on 52, off 52, on 54, off 54; waits for 0.1125, 1")]
    [TestCase(
        @"d4-. \grace e8 fis4",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.5, 0.8875, 1, 2")]
    [TestCase(
        @"d4~ \grace e8 d4", "2 seconds: on 50, on 52, off 52, off 50; waits for 0.8875, 1, 2")]
    [TestCase(
        @"r4 \grace <d e>16 fis4",
        "2 seconds: on 50, on 52, off 50, off 52, on 54, off 54; waits for 0.94375, 1, 2")]
    [TestCase(
        @"\repeat volta 2 { \grace e8 d4 }",
        "2 seconds: on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50;"
            + " waits for 0.1125, 0.8875, 1, 2")]
    public void GraceNotesSoundAtTheEndOfWhatIsBeforeThem(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // The time does not change how long a note is
    [Test]
    public void TimeDoesNotChangeHowLongANoteIs()
    {
        Assert.That(
            Play(@"d1 \time 6/8 e4."),
            Is.EqualTo("5.5 seconds: on 50, off 50, on 52, off 52; waits for 4, 5.5"));
    }

    // A repeat is played again, and what a tie holds on goes over to the other pass
    [TestCase(
        @"\repeat volta 2 { d4 e4 } fis4",
        "5 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 54, off 54;"
            + " waits for 1, 2, 3, 4, 5")]
    [TestCase(
        @"\repeat volta 2 { d4 d4~ } d4",
        "5 seconds: on 50, off 50, on 50, off 50, on 50, off 50; waits for 1, 2, 3, 4, 5")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { e4 } { fis4 } }",
        "10 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 54, off 54; waits for 4, 5,"
            + " 9, 10")]
    public void RepeatIsPlayedAgain(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // The tempo is that of the pass, also when another staff has it
    [Test]
    public void TempoOfAPassInARepeat_Play()
    {
        Assert.That(
            Play(@"\repeat volta 2 { \tempo 4 = 120 d4 \tempo 4 = 60 e4 }"),
            Is.EqualTo(
                "3 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52;"
                    + " waits for 0.5, 1.5, 2, 3"));
    }

    [Test]
    public void TempoOfAPassInARepeat_PlayWithOtherStaff()
    {
        Assert.That(
            PlayWithOtherStaff(
                @"\repeat volta 2 { d2 }",
                @"\repeat volta 2 { \tempo 4 = 120 d4 \tempo 4 = 60 e4 }"),
            Is.EqualTo("3 seconds: on 50, off 50, on 50, off 50; waits for 1.5, 3"));
    }

    // A rest lasts as long as its bar
    [Test]
    public void RestLastsAsLongAsItsBar()
    {
        Assert.That(
            Play(@"\time 5/4 R1*5/2 \time 3/8 R4. \time 4/4 d4"),
            Is.EqualTo("12.5 seconds: on 50, off 50; waits for 5, 10, 11.5, 12.5"));
    }

    // Under an octave sign the notes sound as they are written in Luna
    [Test]
    public void UnderAnOctaveSignTheNotesSoundAsTheyAreWrittenInLuna()
    {
        Assert.That(
            Play(@"\ottava 1 d4 \ottava 0 e4"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    // A q sounds like the chord that it repeats
    [Test]
    public void QSoundsLikeTheChordThatItRepeats()
    {
        Assert.That(
            Play("<d fis>4 q"),
            Is.EqualTo(
                "2 seconds: on 50, on 54, off 50, off 54, on 50, on 54, off 50, off 54;"
                    + " waits for 1, 2"));
    }

    // So does a length alone
    [Test]
    public void LengthAloneSoundsLikeTheNoteThatItRepeats()
    {
        Assert.That(
            Play("d4 8 8"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 50, off 50, on 50, off 50; waits for 1, 1.5, 2"));
    }

    // Silence is as long without a rest
    [Test]
    public void SilenceIsAsLongWithoutARest()
    {
        Assert.That(
            Play("d4 s e"),
            Is.EqualTo("3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3"));
    }

    // A new line of music is only seen
    [Test]
    public void NewLineOfMusicIsOnlySeen()
    {
        Assert.That(Play(@"d1 \break"), Is.EqualTo("4 seconds: on 50, off 50; waits for 4"));
    }

    // A breath mark does not shorten its note, and neither does a caesura
    [TestCase(@"d4 \caesura e4", "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2")]
    [TestCase(@"d4 \breathe e4", "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2")]
    public void BreathMarkDoesNotShortenItsNote(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // A cadenza is played like all other music
    [Test]
    public void CadenzaIsPlayedLikeAllOtherMusic()
    {
        Assert.That(
            Play(@"d4 \cadenzaOn e4 \cadenzaOff fis4"),
            Is.EqualTo(
                "3 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1, 2, 3"));
    }

    // So is a partial bar
    [Test]
    public void PartialBarIsPlayedLikeAllOtherMusic()
    {
        Assert.That(
            Play(@"d1 \partial 4 e4 fis4"),
            Is.EqualTo(
                "6 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 4, 5, 6"));
    }

    // Ties to nothing and from nothing change nothing that is played
    [Test]
    public void TiesToNothingAndFromNothingChangeNothingThatIsPlayed()
    {
        Assert.That(
            Play(@"d4\laissezVibrer d\repeatTie"),
            Is.EqualTo("2 seconds: on 50, off 50, on 50, off 50; waits for 1, 2"));
    }

    // The notes of an arpeggio still start together
    [Test]
    public void NotesOfAnArpeggioStillStartTogether()
    {
        Assert.That(
            Play(@"<d e>4\arpeggio"),
            Is.EqualTo("1 seconds: on 50, on 52, off 50, off 52; waits for 1"));
    }

    // A barline takes no time, wherever it is
    [Test]
    public void BarlineTakesNoTime()
    {
        Assert.That(
            Play(@"d4 \bar ""||"" e4"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    // Signs that are not ornaments are only drawn
    [Test]
    public void SignsThatAreNotOrnamentsAreOnlyDrawn()
    {
        Assert.That(
            Play(@"d4\open e4\stopped"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    // Each note of an ornament ends when the next one starts, and takes a tenth of a second
    [Test]
    public void EachNoteOfAnOrnamentEndsWhenTheNextOneStarts_Play()
    {
        Assert.That(
            Play(@"d4\mordent e"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 48, off 48, on 50, off 50, on 52, off 52;"
                    + " waits for 0.1, 0.2, 1, 2"));
    }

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

    // Nothing comes at the end of a note that a tie holds on
    [TestCase(@"d4~\pralldown d", "50 at 0, 52 at 0.1, 50 at 0.2, 52 at 0.3, 50 at 0.4")]
    [TestCase(@"d4\lineprall", "52 at 0, 50 at 0.3, 52 at 0.4, 50 at 0.5, 52 at 0.6, 50 at 0.7")]
    public void NothingComesAtTheEndOfANoteThatATieHoldsOn(string notes, string expected)
    {
        Assert.That(StruckNotes(notes), Is.EqualTo(expected));
    }

    // They are as fast in any tempo, but shorter notes have faster ones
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

    // It goes on through a tie, and with a wavy line up to the end of that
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

    // Only the highest note of a chord has it, and what it shares with the chord is not struck
    // again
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

    // A turn over a note that a tie holds on starts with the note above it anyway
    [Test]
    public void TurnOverANoteThatATieHoldsOnStartsWithTheNoteAboveItAnyway()
    {
        Assert.That(
            Play(@"d4~ d\turn"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 48, off 48, on 50,"
                    + " off 50; waits for 1, 1.1, 1.2, 1.3, 2"));
    }

    // Stopped in the middle of an ornament, it still ends the note that sounds
    [Test]
    public void MusicianStoppedInTheMiddleOfAnOrnamentEndsItsNote()
    {
        Assert.That(
            PlayUntilStopped(@"d4\mordent"),
            Is.EqualTo("1 seconds: on 50, off 50; waits for 0.1"));
    }

    // The pedal goes down before its note is struck, and up after the note before it ends
    [Test]
    public void PedalGoesDownBeforeItsNoteIsStruck()
    {
        Assert.That(
            Play(@"d4\sustainOn e f\sustainOff\sustainOn g\sustainOff"),
            Is.EqualTo(
                "4 seconds: pedal 127, on 50, off 50, on 52, off 52, pedal 0, pedal 127, on 53,"
                    + " off 53, pedal 0, on 55, off 55; waits for 1, 2, 3, 4"));
    }

    // It goes down once, and up at the end when the music does not say where
    [TestCase(
        @"d4\sustainOn e\sustainOn",
        "2 seconds: pedal 127, on 50, off 50, on 52, off 52, pedal 0; waits for 1, 2")]
    [TestCase(
        @"d4\sustainOn r\sustainOff",
        "2 seconds: pedal 127, on 50, off 50, pedal 0; waits for 1, 2")]
    public void PedalGoesDownOnceAndUpAtTheEnd_Play(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void PedalGoesDownOnceAndUpAtTheEnd_PlayUntilStopped()
    {
        Assert.That(
            PlayUntilStopped(@"d4\sustainOn e"),
            Is.EqualTo("2 seconds: pedal 127, on 50, off 50, pedal 0; waits for 1"));
    }

    // The middle pedal goes down after its note is struck, as it holds only what sounds already;
    // the left one goes down before
    [TestCase(
        @"d4\sostenutoOn\unaCorda e\sostenutoOff\sostenutoOn f\sostenutoOff\treCorde",
        "3 seconds: soft 127, on 50, sostenuto 127, off 50, sostenuto 0, on 52, sostenuto 127,"
            + " off 52, sostenuto 0, soft 0, on 53, off 53; waits for 1, 2, 3")]
    [TestCase(
        @"d4\sostenutoOn\unaCorda e\unaCorda",
        "2 seconds: soft 127, on 50, sostenuto 127, off 50, on 52, off 52, soft 0, sostenuto 0;"
            + " waits for 1, 2")]
    public void MiddlePedalGoesDownAfterItsNoteIsStruck(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // The strokes of a tremolo press it only once
    [Test]
    public void StrokesOfATremoloPressThePedalOnlyOnce()
    {
        Assert.That(
            Play(@"d4:8\sustainOn"),
            Is.EqualTo(
                "1 seconds: pedal 127, on 50, off 50, on 50, off 50, pedal 0; waits for 0.5, 1"));
    }

    // Two voices are cut at the same barlines, each into notes of its own; with ( ) is the second
    // one
    [TestCase(@"r2 << { c'1 } \\ { e4 f2. } >> r2", "r2 c'2~ with (e4 f4~ f2) c'2 r2")]
    [TestCase(@"r2 << { c'4 d' e'2 } \\ { e1 } >> r2", "r2 c'4 with (e2~ e2) d'4 e'2 r2")]
    [TestCase(
        @"r2 << { c'1 } \\ { e4 f2. } \\ { g2 a } \\ { b2. c'4 } >> r2",
        "r2 c'2~ with (e4 f4~ f2) with (g2 a2) with (b2~ b4 c'4) c'2 r2")]
    public void TwoVoicesAreCutAtTheSameBarlines(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    // Each of them has beams, but none goes from one voice to two, or back
    [Test]
    public void EachOfTwoVoicesHasBeams()
    {
        Assert.That(
            Beams("4/4", @"c8 << { d8 e f } \\ { d4. } >> g8 a b c"),
            Is.EqualTo("c8 d8[ with (d4.) e8 f8] g8[ a8 b8 c8]"));
    }

    // The second one rests where there is one, also with what is for the whole staff
    [TestCase("c4 d2", "c4 d2")]
    [TestCase(
        @"c4\p << { d8 e } \\ { g4 } >> <a b>2\sustainOn",
        @"c4\p d8 with (g4) e8 <a b>2\sustainOn",
        @"r4\p g4 r2")]
    [TestCase(
        @"<< { c4 } \\ { e8 f } >> << { d4 } \\ { g } >> r2",
        "c4 with (e8 f8) d4 with (g4) r2",
        "e8 f8 g4 r2")]
    public void SecondVoiceRestsWhereThereIsOne(string notes, params string[] expected)
    {
        Assert.That(Voices(notes), Is.EqualTo(expected));
    }

    // The third and the fourth one rest also while there are only two
    [TestCase(
        @"<< { c4 } \\ { e8 f } \\ { g4 } \\ { a8 b } >> << { d4 } \\ { g } >> r2",
        "c4 with (e8 f8) with (g4) with (a8 b8) d4 with (g4) r2",
        "e8 f8 g4 r2",
        "g4 r4 r2",
        "a8 b8 r4 r2")]
    [TestCase(
        @"<< { c4 } \\ { e } >> << { d8 e } \\ { g4 } \\ { a } >> r2",
        "c4 with (e4) d8 with (g4) with (a4) e8 r2",
        "e4 g4 r2",
        "r4 a4 r2")]
    public void ThirdAndFourthVoiceRestWhileThereAreOnlyTwo(string notes, params string[] expected)
    {
        Assert.That(Voices(notes), Is.EqualTo(expected));
    }

    private const string Low = @" \new Staff = ""low"" { c1 }";

    // One that goes to another staff rests where it is not, so that the pedals of each staff hold
    // only the notes on it; a second voice starts on its own staff again
    [TestCase(
        @"\new Staff = ""high"" { c4\p \change Staff = ""low"" d e2\f }" + Low,
        @"c4\p r4 r2\f on 0",
        @"r4\p d4 e2\f on 1",
        "c1 on 1")]
    [TestCase(@"\new Staff { r4 \change Staff = ""low"" d2. }" + Low, "r4 d2. on 1", "c1 on 1")]
    [TestCase(
        @"\new Staff { << { c2 } \\ { e4 \change Staff = ""low"" f } >> << { d2 } \\ { g2 } >> }"
            + Low,
        "c2 with (e4 f4) d2 with (g2) on 0",
        "e4 r4 g2 on 0",
        "r4 f4 r2 on 1",
        "c1 on 1")]
    public void VoiceRestsWhileItIsOnAnotherStaff(string staves, params string[] expected)
    {
        Assert.That(VoicesOfScore(staves), Is.EqualTo(expected));
    }

    // A trill that ends on the other staff ends on its own one too, and does not go on after it
    [Test]
    public void TrillThatEndsOnTheOtherStaffEndsOnItsOwnOneToo()
    {
        string[] expected =
        {
            @"c4\startTrillSpan r4\stopTrillSpan e2 on 0",
            @"r4 d4\stopTrillSpan r2 on 1",
            "c1 on 1",
        };
        Assert.That(
            VoicesOfScore(
                @"\new Staff = ""high"" { c4\startTrillSpan \change Staff = ""low"""
                    + @" d\stopTrillSpan \change Staff = ""high"" e2 }" + Low),
            Is.EqualTo(expected));
    }

    // Both press the pedals of their staff, also in the middle of a note of their own
    [TestCase(
        @"<< { d4\sustainOn e f\sustainOff e } \\ { c1 } >>",
        "4 seconds: pedal 127, on 48, pedal 0, off 48; waits for 2, 4")]
    [TestCase(
        @"<< { d4\sustainOn e\sustainOff } \\ { c c\sustainOn } >> r2",
        "4 seconds: pedal 127, on 48, off 48, pedal 0, pedal 127, on 48, off 48, pedal 0;"
            + " waits for 1, 2, 4")]
    [TestCase(
        @"<< { c4 } \\ { e } >> d\sustainOn e2\sustainOff",
        "4 seconds: on 52, off 52, pedal 127, pedal 0; waits for 1, 2, 4")]
    public void BothVoicesPressThePedalsOfTheirStaff_PlaySecondVoice(string notes, string expected)
    {
        Assert.That(PlaySecondVoice(notes), Is.EqualTo(expected));
    }

    [Test]
    public void BothVoicesPressThePedalsOfTheirStaff_Play()
    {
        Assert.That(
            Play(@"<< { d1 } \\ { c4 c\sostenutoOn c c\sostenutoOff } >>"),
            Is.EqualTo("4 seconds: on 50, sostenuto 127, sostenuto 0, off 50; waits for 1, 3, 4"));
    }

    // Before a first grace note the pedal stays up, as it comes with the note itself
    [Test]
    public void PedalStaysUpBeforeAFirstGraceNote_Play()
    {
        Assert.That(
            Play(@"\grace d8 e4\sustainOn r2."),
            Is.EqualTo(
                "4 seconds: on 50, off 50, pedal 127, on 52, off 52, pedal 0; waits for 0.1125,"
                    + " 1, 4"));
    }

    [Test]
    public void PedalStaysUpBeforeAFirstGraceNote_PlayUntilStopped()
    {
        Assert.That(
            PlayUntilStopped(@"<< { d1 } \\ { c4 c\sustainOn c2 } >>"),
            Is.EqualTo("4 seconds: on 50, off 50; waits for 1"));
    }

    // One musician plays the first voice, and another one the second
    [Test]
    public void OneMusicianPlaysTheFirstVoice_Play()
    {
        Assert.That(
            Play(@"c4 << { d } \\ { e8 f } >> r2"),
            Is.EqualTo("4 seconds: on 48, off 48, on 50, off 50; waits for 1, 2, 4"));
    }

    [TestCase(
        @"c4 << { d } \\ { e8 f } >> r2",
        "4 seconds: on 52, off 52, on 53, off 53; waits for 1, 1.5, 2, 4")]
    [TestCase(
        @"\repeat volta 2 { << { c4 } \\ { e } >> } r2",
        "4 seconds: on 52, off 52, on 52, off 52; waits for 1, 2, 4")]
    [TestCase(@"<< { c1 } \\ { e2~ e } >>", "4 seconds: on 52, off 52; waits for 2, 4")]
    [TestCase(
        @"<< { c4 d } \\ { e4:8 f } >>",
        "2 seconds: on 52, off 52, on 52, off 52, on 53, off 53; waits for 0.5, 1, 2")]
    public void OneMusicianPlaysTheFirstVoice_PlaySecondVoice(string notes, string expected)
    {
        Assert.That(PlaySecondVoice(notes), Is.EqualTo(expected));
    }

    // The grace notes of a voice take their time from that voice only
    [Test]
    public void GraceNotesOfAVoiceTakeTheirTimeFromThatVoiceOnly_Play()
    {
        Assert.That(
            Play(@"<< { c4 d } \\ { e4 \grace g8 f4 } >>"),
            Is.EqualTo("2 seconds: on 48, off 48, on 50, off 50; waits for 1, 2"));
    }

    [TestCase(
        @"<< { c4 d } \\ { e4 \grace g8 f4 } >>",
        "2 seconds: on 52, off 52, on 55, off 55, on 53, off 53; waits for 0.8875, 1, 2")]
    [TestCase(
        @"<< { c4 d } \\ { \tuplet 3/2 { e4 f g } } >>",
        "2 seconds: on 52, off 52, on 53, off 53, on 55, off 55; waits for 0.66667, 1.33333, 2")]
    [TestCase(
        @"\tuplet 3/2 { d2 << { e2 d } \\ { c4 d e2 } >> }",
        "4 seconds: on 48, off 48, on 50, off 50, on 52, off 52; waits for 1.33333, 2, 2.66667,"
            + " 4")]
    public void GraceNotesOfAVoiceTakeTheirTimeFromThatVoiceOnly_PlaySecondVoice(
        string notes, string expected)
    {
        Assert.That(PlaySecondVoice(notes), Is.EqualTo(expected));
    }

    // A musician stopped in the middle of a note still ends it
    [Test]
    public void MusicianStoppedInTheMiddleOfANoteStillEndsIt()
    {
        Assert.That(PlayUntilStopped("d4 e4"), Is.EqualTo("2 seconds: on 50, off 50; waits for 1"));
    }

    private const string NoTurns = "";

    // Pages that start at these bars turn half a second before their first note; without a tempo
    // there are 60 quarters a minute
    [TestCase("0, 2", @"c1 d e f", "1 at 7.5")]
    [TestCase("0", @"\repeat volta 2 { c1 } d", NoTurns)]
    public void PagesTurnBeforeTheirFirstNote(string pageStarts, string notes, string expected)
    {
        Assert.That(PageTurns(pageStarts, notes), Is.EqualTo(expected));
    }

    // Back at a repeat, and on again
    [TestCase("0, 1", @"\repeat volta 2 { c1 d } e", "1 at 3.5, 0 at 7.5, 1 at 11.5")]
    [TestCase("0, 1", @"c1 \repeat volta 2 { d } e", "1 at 3.5")]
    [TestCase(
        "0, 1, 2, 3",
        @"c1 \repeat volta 2 { d e } f",
        "1 at 3.5, 2 at 7.5, 1 at 11.5, 2 at 15.5, 3 at 19.5")]
    public void PagesTurnBackAtARepeat(string pageStarts, string notes, string expected)
    {
        Assert.That(PageTurns(pageStarts, notes), Is.EqualTo(expected));
    }

    // The second time the first ending is skipped, and here a whole page with it
    [Test]
    public void PageWithASkippedEndingIsSkippedToo()
    {
        Assert.That(
            PageTurns("0, 1, 2", @"\repeat volta 2 { c1 } \alternative { { d } { e } }"),
            Is.EqualTo("1 at 3.5, 0 at 7.5, 2 at 11.5"));
    }

    // A repeat that starts in the middle of a page
    [Test]
    public void RepeatThatStartsInTheMiddleOfAPage()
    {
        Assert.That(
            PageTurns("0, 2", @"c1 \repeat volta 2 { d e }"),
            Is.EqualTo("1 at 7.5, 0 at 11.5, 1 at 15.5"));
    }

    // A page may start during a rest of several bars, and in another tempo
    [TestCase("0, 2", @"R1*4", "1 at 7.5")]
    [TestCase("0, 2", @"c1 \tempo 4 = 120 d e", "1 at 5.5")]
    [TestCase("0, 1", @"\repeat volta 2 { c1 \tempo 4 = 120 d }", "1 at 3.5, 0 at 5.5, 1 at 7.5")]
    public void PageMayStartDuringARestOfSeveralBars(
        string pageStarts, string notes, string expected)
    {
        Assert.That(PageTurns(pageStarts, notes), Is.EqualTo(expected));
    }

    // Not before the music starts
    [Test]
    public void NoPageTurnsBeforeTheMusicStarts()
    {
        Assert.That(PageTurns("0, 1", @"\tempo 4 = 960 c1 d"), Is.EqualTo("1 at 0"));
    }

    private string Fifths(string key)
    {
        return Answer(LunaMusic.Key(key) + ".fifths()");
    }

    private string Alteration(string key, string letter)
    {
        return Answer(LunaMusic.Key(key) + ".alteration(" + LunaMusic.Letter(letter) + ")");
    }

    private string Ticks(string length)
    {
        return Answer(LunaMusic.Length(length) + ".ticks()");
    }

    private string BarTicks(string time)
    {
        return Answer(LunaMusic.Time(time) + ".bar_ticks()");
    }

    private string Split(string meter, string notes)
    {
        return Answer("split(" + LunaMusic.Meter(meter) + ", " + music.Part(notes) + ")");
    }

    private string Sides(string notes)
    {
        string part = music.Part(notes);
        string meter = "&whole(" + LunaMusic.Meter("4/4") + ", &[" + part + "])";
        return Answer("sides(" + part + ", " + meter + ")");
    }

    private string Bars(string meter, params string[] staves)
    {
        List<string> parts = new List<string>();
        foreach (string staff in staves) parts.Add(music.Part(staff));
        return Answer(
            "bars(" + LunaMusic.Meter(meter) + ", &[" + string.Join(", ", parts) + "])");
    }

    /// <summary>The notes as they are played, with every pass of a repeat</summary>
    private string Unfold(string notes)
    {
        return Answer("unfolded(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "])");
    }

    /// <summary>When the pages that start at these bars are turned</summary>
    private string PageTurns(string pageStarts, string notes)
    {
        return Answer("turns(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "], &["
            + pageStarts + "])");
    }

    private string Beams(string meter, string notes)
    {
        return Answer("beams(" + LunaMusic.Meter(meter) + ", " + music.Part(notes) + ")");
    }

    private string Play(string notes)
    {
        return PlayInTime("4/4", notes);
    }

    private string PlayInTime(string meter, string notes)
    {
        return Answer("plays(" + LunaMusic.Meter(meter) + ", &[" + music.Part(notes) + "], true)");
    }

    /// <summary>What is played when the musician is stopped at the first wait</summary>
    private string PlayUntilStopped(string notes)
    {
        return Answer("plays(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "], false)");
    }

    /// <summary>What is played of the notes, with another staff that is not played</summary>
    private string PlayWithOtherStaff(string notes, string otherStaff)
    {
        string staves = music.Part(notes) + ", " + music.Part(otherStaff);
        return Answer("plays(" + LunaMusic.Meter("4/4") + ", &[" + staves + "], true)");
    }

    private string PlaySecondVoice(string notes)
    {
        return Answer(
            "plays_voice(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "], 1, true)");
    }

    /// <summary>Every note that is struck, and when</summary>
    private string StruckNotes(string notes)
    {
        return Answer("struck_at(" + LunaMusic.Meter("4/4") + ", " + music.Part(notes) + ")");
    }

    /// <summary>The voices one after the other, each as it is played</summary>
    private string[] Voices(string notes)
    {
        return Answer("all_voices(" + music.Part(notes) + ")").Split(" / ");
    }

    private string[] VoicesOfScore(string staves)
    {
        return Answer("voices_of_score(" + music.Score(staves) + ")").Split(" / ");
    }

    /// <summary>How hard each of the notes is struck, up to 127</summary>
    private string Loudness(string notes)
    {
        return LoudnessOfVoice(0, notes);
    }

    private string LoudnessOfSecondVoice(string notes)
    {
        return LoudnessOfVoice(1, notes);
    }

    /// <summary>The same for the voice at this place, where 0 is the first one</summary>
    private string LoudnessOfVoice(int voice, string notes)
    {
        return Answer("strikes(" + LunaMusic.Meter("4/4") + ", " + music.Part(notes) + ", " + voice
            + ")");
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string[] crates = { "body/diana_audio", "body/diana_clock_spi", "body/diana_midi_spi" };
        return music.Ask("music", crates, Rust, questions);
    }

    /// <summary>The functions in Rust that the questions call</summary>
    private const string Rust = """
        use diana_music::*;
        use std::sync::{Arc, Mutex};

        fn split(meter: Meter, part: &[Event]) -> String {
            written(&split_by_bar(part, &whole(meter, &[part]))).join(" ")
        }

        /// [ starts a beam and ] ends it
        fn beams(meter: Meter, part: &[Event]) -> String {
            let mut notes = written(part);
            for group in beam_groups(part, &whole(meter, &[part]), &[]) {
                notes[group.start] = marked(&notes[group.start], '[');
                notes[group.end - 1] = marked(&notes[group.end - 1], ']');
            }
            notes.join(" ")
        }

        /// The mark comes before a second voice
        fn marked(note: &str, mark: char) -> String {
            match note.split_once(" with ") {
                Some((own, second)) => format!("{own}{mark} with {second}"),
                None => format!("{note}{mark}"),
            }
        }

        /// The same for every staff of a score, with the staff that the notes are on
        fn voices_of_score(score: &Score) -> String {
            let mut all: Vec<String> = Vec::new();
            for (index, staff) in score.staves.iter().enumerate() {
                for voice in voices(&staff.events, index) {
                    all.push(format!("{} on {}", written(&voice.events).join(" "), voice.staff));
                }
            }
            all.join(" / ")
        }

        /// The sides of the stem and tie of each piece, or - for a rest
        fn sides(part: &[Event], meter: &Meter) -> String {
            let mut all: Vec<String> = Vec::new();
            for event in split_by_bar(part, meter) {
                all.push(match (event.side(Sign::Stem), event.side(Sign::Tie)) {
                    (Some(stem), Some(tie)) => format!("{stem:?}/{tie:?}"),
                    _ => "-".to_string(),
                });
            }
            all.join(" ")
        }

        /// What each voice of a staff plays
        fn all_voices(part: &[Event]) -> String {
            let mut all: Vec<String> = Vec::new();
            for voice in voices(part, 0) {
                all.push(written(&voice.events).join(" "));
            }
            all.join(" / ")
        }

        /// The events in Luna, each with its length
        fn written(events: &[Event]) -> Vec<String> {
            events.iter().map(|event| {
                let mut pitches: Vec<String> =
                    event.pitches().iter().map(|pitch| note(*pitch)).collect();
                for one in event.shown_accidentals() {
                    pitches[one.note] += if one.has_parentheses { "?" } else { "!" };
                }
                for one in event.note_fingers() {
                    pitches[one.note] += &format!("-{}", one.finger);
                }
                let what = match pitches.len() {
                    0 => "r".to_string(),
                    1 => pitches[0].clone(),
                    _ => format!("<{}>", pitches.join(" ")),
                };
                let tie = if event.is_tied() { "~" } else { "" };
                let end = if event.ends_slur() { ")" } else { "" };
                let start = if event.starts_slur() { "(" } else { "" };
                let loud = match event.dynamic() {
                    Some(dynamic) => format!("\\{dynamic:?}").to_lowercase(),
                    None => String::new(),
                };
                // A dynamic or a hairpin ends one too, without a sign of its own
                let is_plain = event.dynamic().is_none() && event.hairpin().is_none();
                let stop = if event.ends_hairpin() && is_plain { "\\!" } else { "" };
                let wedge = match (event.hairpin_word(), event.hairpin()) {
                    (Some(word), _) => format!("\\{}", word.text().trim_end_matches('.')),
                    (None, Some(Hairpin::Crescendo)) => "\\<".to_string(),
                    (None, Some(Hairpin::Decrescendo)) => "\\>".to_string(),
                    (None, None) => String::new(),
                };
                let mut up = String::new();
                let mut down = String::new();
                for (pedal, on, off) in [
                    (Pedal::Sustain, "\\sustainOn", "\\sustainOff"),
                    (Pedal::Sostenuto, "\\sostenutoOn", "\\sostenutoOff"),
                    (Pedal::Soft, "\\unaCorda", "\\treCorde"),
                ] {
                    up += if event.lifts_pedal(pedal) { off } else { "" };
                    down += if event.presses_pedal(pedal) { on } else { "" };
                }
                let accent = if event.articulations().is_empty() { "" } else { "->" };
                let fermata = match event.fermata() {
                    Some(Fermata::Short) => "\\shortfermata",
                    Some(Fermata::Normal) => "\\fermata",
                    Some(Fermata::Long) => "\\longfermata",
                    Some(Fermata::VeryLong) => "\\verylongfermata",
                    None => "",
                };
                let bow = match event.bow() {
                    Some(Bow::Down) => "\\downbow",
                    Some(Bow::Up) => "\\upbow",
                    None => "",
                };
                let marks = format!("{tie}{end}{start}{stop}{loud}{wedge}{accent}{fermata}{bow}");
                let small = match event.after_grace() {
                    Some(grace) => format!("{{{}}}", written(&grace.notes).join(" ")),
                    None => String::new(),
                };
                let marks = small + &marks + &up + &down;
                let mut lines = String::new();
                lines += if event.ends_phrase() { "\\)" } else { "" };
                lines += if event.starts_phrase() { "\\(" } else { "" };
                lines += if event.ends_trill_line() { "\\stopTrillSpan" } else { "" };
                lines += if event.starts_trill_line() { "\\startTrillSpan" } else { "" };
                lines += if event.ends_words_line() { "\\stopTextSpan" } else { "" };
                if let Some(words) = event.words_with_line() {
                    lines += &format!("'{words}'\\startTextSpan");
                }
                let marks = marks + &lines;
                let fingers: Vec<String> = event.fingers().iter().map(|f| format!("-{f}")).collect();
                let mut marks = marks + &fingers.concat();
                for words in event.texts_over() {
                    marks += &format!("^\"{words}\"");
                }
                for words in event.texts_under() {
                    marks += &format!("_\"{words}\"");
                }
                for technique in event.techniques() {
                    marks += &format!("{technique:?}");
                }
                let key = match event.key() {
                    Some(key) => format!("\\key {:?} \\{:?} ", key.letter, key.mode).to_lowercase(),
                    None => String::new(),
                };
                let clef = match event.clef() {
                    Some(Clef::ALTO) => String::from("\\clef alto "),
                    Some(clef) => format!("{clef:?} "),
                    None => String::new(),
                };
                let time = match event.time() {
                    Some(time) => {
                        let beat = number(Length::new(time.beat, 0));
                        format!("\\time {}/{beat} ", time.beats)
                    }
                    None => String::new(),
                };
                let words = match event.tempo_words() {
                    Some(words) => format!("\"{words}\" "),
                    None => String::new(),
                };
                let speed = match event.tempo() {
                    Some(tempo) => format!("{} = {} ", number(tempo.beat), tempo.per_minute),
                    None => String::new(),
                };
                let mark = match event.mark() {
                    Some(mark) => format!("\\mark {} ", mark.text()),
                    None => String::new(),
                };
                let has_tempo = event.tempo_words().is_some() || event.tempo().is_some();
                let tempo = if has_tempo { format!("\\tempo {words}{speed}") } else { String::new() };
                let from = "|: ".repeat(event.repeat_starts() as usize);
                let mut to = String::new();
                for passes in event.repeat_passes() {
                    to.push_str(&format!(" :| {passes}"));
                }
                let ending = match event.ending() {
                    Some(ending) if ending.first == ending.last => format!("[{} ", ending.first),
                    Some(ending) => format!("[{}-{} ", ending.first, ending.last),
                    None => String::new(),
                };
                let to = " ]".repeat(event.ending_ends() as usize) + &to;
                let to = match event.sign_after() {
                    Some(sign) => format!("{to} {sign:?}"),
                    None => to,
                };
                let to = match event.words_after() {
                    Some(words) => format!("{to} until {words}"),
                    None => to,
                };
                let to = match event.words_before() {
                    Some(words) => format!("{to} from {words}"),
                    None => to,
                };
                let length = match event.fills_bar_of() {
                    Some(time) => format!("bar{}", time.beats),
                    None => number(event.length()),
                };
                let mut with = String::new();
                for voice in event.other_voices() {
                    with.push_str(&format!(" with ({})", written(voice).join(" ")));
                }
                format!("{from}{ending}{clef}{key}{time}{tempo}{mark}{what}{length}{marks}{to}{with}")
            }).collect()
        }

        fn note(pitch: Pitch) -> String {
            let letter = format!("{:?}", pitch.letter).to_lowercase();
            let accidental = match pitch.accidental {
                Accidental::DoubleFlat => "eses",
                Accidental::Flat => "es",
                Accidental::Natural => "",
                Accidental::Sharp => "is",
                Accidental::DoubleSharp => "isis",
            };
            let up = "'".repeat((pitch.octave - 3).max(0) as usize);
            let down = ",".repeat((3 - pitch.octave).max(0) as usize);
            format!("{letter}{accidental}{up}{down}")
        }

        fn number(length: Length) -> String {
            // t is a length in a tuplet, and T the last one of it
            let tuplet = match length.tuplet {
                None => "",
                Some(tuplet) if tuplet.is_last => "T",
                Some(_) => "t",
            };
            let dots = ".".repeat(length.dots as usize);
            let duration = match length.duration {
                Duration::DoubleWhole => String::from("\\breve"),
                duration => duration.number().to_string(),
            };
            format!("{duration}{dots}{tuplet}")
        }

        /// Keeps what is sent on MIDI channel 1
        #[derive(Clone, Default)]
        struct Recorder(Arc<Mutex<Vec<String>>>);

        impl diana_midi_spi::MidiSink for Recorder {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                match message[0] {
                    0x90 => self.0.lock().unwrap().push(format!("on {}", message[1])),
                    0x80 => self.0.lock().unwrap().push(format!("off {}", message[1])),
                    0xB0 => {
                        let name = match message[1] {
                            64 => "pedal",
                            66 => "sostenuto",
                            67 => "soft",
                            _ => "other",
                        };
                        self.0.lock().unwrap().push(format!("{name} {}", message[2]))
                    }
                    other if other & 0x0F == 0 => {
                        self.0.lock().unwrap().push(format!("message {other:X}"))
                    }
                    _ => {}
                }
                Ok(())
            }
        }

        /// Keeps how hard each note on MIDI channel 1 is struck
        #[derive(Clone, Default)]
        struct Strikes(Arc<Mutex<Vec<String>>>);

        impl diana_midi_spi::MidiSink for Strikes {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                if message[0] == 0x90 {
                    self.0.lock().unwrap().push(message[2].to_string());
                }
                Ok(())
            }
        }

        fn score(meter: Meter, staves: &[&[Event]]) -> Score {
            let key = Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major };
            let staves = staves.iter().map(|events| Staff {
                name: InstrumentName::default(),
                clef: Clef::BASS,
                key,
                time: meter.time,
                pickup: meter.pickup,
                events: events.to_vec(),
            }).collect();
            Score { title: None, composer: None, staves, pianos: Vec::new() }
        }

        /// The meter that music starts with, together with the changes in these staves
        fn whole(meter: Meter, staves: &[&[Event]]) -> Meter {
            score(meter, staves).meter().expect("the staves agree")
        }

        /// Where each bar starts and ends
        fn bars(meter: Meter, staves: &[&[Event]]) -> String {
            let end = meter.start() + staves[0].iter().map(|event| event.length().ticks()).sum::<u32>();
            let Some(whole) = score(meter, staves).meter() else {
                return "no meter".to_string();
            };
            let bars: Vec<String> = whole.bars(end).iter().map(|bar| {
                format!("{}: {} to {}", bar.index, bar.start, bar.end)
            }).collect();
            bars.join(", ")
        }

        /// The first of the staves as it is played
        fn unfolded(meter: Meter, staves: &[&[Event]]) -> String {
            written(&score(meter, staves).unfolded().staves[0].events).join(" ")
        }

        /// When the pages that start at these bars of 4/4 are turned
        fn turns(meter: Meter, staves: &[&[Event]], bars: &[u32]) -> String {
            let mut starts: Vec<u32> = Vec::new();
            for bar in bars {
                starts.push(bar * 4 * Duration::Quarter.ticks());
            }
            let mut turns: Vec<String> = Vec::new();
            for time in diana_audio::page_times(&score(meter, staves), &starts) {
                turns.push(format!("{} at {}", time.page, seconds(time.after)));
            }
            turns.join(", ")
        }

        /// How hard the notes of one voice of this staff are struck
        fn strikes(meter: Meter, part: &[Event], voice: usize) -> String {
            let strikes = Strikes::default();
            let player = diana_audio::MidiPlayer::new(Some(Box::new(strikes.clone())));
            let mut clock = Clock { moments: Vec::new(), goes_on: true };
            let part = voices(part, 0)[voice].events.clone();
            diana_audio::Musician::new("test", part, meter, Vec::new(), Vec::new(), Vec::new(), player)
                .play(&mut clock);
            strikes.0.lock().unwrap().join(" ")
        }

        /// Never sleeps, and keeps every moment it should wait for
        struct Clock {
            moments: Vec<String>,
            goes_on: bool,
        }

        impl diana_clock_spi::Waiter for Clock {
            fn wait_until(&mut self, since_start: std::time::Duration) -> bool {
                self.moments.push(seconds(since_start));
                self.goes_on
            }
        }

        /// The moment that the music has got to, in seconds
        #[derive(Clone)]
        struct Now(Arc<Mutex<String>>);

        impl diana_clock_spi::Waiter for Now {
            fn wait_until(&mut self, since_start: std::time::Duration) -> bool {
                *self.0.lock().unwrap() = seconds(since_start);
                true
            }
        }

        /// Keeps which notes are struck, and when
        struct TimedNotes {
            now: Now,
            notes: Arc<Mutex<Vec<String>>>,
        }

        impl diana_midi_spi::MidiSink for TimedNotes {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                if message[0] == 0x90 {
                    let now = self.now.0.lock().unwrap();
                    self.notes.lock().unwrap().push(format!("{} at {now}", message[1]));
                }
                Ok(())
            }
        }

        fn struck_at(meter: Meter, part: &[Event]) -> String {
            let played = score(meter, &[part]);
            let meter = played.meter().expect("one staff agrees with itself");
            let mut now = Now(Arc::new(Mutex::new("0".to_string())));
            let notes = Arc::new(Mutex::new(Vec::new()));
            let timed = TimedNotes { now: now.clone(), notes: notes.clone() };
            let player = diana_audio::MidiPlayer::new(Some(Box::new(timed)));
            let tempos = played.tempo_changes();
            let keys = played.staves[0].key_changes();
            diana_audio::Musician::new("test", part.to_vec(), meter, tempos, Vec::new(), keys, player)
                .play(&mut now);
            notes.lock().unwrap().join(", ")
        }

        /// Rounded to a hundred thousandth
        fn seconds(time: std::time::Duration) -> String {
            ((time.as_secs_f64() * 100_000.0).round() / 100_000.0).to_string()
        }

        /// The first voice of the first of the staves, at the tempos of all of them
        fn plays(meter: Meter, staves: &[&[Event]], goes_on: bool) -> String {
            plays_voice(meter, staves, 0, goes_on)
        }

        fn plays_voice(meter: Meter, staves: &[&[Event]], voice: usize, goes_on: bool) -> String {
            let recorder = Recorder::default();
            let player = diana_audio::MidiPlayer::new(Some(Box::new(recorder.clone())));
            let played = score(meter, staves).unfolded();
            let meter = played.meter().expect("the staves agree");
            let tempos = played.tempo_changes();
            let part = voices(&played.staves[0].events, 0)[voice].events.clone();
            let pedals = diana_music::pedal_changes(&played.staves[0].events);
            let keys = played.staves[0].key_changes();
            let mut musician =
                diana_audio::Musician::new("test", part, meter, tempos, pedals, keys, player);
            let lasts = seconds(musician.duration());
            let mut clock = Clock { moments: Vec::new(), goes_on };
            musician.play(&mut clock);
            let sent = recorder.0.lock().unwrap().join(", ");
            format!("{lasts} seconds: {sent}; waits for {}", clock.moments.join(", "))
        }
        """;
}
