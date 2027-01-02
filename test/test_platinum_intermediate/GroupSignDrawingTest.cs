using NUnit.Framework;

/// <summary>Braces and brackets that are not those that a piano or a group usually has</summary>
[TestFixture]
public class GroupSignDrawingTest : DrawingTest
{
    const string Staff = @"\new Staff { \clef bass c1 } ";
    const string Brace = @"\with { systemStartDelimiter = #'SystemStartBrace } ";
    const string Bracket = @"\with { systemStartDelimiter = #'SystemStartBracket } ";
    const string Removed = @"\with { \remove System_start_delimiter_engraver } ";
    const string Two = "<< " + Staff + Staff + ">> ";

    const string BraceOfTwo = "start 13; brace 13; end 13; apart 9";
    const string BracketOfTwo = "start 13; brace ; bracket 13; end 13; apart 9";
    const string BraceInBracket =
        "start 23.5; brace 13 outside of a bracket; bracket 23.5; end 23.5; apart 9 10.5";

    // Each one is drawn like the group that usually has that sign, which is after it
    [TestCase(@"\new StaffGroup " + Brace + Two, BraceOfTwo)]
    [TestCase(@"\new PianoStaff " + Two, BraceOfTwo)]
    [TestCase(@"\new PianoStaff " + Bracket + Two, BracketOfTwo)]
    [TestCase(@"\new StaffGroup " + Two, BracketOfTwo)]
    [TestCase(@"\new StaffGroup << \new StaffGroup " + Brace + Two + Staff + ">>", BraceInBracket)]
    [TestCase(@"\new StaffGroup << \new PianoStaff " + Two + Staff + ">>", BraceInBracket)]
    // Without its own sign the group still joins the barlines
    [TestCase(@"\new StaffGroup " + Removed + @"<< \new PianoStaff " + Two + Staff + ">>",
        "start 23.5; brace 13; end 23.5; apart 9 10.5")]
    [TestCase(@"\new StaffGroup " + Brace + @"<< \new PianoStaff " + Two + Staff + ">>",
        "start 23.5; brace 23.5 13 outside of a bracket; end 23.5; apart 9 10.5")]
    public void SignsInFront(string staves, string expected)
    {
        Assert.That(DrawScore(new JoinReader(), staves), Is.EqualTo(expected));
    }
}
