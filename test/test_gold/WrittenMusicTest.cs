using NUnit.Framework;

/// <summary>How music is written: keys, lengths, notes that barlines cut, and beams</summary>
[TestFixture]
public class WrittenMusicTest : MusicTest
{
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
    [TestCase("256", "315")]
    [TestCase(@"\longa.", "483840")]
    [TestCase("4*2/3", "13440")]
    [TestCase("4.*1/9", "3360")]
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

    [Test]
    public void NotesInsideTheirBarAreLeftAlone()
    {
        Assert.That(Split("4/4", "d4 d4 d4 d4 d4 d4 d4 d4"), Is.EqualTo("d4 d4 d4 d4 d4 d4 d4 d4"));
    }

    [TestCase("d2 d1", "d2 d2~ d2")]
    [TestCase("r2 d2. r4 r2", "r2 d2~ d4 r4 r2")]
    public void NoteAcrossTheBarlineBecomesTiedNotes(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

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

    [TestCase("1/8", "d16.. d16..", "d16.. d64~ d16.")]
    [TestCase("2/8", "d8 d16. d16.", "d8 d16. d32~ d16")]
    [TestCase("1/8", "d16. d32. d32.", "d16. d32~ d64 d32.")]
    [TestCase("1/16", "d32. d32.", "d32. d64~ d32")]
    [TestCase("1/16", "d64. d32. d8", "d64. d32~ d128~ d128 d32..~ d16~ d128")]
    [TestCase(
        "1/8", @"\repeat unfold 5 { d64.. } r8",
        "d64.. d64.. d64.. d64.. d64~ d128. r16.. r256 r128.")]
    public void PiecesMayBeAsShortAsA256th(string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void PiecesMayBeAsLongAsALonga()
    {
        Assert.That(Split("4/1", @"d1 d\longa. r1"), Is.EqualTo(@"d1 d1~ d\breve~ d\breve. r1"));
    }

    // A note with a * stays whole, also over the middle of a bar
    [Test]
    public void MultipliedNotesStayWhole()
    {
        Assert.That(Split("4/4", "d4*3/2 d4. d4*1 | d2*2"), Is.EqualTo("d4 d8~ d4 d4 d2"));
    }

    [Test]
    public void PiecesMayBeAsLongAsADoubleWhole()
    {
        Assert.That(Split("4/2", @"d1 d\breve. r\breve"), Is.EqualTo(@"d1 d1~ d\breve r\breve"));
    }

    // Its first piece is 5/256 long: a 64th and a 256th
    [Test]
    public void PieceOf5256()
    {
        Assert.That(
            Split("1/16", "d64.. d64.. d64.. r8"),
            Is.EqualTo("d64.. d64.. d128~ d64~ d256 r32 r128. r16 r64 r256"));
    }

    [TestCase("r2. d2( e2)", "r2. d4~( d4 e4~ e4)")]
    [TestCase("d2.( d2)( e4)", "d2.( d4~) d4( e4)")]
    public void SlurGoesOverAllThePiecesOfItsNotes(string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void AllPiecesOfANoteHaveTheSidesThatTheMusicAsksFor()
    {
        Assert.That(Sides(@"\stemUp \tieDown r2. d2"), Is.EqualTo("- Above/Below Above/Below"));
    }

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

    [Test]
    public void SmallNotesAreAtTheEndOfANoteThatIsCut()
    {
        Assert.That(
            Split("4/4", @"r2. \afterGrace d2 { e16 fis } r2."),
            Is.EqualTo("r2. d4~ d4{e16 fis16} r4 r2"));
    }

    [Test]
    public void OrnamentsAreAtTheStartOfANoteThatIsCut()
    {
        Assert.That(Split("4/4", @"r2. d2\trill\open"), Is.EqualTo("r2. d4~TrillOpen d4"));
    }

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

    [Test]
    public void ChordIsCutLikeANote()
    {
        Assert.That(Split("4/4", "r2. <c e>2"), Is.EqualTo("r2. <c e>4~ <c e>4"));
    }

    [TestCase("4/4", "d4 d2 d4", "d4 d4~ d4 d4")]
    [TestCase("4/4", "d2. r4 d1", "d2. r4 d1")]
    [TestCase("2/4", "d8 d4 d8", "d8 d8~ d8 d8")]
    [TestCase("6/8", "d8 d8 d4 d8 d8", "d8 d8 d8~ d8 d8 d8")]
    public void NoteAcrossTheMiddleOfAnEvenBarIsCutThere(
        string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("3/4", "d4 d2", "d4 d2")]
    [TestCase("7/4", "d4 d4 d1 d4", "d4 d4 d1 d4")]
    public void BarWithAnOddNumberOfBeatsHasNoMiddle(string meter, string notes, string expected)
    {
        Assert.That(Split(meter, notes), Is.EqualTo(expected));
    }

    [TestCase("d4 d1 d2", "d4 d1 d2")]
    [TestCase("d2 d1", "d4~ d4 d4~ d2~ d4")]
    public void FirstBarlineComesAfterThePickup(string notes, string expected)
    {
        Assert.That(Split(@"4/4 \partial 4", notes), Is.EqualTo(expected));
    }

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

    [TestCase("d4. d4:16 d4.", "d4. d8~ d8 d4.")]
    [TestCase("d4. d4:8 d4.", "d4. d4 d4.")]
    public void NoteWithATremoloStaysWholeWhenItsPiecesWouldBeTooShort(
        string notes, string expected)
    {
        Assert.That(Split("4/4", notes), Is.EqualTo(expected));
    }

    [Test]
    public void RepeatSignsStayAroundAllPiecesOfANote()
    {
        Assert.That(
            Split("4/4", @"\repeat volta 2 { d2. e2 } d2."),
            Is.EqualTo("|: d2. e4~ e4 :| 2 d4~ d2"));
    }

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

    [Test]
    public void RepeatsThatStartAndEndTogetherStayAroundAllPiecesToo()
    {
        Assert.That(
            Split("4/4", @"\repeat volta 3 { \repeat volta 2 { d1. } } d2"),
            Is.EqualTo("|: |: d1~ d2 :| 2 :| 3 d2"));
    }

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
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { \volta 1,3 { e4 } \volta 2 { fis4 } } r4",
        "d1 e4 d1 fis4 d1 e4 r4")]
    [TestCase(
        @"\repeat volta 4 { d1 } \alternative { \volta 1,2 { e4 } \volta 3,4 { fis4 } } r4",
        "d1 e4 d1 e4 d1 fis4 d1 fis4 r4")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { \volta 1 { e4 } \volta 3 { fis4 } \volta 2 {"
            + " g4 } }",
        "d1 e4 d1 g4 d1 fis4")]
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 3 { r2. } \alternative { \volta 1,3 { e1 } \volta 2 {"
            + " g1 } } }",
        "d4 r2. e1 r2. g1 r2. e1 d4 r2. e1 r2. g1 r2. e1")]
    public void EveryPassHasItsOwnEnding(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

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

    [TestCase("d8 d8 d4 r8 d8 d4", "d8[ d8] d4 r8 d8 d4")]
    [TestCase("<c e>8 d8 <d f>4 r2", "<c e>8[ d8] <d f>4 r2")]
    public void EighthsInOneBeatAreGrouped(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

    [TestCase("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8] d8[ d8 d8 d8]")]
    [TestCase("4/4", "d4 d8 d8 d8 d8 r8 d8", "d4 d8[ d8] d8[ d8] r8 d8")]
    [TestCase("4/4", "r8 d8 d8 d8 d2", "r8 d8[ d8 d8] d2")]
    [TestCase("2/4", "d8 d8 d8 d8", "d8[ d8] d8[ d8]")]
    public void PlainEighthsShareABeamForHalfABarOf44(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [TestCase(@"d2 d4 d8 d8 \partial 4. d8 d8 d8 d1", "d2 d4 d8[ d8] d8[ d8 d8] d1")]
    [TestCase(@"d4 \partial 4 d8 d8 d8 d8 d2", "d4 d8[ d8] d8[ d8] d2")]
    public void PartialBarHasTheBeatsAtTheEndOfAWholeOne(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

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

    [TestCase("5/8", "d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8]")]
    [TestCase("8/8", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8] d8[ d8]")]
    [TestCase("7/8", "d8 d8 d8 d8 d8 d16 d16 d8", "d8 d8 d8 d8 d8 d16[ d16] d8")]
    [TestCase("4/8", "d8 d8 d8 d8", "d8[ d8] d8[ d8]")]
    [TestCase("2/8", "d8 d8", "d8[ d8]")]
    public void BeatsOfUnequalLength(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // \time 2,2,3 7/8 says itself which notes belong together
    [TestCase("2,2,3 7/8", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8] d8[ d8 d8]")]
    [TestCase("3,2,2 7/8", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8] d8[ d8]")]
    [TestCase(
        "2,2,3 7/8",
        "d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16 d16",
        "d16[ d16 d16 d16] d16[ d16 d16 d16] d16[ d16 d16 d16 d16 d16]")]
    [TestCase("2,3 5/8", "d8 d8 d8 d8 d8", "d8[ d8] d8[ d8 d8]")]
    [TestCase("2,3,3 8/8", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8 d8] d8[ d8 d8]")]
    [TestCase("2,2,2 6/8", "d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8] d8[ d8]")]
    [TestCase("3,2 5/4", "d8 d8 d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8] d8[ d8 d8 d8]")]
    [TestCase("1,2,1 4/8", "d8 d8 d8 d8", "d8 d8[ d8] d8")]
    [TestCase("7 7/8", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8 d8]")]
    [TestCase("3,2,2 7/8", "d8 d16 d16 d8 d8 d8 d8 d8", "d8[ d16 d16 d8] d8[ d8] d8[ d8]")]
    [TestCase("3,2 5/8", "d8. d16 d8 d8 d8", "d8.[ d16 d8] d8[ d8]")]
    [TestCase("2,3 5/8 \\partial 8", "d8 d8 d8 d8 d8 d8", "d8 d8[ d8] d8[ d8 d8]")]
    public void GroupsOfBeatsHaveTheirOwnBeams(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    // Very short notes go a quarter at a time in them too
    [TestCase(
        "1,2 3/2",
        "d32 d32 d32 d32 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8",
        "d32[ d32 d32 d32 d8] d8[ d8] d8[ d8 d8 d8 d8 d8 d8 d8]")]
    [TestCase(
        "3,3 6/4",
        "d16 d16 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8 d8",
        "d16[ d16 d8] d8[ d8 d8 d8] d8[ d8 d8 d8 d8 d8]")]
    public void ShortNotesInGroupsOfBeatsGoAQuarterAtATime(
        string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

    [Test]
    public void GroupsOfBeatsChangeInsideTheMusic()
    {
        Assert.That(
            Beams("4/4", @"d1 \time 2,3 5/8 d8 d8 d8 d8 d8 \time 5/8 d8 d8 d8 d8 d8"),
            Is.EqualTo(@"d1 \time 5/8 d8[ d8] d8[ d8 d8] \time 5/8 d8[ d8 d8] d8[ d8]"));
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

    [TestCase("4/4", @"d2 \repeat volta 2 { d8 d8 } d8 d8", "d2 |: d8[ d8 :| 2] d8[ d8]")]
    [TestCase("3/4", @"d8 d8 d8 \repeat volta 2 { d8 d8 d8 }", "d8[ d8 d8] |: d8[ d8 d8 :| 2]")]
    public void RepeatSignEndsABeam(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void DottedEighthGoesOnOverTheStartOfBeat2()
    {
        Assert.That(Beams("2/4", "d8 d8. d16 d8"), Is.EqualTo("d8[ d8. d16 d8]"));
    }

    [TestCase(@"4/4 \partial 4.", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8 d8]")]
    [TestCase(@"6/8 \partial 8", "d8 d8 d8 d8", "d8 d8[ d8 d8]")]
    public void PickupIsTheEndOfABar(string meter, string notes, string expected)
    {
        Assert.That(Beams(meter, notes), Is.EqualTo(expected));
    }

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

    [Test]
    public void TenSixteenthsInTheTimeOfEightFillTwoBeats()
    {
        Assert.That(
            Beams("4/4", @"\tuplet 10/8 { d16 d d d d d d d d d } d2"),
            Is.EqualTo("d16t[ d16t d16t d16t d16t] d16t[ d16t d16t d16t d16T] d2"));
    }

    [TestCase(@"\tuplet 3/2 { d8 d d } d8 d d d", "d8t[ d8t d8T] d8[ d8] d8[ d8]")]
    [TestCase(@"\tuplet 3/2 { d8 r d } \tuplet 3/2 { d4 d8 }", "d8t r8t d8T d4t d8T")]
    public void ThreeEighthsOfATripletFillABeat(string notes, string expected)
    {
        Assert.That(Beams("4/4", notes), Is.EqualTo(expected));
    }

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
}
