using NUnit.Framework;

/// <summary>
/// Bars of rest, heads of other shapes, hidden and small notes, slashes and the second note of a
/// trill
/// </summary>
public partial class NoteDrawingTest
{
    // An empty bar is wider in music with sixteenths
    [TestCase("c4 c c c R1", "7.88")]
    [TestCase("c8 c c4 c c R1", "7.94")]
    [TestCase("c16 c c c c4 c c R1", "15.7")]
    public void EmptyBarIsWiderNearSixteenths(string notes, string expected)
    {
        Assert.That(Draw(new LastBarReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Many bars in one, with their number: up to ten in signs that add up to it
    [TestCase("R1*2 c1 R1", "W | W | - | W")]
    [TestCase(@"\compressMMRests { R1 R1*2 R1*3 R1*4 }", "W | 2D | 3DW | 4L")]
    [TestCase(@"\compressMMRests { R1*7 R1*10 R1*11 R1*120 }", "7LDW | 10MD | 11= | 120=")]
    [TestCase(@"\compressEmptyMeasures R1*2 \expandEmptyMeasures R1*2", "2D | W | W")]
    // The signs of both voices, but one number
    [TestCase(@"\compressMMRests { << { R1*2 } \\ { R1*2 } >> c1 }", "2D | -")]
    [TestCase(@"\compressMMRests { << { R1*2 } \\ { c1 c } >> c1 }", "W | W | -")]
    [TestCase(@"\repeat volta 2 { \compressMMRests R1*2 } c1", "2D | -")]
    public void ManyBarsOfRestInOne(string notes, string expected)
    {
        Assert.That(Draw(new ManyRestReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each bar counts as much as the sign for one of them
    [TestCase(@"\time 3/4 \compressMMRests { R2.*5 c''2. }", "5LW | -")]
    [TestCase(@"\time 4/2 \compressMMRests { R1*2 R1*4 R1*10 }", "D | 2L | 5MD")]
    public void ManyBarsOfRestInOtherMeters(string notes, string expected)
    {
        string staff = @"\new Staff { " + notes + " }";
        Assert.That(DrawScore(new ManyRestReader(), staff), Is.EqualTo(expected));
    }

    // Only where all staves rest, up to what any of them has next
    [TestCase(@"\compressMMRests R1*3 c1", "R1*3 c1", "3DW | -")]
    [TestCase("R1*3 c1", @"\compressMMRests R1*3 c1", "3DW | -")]
    [TestCase(@"\compressMMRests R1*3 c1", "c1 R1*2 c1", "W | 2D | -")]
    [TestCase(@"\compressMMRests R1*3 c1", "R1*2 c1 c", "2D | W | -")]
    [TestCase(@"\compressMMRests R1*4", "R1 R1*3", "W | 3DW")]
    [TestCase(@"\compressMMRests R1*4", @"R1*2 \bar ""||"" R1*2", "2D | 2D")]
    [TestCase(@"\compressMMRests R1*3 c1", "R1*2", "2D | W | -")]
    [TestCase(@"\compressMMRests R1*3", "c4 c c c c1 c", "W | W | W")]
    public void ManyBarsOfRestInTwoStaves(string upper, string lower, string expected)
    {
        Assert.That(
            Draw(new ManyRestReader(), CMajor, "4/4", upper, lower), Is.EqualTo(expected));
    }

    [Test]
    public void ManyBarsOfRestHaveTheirMarksOverTheNumber()
    {
        Assert.That(
            Draw(
                new HeightReader.Builder().Name("fermata").Other("time 3").Build(),
                CMajor,
                "4/4",
                @"\compressMMRests R1*3\fermata"),
            Is.EqualTo("over"));
    }

    [TestCase("c4 c c c", "same place", Description = "p at R1")]
    [TestCase("cis4 c c c", "same place", Description = "p at R1 over a sharp")]
    public void WhatStartsWithABarOfRestIsAtItsStart_LeftPAndQuarterStemUpInTwoStaves(
        string lower, string expected)
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("p")
                .Other("quarter stem up")
                .Build(), CMajor, "4/4", @"R1\p", lower),
            Is.EqualTo(expected));
    }

    [Test]
    public void WhatStartsWithABarOfRestIsAtItsStart_TempoAtR1()
    {
        Assert.That(
            Draw(
                new LeftReader.Builder().Name("tempo quarter").Other("quarter stem up").Build(),
                CMajor,
                "4/4",
                @"c1 \tempo 4 = 90 R1",
                "c1 c4 c c c"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void WhatStartsWithABarOfRestIsAtItsStart_FermataAtR1()
    {
        Assert.That(
            Draw(new LeftReader.Builder()
                .Name("fermata")
                .Other("whole rest")
                .Build(), CMajor, "4/4", @"R1\fermata", "c4 c c c"),
            Is.EqualTo("same place"));
    }

    [Test]
    public void WhatStartsWithABarOfRestIsAtItsStart_FermataOverR1()
    {
        Assert.That(
            Draw(new OverReader("fermata"), CMajor, "4/4", @"R1\fermata"),
            Is.EqualTo("over all"));
    }

    // Heads of other shapes have stems and flags of their own, as no glyph has them all
    [TestCase(@"\xNotesOn c4 d8 r r2", "2 cross, 1 eighth flag down, 0 quarter stem up")]
    [TestCase(@"\xNotesOn c2 d4. e8", "1 hollow cross, 2 cross, 1 dot, 0 half stem up")]
    [TestCase(@"\xNotesOn c1", "1 hollow cross, 0 cross, 0 whole")]
    [TestCase(@"\harmonicsOn c4 r d2", "2 diamond, 0 half stem up")]
    [TestCase(@"\harmonicsOn c1", "1 whole diamond, 0 whole")]
    [TestCase(@"<c g\harmonic>4 c\harmonic c2", "1 head, 2 diamond, 1 half stem up")]
    [TestCase(@"\xNotesOn c8 d e <f a> r2", "5 cross, 1 beam, 0 head")]
    [TestCase(
        @"\xNote c4 d <\xNote c g>2",
        "1 cross, 1 hollow cross, 1 quarter stem down, 1 half head")]
    [TestCase(@"<\xNote c g>4 q <c g> r", "2 cross, 4 head")]
    // The head of each piece of a note that is cut at a barline is the same
    [TestCase(@"\xNotesOn r2. c4", "1 cross")]
    [TestCase(@"\xNotesOn \grace d8 c4 r2.", "2 cross, 1 eighth flag up")]
    public void HeadsOfOtherShapes(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Two voices share a head only if it has the same shape in both
    [TestCase(@"\xNotesOn e4", "1 quarter stem up, 1 cross", "beside")]
    [TestCase(@"\harmonicsOn e4", "1 quarter stem up, 1 diamond", "beside")]
    [TestCase(@"\xNotesOn e4", "2 cross", "same place")]
    public void HeadsOfTwoVoicesOnOneLine(string lower, string count, string expected)
    {
        string upper = count == "2 cross" ? @"\xNotesOn e4" : "e4";
        string notes = "<< { " + upper + @" } \\ { " + lower + " } >> r2.";
        Assert.That(Count(count, CMajor, "4/4", notes), Is.EqualTo(count));
        Assert.That(Draw(new TwoHeadsReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Heads, stems, flags, dots, accidentals, ledger lines and rests are gone, but not what is at
    // the notes
    [TestCase(@"\hideNotes d4 r8 cis8 d4. e8", "0 quarter stem down, 0 eighth rest, 0 dot, 0 sharp")]
    [TestCase(@"\hideNotes <c e>4 d4:16 r2", "0 head, 0 half rest")]
    [TestCase(@"d4 \hideNotes d \unHideNotes d d", "3 quarter stem down")]
    [TestCase(@"\hideNotes d4\p d\fermata d2~ d1", "1 p, 1 fermata, 1 tie, 0 half stem down")]
    [TestCase(@"\hideNotes \grace e8 d4 r2.", "0 eighth flag up, 0 head")]
    // Each piece of a note that is cut at a barline is hidden, but not the tie
    [TestCase(@"r2. \hideNotes d2 \unHideNotes r2.", "0 tie, 0 half stem down")]
    // A rest for a whole bar is still there
    [TestCase(@"\hideNotes R1", "1 whole rest")]
    // The beam stays while one of its notes can be seen
    [TestCase(@"d8 \hideNotes e f \unHideNotes e r2", "2 head, 1 beam")]
    [TestCase(@"\hideNotes d8 e \unHideNotes f e r2", "2 head, 1 beam")]
    [TestCase(@"\hideNotes d8 e f e r2", "0 head, 0 beam")]
    public void HiddenNotesAreNotDrawn(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The last note is as far from the first one when those between them are hidden
    [TestCase(@"g4 cis8 <d a> r4 g", "3000")]
    [TestCase(@"g4 \hideNotes cis8 <d a> r4 \unHideNotes g", "3000")]
    public void HiddenNotesTakeTheirRoom(string notes, string expected)
    {
        Assert.That(
            Draw(new NoteRoomReader("quarter stem down"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Only the head or the rest itself is gone
    [TestCase(
        @"\hide cis4. \hide d8 \hide r4. \hide r8",
        "1 sharp, 2 dot, 1 eighth flag down, 2 stem")]
    [TestCase(@"<\hide c g>4 q r2", "2 head, 1 half rest, 2 stem")]
    [TestCase(
        @"\hide c,4 d2.",
        "1 half stem down, 1 dot, 1 stem, 2 ledger line")]
    [TestCase(@"\hide c8[ d] r4 r2", "1 head, 1 half rest, 1 quarter rest, 2 stem, 1 beam")]
    [TestCase(@"\hide d4-. \hide d\p \hide d2~ d1", "1 p, 1 staccato above, 3 stem, 1 tie")]
    [TestCase(
        @"\grace \hide d8 c4 r2.",
        "1 quarter stem up, 1 dot, 1 eighth flag up at 70%, 1 half rest")]
    public void HiddenHeadsLeaveTheRest(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"g4 \hide cis8 \hide <d a> \hide r4 g", "3000")]
    public void HiddenHeadsTakeTheirRoom(string notes, string expected)
    {
        Assert.That(
            Draw(new NoteRoomReader("quarter stem down"), CMajor, "4/4", notes),
            Is.EqualTo(expected));
    }

    // Heads, rests and signs are smaller, but stems are as long and as thick as others
    [TestCase(
        @"\tiny cis4. r8 r4. d8",
        "2 head at 79%, 1 sharp at 79%, 2 dot at 79%, 1 eighth flag down at 79%, 1"
            + " quarter rest at 79%, 1 eighth rest at 79%, 2 stem")]
    [TestCase(
        @"\teeny d4 \small d \large d \huge d",
        "1 head at 71%, 1 head at 89%, 1 head at 112%, 1 head at 126%, 4 stem")]
    [TestCase(
        @"\once \tiny d4 d2.",
        "1 head at 79%, 1 half stem down, 1 dot, 1 stem")]
    [TestCase(
        @"\tiny d8 e r4 r2",
        "2 head at 79%, 1 half rest at 79%, 1 quarter rest at 79%, 2 stem, 1 beam")]
    [TestCase(
        @"\tiny \tuplet 3/2 { d4 e f } r2",
        "3 head at 79%, 1 half rest at 79%, 1 triplet at 35%, 5 stem")]
    [TestCase(
        @"\tiny d4-. d\p d2\fermata",
        "2 head at 79%, 1 half head at 79%, 1 p at 79%, 1 staccato above at 79%, 1"
            + " fermata at 79%, 3 stem")]
    [TestCase(
        @"\tiny <d f>4\arpeggio c,2.",
        "2 head at 79%, 1 half head at 79%, 1 dot at 79%, 2 stem")]
    [TestCase(@"\tiny R1", "1 whole rest at 79%")]
    [TestCase(
        @"<< { \tiny b4 c' } \\ { g,4 a, } >> r2",
        "2 head at 79%, 2 quarter stem down, 1 half rest, 2 stem")]
    public void SmallAndLargeNotes(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // A flag or a beam is where the stem would end
    [TestCase(@"\omit Stem d4 d8 r d2", "2 head, 1 half head, 1 eighth flag down, 1 eighth rest")]
    [TestCase(@"\omit Stem d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest, 1 beam")]
    [TestCase(@"\omit Flag d8 r d16 r8. r2", "2 head, 1 dot, 1 half rest, 2 eighth rest, 2 stem")]
    [TestCase(@"\omit Dots d4. r4. r4", "1 quarter stem down, 2 quarter rest")]
    [TestCase(
        @"\omit Accidental cis4 dis! eis? r",
        "1 quarter stem up, 2 quarter stem down, 1 sharp, 1 quarter rest")]
    [TestCase(
        @"\omit TupletNumber \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 2 stem")]
    [TestCase(
        @"\omit TupletBracket \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 1 triplet at 44%")]
    [TestCase(
        @"\omit TupletBracket \omit TupletNumber \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest")]
    [TestCase(
        @"\once \omit TupletNumber \tuplet 3/2 { d8 e f } \tuplet 3/2 { d e f } r2",
        "6 head, 1 half rest, 1 triplet at 44%, 6 stem, 2 beam")]
    [TestCase(@"\omit NoteHead d4. e8 c,2", "1 dot, 1 eighth flag down, 3 stem")]
    [TestCase(@"\omit Rest r4 d d r", "2 quarter stem down")]
    [TestCase(
        @"\omit Beam d8 e r4 \undo \omit Beam d8 e r4",
        "4 head, 2 quarter rest, 4 stem, 1 beam")]
    [TestCase(@"\omit Tie d2~ d", "2 half stem down")]
    [TestCase(@"\omit Slur d2( d)", "2 half stem down")]
    [TestCase(@"\omit Script d4-. d\fermata d2", "1 half stem down, 2 quarter stem down")]
    [TestCase(@"\omit Fingering d2-. d-1", "2 half stem down, 1 staccato above")]
    [TestCase(@"\omit DynamicText d2\p \once \hide BreathingSign d\breathe", "2 half stem down")]
    public void SignsThatAreLeftOut(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Hidden ones are not drawn either, but the first stem hides its beams too
    [TestCase(@"\hide Stem d4 d8 r d2", "2 head, 1 half head, 1 eighth rest")]
    [TestCase(@"\hide Stem d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest")]
    [TestCase(@"\once \hide Stem d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest, 1 stem")]
    [TestCase(
        @"d8 \once \hide Stem e r4 r2",
        "2 head, 1 half rest, 1 quarter rest, 1 stem, 1 beam")]
    [TestCase(@"\hide Flag d8 r d16 r8. r2", "2 head, 1 dot, 1 half rest, 2 eighth rest, 2 stem")]
    [TestCase(@"\hide Dots d4. r4. r4", "1 quarter stem down, 2 quarter rest")]
    [TestCase(
        @"\hide Accidental cis4 dis r2",
        "1 quarter stem up, 1 quarter stem down, 1 half rest")]
    [TestCase(
        @"\hide TupletNumber \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 2 stem")]
    [TestCase(
        @"\hide TupletBracket \tuplet 3/2 { d4 e f } r2",
        "3 quarter stem down, 1 half rest, 1 triplet at 44%")]
    [TestCase(@"\hide NoteHead d4. e8 d2", "1 dot, 1 eighth flag down, 3 stem")]
    [TestCase(@"\hide Rest r4 d d r", "2 quarter stem down")]
    [TestCase(@"\hide Beam d8 e r4 r2", "2 head, 1 half rest, 1 quarter rest, 2 stem")]
    [TestCase(@"\once \hide Tie d4~ d~ d2", "1 half stem down, 2 quarter stem down, 1 tie")]
    [TestCase(@"\hide Slur \hide Hairpin d2(\< d)\!", "2 half stem down")]
    [TestCase(@"\hide Script d4-. d\fermata d2", "1 half stem down, 2 quarter stem down")]
    [TestCase(
        @"\hide Fingering \hide DynamicText d2-.\p d-1",
        "2 half stem down, 1 staccato above")]
    public void SignsThatAreHidden(string notes, string expected)
    {
        Assert.That(Draw(new LookReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Each quarter of a \tupletSpan 4 has a number of its own
    [TestCase(@"\tupletSpan 4 \tuplet 3/2 { d8 e f d e f } r2", "2 triplet")]
    [TestCase(@"\tupletSpan 2 \tuplet 3/2 { d8 e f d e f } r2", "1 triplet")]
    public void TupletSpan(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Slashes are hollow from a half on, and have no accidentals
    [TestCase(@"\improvisationOn d4 d8 r d2", "2 slash head, 1 hollow slash head, 0 head, 0 dot")]
    [TestCase(@"\improvisationOn cis1", "1 hollow slash head, 0 whole, 0 sharp")]
    [TestCase(@"\improvisationOn <d fis>4 d8 d r2", "4 slash head, 1 beam, 0 sharp")]
    [TestCase(@"\improvisationOn r2. d4", "1 slash head")]
    [TestCase(@"\improvisationOn \grace d8 d4 r2.", "2 slash head, 1 eighth flag up")]
    // The next note has its own accidental, as nobody saw that of the slash
    [TestCase(@"\improvisationOn cis4 \improvisationOff cis cis r", "1 slash head, 1 sharp")]
    [TestCase(@"\improvisationOn cis4 \improvisationOff c r2", "1 slash head, 0 natural")]
    public void SlashesForARhythm(string notes, string expected)
    {
        Assert.That(Count(expected, CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // They are twice as high as other heads
    [TestCase(@"\improvisationOn e4-. d d2", "staccato above", "2 high, staccato above over it")]
    [TestCase(@"\improvisationOn a4-> d d2", "accent above", "2 high, accent above over it")]
    public void SlashesHaveRoomForSigns(string notes, string sign, string expected)
    {
        Assert.That(Draw(new SlashReader(sign), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // The second note of a trill is a small head after its note, dots and flag
    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan", "flat 5 after 1")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan e d2.\stopTrillSpan", "natural 5 after 1")]
    [TestCase(@"\pitchedTrill d4.\startTrillSpan fis e8\stopTrillSpan d2", "sharp 6 after 1")]
    [TestCase(@"\pitchedTrill c8\startTrillSpan d d4.\stopTrillSpan d2", "natural 4 after 1")]
    [TestCase(@"\pitchedTrill <d f>4\startTrillSpan g e2.\stopTrillSpan", "natural 7 after 2")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan c'' d2.\stopTrillSpan", "natural 17 after 1")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan cis d2.\stopTrillSpan", "sharp 3 after 1")]
    [TestCase(
        @"\afterGrace \pitchedTrill d2\startTrillSpan ees { c16 d } e2\stopTrillSpan",
        "flat 5 after 1")]
    [TestCase(
        @"\pitchedTrill \parenthesize d4\startTrillSpan ees d2.\stopTrillSpan",
        "flat 5 after 1")]
    public void SecondNoteOfATrillIsASmallHeadInParentheses(string notes, string expected)
    {
        Assert.That(Draw(new TrillHeadReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    // Its accidental is left out only after the same sharp or flat in the bar, and it holds for the
    // notes after it
    [TestCase(@"ees4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan", "5 after 2")]
    [TestCase(@"ees4 \pitchedTrill d4\startTrillSpan ees! d2\stopTrillSpan", "flat 5 after 2")]
    [TestCase(@"ees4 \pitchedTrill d4\startTrillSpan e d2\stopTrillSpan", "natural 5 after 2")]
    [TestCase(@"ees1 \pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan", "flat 5 after 2")]
    [TestCase(@"ees'4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan", "flat 5 after 2")]
    [TestCase(@"\pitchedTrill <d ees>4\startTrillSpan ees d2.\stopTrillSpan", "flat 5 after 2")]
    [TestCase(
        @"\pitchedTrill d4\startTrillSpan ees \pitchedTrill d\stopTrillSpan\startTrillSpan ees"
            + @" d2\stopTrillSpan",
        "flat 5 after 1; 5 after 2")]
    [TestCase(@"ees1~ ees4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan", "flat 5 after 3")]
    [TestCase(
        @"<< { d4 e2. } \\ { ees,4 \pitchedTrill d4\startTrillSpan ees d2\stopTrillSpan } >>",
        "flat 5 after 4")]
    public void SecondNoteOfATrillHasItsAccidental(string notes, string expected)
    {
        Assert.That(Draw(new TrillHeadReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d4\stopTrillSpan ees2", "1 flat, 0 natural")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d4\stopTrillSpan e2", "1 flat, 1 natural")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan ees1", "2 flat, 0 natural")]
    [TestCase(@"\pitchedTrill d4\startTrillSpan e d4\stopTrillSpan ees2", "1 flat, 1 natural")]
    [TestCase(
        @"<< { r4 c' ees2 } \\ { \pitchedTrill d4\startTrillSpan ees d2.\stopTrillSpan } >>",
        "1 flat, 0 natural")]
    // Its own note counts more
    [TestCase(@"\pitchedTrill ees4\startTrillSpan e d4\stopTrillSpan e2", "1 flat, 2 natural")]
    [TestCase(@"\pitchedTrill ees4\startTrillSpan e d4\stopTrillSpan ees2", "1 flat, 1 natural")]
    public void SecondNoteOfATrillCountsForTheNotesAfterIt(string notes, string expected)
    {
        Assert.That(
            Draw(new CountReader("0 flat, 0 natural"), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
