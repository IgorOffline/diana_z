using NUnit.Framework;

/// <summary>The names of notes in other languages, from a \language on</summary>
[TestFixture]
public class LunaLanguageTest : LunaTranslatorTest
{
    [TestCase(
        @"\language ""english"" c4 cs css cx cf cff",
        "C3 Quarter, C#3 Quarter, C##3 Quarter, C##3 Quarter, Cb3 Quarter, Cbb3"
            + " Quarter")]
    [TestCase(
        @"\language ""english"" c-natural4 c-sharp c-sharpsharp c-flat c-flatflat",
        "C3 Quarter, C#3 Quarter, C##3 Quarter, Cb3 Quarter, Cbb3 Quarter")]
    // es and as are E and A sharp, and not flat
    [TestCase(
        @"\language ""english"" es4 as bs ess af bf",
        "E#3 Quarter, A#3 Quarter, B#3 Quarter, E##3 Quarter, Ab3 Quarter, Bb3"
            + " Quarter")]
    // h is B, and b is B flat
    [TestCase(
        @"\language ""deutsch"" h4 b his hisis heses",
        "B3 Quarter, Bb3 Quarter, B#3 Quarter, B##3 Quarter, Bbb3 Quarter")]
    [TestCase(
        @"\language ""deutsch"" es4 eses as asas ases cis ces",
        "Eb3 Quarter, Ebb3 Quarter, Ab3 Quarter, Abb3 Quarter, Abb3 Quarter, C#3"
            + " Quarter, Cb3 Quarter")]
    [TestCase(
        @"\language ""italiano"" do4 re mi fa sol la si",
        "C3 Quarter, D3 Quarter, E3 Quarter, F3 Quarter, G3 Quarter, A3 Quarter, B3"
            + " Quarter")]
    [TestCase(
        @"\language ""italiano"" dod4 dodd reb rebb sold sib",
        "C#3 Quarter, C##3 Quarter, Db3 Quarter, Dbb3 Quarter, G#3 Quarter, Bb3"
            + " Quarter")]
    // Both d and s are a sharp there, and a quarter tone has a q
    [TestCase(
        @"\language ""catalan"" do4 dod dos doss dodd reb rebb sib",
        "C3 Quarter, C#3 Quarter, C#3 Quarter, C##3 Quarter, C##3 Quarter, Db3 Quarter, Dbb3"
            + " Quarter, Bb3 Quarter")]
    [TestCase(@"\language ""català"" sol4 sold", "G3 Quarter, G#3 Quarter")]
    [TestCase(
        @"\language ""english"" cs4 \language ""nederlands"" cis",
        "C#3 Quarter, C#3 Quarter")]
    public void NamesInEachLanguage(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A \language holds from there on, also after the braces around it end, and music keeps the
    // names that were in force where it is written
    [TestCase(
        @"\repeat unfold 2 { \language ""english"" cs4 } ds",
        "C#3 Quarter, C#3 Quarter, D#3 Quarter")]
    [TestCase(
        @"\language ""deutsch"" \relative c' { h4 \language ""english"" bf }",
        "B3 Quarter, Bb3 Quarter")]
    public void ALanguageHoldsFromThereOn(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\language ""english"" \new Staff { cs'4 } \language ""deutsch"" \new Staff { h4 }",
        InC + "C#4 Quarter\n" + InC + "B3 Quarter")]
    [TestCase(
        @"\new PianoStaff << \new Staff { c'4 } \language ""italiano"" \new Staff { re4 } >>",
        InC + "C4 Quarter\n" + InC + "D3 Quarter\npiano from 0 to 1")]
    public void ALanguageBetweenStaves(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(
        "\\language \"english\"\nmusic melody { cs'4 }\n\\language \"nederlands\"\n"
            + "score s << \\new Staff { \\melody cis'4 } >>",
        InC + "C#4 Quarter, C#4 Quarter")]
    [TestCase(
        "\\language \"deutsch\"\nscore s << \\new Staff { h4 } >>\n"
            + "score t << \\new Staff { b4 } >>",
        InC + "B3 Quarter\n" + InC + "Bb3 Quarter")]
    public void ALanguageAtTheTopOfTheFile(string file, string expected)
    {
        Assert.That(LunaRust.Score(TranslateFile(file)), Is.EqualTo(expected));
    }

    // Everything with a pitch reads the names of the language
    [TestCase(
        @"\language ""deutsch"" \key h \major h4 \key b \major b",
        "B3 Quarter in B major, Bb3 Quarter in Bb major")]
    [TestCase(
        @"\language ""english"" \transpose c ef { c4 } \fixed cs' { cs4 }",
        "Eb3 Quarter, C#4 Quarter")]
    [TestCase(
        @"\language ""english"" <cs es gs>4 \pitchedTrill cs4\startTrillSpan ds e\stopTrillSpan",
        "<C#3 E#3 G#3> Quarter, C#3 Quarter wave with D#3, E3 Quarter wave ends")]
    [TestCase(
        @"\language ""italiano"" \relative do' { mi4 sol do }",
        "E4 Quarter, G4 Quarter, C5 Quarter")]
    public void EverythingWithAPitch(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // So do chord names, from a \language before them
    [TestCase(
        @"\language ""english"" \new ChordNames \chordmode { cs1:m bf:7/af }"
            + @" \new Staff { c'1 c' }",
        InC + "C4 Whole, C4 Whole\n"
            + "chords over 0: <C#4 E4 G#4> Whole C#m, <Ab4 Bb4 D5 F5> Whole Bb^7/Ab")]
    [TestCase(
        @"\language ""deutsch"" \chords { h1/+fis } \new Staff { c'1 }",
        InC + "C4 Whole\nchords over 0: <F#4 B4 D#5 F#5> Whole B/F#")]
    public void ChordNamesInALanguage(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    // A name from another language, a language that Luna does not have, and a \language where
    // there are no note names, as among drums
    [TestCase(
        "h4",
        @"1:11: h is not a note name in ""nederlands"", but it is one in ""deutsch"":"
            + @" write \language ""deutsch"" before it")]
    [TestCase(
        "do4",
        @"1:11: do is not a note name in ""nederlands"", but it is one in ""italiano"":"
            + @" write \language ""italiano"" before it")]
    [TestCase(
        @"\language ""english"" cis4",
        @"1:31: cis is not a note name in ""english"", but it is one in ""nederlands"":"
            + @" write \language ""nederlands"" before it")]
    [TestCase(
        @"\language ""deutsch"" bes4",
        @"1:31: bes is not a note name in ""deutsch"", but it is one in ""nederlands"":"
            + @" write \language ""nederlands"" before it")]
    [TestCase(
        @"\language ""english"" ss4",
        @"1:31: ss is the name of a drum, which needs a \drummode, as in \new"
            + @" DrumStaff \drummode { bd4 sn }")]
    [TestCase(
        @"\language ""klingon"" c4",
        @"1:11: \language ""klingon"" is not supported: use ""nederlands"", ""english"","
            + @" ""deutsch"", ""italiano"" or ""catalan""")]
    [TestCase(
        @"\language ""English"" c4",
        @"1:11: \language ""English"" is not supported: use ""nederlands"", ""english"","
            + @" ""deutsch"", ""italiano"" or ""catalan""")]
    [TestCase(
        @"\language ""suomi"" c4",
        @"1:11: \language ""suomi"" is not supported: use ""nederlands"", ""english"","
            + @" ""deutsch"", ""italiano"" or ""catalan""")]
    [TestCase(
        @"\language english c4",
        @"1:11: a \language needs its name in quotes, as in \language ""english""")]
    [TestCase(
        @"c4 \language",
        @"1:14: a \language needs its name in quotes, as in \language ""english""")]
    public void MistakesWithLanguages(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new DrumStaff \drummode { \language ""english"" bd4 }",
        @"1:39: a \language cannot be inside drums, which have no note names: write"
            + @" it before the \drummode")]
    [TestCase(
        @"\new ChordNames \chordmode { \language ""english"" cs1 } \new Staff { c'1 }",
        @"1:41: a \language cannot be inside a \chordmode: write it before the"
            + @" \chordmode")]
    public void NoLanguageAmongDrumsOrChordNames(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }
}
