using NUnit.Framework;

/// <summary>How music is played: which notes sound, when, and how long</summary>
[TestFixture]
public class PlayedMusicTest : MusicTest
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

    [Test]
    public void VoicesInsideATriplet()
    {
        Assert.That(
            Play(@"\tuplet 3/2 { d2 << { e2 d } \\ { c1 } >> }"),
            Is.EqualTo(
                "4 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 1.33333,"
                    + " 2.66667, 4"));
    }

    [Test]
    public void PickupIsPlayedRightAway()
    {
        Assert.That(
            PlayInTime(@"4/4 \partial 4", "d4 e1"),
            Is.EqualTo("5 seconds: on 50, off 50, on 52, off 52; waits for 1, 5"));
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
    // A \repeat segno is played the same way
    [TestCase(
        @"\repeat segno 2 { d1 } \alternative { { e4 } { fis4 } }",
        "10 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 54, off 54; waits for 4, 5,"
            + " 9, 10")]
    // In the last pass it ends at the \fine
    [TestCase(
        @"\repeat segno 2 { d4 e \volta 2 \fine \volta 1 fis }",
        "5 seconds: on 50, off 50, on 52, off 52, on 54, off 54, on 50, off 50, on 52, off 52;"
            + " waits for 1, 2, 3, 4, 5")]
    [TestCase(
        @"d1 \repeat segno 3 { e4 \volta 3 \fine \volta 1,2 { fis4 } }",
        "9 seconds: on 50, off 50, on 52, off 52, on 54, off 54, on 52, off 52, on 54, off 54,"
            + " on 52, off 52; waits for 4, 5, 6, 7, 8, 9")]
    // So is what a sign of a \repeat percent stands for
    [TestCase(
        @"\repeat percent 2 { d4 e4 } fis4",
        "5 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 54, off 54;"
            + " waits for 1, 2, 3, 4, 5")]
    [TestCase(
        @"\repeat volta 2 { \repeat percent 2 { d1 e } }",
        "32 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50,"
            + " on 52, off 52, on 50, off 50, on 52, off 52; waits for 4, 8, 12, 16, 20, 24, 28,"
            + " 32")]
    [TestCase(
        @"\repeat percent 2 { d1. e2 }",
        "16 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52; waits for 6, 8,"
            + " 14, 16")]
    [TestCase(
        @"\repeat percent 2 { \repeat percent 2 { d4 } e2 }",
        "8 seconds: on 50, off 50, on 50, off 50, on 52, off 52, on 50, off 50, on 50, off 50,"
            + " on 52, off 52; waits for 1, 2, 4, 5, 6, 8")]
    [TestCase(
        @"\repeat percent 2 { \tempo 4 = 120 d4 \tempo 4 = 60 e }",
        "3 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52; waits for 0.5,"
            + " 1.5, 2, 3")]
    public void RepeatIsPlayedAgain(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // Chord names are played as chords from the root up; N.C. and s are silent
    [TestCase(
        @"\chords { c2 g4:7 r } \new Staff { c2 d4 e }",
        "4 seconds: on 60, on 64, on 67, off 60, off 64, off 67, on 67, on 71, on 74, on 77,"
            + " off 67, off 71, off 74, off 77; waits for 2, 3, 4")]
    [TestCase(
        @"\chords { c2:9/e } \new Staff { c2 }",
        "2 seconds: on 52, on 55, on 58, on 60, on 74, off 52, off 55, off 58, off 60, off 74;"
            + " waits for 2")]
    [TestCase(
        @"\chords { s2 c4/e a:m/+g } \new Staff { c2 d4 e }",
        "4 seconds: on 52, on 55, on 60, off 52, off 55, off 60, on 67, on 69, on 72, on 76,"
            + " off 67, off 69, off 72, off 76; waits for 2, 3, 4")]
    // Chords that are written as notes sound as they are written, also under the last staff
    [TestCase(
        @"\new Staff { c2 d } \new ChordNames { <g c' e'>2 \germanChords <bes d'> }",
        "4 seconds: on 55, on 60, on 64, off 55, off 60, off 64, on 58, on 62, off 58, off 62;"
            + " waits for 2, 4")]
    // They are played again with the repeats of the staves, and stop at a \fine
    [TestCase(
        @"\chords { c1 | d | e } \new Staff { \repeat volta 2 { c1 } \alternative { { d1 } { e1 } } }",
        "16 seconds: on 60, on 64, on 67, off 60, off 64, off 67, on 62, on 66, on 69, off 62,"
            + " off 66, off 69, on 60, on 64, on 67, off 60, off 64, off 67, on 64, on 68, on 71,"
            + " off 64, off 68, off 71; waits for 4, 8, 12, 16")]
    [TestCase(
        @"\chords { c2 d e } \new Staff { \repeat segno 2 { c2 d \volta 2 \fine \volta 1 e } }",
        "10 seconds: on 60, on 64, on 67, off 60, off 64, off 67, on 62, on 66, on 69, off 62,"
            + " off 66, off 69, on 64, on 68, on 71, off 64, off 68, off 71, on 60, on 64, on 67,"
            + " off 60, off 64, off 67, on 62, on 66, on 69, off 62, off 66, off 69;"
            + " waits for 2, 4, 6, 8, 10")]
    // A repeat that ends inside a chord cuts it there, and the last pass holds it on
    [TestCase(
        @"\chords { c1 } \new Staff { \repeat volta 2 { c2 } d2 }",
        "6 seconds: on 60, on 64, on 67, off 60, off 64, off 67, on 60, on 64, on 67, off 60,"
            + " off 64, off 67; waits for 2, 6")]
    // Where a jump lands inside a chord, it is silent until the next one
    [TestCase(
        @"\chords { c1 d } \new Staff { c2 \repeat volta 2 { c2 } \alternative { { d1 } { e1 } } }",
        "10 seconds: on 60, on 64, on 67, off 60, off 64, off 67, on 62, on 66, on 69, off 62,"
            + " off 66, off 69; waits for 4, 8, 10")]
    public void ChordNamesArePlayed(string staves, string expected)
    {
        Assert.That(PlayChords(staves), Is.EqualTo(expected));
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

    [Test]
    public void RestLastsAsLongAsItsBar()
    {
        Assert.That(
            Play(@"\time 5/4 R1*5/2 \time 3/8 R4. \time 4/4 d4"),
            Is.EqualTo("12.5 seconds: on 50, off 50; waits for 5, 10, 11.5, 12.5"));
    }

    [Test]
    public void UnderAnOctaveSignTheNotesSoundAsTheyAreWrittenInLuna()
    {
        Assert.That(
            Play(@"\ottava 1 d4 \ottava 0 e4"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    [Test]
    public void QSoundsLikeTheChordThatItRepeats()
    {
        Assert.That(
            Play("<d fis>4 q"),
            Is.EqualTo(
                "2 seconds: on 50, on 54, off 50, off 54, on 50, on 54, off 50, off 54;"
                    + " waits for 1, 2"));
    }

    [Test]
    public void LengthAloneSoundsLikeTheNoteThatItRepeats()
    {
        Assert.That(
            Play("d4 8 8"),
            Is.EqualTo(
                "2 seconds: on 50, off 50, on 50, off 50, on 50, off 50; waits for 1, 1.5, 2"));
    }

    [Test]
    public void SilenceIsAsLongWithoutARest()
    {
        Assert.That(
            Play("d4 s e"),
            Is.EqualTo("3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3"));
    }

    [Test]
    public void NewLineOfMusicIsOnlySeen()
    {
        Assert.That(Play(@"d1 \break"), Is.EqualTo("4 seconds: on 50, off 50; waits for 4"));
    }

    [TestCase(@"d4 \caesura e4", "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2")]
    [TestCase(@"d4 \breathe e4", "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2")]
    public void BreathMarkDoesNotShortenItsNote(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void CadenzaIsPlayedLikeAllOtherMusic()
    {
        Assert.That(
            Play(@"d4 \cadenzaOn e4 \cadenzaOff fis4"),
            Is.EqualTo(
                "3 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1, 2, 3"));
    }

    [Test]
    public void PartialBarIsPlayedLikeAllOtherMusic()
    {
        Assert.That(
            Play(@"d1 \partial 4 e4 fis4"),
            Is.EqualTo(
                "6 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 4, 5, 6"));
    }

    [TestCase(
        @"d4\laissezVibrer d\repeatTie",
        "2 seconds: on 50, off 50, on 50, off 50; waits for 1, 2")]
    [TestCase(
        @"<d e\laissezVibrer>4 <d e\repeatTie>",
        "2 seconds: on 50, on 52, off 50, off 52, on 50, on 52, off 50, off 52; waits for 1, 2")]
    // Only the one that is really tied is held on
    [TestCase(
        @"<d~ e\laissezVibrer>4 <d e\repeatTie>",
        "2 seconds: on 50, on 52, off 52, on 52, off 50, off 52; waits for 1, 2")]
    public void TiesToNothingAndFromNothingChangeNothingThatIsPlayed(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void NotesOfAnArpeggioStillStartTogether()
    {
        Assert.That(
            Play(@"<d e>4\arpeggio"),
            Is.EqualTo("1 seconds: on 50, on 52, off 50, off 52; waits for 1"));
    }

    [Test]
    public void RestsAsHighAsNotesAreSilent()
    {
        Assert.That(
            Play(@"d4 a\rest d"),
            Is.EqualTo("3 seconds: on 50, off 50, on 50, off 50; waits for 1, 2, 3"));
    }

    [TestCase(@"\xNotesOn <d e>4")]
    [TestCase(@"\xNote <d e>4")]
    [TestCase(@"<\xNote d e>4")]
    [TestCase(@"\hideNotes <d e>4")]
    [TestCase(@"\hide <d e>4")]
    [TestCase(@"<\hide d e>4")]
    [TestCase(@"\tiny <d e>4")]
    [TestCase(@"\omit Stem \omit Accidental <d e>4")]
    [TestCase("<d e>2*1/2")]
    [TestCase("<d e>8*2")]
    [TestCase(@"<d\4 e\3>4")]
    [TestCase(@"<d\rightHandFinger 1 e\rightHandFinger 2>4")]
    [TestCase(@"<d\thumb e>4\espressivo\coda\rtoe")]
    [TestCase(@"\improvisationOn <d e>4")]
    [TestCase(@"<d e\harmonic>4")]
    public void NotesWithOtherHeadsOrNoneSoundTheSame(string notes)
    {
        Assert.That(
            Play(notes), Is.EqualTo("1 seconds: on 50, on 52, off 50, off 52; waits for 1"));
    }

    [Test]
    public void BarlineTakesNoTime()
    {
        Assert.That(
            Play(@"d4 \bar ""||"" e4"),
            Is.EqualTo("2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2"));
    }

    // Repeat signs by hand are only drawn: nothing is played again, and \bar "" is nothing at all
    [TestCase(
        @"d4 \bar "".|:"" e4 \bar "":|."" f4",
        "3 seconds: on 50, off 50, on 52, off 52, on 53, off 53; waits for 1, 2, 3")]
    [TestCase(
        @"d4 \bar "":..:"" e4 \bar """" f4 g \noBreak",
        "4 seconds: on 50, off 50, on 52, off 52, on 53, off 53, on 55, off 55;"
            + " waits for 1, 2, 3, 4")]
    public void RepeatSignsByHandAreNotPlayed(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void PedalGoesDownBeforeItsNoteIsStruck()
    {
        Assert.That(
            Play(@"d4\sustainOn e f\sustainOff\sustainOn g\sustainOff"),
            Is.EqualTo(
                "4 seconds: pedal 127, on 50, off 50, on 52, off 52, pedal 0, pedal 127, on 53,"
                    + " off 53, pedal 0, on 55, off 55; waits for 1, 2, 3, 4"));
    }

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

    [Test]
    public void StrokesOfATremoloPressThePedalOnlyOnce()
    {
        Assert.That(
            Play(@"d4:8\sustainOn"),
            Is.EqualTo(
                "1 seconds: pedal 127, on 50, off 50, on 50, off 50, pedal 0; waits for 0.5, 1"));
    }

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

    [Test]
    public void RepeatThatStartsInTheMiddleOfAPage()
    {
        Assert.That(
            PageTurns("0, 2", @"c1 \repeat volta 2 { d e }"),
            Is.EqualTo("1 at 7.5, 0 at 11.5, 1 at 15.5"));
    }

    [TestCase("0, 2", @"R1*4", "1 at 7.5")]
    [TestCase("0, 2", @"c1 \tempo 4 = 120 d e", "1 at 5.5")]
    [TestCase("0, 1", @"\repeat volta 2 { c1 \tempo 4 = 120 d }", "1 at 3.5, 0 at 5.5, 1 at 7.5")]
    public void PageMayStartDuringARestOfSeveralBars(
        string pageStarts, string notes, string expected)
    {
        Assert.That(PageTurns(pageStarts, notes), Is.EqualTo(expected));
    }

    [Test]
    public void NoPageTurnsBeforeTheMusicStarts()
    {
        Assert.That(PageTurns("0, 1", @"\tempo 4 = 960 c1 d"), Is.EqualTo("1 at 0"));
    }

    // A staccato grace note is half as long, and what is after it comes at the same time
    [TestCase(
        @"\grace e8-. fis4", "1 seconds: on 52, off 52, on 54, off 54; waits for 0.05625, 0.1125, 1")]
    [TestCase(
        @"\grace e8\prall\fermata\bachschleifer\arpeggio fis4",
        "1 seconds: on 52, off 52, on 54, off 54; waits for 0.1125, 1")]
    public void SignsOfGraceNotes(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    // What a tie holds on is struck only once, at the first of its notes
    [TestCase(@"\grace fis8~ fis4", "1 seconds: on 54, off 54; waits for 0.1125, 1")]
    [TestCase(
        @"\grace { e16~ e } fis4",
        "1 seconds: on 52, off 52, on 54, off 54; waits for 0.05625, 0.1125, 1")]
    [TestCase(
        @"d4 \grace { e16 fis~ } fis4",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.8875, 0.94375, 1, 2")]
    [TestCase(
        @"\afterGrace d4 { e16 fis~ } fis4",
        "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.8875, 0.94375, 1, 2")]
    [TestCase(
        @"\grace e8~ <e g>4", "1 seconds: on 52, on 55, off 52, off 55; waits for 0.1125, 1")]
    [TestCase(
        @"\grace <e g>8~ e4", "1 seconds: on 52, on 55, off 55, off 52; waits for 0.1125, 1")]
    [TestCase(
        @"d4~ \grace e8 d4", "2 seconds: on 50, on 52, off 52, off 50; waits for 0.8875, 1, 2")]
    [TestCase(
        @"\grace <e~ g>8 <e b>4",
        "1 seconds: on 52, on 55, off 55, on 59, off 52, off 59; waits for 0.1125, 1")]
    public void TiesOfGraceNotesHoldThemOn(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }

    [Test]
    public void TremoloOfAGraceNoteStrikesItAgainAndAgain()
    {
        Assert.That(
            Play(@"\grace e8:16 fis4"),
            Is.EqualTo(
                "1 seconds: on 52, off 52, on 52, off 52, on 54, off 54;"
                    + " waits for 0.05625, 0.1125, 1"));
    }
}
