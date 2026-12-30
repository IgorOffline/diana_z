using NUnit.Framework;

/// <summary>Notes named in other languages sound as those of the same pitch</summary>
[TestFixture]
public class LanguageTest : MusicTest
{
    [TestCase(
        @"\language ""english"" cs'4 ef' bf fx'",
        "4 seconds: on 61, off 61, on 63, off 63, on 58, off 58, on 67, off 67;"
            + " waits for 1, 2, 3, 4")]
    [TestCase(
        @"\language ""deutsch"" h4 b as' his",
        "4 seconds: on 59, off 59, on 58, off 58, on 68, off 68, on 60, off 60;"
            + " waits for 1, 2, 3, 4")]
    [TestCase(
        @"\language ""italiano"" do'4 re' mib' sold'",
        "4 seconds: on 60, off 60, on 62, off 62, on 63, off 63, on 68, off 68;"
            + " waits for 1, 2, 3, 4")]
    public void NamesInOtherLanguages(string notes, string expected)
    {
        Assert.That(Play(notes), Is.EqualTo(expected));
    }
}
