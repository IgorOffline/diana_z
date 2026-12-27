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
}
