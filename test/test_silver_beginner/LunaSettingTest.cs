using NUnit.Framework;

/// <summary>Tempos, marks, keys, clefs, times and octave signs, which hold from there on</summary>
[TestFixture]
public class LunaSettingTest : LunaTranslatorTest
{
    const string NeedsQuotes = ": only a single word can be without quotes here, and not one that"
        + @" is a note: write them in quotes, as in \tempo ""Lento assai""";

    private const string NothingPlayed =
        @": nothing is played at this \tempo: a note or rest must follow";

    // Tempos: how many beats there are in a minute, from the next note or rest on
    [TestCase(
        @"\tempo 4 = 90 c4 d \tempo 8.=120 r <c e>",
        "C3 Quarter at 90 Quarter, D3 Quarter, - Quarter at 120 Eighth., <C3 E3> Quarter")]
    // Between any two events: in the middle of a tie, a slur or a triplet, and before a bar check
    [TestCase(
        @"c1~ \tempo 2 = 40 | c4( \tempo 4 = 90 d) \tuplet 3/2 { e8 \tempo 4 = 80 f g }",
        "C3 Whole~, C3 Quarter( at 40 Half, D3 Quarter) at 90 Quarter, E3 Eighth/3,"
            + " F3 Eighth/3 at 80 Quarter, G3 Eighth/3!")]
    [TestCase(
        @"\repeat unfold 2 { \tempo 4 = 90 c4\p d }",
        "C3 Quarter p at 90 Quarter, D3 Quarter, C3 Quarter p at 90 Quarter, D3 Quarter")]
    [TestCase(@"\tempo 4 = 90 \repeat unfold 2 { c4 }", "C3 Quarter at 90 Quarter, C3 Quarter")]
    [TestCase(@"\relative { c4 \tempo 4 = 90 g }", "C3 Quarter, G2 Quarter at 90 Quarter")]
    [TestCase(@"\tempo 4 = 90 \tempo 4 = 90 c4", "C3 Quarter at 90 Quarter")]
    [TestCase(
        @"\tempo 4 = 90 \tempo 4 = 60 c4",
        @"1:25: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(@"c2 \tempo 8 = 90 d", "C3 Half, D3 Half at 90 Eighth")]
    [TestCase(@"\tempo 4 = 72 - 80 c4", "C3 Quarter at 72-80 Quarter")]
    [TestCase(@"\tempo 4. = 72-80 c4-1", "C3 Quarter finger 1 at 72-80 Quarter.")]
    [TestCase(@"\tempo ""a"" 4 = 72 -80 c4", "C3 Quarter at 72-80 Quarter 'a'")]
    [TestCase(@"\tempo 4 = 72- 80 \tempo 4 = 72 - 80 c4", "C3 Quarter at 72-80 Quarter")]
    [TestCase(
        @"\tempo 4 = 72 - 80 \tempo 4 = 72 c4",
        @"1:30: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(
        @"\tempo 4 = 80 - 72 c4",
        @"1:27: a range of tempos goes from the slowest to the fastest, as in \tempo 4 = 72 - 80,"
            + " but 72 is not faster than 80")]
    [TestCase(
        @"\tempo 4 = 80-80 c4",
        @"1:24: a range of tempos goes from the slowest to the fastest, as in \tempo 4 = 72 - 80,"
            + " but 80 is not faster than 80")]
    [TestCase(
        @"\tempo 4 = 72 - 1000 c4", "1:27: a tempo needs 20 to 999 beats a minute, not 1000")]
    [TestCase(
        @"\tempo 4 = 72 - c4",
        @"1:27: a range of tempos goes from one number to another, as in \tempo 4 = 72 - 80")]
    [TestCase(
        @"\tempo 4 = 72_80 c4",
        @"1:24: a range of tempos has a - between its numbers, as in \tempo 4 = 72 - 80")]
    [TestCase(@"\tempo 4 = 90 c", "1:25: 'c' needs a length, like c4" + NoLength)]
    [TestCase(@"c4 \tempo 4 = 90", "1:14" + NothingPlayed)]
    [TestCase(@"\tempo 4 = 90", "1:11" + NothingPlayed)]
    [TestCase(@"\tempo 4 = 19 c4", "1:22: a tempo needs 20 to 999 beats a minute, not 19")]
    [TestCase(@"\tempo 4 = 1000 c4", "1:22: a tempo needs 20 to 999 beats a minute, not 1000")]
    // A short beat needs more of them, as 4 quarters a minute are the slowest
    [TestCase(
        @"\tempo 16 = 20 c4 \tempo 32 = 32 d",
        "C3 Quarter at 20 Sixteenth, D3 Quarter at 32 ThirtySecond")]
    [TestCase(@"\tempo 32 = 31 c4", "1:23: a tempo needs 32 to 999 beats a minute, not 31")]
    [TestCase(@"\tempo 32. = 21 c4", "1:24: a tempo needs 22 to 999 beats a minute, not 21")]
    [TestCase(@"\tempo 32. = 22 c4", "C3 Quarter at 22 ThirtySecond.")]
    [TestCase(@"\tempo \breve = 30 c4", "C3 Quarter at 30 DoubleWhole")]
    [TestCase(
        @"\tempo \longa = 30 c4",
        @"1:18: a tempo cannot count a \longa: use a beat of \breve, 1, 2, 4, 8, 16 or 32")]
    // The font has neither of these for a tempo mark, see FontTest
    [TestCase(
        @"\tempo 128 = 90 c4",
        @"1:18: a tempo cannot count 128ths: use a beat of \breve, 1, 2, 4, 8, 16 or 32")]
    [TestCase(
        @"\tempo 64 = 90 c4",
        @"1:18: a tempo cannot count 64ths: use a beat of \breve, 1, 2, 4, 8, 16 or 32")]
    [TestCase(
        @"\tempo 64. = 90 c4",
        @"1:18: a tempo cannot count 64ths: use a beat of \breve, 1, 2, 4, 8, 16 or 32")]
    [TestCase(
        @"\tempo 3 = 90 c4",
        @"1:18: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256")]
    [TestCase(@"\tempo Allegro c4", "C3 Quarter 'Allegro'")]
    [TestCase(@"\tempo Allegro 4 = 90 c4", "C3 Quarter at 90 Quarter 'Allegro'")]
    [TestCase(@"\tempo fis c4", "1:18" + NeedsQuotes)]
    [TestCase(@"\tempo Molto vivace c4", "1:18" + NeedsQuotes)]
    [TestCase(@"\tempo Poco-Allegro c4", "1:18" + NeedsQuotes)]
    public void Tempos(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Words of a tempo, with or without how fast it is; alone they are not a tempo of their own
    [TestCase(
        @"\tempo ""Allegro"" 4 = 120 c4 d \tempo ""Più mosso""8.=60 r",
        "C3 Quarter at 120 Quarter 'Allegro', D3 Quarter, - Quarter at 60 Eighth. 'Più mosso'")]
    [TestCase(@"\tempo 4 = 90 c4 \tempo ""rit."" d", "C3 Quarter at 90 Quarter, D3 Quarter 'rit.'")]
    // Nothing in them is a comment, a brace or a note
    [TestCase(@"\tempo ""50% {c4} %{"" c4", "C3 Quarter '50% {c4} %{'")]
    [TestCase(@"\tempo ""Živo – „Скоро“"" c4", "C3 Quarter 'Živo – „Скоро“'")]
    // Together with other changes, and in every pass that is written out
    [TestCase(
        @"\key d \major \tempo ""a"" \clef bass c4 \repeat unfold 2 { \tempo ""b"" d }",
        "C3 Quarter 'a' in D major in Bass, D3 Quarter 'b', D3 Quarter 'b'")]
    [TestCase(@"\tempo ""a"" 4 = 90 \tempo ""a"" 4 = 90 c4", "C3 Quarter at 90 Quarter 'a'")]
    [TestCase(
        @"\tempo ""a"" \tempo ""b"" c4",
        @"1:22: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(
        @"\tempo ""a"" \tempo 4 = 90 c4",
        @"1:22: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(
        @"\tempo ""a"" 4 = 90 \tempo 4 = 90 c4",
        @"1:29: another \tempo starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    // Words before a repeat change nothing that every pass would have to start with
    [TestCase(
        @"\tempo ""a"" \repeat volta 2 { c4 \tempo 4 = 60 d }",
        "|: C3 Quarter 'a', D3 Quarter at 60 Quarter :| 2")]
    [TestCase(
        @"\tempo 4 = 90 \repeat volta 2 { c4 \tempo ""rit."" d }",
        "|: C3 Quarter at 90 Quarter, D3 Quarter 'rit.' :| 2")]
    [TestCase(
        @"\tempo ""a"" 4 = 90 \repeat volta 2 { c4 \tempo 4 = 60 d }",
        @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one"
            + @" inside its { }, so that every pass starts with it")]
    [TestCase(@"c4 \tempo ""a""", "1:14" + NothingPlayed)]
    [TestCase(
        @"\tempo """" c4", @"1:18: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\tempo ""  "" 4 = 90 c4",
        @"1:18: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\tempo ""a c4", @"1:18: these words never end: close them with "" on the same line")]
    [TestCase(
        "\\tempo \"a\nb\" c4",
        @"1:18: these words never end: close them with "" on the same line")]
    [TestCase(@"\tempo ""a \""b\"""" c4", @"1:18: words cannot have a '\'" + NotDrawable)]
    [TestCase("\\tempo \"a\tb\" c4", @"1:18: words cannot have a U+0009" + NotDrawable)]
    [TestCase("\\tempo \"a\u00ADb\" c4", @"1:18: words cannot have a U+00AD" + NotDrawable)]
    // The first letters after those that can be drawn
    [TestCase("\\tempo \"\u0180\" c4", "1:18: words cannot have a '\u0180'" + NotDrawable)]
    [TestCase("\\tempo \"\u0460\" c4", "1:18: words cannot have a '\u0460'" + NotDrawable)]
    [TestCase(@"\tempo ""a"" 4 = 19 c4", "1:26: a tempo needs 20 to 999 beats a minute, not 19")]
    public void WordsOfATempo(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Rehearsal marks: each \default is one more than the one before, and words do not count
    [TestCase(
        @"\mark \default c4 \mark \default d \mark 5 e \mark ""Solo"" f \mark \default r",
        "C3 Quarter mark 1, D3 Quarter mark 2, E3 Quarter mark 5, F3 Quarter mark 'Solo',"
            + " - Quarter mark 6")]
    // Written out twice, it counts twice, and a repeat with signs is there once
    [TestCase(
        @"\repeat unfold 2 { c4 \mark \default } d",
        "C3 Quarter, C3 Quarter mark 1, D3 Quarter mark 2")]
    [TestCase(
        @"\repeat volta 2 { \mark \default c4 \mark \default } d",
        "|: C3 Quarter mark 1 :| 2, D3 Quarter mark 2")]
    // Anywhere between two notes, also in front of a length alone
    [TestCase(
        @"c8[ \mark \default d] \mark 999 4 \mark \default \grace d8 c4",
        "C3 Eighth [, D3 Eighth ] mark 1, D3 Quarter mark 999, {D3 Eighth} C3 Quarter mark 1000")]
    [TestCase(@"c4 \mark 3 \mark 3 d", "C3 Quarter, D3 Quarter mark 3")]
    [TestCase(
        @"c4 \mark 3 \mark 4 d",
        @"1:22: another \mark is at the same time, on line 1: all staves of a score share one")]
    [TestCase(
        @"\mark \default",
        @"1:11: nothing is played at this \mark, and the music goes on: a note or rest must follow"
            + " it, as in s1")]
    [TestCase(@"\mark 0 c4", "1:17: a \\mark needs a number from 1, which is an A, to 999")]
    [TestCase(@"\mark 1000 c4", "1:17: a \\mark needs a number from 1, which is an A, to 999")]
    [TestCase(
        @"\mark "" "" c4", @"1:17: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"\mark \default \mark \default \grace d8 c4",
        @"1:26: there is another \mark here, and grace notes come after one of them: write it"
            + @" only once, in one staff")]
    public void RehearsalMarks(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Signs to jump to, at the end of a bar: segnos and codas are counted each for themselves
    [TestCase(
        @"c1 \segnoMark \default d \codaMark \default e \segnoMark \default f \codaMark 5",
        "C3 Whole Segno(1), D3 Whole Coda(1), E3 Whole Segno(2), F3 Whole Coda(5)")]
    [TestCase(
        @"R1*2 \mark \default \segnoMark 3 \break \bar ""||"" \segnoMark 3 \key d \major c1",
        "- Bar4_Quarter, - Bar4_Quarter // Segno(3) then Double, C3 Whole mark 1 in D major")]
    [TestCase(
        @"\repeat unfold 2 { c1 \segnoMark \default } d",
        "C3 Whole Segno(1), C3 Whole Segno(2), D3 Whole")]
    [TestCase(
        @"\repeat volta 2 { c1 } \alternative { { d \codaMark \default } { e \segnoMark \default"
            + @" } }",
        "|: C3 Whole, [1/2 D3 Whole ] Coda(1), [2/2 E3 Whole ] Segno(1)")]
    [TestCase(
        @"\segnoMark \default c1",
        @"1:11: a \segnoMark comes after a bar of music, not at the start")]
    [TestCase(
        @"c4 \codaMark \default d",
        @"1:14: a \codaMark must be at the end of a bar: this one comes 1/4 into a 4/4 bar")]
    [TestCase(
        @"c1 \segnoMark 0",
        @"1:25: a \segnoMark needs a number from 1, which is the first one, to 999")]
    [TestCase(
        @"c1 \segnoMark \default \codaMark \default d",
        @"1:34: another \segnoMark is at the same time, on line 1: there is only one sign at a"
            + @" time")]
    [TestCase(
        @"c1 \segnoMark 2 \segnoMark \default d",
        @"1:27: another \segnoMark is at the same time, on line 1: there is only one sign at a"
            + @" time")]
    [TestCase(
        @"c1 \segnoMark 2 \segnoMark 2 \grace c8 d1",
        @"1:27: there is another \segnoMark here, and grace notes come after one of them: write"
            + @" it only once, in one staff")]
    public void SignsToJumpTo(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"c1 \textEndMark ""D.S. al Coda"" d4 \textEndMark ""a"" e2. \textEndMark ""Fine""",
        "C3 Whole until 'D.S. al Coda', D3 Quarter until 'a', E3 Half. until 'Fine'")]
    [TestCase(
        @"\textEndMark ""a"" c1",
        @"1:11: a \textEndMark comes after a note or rest, not at the start")]
    [TestCase(
        @"c1 \textEndMark """"",
        @"1:27: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"c1 \textEndMark ""a"" \textEndMark ""a""",
        @"1:31: another \textEndMark is at the same time, on line 1: write all words in one of"
            + @" them")]
    public void WordsThatEndWhereANoteDoes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Words that start where a note does; those of both kinds may be at the same time
    [TestCase(
        @"\textMark ""Start"" c1 \textMark ""Trio"" \textEndMark ""Fine"" \mark \default d2"
            + @" \textMark ""a"" r",
        "C3 Whole from 'Start' until 'Fine', D3 Half mark 1 from 'Trio', - Half from 'a'")]
    [TestCase(
        @"\repeat unfold 2 { \textMark ""a"" \grace c8 d1 }",
        "{C3 Eighth} D3 Whole from 'a', {C3 Eighth} D3 Whole from 'a'")]
    [TestCase(
        @"c1 \textMark ""a""",
        @"1:14: nothing is played at this \textMark: a note or rest must follow,"
            + @" or use \textEndMark")]
    [TestCase(
        @"\textMark """" c1", @"1:21: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(
        @"c1 \textMark ""a"" \textMark ""b"" c",
        @"1:28: another \textMark is at the same time, on line 1: write all words in one of them")]
    public void WordsThatStartWhereANoteDoes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Changes of the key: from the next note or rest on
    [TestCase(
        @"c4 \key g \major d \key bes \minor r <c e>",
        "C3 Quarter, D3 Quarter in G major, - Quarter in Bb minor, <C3 E3> Quarter")]
    // Between any two events, with a tempo in any order; ties and slurs go on over it
    [TestCase(
        @"c1~ \key d \major | c2( \tempo 4 = 90 \key c \major d) | \key f \major \tempo 4 = 80 e",
        "C3 Whole~, C3 Half( in D major, D3 Half) at 90 Quarter in C major,"
            + " E3 Half at 80 Quarter in F major")]
    [TestCase(
        @"\tuplet 3/2 { c8 \key d \major d e }",
        "C3 Eighth/3, D3 Eighth/3 in D major, E3 Eighth/3!")]
    [TestCase(@"\relative { c4 \key b \major g }", "C3 Quarter, G2 Quarter in B major")]
    [TestCase(
        @"\repeat unfold 2 { \key g \major c4 d }",
        "C3 Quarter in G major, D3 Quarter, C3 Quarter in G major, D3 Quarter")]
    // The key does not change the notes: f is F
    [TestCase(@"\key g \major f4", "F3 Quarter in G major")]
    [TestCase(@"c4 \key g \major \key g \major d", "C3 Quarter, D3 Quarter in G major")]
    [TestCase(
        @"c4 \key g \major \key e \minor d",
        @"1:28: another \key starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"c4 \key g \major",
        @"1:14: nothing is played after this \key: a note or rest must follow")]
    public void ChangesOfTheKey(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"c4 \clef treble d \clef alto r \clef tenor <c e>",
        "C3 Quarter, D3 Quarter in Treble, - Quarter in Alto, <C3 E3> Quarter in Tenor")]
    // In any order with a key and a tempo; a tie and a slur go on over it
    [TestCase(
        @"c1~ \clef bass \key d \major | c2( \tempo 4 = 90 \key c \major \clef alto d)",
        "C3 Whole~, C3 Half( in D major in Bass, D3 Half) at 90 Quarter in C major in Alto")]
    [TestCase(
        @"\tuplet 3/2 { c8 \clef alto d e }", "C3 Eighth/3, D3 Eighth/3 in Alto, E3 Eighth/3!")]
    [TestCase(@"\relative { c4 \clef treble b }", "C3 Quarter, B2 Quarter in Treble")]
    [TestCase(@"\repeat unfold 2 { \clef alto c4 }", "C3 Quarter in Alto, C3 Quarter in Alto")]
    [TestCase(@"c4 \clef alto \clef alto d", "C3 Quarter, D3 Quarter in Alto")]
    [TestCase(
        @"c4 \clef alto \key d \major \clef bass d",
        "C3 Quarter, D3 Quarter in D major in Bass")]
    [TestCase(
        @"c4 \clef alto", @"1:14: nothing is played after this \clef: a note or rest must follow")]
    [TestCase(@"c4 \clef drum d", "1:20: clef 'drum'" + UnknownClef)]
    public void ChangesOfTheClef(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The other clefs, some of which have two names, and those with a small number at them
    [TestCase(
        @"\clef french c4 \clef soprano d \clef mezzosoprano e \clef baritone f",
        "C3 Quarter in French, D3 Quarter in Soprano, E3 Quarter in Mezzo_soprano,"
            + " F3 Quarter in Baritone")]
    [TestCase(
        @"\clef varbaritone c4 \clef subbass d \clef violin e",
        "C3 Quarter in F_baritone, D3 Quarter in Subbass, E3 Quarter in Treble")]
    [TestCase(
        @"\clef ""G"" c4 \clef ""G2"" d \clef ""C"" e \clef ""F"" f \clef ""tenor"" g",
        "C3 Quarter in Treble, D3 Quarter in Treble, E3 Quarter in Alto, F3 Quarter in Bass,"
            + " G3 Quarter in Tenor")]
    [TestCase(
        @"\clef ""treble_8"" c4 \clef ""bass^8"" d \clef ""alto_15"" e \clef ""C^15"" f",
        "C3 Quarter in Treble(-1), D3 Quarter in Bass(1), E3 Quarter in Alto(-2),"
            + " F3 Quarter in Alto(2)")]
    [TestCase(@"c4 \clef treble \clef violin d", "C3 Quarter, D3 Quarter in Treble")]
    [TestCase(
        @"c4 \clef treble \clef ""treble_8"" d",
        "C3 Quarter, D3 Quarter in Treble(-1)")]
    [TestCase(
        @"\clef treble_8 c4", @"1:17: a clef with a number needs quotes, like \clef ""treble_8""")]
    [TestCase(
        @"\clef bass^15 c4", @"1:17: a clef with a number needs quotes, like \clef ""bass^15""")]
    [TestCase(
        @"\clef ""GG"" c4 \clef tenorG d \clef ""tenorG"" e",
        "C3 Quarter in Double_g, D3 Quarter in Tenor_g, E3 Quarter in Tenor_g")]
    [TestCase(
        @"\clef ""treble_(8)"" c4 \clef ""bass^[15]"" d \clef ""GG_8"" e",
        "C3 Quarter in Treble(-1) in parentheses, D3 Quarter in Bass(2) in brackets,"
            + " E3 Quarter in Double_g(-1)")]
    [TestCase(@"\clef ""treble_(8]"" c4", "1:17: clef \"treble_(8]\"" + UnknownClef)]
    [TestCase(@"\clef ""bass_9"" c4", "1:17: clef \"bass_9\"" + UnknownClef)]
    [TestCase(@"\clef ""bass_8^8"" c4", "1:17: clef \"bass_8^8\"" + UnknownClef)]
    [TestCase(@"\clef """" c4", "1:17: clef \"\"" + UnknownClef)]
    [TestCase(@"\clef c4", "1:17: clef 'c'" + UnknownClef)]
    [TestCase(
        @"\clef ""treble c4", @"1:17: these words never end: close them with "" on the same line")]
    public void OtherClefs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The church modes, two of which are major and minor by another name
    [TestCase(
        @"\key d \dorian c4 \key e \phrygian d \key f \lydian e \key g \mixolydian f",
        "C3 Quarter in D dorian, D3 Quarter in E phrygian, E3 Quarter in F lydian,"
            + " F3 Quarter in G mixolydian")]
    [TestCase(
        @"\key bes \locrian c4 \key a \aeolian d \key c \ionian e",
        "C3 Quarter in Bb locrian, D3 Quarter in A minor, E3 Quarter in C major")]
    [TestCase(@"\transpose c d { \key d \dorian c4 }", "D3 Quarter in E dorian")]
    [TestCase(@"c4 \key c \major \key c \ionian d", "C3 Quarter, D3 Quarter in C major")]
    [TestCase(
        @"c4 \key d \dorian \key d \minor d",
        @"1:29: another \key starts at the same time, on line 1: a staff has one at a time")]
    [TestCase(
        @"\key d \blues c4",
        @"1:18: a \key needs its mode after the d: \major, \minor, \ionian, \dorian, \phrygian,"
            + @" \lydian, \mixolydian, \aeolian or \locrian, not '\blues'")]
    [TestCase(
        @"\key d minor c4",
        @"1:18: a \key needs its mode after the d: \major, \minor, \ionian, \dorian, \phrygian,"
            + @" \lydian, \mixolydian, \aeolian or \locrian, not 'minor'")]
    [TestCase(
        @"\key d c4",
        @"1:18: a \key needs its mode after the d: \major, \minor, \ionian, \dorian, \phrygian,"
            + @" \lydian, \mixolydian, \aeolian or \locrian, not 'c'")]
    public void ChurchModes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Changes of the time, at the start of a bar; the bar checks after one count its bars
    [TestCase(
        @"c1 | \time 3/4 d2. | e | \time 6/8 f | \time 4/4 g1 |",
        "C3 Whole, D3 Half. in 3/4, E3 Half., F3 Half. in 6/8, G3 Whole in 4/4")]
    // A block starts in 4/4 when it does not say otherwise
    [TestCase(@"\time 2/4 c2 | d | \time 3/8 e4. |", "C3 Half in 2/4, D3 Half, E3 Quarter. in 3/8")]
    [TestCase(
        @"c1 \key d \major \time 3/4 \clef alto \tempo 4 = 90 d2.",
        "C3 Whole, D3 Half. at 90 Quarter in D major in Alto in 3/4")]
    [TestCase(
        @"\repeat unfold 2 { \time 3/4 c2. | \time 2/4 d2 | }",
        "C3 Half. in 3/4, D3 Half in 2/4, C3 Half. in 3/4, D3 Half in 2/4")]
    [TestCase(@"\relative { c1 \time 3/4 b2. }", "C3 Whole, B2 Half. in 3/4")]
    [TestCase(@"c1~ \time 3/4 c2.", "C3 Whole~, C3 Half. in 3/4")]
    [TestCase(@"c1 \time 4/4 \time 4/4 d", "C3 Whole, D3 Whole in 4/4")]
    [TestCase(@"c1 \time 3/4 d1 | e2.", "1:27: bar check failed: this | comes 1/4 into a 3/4 bar")]
    [TestCase(
        @"c2 \time 3/4 d2.",
        @"1:14: a \time must come at the start of a bar: this one comes 2/4 into a 4/4 bar")]
    [TestCase(
        @"c1 \time 3/4 d2 \time 2/4 e2",
        @"1:27: a \time must come at the start of a bar: this one comes 2/4 into a 3/4 bar")]
    [TestCase(
        @"c1 \time 3/4 d2 \tuplet 3/2 { e4 e e }",
        "C3 Whole, D3 Half in 3/4, E3 Quarter/3, E3 Quarter/3, E3 Quarter/3!")]
    [TestCase(
        @"\time 5/32 c8 d32 | \time 3/64 e32. |",
        "C3 Eighth in 5/32, D3 ThirtySecond, E3 ThirtySecond. in 3/64")]
    [TestCase(
        @"c1 \time 3/4 \time 2/4 d2",
        @"1:24: another \time starts at the same time, on line 1: all staves of a score share"
            + @" one")]
    [TestCase(
        @"c1 \time 3/4", @"1:14: nothing is played after this \time: a note or rest must follow")]
    [TestCase(@"c1 \time 3/5 d2.", @"1:20: \time 3/5: the beat must be 1, 2, 4, 8, 16, 32 or 64")]
    // Groups of beats, which decide what is beamed together
    [TestCase(
        @"c1 \time 2,2,3 7/8 c2.. \time 3, 2 5/8 c8 c2 \time 5/8 c8 c2",
        "C3 Whole, C3 Half.. in 2,2,3 7/8, C3 Eighth in 3,2 5/8, C3 Half, C3 Eighth in 5/8,"
            + " C3 Half")]
    [TestCase(@"\time 2,2,3 7/8 R2..", "- Bar7_Eighth in 2,2,3 7/8")]
    [TestCase(
        @"\time 2,2 7/8 c2..",
        @"1:17: \time 2,2 7/8: the groups must have 7 beats in all, not 4")]
    [TestCase(@"\time 0,7 7/8 c2..", "1:17: a group has 1 to 64 beats, not 0")]
    [TestCase(@"\time 6,999 7/8 c2..", "1:19: a group has 1 to 64 beats, not 999")]
    [TestCase(
        @"\time 3,3,2 4/4 c1",
        @"1:17: 4/4 always has the same beams, so it has no groups: write \time 4/4, or 8/8 as in"
            + @" \time 3,3,2 8/8")]
    [TestCase(
        @"\time 1,2 3/4 c2.",
        @"1:17: 3/4 always has the same beams, so it has no groups: write \time 3/4")]
    [TestCase(
        @"\time 2,2,3 c2..",
        @"1:11: a \time with groups of beats needs a fraction after them, as in \time 2,2,3 7/8")]
    [TestCase(@"\time 2, 7/8 c2..", "1:20: missing NUMBER at '7/8'")]
    public void ChangesOfTheTime(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\numericTimeSignature c1 \defaultTimeSignature \time 2/2 d",
        "numbers C3 Whole, signs D3 Whole in 2/2")]
    [TestCase(@"c2 \defaultTimeSignature \numericTimeSignature r", "C3 Half, numbers - Half")]
    [TestCase(
        @"\repeat unfold 2 { \time 2/2 \numericTimeSignature c1 }",
        "numbers C3 Whole in 2/2, numbers C3 Whole in 2/2")]
    [TestCase(
        @"c1 \numericTimeSignature",
        @"1:14: nothing is played after this \numericTimeSignature: a note or rest must follow")]
    [TestCase(@"c4 \numericTimeSignatures d", @"1:14: '\numericTimeSignatures'" + NotInMusic)]
    public void NumericTimeSignature(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \ottava: the notes sound as they are written here, and are only drawn an octave or more away
    [TestCase(
        @"\ottava 1 c''4 d'' \ottava 0 e'' f''",
        "(1) C5 Quarter, D5 Quarter, (0) E5 Quarter, F5 Quarter")]
    [TestCase(
        @"\ottava 2 c1 \ottava 3 c \ottava -1 c \ottava -2 r \ottava -3 R",
        "(2) C3 Whole, (3) C3 Whole, (-1) C3 Whole, (-2) - Whole, (-3) - Bar4_Quarter")]
    [TestCase(@"c1 \clef alto \time 3/4 \ottava 1 c2.", "C3 Whole, (1) C3 Half. in Alto in 3/4")]
    [TestCase(@"\ottava 1 \ottava -1 c1 \ottava 0", "(-1) C3 Whole")]
    [TestCase(
        @"\repeat unfold 2 { \ottava 1 c4 } \transpose c d { \ottava 0 c }",
        "(1) C3 Quarter, (1) C3 Quarter, (0) D3 Quarter")]
    [TestCase(@"\tuplet 3/2 { c8 \ottava 1 d e }", "C3 Eighth/3, (1) D3 Eighth/3, E3 Eighth/3!")]
    [TestCase(
        @"c1 \ottava 1",
        @"1:14: nothing is played after this \ottava: a note or rest must follow")]
    [TestCase(
        @"\ottava 4 c1",
        @"1:19: an \ottava is 1, 2 or 3 for octaves up, -1, -2 or -3 for octaves down,"
            + @" or 0 to end it, not 4")]
    [TestCase(
        @"\ottava ^1 c1",
        @"1:19: an \ottava is 1, 2 or 3 for octaves up, -1, -2 or -3 for octaves down,"
            + @" or 0 to end it, not ^1")]
    public void Ottava(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Which notes have accidentals
    [TestCase(
        @"\accidentalStyle modern c2 \accidentalStyle ""modern-cautionary"" d",
        "accidentals Modern C3 Half, accidentals ModernCautionary D3 Half")]
    [TestCase(
        @"\accidentalStyle Staff.forget c2 \accidentalStyle default d",
        "accidentals Forget C3 Half, accidentals Default D3 Half")]
    [TestCase(@"\accidentalStyle dodecaphonic r1", "accidentals Dodecaphonic - Whole")]
    [TestCase(
        @"\accidentalStyle neo-modern c2 \accidentalStyle neo-modern-cautionary d",
        "accidentals NeoModern C3 Half, accidentals NeoModernCautionary D3 Half")]
    [TestCase(@"\accidentalStyle Staff.teaching c1", "accidentals Teaching C3 Whole")]
    [TestCase(
        @"\accidentalStyle voice c4",
        @"1:11: there is no accidental style voice: " + StyleNames)]
    [TestCase(@"c4 \accidentalStyle", @"1:14: a \accidentalStyle needs its name: " + StyleNames)]
    [TestCase(
        @"c4 \accidentalStyle modern",
        @"1:14: nothing is played after this \accidentalStyle modern: a note or rest must follow")]
    public void AccidentalStyles(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Those for a piano are only for its staves
    [TestCase(
        @"\new PianoStaff << \new Staff { \accidentalStyle piano c1 } \new Staff { c1 } >>",
        InC + "accidentals Piano C3 Whole\n" + InC + "C3 Whole\npiano from 0 to 1")]
    [TestCase(
        @"\new PianoStaff << \new Staff { \accidentalStyle piano-cautionary c1 } \new Staff { c1 }"
            + " >>",
        InC + "accidentals PianoCautionary C3 Whole\n" + InC + "C3 Whole\npiano from 0 to 1")]
    [TestCase(
        @"\new Staff { \accidentalStyle piano c1 } \new Staff { c1 }",
        @"1:25: a piano style is only for the staves of a \new PianoStaff")]
    [TestCase(
        @"\new PianoStaff << \new Staff { \accidentalStyle Staff.piano c1 } \new Staff { c1 } >>",
        "1:44: a piano style is for all staves of its piano: write it without the Staff.")]
    // Before the staves it is for all of them, except one that has a style of its own
    [TestCase(
        @"\new PianoStaff << \accidentalStyle piano \new Staff { c1 } \new Staff { c1 } >>",
        InC + "accidentals Piano C3 Whole\n" + InC
            + "accidentals Piano C3 Whole\npiano from 0 to 1")]
    [TestCase(
        @"\new PianoStaff << \accidentalStyle piano-cautionary"
            + @" \new Staff { \accidentalStyle modern c1 } \new Staff { c1 } >>",
        InC + "accidentals Modern C3 Whole\n" + InC
            + "accidentals PianoCautionary C3 Whole\npiano from 0 to 1")]
    [TestCase(
        @"\new PianoStaff << \accidentalStyle modern \new Staff { c1 } \new Staff { c1 } >>",
        "1:31: " + StyleBeforeStaves)]
    [TestCase(
        @"\new StaffGroup << \accidentalStyle piano \new Staff { c1 } \new Staff { c1 } >>",
        "1:31: " + StyleBeforeStaves)]
    // For the whole score is the same only where it has no other staves
    [TestCase(
        @"\new PianoStaff << \new Staff { \accidentalStyle Score.piano-cautionary c1 }"
            + @" \new Staff { c1 } >>",
        InC + "accidentals PianoCautionary C3 Whole\n" + InC + "C3 Whole\npiano from 0 to 1")]
    [TestCase(
        @"\new PianoStaff << \new Staff { \accidentalStyle Score.piano c1 } \new Staff { c1 } >>"
            + @" \new Staff { c1 }",
        "1:44: " + OnlyScoreStyle)]
    [TestCase(@"\new Staff { \accidentalStyle Score.modern c1 }", "1:25: " + OnlyScoreStyle)]
    public void AccidentalStylesOfAPiano(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // Words that what is after them waits for
    [TestCase(
        @"\textLengthOn c4^""a"" d e_""b"" \textLengthOff f^""c""",
        "C3 Quarter room over 'a', D3 Quarter, E3 Quarter room under 'b', F3 Quarter over 'c'")]
    [TestCase(@"\textLengthOn R1^""a""", "- Bar4_Quarter over 'a'")]
    public void RoomForWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string StyleBeforeStaves =
        @"before the staves of a \new PianoStaff there can only be the style piano or"
        + " piano-cautionary, and none before those of another group: write this in each staff";

    private const string OnlyScoreStyle =
        "a style for the whole Score is only supported for a piano without other staves, as in"
        + @" \accidentalStyle Score.piano: write one without the Score. in each staff";

    private const string StyleNames =
        @"write \accidentalStyle default, modern, modern-cautionary, neo-modern,"
        + " neo-modern-cautionary, teaching, piano, piano-cautionary, forget or dodecaphonic";
}
