using NUnit.Framework;

namespace Diana.Test;

/// The words of a \markup that are moved, and the room between them
[TestFixture]
public class LunaMarkupMoveTest : LunaTranslatorTest
{
    private static string Staff(string markup)
    {
        return @"\new Staff { c''1^\markup " + markup + " }";
    }

    [TestCase(@"{ a \hspace #2.5 b }", "TextKind::Space(250)")]
    [TestCase(@"{ a \hspace #-1 b }", "TextKind::Space(-100)")]
    [TestCase(@"\raise #1 b", "TextKind::Moved { right: 0, up: 100 }")]
    [TestCase(@"\lower #.5 { a b }", "TextKind::Moved { right: 0, up: -50 }")]
    [TestCase(@"\translate #'(1 . -2) b", "TextKind::Moved { right: 100, up: -200 }")]
    [TestCase(@"\halign #0.25 b", "TextKind::Aligned(25)")]
    public void MovedWords(string markup, string expected)
    {
        string staff = Staff(markup);
        Assert.That(TranslateTwo(staff, staff)[0], Does.Contain(expected));
    }

    [TestCase(@"\lower #1 b", @"\raise #-1 b")]
    [TestCase(@"\translate #'(0 . 1) b", @"\raise #1 b")]
    [TestCase(@"\translate #(cons 1 2) b", @"\translate #'(1 . 2) b")]
    [TestCase(@"\left-align b", @"\halign #-1 b")]
    [TestCase(@"\right-align b", @"\halign #1 b")]
    [TestCase(@"\teeny b", @"\fontsize #-3 b")]
    public void SameWords(string markup, string same)
    {
        string[] both = TranslateTwo(Staff(markup), Staff(same));
        Assert.That(both[0], Is.EqualTo(both[1]).And.Contain("Event::"));
    }

    [TestCase(@"\raise 1 b", @"\raise", @"\raise #1")]
    [TestCase(@"\raise #1001 b", @"\raise", @"\raise #1")]
    [TestCase(@"\lower #x b", @"\lower", @"\lower #1")]
    [TestCase(@"\halign #LEFT b", @"\halign", @"\halign #-1")]
    [TestCase(@"\translate #1 b", @"\translate", @"\translate #'(1 . 2)")]
    [TestCase(@"\hspace b", @"\hspace", @"\hspace #3")]
    public void NumberThatIsNotRight(string markup, string command, string example)
    {
        Assert.That(
            TranslateMusic("c4^\\markup " + markup),
            Is.EqualTo(
                "1:14: a " + command + " needs a # and how far after it, from -1000 to 1000, as in "
                    + example));
    }

    [Test]
    public void OnlyRoom()
    {
        Assert.That(
            TranslateMusic(@"c4^\markup \hspace #3"),
            Is.EqualTo(@"1:14: this \markup has no words, as in c4^\markup \italic ""dolce"""));
    }
}
