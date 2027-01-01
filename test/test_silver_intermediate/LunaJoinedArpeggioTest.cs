using NUnit.Framework;

/// <summary>\set Staff.connectArpeggios, which makes one line of the arpeggios that several voices
/// of a staff have at the same time</summary>
[TestFixture]
public class LunaJoinedArpeggioTest : LunaTranslatorTest
{
    private const string Plugin = @"\consists Span_arpeggio_engraver";

    private const string With = @"\with { " + Plugin + " } ";

    private const string On = @"\set Staff.connectArpeggios = ##t ";

    private const string Off = @"\set Staff.connectArpeggios = ##f ";

    private const string NoPlugin =
        @"this does nothing without the part that joins arpeggios: write \new Staff \with { "
        + Plugin + " }";

    /// <summary>For each voice a letter for each note, small ones too: j where its arpeggio is
    /// joined, a where it is not, and - without one</summary>
    private string Joined(string staff)
    {
        string text = TranslateScore(@"\new Staff " + staff);
        if (!text.StartsWith(InC)) return text;
        string found = "";
        foreach (string note in text.Substring(InC.Length).Split(", "))
        {
            if (note.Contains("<< ") && found != "") found += "|";
            found += note.Contains(" joined") ? "j" : note.Contains(" arpeggio") ? "a" : "-";
        }
        return found;
    }

    [TestCase(With + @"{ c'4\arpeggio " + On + @"c'\arpeggio c' " + Off + @"c'\arpeggio }", "aj-a")]
    [TestCase(
        With + "{ " + On + @"c'4\arpeggio \unset Staff.connectArpeggios c'2.\arpeggio }", "ja")]
    [TestCase(
        With + "{ " + On + @"c'4\arpeggio \once " + Off + @"c'\arpeggio c'2\arpeggio }", "jaj")]
    [TestCase(With + @"{ c'4\arpeggio \once " + On + @"c'\arpeggio c'2\arpeggio }", "aja")]
    [TestCase(@"\with { " + Plugin + @" connectArpeggios = ##t } { c'1\arpeggio }", "j")]
    [TestCase(
        @"\with { connectArpeggios = ##t \consists ""Span_arpeggio_engraver"" } { c'1\arpeggio }",
        "j")]
    // Without the \consists it is not joined anyway
    [TestCase("{ " + Off + @"c'1\arpeggio }", "a")]
    [TestCase(@"{ \unset Staff.connectArpeggios c'1\arpeggio }", "a")]
    public void ArpeggiosThatAreJoined(string staff, string expected)
    {
        Assert.That(Joined(staff), Is.EqualTo(expected));
    }

    // It is for all voices of the staff, whichever of them says it
    [TestCase(
        On + @"<< { c''2\arpeggio d''\arpeggio } \\ { c'2\arpeggio d'\arpeggio } >>",
        On + @"<< { c''2\arpeggio d''\arpeggio } \\ { c'2\arpeggio d'\arpeggio } >>")]
    [TestCase(
        "<< { " + On + @"c''2\arpeggio d''\arpeggio } \\ { c'2\arpeggio d'\arpeggio } >>",
        On + @"<< { c''2\arpeggio d''\arpeggio } \\ { c'2\arpeggio d'\arpeggio } >>")]
    [TestCase(
        @"<< { c''2\arpeggio d''\arpeggio } \\ { " + On + @"c'2\arpeggio d'\arpeggio } >>",
        On + @"<< { c''2\arpeggio d''\arpeggio } \\ { c'2\arpeggio d'\arpeggio } >>")]
    [TestCase(
        @"<< { c''2\arpeggio d''\arpeggio } \\ { c'2\arpeggio " + On + @"d'\arpeggio } >>",
        @"<< { c''2\arpeggio " + On + @"d''\arpeggio } \\ { c'2\arpeggio d'\arpeggio } >>")]
    // The second voice has the last word at the same time
    [TestCase(
        "<< { " + Off + @"c''1\arpeggio } \\ { " + On + @"c'1\arpeggio } >>",
        On + @"<< { c''1\arpeggio } \\ { c'1\arpeggio } >>")]
    // At the end of a voice it is for what comes after all of them
    [TestCase(
        @"<< { c''1\arpeggio } \\ { c'1\arpeggio " + On + @"} >> c'1\arpeggio",
        @"<< { c''1\arpeggio } \\ { c'1\arpeggio } >> " + On + @"c'1\arpeggio")]
    [TestCase(@"\unset  Staff . connectArpeggios c'1", @"\unset Staff.connectArpeggios c'1")]
    public void TwoWaysToWriteTheSame(string one, string other)
    {
        string[] both = TranslateTwo(
            @"\new Staff " + With + "{ " + one + " }", @"\new Staff " + With + "{ " + other + " }");
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("Event::"));
    }

    [TestCase("{ " + On + @"c'1\arpeggio }", "1:25: " + NoPlugin)]
    [TestCase(@"\with { connectArpeggios = ##t } { c'1 }", "1:31: " + NoPlugin)]
    [TestCase(
        With + @"{ \set connectArpeggios = ##t c'1 }",
        "1:68: arpeggios are joined between voices: write " + @"\set Staff.connectArpeggios = ##t")]
    [TestCase(
        With + @"{ \once \set PianoStaff.connectArpeggios = ##t c'1 }",
        "1:68: arpeggios are joined only between the voices of one staff so far: write "
            + @"\once \set Staff.connectArpeggios = ##t")]
    [TestCase(
        With + @"{ \once " + On + @"\grace d'8 c'1 }",
        @"1:68: write this \once \set Staff.connectArpeggios = ##t after the grace notes: before"
            + " them it is only for the first of these, which is not supported yet")]
    [TestCase(
        @"\with { \consists Ambitus_engraver } { c'1 }",
        "1:31: only " + Plugin + @" is supported, for \set Staff.connectArpeggios, not"
            + " Ambitus_engraver")]
    [TestCase(
        @"\with { \consists } { c'1 }",
        "1:31: only " + Plugin + @" is supported, for \set Staff.connectArpeggios, not one without"
            + " a name")]
    [TestCase(
        @"\with { connectArpeggios = 3 } { c'1 }",
        "1:31: connectArpeggios needs ##t or ##f, as in connectArpeggios = ##t")]
    public void SettingsThatAreNotSupported(string staff, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff " + staff), Is.EqualTo(expected));
    }

    [Test]
    public void AGroupHasNoJoinedArpeggios()
    {
        Assert.That(
            TranslateScore(@"\new PianoStaff " + With + @"<< \new Staff { c'1 } >>"),
            Is.EqualTo(
                "1:36: " + Plugin
                + @" is for a single staff: write it in the \with of that one"));
    }
}
