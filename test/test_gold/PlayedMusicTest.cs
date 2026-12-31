using NUnit.Framework;

/// <summary>How music is played: which notes sound, when, and how long</summary>
[TestFixture]
public partial class PlayedMusicTest : MusicTest
{
    // Dots last longer, ties are held and rests are silent: fis is struck once, and the rest ends
    // it
    // Each moment that is waited for is in seconds from the start
    [Test]
    public void DotsLastLonger()
    {
        Assert.That(
            Play("d4. e8 fis2~ fis4 r4"),
            Is.EqualTo(
                "6 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1.5, 2, 4, 5,"
                    + " 6"));
    }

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

    // The same note of both parts is struck once
    [Test]
    public void TwoPartsOnOneStaff()
    {
        Assert.That(
            Play(@"\partCombine { c'4 c' r c' } { a4 c' b r }"),
            Is.EqualTo(
                "4 seconds: on 57, on 60, off 57, off 60, on 60, off 60, on 59, off 59, on 60,"
                    + " off 60; waits for 1, 2, 3, 4"));
    }

    // It plays only while the parts are apart; after that the first voice has the notes of both
    [Test]
    public void SecondVoiceOfTwoParts()
    {
        Assert.That(
            PlaySecondVoice(@"\partCombine { c'2 d'4 r } { r4 e b f }"),
            Is.EqualTo("4 seconds: on 52, off 52; waits for 1, 2, 3, 4"));
    }

    [Test]
    public void DoubleWholeLastsAsLongAsTwoWholeOnes()
    {
        Assert.That(
            Play(@"d\breve e1"),
            Is.EqualTo("12 seconds: on 50, off 50, on 52, off 52; waits for 8, 12"));
    }

    [TestCase(@"d\longa e1", "20 seconds: on 50, off 50, on 52, off 52; waits for 16, 20")]
    [TestCase(
        "d256 e r128 f8",
        "0.5625 seconds: on 50, off 50, on 52, off 52, on 53, off 53; waits for 0.01563, 0.03125,"
            + " 0.0625, 0.5625")]
    [TestCase(
        "d4*3/2 e r8*2 f4",
        "5 seconds: on 50, off 50, on 52, off 52, on 53, off 53; waits for 1.5, 3, 4, 5")]
    [TestCase(@"\skip d4 e", "2 seconds: on 52, off 52; waits for 1, 2")]
    public void LongestAndMultipliedNotes(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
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
    // A ~ inside the chord holds only its own note: here c, while e is struck again
    [TestCase(
        "<c~ e>4 <c e>", "2 seconds: on 48, on 52, off 52, on 52, off 48, off 52; waits for 1, 2")]
    [TestCase(
        "<c e~ g>4 <d e f>",
        "2 seconds: on 48, on 52, on 55, off 48, off 55, on 50, on 53, off 50, off 52, off 53;"
            + " waits for 1, 2")]
    public void TieHoldsOnlyWhatComesAgain(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // An articulation inside a chord is only for its own note, and adds to those after the chord
    [TestCase(
        "<c-. e>4 d",
        "2 seconds: on 48, on 52, off 48, off 52, on 50, off 50; waits for 0.5, 1, 2")]
    [TestCase(
        "<c-. e-!>4", "1 seconds: on 48, on 52, off 52, off 48; waits for 0.125, 0.5, 1")]
    [TestCase(
        "<c-. e>4-.", "1 seconds: on 48, on 52, off 48, off 52; waits for 0.25, 0.5, 1")]
    [TestCase(
        "<c-.~ e>4 <c e>",
        "2 seconds: on 48, on 52, off 52, on 52, off 48, off 52; waits for 1, 2")]
    [TestCase(
        @"\grace <c-. e>8 d4",
        "1 seconds: on 48, on 52, off 48, off 52, on 50, off 50; waits for 0.05625, 0.1125, 1")]
    [TestCase(
        "<c-. e>4:8",
        "1 seconds: on 48, on 52, off 48, off 52, on 48, on 52, off 48, off 52;"
            + " waits for 0.25, 0.5, 0.75, 1")]
    // Where the chord slides on, its notes stay until then, and so does the note of an ornament
    [TestCase(
        @"<c-. e>4\glissando <d f>",
        "2 seconds: on 48, on 52, off 48, off 52, on 49, on 53, off 49, off 53, on 50, on 53,"
            + " off 50, off 53; waits for 0.95, 1, 2")]
    [TestCase(
        @"<c-. a>4\prall",
        "1 seconds: on 48, on 57, off 57, on 59, off 59, on 57, off 48, off 57;"
            + " waits for 0.1, 0.2, 0.5, 1")]
    [TestCase(
        @"<c a-.>4\prall",
        "1 seconds: on 48, on 57, off 57, on 59, off 59, on 57, off 48, off 57;"
            + " waits for 0.1, 0.2, 1")]
    [TestCase(
        @"\afterGrace <c-. e>4 { d16 }",
        "1 seconds: on 48, on 52, off 48, off 52, on 50, off 50; waits for 0.5, 0.94375, 1")]
    public void ArticulationInsideAChordIsForItsNote(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // Backwards, a tie holds the note that comes first then, and a tuplet stays as fast as it is
    [TestCase(
        @"\retrograde { c4 d8~ 4 }",
        "2.5 seconds: on 50, off 50, on 48, off 48; waits for 1, 1.5, 2.5")]
    [TestCase(
        @"\retrograde { \tuplet 3/2 { c4 d8 } e4 }",
        "2 seconds: on 52, off 52, on 50, off 50, on 48, off 48; waits for 1, 1.33333, 2")]
    // What is left out has no time either
    [TestCase(
        @"\keepWithTag ""a"" { \tag ""a"" c4 \tag ""b"" d1 e4 }",
        "2 seconds: on 48, off 48, on 52, off 52; waits for 1, 2")]
    public void MusicTurnedAroundAndLeftOut(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void TwoNamesOfOneKeyOnThePianoAreStruckOnce()
    {
        Assert.That(Play("<cis des>4"), Is.EqualTo("1 seconds: on 49, off 49; waits for 1"));
    }

    [Test]
    public void ThreeInTheTimeOfTwo()
    {
        Assert.That(
            Play(@"\tuplet 3/2 { d8 e d~ } d8"),
            Is.EqualTo(
                "1.5 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.33333,"
                    + " 0.66667, 1, 1.5"));
    }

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

    [TestCase(
        "d4:8 e", "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52; waits for 0.5, 1, 2")]
    [TestCase(
        "<d f>4:8",
        "1 seconds: on 50, on 53, off 50, off 53, on 50, on 53, off 50, off 53; waits for 0.5, 1")]
    [TestCase(
        @"\tuplet 3/2 { d4:8 e f }",
        "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52, on 53, off 53;"
            + " waits for 0.33333, 0.66667, 1.33333, 2")]
    // A \repeat tremolo goes to and fro between two notes
    [TestCase(
        @"\repeat tremolo 2 { d8 e } fis4",
        "3 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 54, off 54;"
            + " waits for 0.5, 1, 1.5, 2, 3")]
    [TestCase(
        @"\repeat tremolo 2 { <d f>8 e~ } e4",
        "3 seconds: on 50, on 53, off 50, off 53, on 52, off 52, on 50, on 53, off 50, off 53,"
            + " on 52, off 52; waits for 0.5, 1, 1.5, 2, 3")]
    [TestCase(
        @"\repeat percent 2 { \repeat tremolo 2 { d8 e } }",
        "4 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50,"
            + " on 52, off 52, on 50, off 50, on 52, off 52; waits for 0.5, 1, 1.5, 2, 2.5, 3, 3.5,"
            + " 4")]
    public void TremoloStrikesANoteAgainAndAgain(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // The first voice goes on, so a tie may lead into the others and out of them
    [Test]
    public void TieGoesThroughPassingVoices()
    {
        Assert.That(
            Play(@"d4~ << { \voiceOne d~ } \new Voice { \voiceTwo a, } >> \oneVoice d e"),
            Is.EqualTo("4 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3, 4"));
    }

    [Test]
    public void FirstStrokeOfATremoloHoldsATieOn()
    {
        Assert.That(
            Play("d4~ d:8~ d"),
            Is.EqualTo("3 seconds: on 50, off 50, on 50, off 50; waits for 1, 1.5, 2, 3"));
    }

    [Test]
    public void EachStrokeOfAStaccatoTremoloIsShort()
    {
        Assert.That(
            Play("d4:8-."),
            Is.EqualTo("1 seconds: on 50, off 50, on 50, off 50; waits for 0.25, 0.5, 0.75, 1"));
    }

    // In half steps of 0.05 seconds at the end of the note, up or down
    [TestCase(
        @"d4\glissando e",
        "2 seconds: on 50, off 50, on 51, off 51, on 52, off 52; waits for 0.95, 1, 2")]
    [TestCase(
        @"f4\glissando d",
        "2 seconds: on 53, off 53, on 52, off 52, on 51, off 51, on 50, off 50;"
            + " waits for 0.9, 0.95, 1, 2")]
    [TestCase(
        @"d4\glissando dis", "2 seconds: on 50, off 50, on 51, off 51; waits for 1, 2")]
    [TestCase(@"d4\glissando d", "2 seconds: on 50, off 50, on 50, off 50; waits for 1, 2")]
    // In at most half the time of a short note, where some half steps are left out
    [TestCase(
        @"\tempo 4 = 240 d16\glissando a r8",
        "0.25 seconds: on 50, off 50, on 54, off 54, on 57, off 57;"
            + " waits for 0.03125, 0.0625, 0.125, 0.25")]
    // Before the end of a short note
    [TestCase(
        @"d4-.\glissando e",
        "2 seconds: on 50, off 50, on 51, off 51, on 52, off 52; waits for 0.45, 0.5, 1, 2")]
    // Each note of a chord to its own one; the third has none, and a tied one stays
    [TestCase(
        @"<d f a>4\glissando <e gis>",
        "2 seconds: on 50, on 53, on 57, off 50, off 53, on 51, on 54, off 54, on 55,"
            + " off 51, off 55, off 57, on 52, on 56, off 52, off 56; waits for 0.9, 0.95, 1, 2")]
    [TestCase(
        @"<d f>4~\glissando <d g>",
        "2 seconds: on 50, on 53, off 53, on 54, off 54, on 55, off 50, off 55;"
            + " waits for 0.95, 1, 2")]
    // After the notes of an ornament
    [TestCase(
        @"d4\mordent\glissando e",
        "2 seconds: on 50, off 50, on 48, off 48, on 50, off 50, on 51, off 51, on 52, off 52;"
            + " waits for 0.1, 0.2, 0.95, 1, 2")]
    public void SlidesGoInHalfSteps(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\grace d8\glissando f4",
        "1 seconds: on 50, off 50, on 51, off 51, on 52, off 52, on 53, off 53;"
            + " waits for 0.05625, 0.08438, 0.1125, 1")]
    [TestCase(
        @"d4\glissando \grace f8 g4",
        "2 seconds: on 50, off 50, on 51, off 51, on 52, off 52, on 53, off 53, on 55, off 55;"
            + " waits for 0.7875, 0.8375, 0.8875, 1, 2")]
    [TestCase(
        @"\afterGrace d4 { e16 f\glissando } d4",
        "2 seconds: on 50, off 50, on 52, off 52, on 53, off 53, on 51, off 51, on 50, off 50;"
            + " waits for 0.8875, 0.94375, 0.97188, 1, 2")]
    public void SlidesFromAndToGraceNotes(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // A slur changes nothing here: notes last until the next one anyway
    [Test]
    public void SlurChangesNothingHere()
    {
        Assert.That(
            Play("d4( e)"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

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

    [Test]
    public void BowStrokeIsOnlyDrawn()
    {
        Assert.That(
            Play(@"d4\downbow r e\upbow"),
            Is.EqualTo("3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3"));
    }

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

    // A range is played at its middle, here at 60
    [Test]
    public void RangeOfTemposIsPlayedAtItsMiddle()
    {
        Assert.That(
            Play(@"\tempo 4 = 50 - 70 d1"),
            Is.EqualTo("4 seconds: on 50, off 50; waits for 4"));
    }

    [Test]
    public void TempoAtTheStartOfANoteDecidesHowLongHalfASecondOfItIs()
    {
        Assert.That(
            Play(@"\tempo 4 = 240 d1-. \tempo 4 = 30 d-."),
            Is.EqualTo("9 seconds: on 50, off 50, on 50, off 50; waits for 0.5, 1, 1.5, 9"));
    }

    [Test]
    public void AccidentalsOfOtherStylesSoundTheSame()
    {
        Assert.That(
            Play(@"\accidentalStyle forget dis4 d"),
            Is.EqualTo("2 seconds: on 51, off 51, on 50, off 50; waits for 1, 2"));
    }

    // What is left out, or not drawn, still sounds
    [TestCase("")]
    [TestCase(@"\omit NoteHead \omit Staff.BarLine")]
    [TestCase(@"\override NoteHead.color = ""red"" \override Tie.color = ""blue"" \aikenHeads")]
    [TestCase(@"\mergeDifferentlyHeadedOn \once \mergeDifferentlyDottedOn")]
    [TestCase(@"\hide Tie \omit Script \omit Slur \omit Staff.KeySignature")]
    [TestCase(@"\omit Tie \hide Script \omit DynamicText \omit Staff.Clef")]
    public void SignsThatAreLeftOutSoundTheSame(string without)
    {
        string notes = @" \key d \major fis4-.\f d2~ d4( e1) r";
        Assert.That(
            Play(without + notes),
            Is.EqualTo(
                "12 seconds: on 54, off 54, on 50, off 50, on 52, off 52;"
                    + " waits for 0.5, 1, 3, 4, 8, 12"));
    }

    [Test]
    public void NoteThatFallsSoundsTheSame()
    {
        Assert.That(
            Play(@"d1\bendAfter -4"), Is.EqualTo("4 seconds: on 50, off 50; waits for 4"));
    }

    [Test]
    public void NotesInParenthesesSoundTheSame()
    {
        Assert.That(
            Play(@"\parenthesize d1 <d \parenthesize d'>1"),
            Is.EqualTo("8 seconds: on 50, off 50, on 50, on 62, off 50, off 62; waits for 4, 8"));
    }

    [Test]
    public void ManyBarsOfRestInOneAreAsLong()
    {
        Assert.That(
            Play(@"d1 \compressMMRests R1*3 d1"),
            Is.EqualTo("20 seconds: on 50, off 50, on 50, off 50; waits for 4, 8, 12, 16, 20"));
    }

    [Test]
    public void SidesOfTupletsChangeNoTimes()
    {
        Assert.That(
            Play(@"\tupletUp \tuplet 3/2 { d2 \tupletDown e d }"),
            Is.EqualTo(
                "4 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 1.33333,"
                    + " 2.66667, 4"));
    }

    // One in another staff holds too, also when it starts during a note
    [Test]
    public void TempoInAnotherStaffHoldsToo()
    {
        Assert.That(
            PlayWithOtherStaff("d2 e", @"r4 \tempo 4 = 120 r2."),
            Is.EqualTo("2.5 seconds: on 50, off 50, on 52, off 52; waits for 1.5, 2.5"));
    }

    [TestCase(@"<< { d1 } \\ { s2 \tempo 4 = 120 s2 } >>", "3 seconds: on 50, off 50; waits for 3")]
    [TestCase(
        @"<< { \repeat volta 2 { d1 } e } \\ { s2 \tempo 4 = 120 s2 s1 } >>",
        "7 seconds: on 50, off 50, on 50, off 50, on 52, off 52; waits for 3, 5, 7")]
    public void TempoInAnotherVoiceHoldsInEveryPass(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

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
}
