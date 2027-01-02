using NUnit.Framework;

/// <summary>A \context Voice that plays at the same time as the voice it goes on with</summary>
[TestFixture]
public class LunaVoiceJoinTest : LunaTranslatorTest
{
    private const string NotTogether =
        @"the voice ""a"" has something else at the same time that does not start and end with"
        + @" this: only what is equally long can have one stem, so write a \new Voice for it";

    private const string OnlyNotes =
        @"a \context Voice = ""a"" that plays with that voice can only have notes, rests and their"
        + " signs: write all else in the voice itself";

    private const string AtTheSameTime =
        @"this is at the same time as something else in the voice ""a"", ";

    // The voice, what is played with it, and how both are written in one
    [TestCase("c''2 d''", "a'2 b'", "<c'' a'>2 <d'' b'>")]
    [TestCase("c''2 d''", "<a' f'>2 b'", "<c'' a' f'>2 <d'' b'>")]
    [TestCase("c''4( d'') c''8[ d''] e''4", "a'4( b') a'8[ b'] c''4",
        "<c'' a'>4( <d'' b'>) <c'' a'>8[ <d'' b'>] <e'' c''>4")]
    [TestCase(@"\tuplet 3/2 { c''8 d'' e'' } c''2.", @"\tuplet 3/2 { a'8 b' c'' } a'2.",
        @"\tuplet 3/2 { <c'' a'>8 <d'' b'> <e'' c''> } <c'' a'>2.")]
    // A tie, an arpeggio or a finger of one is for all that the voice plays then
    [TestCase("c''2~ c''", "a'2 a'", "<c'' a'>2~ <c'' a'>")]
    [TestCase("c''2-1 d''-.", @"a'2-2\arpeggio b'->", @"<c'' a'>2-1-2\arpeggio <d'' b'>-.->")]
    [TestCase("<c''-5 e''>2 d''!", "<a'-1 f'>2 b'?", "<c''-5 e'' a'-1 f'>2 <d''! b'?>")]
    // Rests are one rest, and a skip has only its signs
    [TestCase("c''2 r4 r", "a'2 r4 r", "<c'' a'>2 r4 r")]
    [TestCase("R1 c''", "R1 a'", "R1 <c'' a'>")]
    [TestCase("c''4 d'' s e''", @"s4\p s\< r s\f", @"c''4\p d''\< r e''\f")]
    [TestCase("s1", "a'4 b' c''2", "a'4 b' c''2")]
    [TestCase(@"s1\p", "a'4 b' c''2", @"a'4\p b' c''2")]
    [TestCase("c''4 s2.", "s2 c''2", "c''4 s4 c''2")]
    [TestCase("c''2", "s2 a'2", "c''2 a'2")]
    public void NotesInTheSameVoice(string voice, string other, string expected)
    {
        CheckSame(
            @"\new Staff << \new Voice = ""a"" { " + voice + @" } \context Voice = ""a"" { " + other
                + " } >>",
            @"\new Staff \new Voice = ""a"" { " + expected + " }");
    }

    [TestCase(
        @"\oneVoice d'2 e' \voiceTwo f'1", @"\voiceOne \context Voice = ""a"" { f'2 g' } d''1",
        @"\oneVoice <d' f'>2 <e' g'> \voiceTwo f'1", @"\voiceOne s1 d''1")]
    [TestCase(
        @"\voiceTwo c'4 d'", @"\voiceOne c''2 \context Voice = ""a"" { e'4 f' }",
        @"\voiceTwo c'4 d' e' f'", @"\voiceOne c''2 s2")]
    // Each time of the repeat has its notes
    [TestCase(
        @"\voiceTwo c'4 d' e' f'",
        @"\voiceOne \repeat unfold 2 { c''4 \context Voice = ""a"" { a'4 } }",
        @"\voiceTwo c'4 <d' a'> e' <f' a'>", @"\voiceOne \repeat unfold 2 { c''4 s }")]
    public void NotesFromAnotherVoice(string voice, string other, string one, string expected)
    {
        CheckSame(Voices(voice, other), Voices(one, expected));
    }

    [Test]
    public void NotesInARelative()
    {
        CheckSame(
            @"\new Staff \relative c' << \new Voice = ""a"" { \voiceTwo c4 d }"
                + @" \new Voice = ""b"" { \voiceOne g'4 \context Voice = ""a"" { a } } >>",
            Voices(@"\voiceTwo c'4 <d' a''>", @"\voiceOne g''4 s"));
    }

    [Test]
    public void LyricsOfAVoiceWithOthersInIt()
    {
        string lyrics = @" \new Lyrics \lyricsto ""a"" { la lo }";
        CheckSame(
            @"\new Staff << \new Voice = ""a"" { c''2 d'' } \context Voice = ""a"" { a'2 b' } >>"
                + lyrics,
            @"\new Staff \new Voice = ""a"" { <c'' a'>2 <d'' b'> }" + lyrics);
    }

    [TestCase("c''2 d''", "a'4 b' c''2", "1:79: " + NotTogether)]
    [TestCase("c''4 d''", "a'2", "1:79: " + NotTogether)]
    [TestCase("c''2 d''", @"s4 s4\f", "1:82: " + NotTogether)]
    [TestCase("c''2 d''", @"\stemDown a'2", "1:79: " + OnlyNotes)]
    [TestCase("c''2 d''", @"\clef bass a'2", "1:79: " + OnlyNotes)]
    [TestCase("c''2 d''", "r2 a'",
        "1:79: " + AtTheSameTime
            + "where a rest or its signs cannot be added: write it in that voice")]
    [TestCase("c''2 d''", "c''2 a'",
        "1:79: " + AtTheSameTime + "which has the same note: write it only once")]
    [TestCase(@"c''2\p d''", @"a'2\f b'",
        "1:84: " + AtTheSameTime + @"which has a \p: write that one here too, not a \f")]
    [TestCase("c''2 d''", @"a'2\glissando b'",
        "1:79: " + AtTheSameTime + "and has a sign for only one of them: write both as one chord,"
            + " like <c' e'>4")]
    public void WhatDoesNotGoTogether(string voice, string other, string expected)
    {
        Assert.That(
            TranslateScore(
                @"\new Staff << \new Voice = ""a"" { " + voice + @" } \context Voice = ""a"" { "
                    + other + " } >>"),
            Is.EqualTo(expected));
    }

    // A whole note has no stem, so another length can stand beside it
    [TestCase("a'1 r2", @"\voiceTwo a1.", @"\new Voice { \voiceTwo a'1 r2 }")]
    [TestCase("a'2 f'1", @"\voiceTwo a2 a1.", @"\new Voice { s2 \voiceTwo f'1 }")]
    public void WholeNotesBesideAnother(string other, string voice, string beside)
    {
        string high = @"\new Voice = ""b"" { \voiceOne c''1 c'' } ";
        string low = @"\new Voice = ""a"" { ";
        string rust = TranslateTwo(
            @"\new Staff << " + high + low + voice + @" } \new Voice { \context Voice = ""a"" { "
                + other + " } } >>",
            @"\new Staff << " + high + low + voice + " } " + beside + " >>")[0];
        Assert.That(rust, Does.Contain("Duration::Whole, 1)").And.Contain("with_shift(0)"));
    }

    // The voice may be written later, when it is there by then
    [Test]
    public void VoiceThatIsWrittenLater()
    {
        CheckSame(
            @"\new Staff << \new Voice { \voiceOne c''2 \context Voice = ""a"" { a'2 } }"
                + @" \new Voice = ""a"" { \voiceTwo c'2 d' } >>",
            @"\new Staff << \new Voice { \voiceOne c''2 s }"
                + @" \new Voice = ""a"" { \voiceTwo c'2 <d' a'> } >>");
    }

    [Test]
    public void VoiceThatIsNotThereYet()
    {
        Assert.That(
            TranslateScore(
                @"\new Staff << \new Voice { \context Voice = ""a"" { a'2 } c'' }"
                    + @" \new Voice = ""a"" { c'2 d' } >>"),
            Does.Contain("cannot be played with that voice from here"));
    }

    [Test]
    public void NotInATuplet()
    {
        Assert.That(
            TranslateScore(
                Voices("c''2", @"\tuplet 3/2 { \context Voice = ""a"" { c'4 c' c' } }")),
            Does.Contain(
                "that plays with that voice cannot be inside of a \\tuplet or the like: write the"
                    + @" \tuplet in its braces"));
    }

    // Only the last time ends the voice, so the others can share beams
    [Test]
    public void RepeatedNotesAtTheEndOfAVoice()
    {
        CheckSame(
            Voices("c''2", @"\repeat unfold 4 { e'8 }"), Voices("c''2", "e'8 e' e' e'"));
    }

    // The notes have a voice of their own, so it does nothing
    [TestCase(@"\new Staff << \stemDown { c'4 } >>", @"\new Staff { c'4 }")]
    [TestCase(@"\new RhythmicStaff << \stemUp { r4 c } >>", @"\new RhythmicStaff { r4 c }")]
    // Each of them is another kind of staff, or a voice on another staff
    [TestCase(
        @"\new Staff { c'4 } \context RhythmicStaff { c4 }",
        @"\new Staff { c'4 } \new RhythmicStaff { c4 }")]
    [TestCase(
        @"\new Staff \new Voice = ""a"" { c'4 } \new Staff \new Voice = ""a"" { c4 }",
        @"\new Staff { c'4 } \new Staff { c4 }")]
    [TestCase(
        @"\new Staff \context Voice = ""a"" { \clef bass \context Staff << \new Voice { c4 }"
            + @" \new Voice { e4 } >> }",
        @"\new Staff \new Voice { \clef bass << \new Voice { c4 } \new Voice { e4 } >> }")]
    // For the whole piano, where the last one counts
    [TestCase(
        @"\new PianoStaff << \new Staff { \set PianoStaff.midiInstrument = ""violin"" c'4 }"
            + @" \new Staff << \set PianoStaff.midiInstrument = ""flute"" { c4 } >> >>",
        @"\new PianoStaff << \set PianoStaff.midiInstrument = ""flute"" \new Staff { c'4 }"
            + @" \new Staff { c4 } >>")]
    public void ContextsAroundTheVoices(string one, string other)
    {
        CheckSame(one, other);
    }

    [TestCase(
        @"\new Staff << \stemDown { \autoBeamOff c'4 } >>",
        "this starts with something for the voice that is there already")]
    [TestCase(@"\new Staff << \stemDown >>", "would have a voice of its own here")]
    [TestCase(
        @"\new RhythmicStaff { c4 } \context Staff { c'4 }",
        @"a \context Staff goes on with what started on line 1")]
    public void ContextsThatGoOn(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Does.Contain(expected));
    }

    private static string Voices(string one, string other)
    {
        return @"\new Staff << \new Voice = ""a"" { " + one + @" } \new Voice = ""b"" { " + other
            + " } >>";
    }

    private void CheckSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("Event::"));
    }
}
