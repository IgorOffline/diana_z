using NUnit.Framework;

/// <summary>How far fingers are from their notes, by \override Fingering.padding, and which signs
/// come before them, by \override Script.script-priority</summary>
[TestFixture]
public class LunaScriptOrderTest : LunaTranslatorTest
{
    const string First = @"\override Script.script-priority = #-100 ";

    // In hundredths of a staff space; notes without fingers have none
    [TestCase(@"\override Fingering.padding = #0.2 c4-1 d", 20)]
    [TestCase(@"\once \override Fingering.padding = #2 c4-1 d-2", 200)]
    [TestCase(@"\override Staff.Fingering.padding = #1.5 << { c''4 } \\ { a4-1 } >>", 150)]
    [TestCase(@"\override Staff.Fingering.padding = #1.5 \override Fingering.padding = #1 c4-1",
        100)]
    [TestCase(@"\override Fingering.padding = #1 \grace c8-1 d4", 100)]
    public void RoomBetweenFingersAndNotes(string music, int expected)
    {
        CheckPadding(TranslateFile("music m { " + music + " }"), expected);
    }

    [TestCase(@"\new Staff \with { \override Fingering.padding = #0.2 } { c'4-1 d' }")]
    [TestCase(@"\new Staff \with { \override Fingering.padding = #0.2 }"
        + @" << { \voiceOne c''4 } \new Voice { \voiceTwo a4-1 } >>")]
    public void PaddingInAWith(string staff)
    {
        CheckPadding(TranslateFile("score s << " + staff + " >>"), 20);
    }

    static void CheckPadding(string translated, int expected)
    {
        string[] parts = translated.Split(".with_finger_padding(");
        Assert.That(parts.Length, Is.EqualTo(2));
        Assert.That(parts[1], Does.StartWith(expected + ")"));
    }

    // Only at notes with a sign that comes nearer to them
    [TestCase(@"c4-1\trill d-1 e->-1", 1)]
    [TestCase(@"c4-1\fermata d-1\downbow e-.\prall", 2)]
    [TestCase(@"c4-.-1\trill\fermata\upbow \revert Script.script-priority d-1\trill", 1)]
    [TestCase(@"c4\flageolet-1\trill r\fermata", 2)]
    public void SignsBeforeFingers(string music, int expected)
    {
        string translated = TranslateFile("music m { " + First + music + " }");
        Assert.That(translated.Split(".with_scripts_first()").Length - 1, Is.EqualTo(expected));
    }

    const string Written = @"after an \override Script.script-priority these signs are in the order"
        + " that they are written in, and only the usual one is supported: write ";

    [TestCase(First + @"c4\fermata\trill", Written + @"\trill before \fermata")]
    [TestCase(First + @"c4\trill-.", Written + @"-. before \trill")]
    [TestCase(First + @"c4\downbow\fermata", Written + @"\fermata before \downbow")]
    [TestCase(First + @"c4->\trill",
        @"after an \override Script.script-priority other signs would come between the note and"
        + @" this one, which is not supported yet: write \revert Script.script-priority before the"
        + " note")]
    [TestCase(@"\override Script.script-priority = #-10 c4",
        "only a script-priority of -100 or less is supported, which puts a trill, a fermata and a"
        + @" bow stroke next to the note, before its fingers: write \override"
        + " Script.script-priority = #-100")]
    [TestCase(@"\override Fingering.padding = #UP c4",
        "this padding is how far fingers are from the staff and its notes, in spaces between staff"
        + @" lines, as in \override Fingering.padding = #1, and at most 100 of them")]
    [TestCase(First + @"\grace c8\trill d4",
        @"grace notes after this Script.script-priority are not supported yet: write \revert"
        + " Script.script-priority before them")]
    public void Mistakes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.EndWith(": " + expected));
    }

    [Test]
    public void PaddingIsForASingleStaff()
    {
        Assert.That(
            TranslateScore(@"\new PianoStaff \with { \override Fingering.padding = #1 }"
                + @" << \new Staff { c'4 } >>"),
            Does.EndWith(@"an \override is for a single staff: write it in the \with of that one"));
    }
}
