using NUnit.Framework;

/// <summary>A \set Staff.midiInstrument between staves, which is for the first one</summary>
[TestFixture]
public class LunaFirstStaffSettingTest : LunaTranslatorTest
{
    private const string Violin = @"\set Staff.midiInstrument = ""violin"" ";
    private const string Name = @"\set Staff.instrumentName = ""X"" ";

    [TestCase(
        @"\new Staff { c''1 } " + Violin + @"\new Lyrics \lyricmode { la1 } \new Staff { e'1 }",
        @"\new Staff { " + Violin + @"c''1 } \new Lyrics \lyricmode { la1 } \new Staff { e'1 }")]
    [TestCase(
        @"\new Staff { c''1 } \new Staff { d'1 } " + Name + @"\new Staff { e'1 }",
        @"\new Staff { " + Name + @"c''1 } \new Staff { d'1 } \new Staff { e'1 }")]
    [TestCase(
        @"<< \context Staff = ""u"" \relative c'' { c1 } " + Violin + Name + ">>",
        @"\context Staff = ""u"" \relative c'' { " + Name + Violin + "c1 }")]
    // It also counts when the first staff is in a piano, and more than a name in its \with
    [TestCase(
        @"\new PianoStaff << \new Staff \with { instrumentName = ""Y"" } { c''1 }"
            + @" \new Staff { d'1 } >> " + Name + @"\new Staff { e'1 }",
        @"\new PianoStaff << \new Staff { " + Name + @"c''1 } \new Staff { d'1 } >>"
            + @" \new Staff { e'1 }")]
    [TestCase(
        @"\new Staff << { c''1 } \\ { c'1 } >> " + Violin,
        @"\new Staff << { " + Violin + @"c''1 } \\ { c'1 } >>")]
    public void IsForTheFirstStaff(string score, string inStaff)
    {
        string[] both = TranslateTwo(score, inStaff);
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    // Without a staff before it, or with one that has its own, there is none that it is for
    [TestCase(Name + @"\new Staff { c'1 }", "1:14: mismatched input")]
    [TestCase(@"\new Staff { " + Name + "c'1 } " + Name, "mismatched input")]
    public void HasNoStaff(string score, string expected)
    {
        Assert.That(TranslateTwo(score, @"\new Staff { c'1 }")[0], Does.Contain(expected));
    }
}
