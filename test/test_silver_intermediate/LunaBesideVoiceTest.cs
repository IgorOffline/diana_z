using NUnit.Framework;

/// <summary>A \key and the like between the voices of a << >>, which is for all of them, and a
/// \partial of several notes or at the start of a repeat in voices</summary>
[TestFixture]
public class LunaBesideVoiceTest : LunaTranslatorTest
{
    const string High = @"\new Voice { \voiceOne c''8 d'' e'' f'' }";
    const string Low = @"\new Voice { \voiceTwo c''2 }";

    [TestCase(@"\key d \major")]
    [TestCase(@"\key d \major \time 2/4 \clef bass")]
    [TestCase(@"\override Staff.NoteCollision.merge-differently-headed = ##t")]
    [TestCase(@"\tempo 4 = 60")]
    [TestCase(@"\set Staff.subdivideBeams = ##t")]
    [TestCase(@"\override Staff.Hairpin.minimum-length = #8")]
    public void SettingsForAllVoices(string settings)
    {
        string before = Staff("c''1 " + settings + " << " + High + " " + Low + " >>");
        string inside = Staff("c''1 << " + settings + " " + High + " " + Low + " >>");
        string[] same = TranslateTwo(before, inside);
        Assert.That(same[0], Does.Contain("Event::"));
        Assert.That(same[1], Is.EqualTo(same[0]));
    }

    [TestCase("<< " + High + @" \key d \major " + Low + " >>")]
    [TestCase("<< " + High + " " + Low + @" \key d \major >>")]
    public void SettingsAfterAVoice(string voices)
    {
        string before = Staff(@"c''1 \key d \major << " + High + " " + Low + " >>");
        string[] same = TranslateTwo(before, Staff("c''1 " + voices));
        Assert.That(same[0], Does.Contain("Event::"));
        Assert.That(same[1], Is.EqualTo(same[0]));
    }

    [Test]
    public void SettingsBesideTheVoiceFromBefore()
    {
        string voices = @"{ \voiceOne c''8 d'' e'' f'' } " + Low + @" >> \oneVoice c''4";
        string[] same = TranslateTwo(
            Staff(@"c''4 \key d \major << " + voices), Staff(@"c''4 << \key d \major " + voices));
        Assert.That(same[0], Does.Contain("Event::"));
        Assert.That(same[1], Is.EqualTo(same[0]));
    }

    [TestCase(@"<< \stemUp " + High + " " + Low + " >>",
        @"this \stemUp is not for the voices beside it: write it in the braces of each voice that"
        + " it is for")]
    [TestCase(@"<< \set subdivideBeams = ##t " + High + " " + Low + " >>",
        @"this is not for the voices beside it: write \set Staff.subdivideBeams for all of them")]
    [TestCase(@"<< \key d \major " + High + " >>",
        @"only one voice is in these << >>: leave them out, as in \new Staff { \key d \major \new"
        + " Voice { d'4 } }, or write another one next to it")]
    [TestCase(@"<< { \repeat volta 2 { c''1 } \repeat volta 2 { \partial 4 c''4 } } \\"
        + @" { \repeat volta 2 { e'1 } \repeat volta 2 { \partial 2 e'4 } } >>",
        @"another voice has another \partial, on line 1: it is for all of them, so one is enough")]
    [TestCase(@"<< { c''2 \partial 4 c''4 } \\ { f'2. } >>",
        @"a note, rest or tuplet of another voice or staff goes on over this \partial: it must end"
        + " there")]
    [TestCase(@"\partial 4*0 c''4 c''1", "a length can be multiplied by 1 to 9999, not 0")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.EndWith(expected));
    }

    // Slurs, ties and a \stemUp go on over a \partial inside the voices
    [TestCase(@"\partial 2 c''2)", "e'2")]
    [TestCase("c''2)", @"\partial 2 e'2")]
    [TestCase(@"\partial 2 c''2)", @"\partial 2 e'2")]
    public void PickupInsideVoices(string high, string low)
    {
        string[] same = TranslateTwo(
            Staff(@"<< { \stemDown c''1( " + high + @" } \\ { e'1~ " + low + " } >> c''1"),
            Staff(@"<< { \stemDown c''1( \partial 2 c''2) } \\ { e'1~ \partial 2 e'2 } >> c''1"));
        Assert.That(same[0], Does.Contain("Event::").And.Contain("with_partial"));
        Assert.That(same[1], Is.EqualTo(same[0]));
    }

    // As at the start of the voices, one voice may have it alone, also before its repeat
    [TestCase(@"\repeat volta 2 { \partial 4 c''4 c''1 c''2. }", "e'4 e'1 e'2.")]
    [TestCase(@"\repeat volta 2 { \partial 4 c''4 c''1 c''2. }",
        @"\repeat volta 2 { \partial 4 e'4 e'1 e'2. }")]
    [TestCase(@"\partial 4 \repeat volta 2 { c''4 c''1 c''2. }",
        @"\partial 4 \repeat volta 2 { e'4 e'1 e'2. }")]
    public void PickupsAtRepeatsInVoices(string high, string low)
    {
        string first = @"\repeat volta 2 { << { c''1 } \\ { e'1 } >> } ";
        string second = @"\repeat volta 2 { \partial 4 << { c''4 c''1 c''2. }"
            + @" \\ { e'4 e'1 e'2. } >> }";
        string voices = @"<< { \repeat volta 2 { c''1 } " + high
            + @" } \\ { \repeat volta 2 { e'1 } " + low + " } >>";
        if (!low.Contains("repeat")) voices = voices.Replace(@"{ \repeat volta 2 { e'1 }", "{ e'1");
        string[] same = TranslateTwo(Staff(first + second), Staff(voices));
        Assert.That(same[0], Does.Contain(".with_partial("));
        Assert.That(same[1], Is.EqualTo(same[0]));
    }

    [TestCase("8*3", ".multiplied(3, 1)")]
    [TestCase("8*5", ".multiplied(5, 1)")]
    [TestCase("8*3/2", ".multiplied(3, 2)")]
    public void PickupsOfSeveralNotes(string length, string expected)
    {
        string music = @"music m { c'1 \partial " + length + " c'" + length + " c'1 }";
        string partial = TranslateFile(music).Split(".with_partial(")[1];
        Assert.That(partial, Does.StartWith("Length::new(Duration::Eighth, 0)" + expected));
    }

    static string Staff(string music)
    {
        return @"\new Staff { " + music + " }";
    }
}
