using NUnit.Framework;

/// <summary>Where the fingers, the strings and the plucking fingers of chords are, by \set
/// fingeringOrientations and the like, when tuplets have brackets, and the styles of heads
/// </summary>
[TestFixture]
public class LunaFingerPlaceTest : LunaTranslatorTest
{
    private const string Words = "1:11: the places of fingers and strings are left, right, up and"
        + " down, between parentheses, as in fingeringOrientations = #'(left) or #'(up down)";

    private const string Styles = "1:11: this style of heads is not supported: there are #'default,"
        + " #'cross, #'harmonic, #'harmonic-mixed, #'triangle, #'xcircle, #'baroque and"
        + @" #'neomensural, and \improvisationOn for slashes without accidentals";

    // Beside the heads, each on the side that the last \set says
    [TestCase(
        @"\set fingeringOrientations = #'(left) <c-1 e-2>4 q",
        "<C3 E3> Quarter finger 1 for note 0 (left) finger 2 for note 1 (left), <C3 E3>"
            + " Quarter")]
    [TestCase(
        @"\set Voice.fingeringOrientations = #'( left ) <c-1 e-2>4",
        "<C3 E3> Quarter finger 1 for note 0 (left) finger 2 for note 1 (left)")]
    [TestCase(
        @"\set fingeringOrientations = #'(left right) <c-1 e-2>4",
        "<C3 E3> Quarter finger 1 for note 0 (right) finger 2 for note 1 (right)")]
    [TestCase(
        @"\set fingeringOrientations = #'(left) <c^1 e-2 g_3>4",
        "<C3 E3 G3> Quarter finger 1 for note 0 (above) finger 2 for note 1 (left)"
            + " finger 3 for note 2 (below)",
        Description = "a ^ or _ counts more")]
    [TestCase(
        @"\set fingeringOrientations = #'(left) <c\thumb e-2>4",
        "<C3 E3> Quarter finger THUMB for note 0 (left) finger 2 for note 1 (left)")]
    [TestCase(
        @"\set fingeringOrientations = #'(left) c4-1 <c e>4-1-2",
        "C3 Quarter finger 1, <C3 E3> Quarter finger 1 finger 2",
        Description = "only for those in a chord")]
    // One of them goes up and one goes down, whatever the order of the words
    [TestCase(
        @"\set fingeringOrientations = #'(down left) <g-3 c-1 e-2>4",
        "<G3 C3 E3> Quarter finger 3 for note 0 (left) finger 1 for note 1 (below)"
            + " finger 2 for note 2 (left)")]
    [TestCase(
        @"\set fingeringOrientations = #'(left up) <g-3 c-1 e-2>4",
        "<G3 C3 E3> Quarter finger 3 for note 0 (above) finger 1 for note 1 (left)"
            + " finger 2 for note 2 (left)")]
    [TestCase(
        @"\set fingeringOrientations = #'(up right down) <c-1 e-2 g-3 b-4>4",
        "<C3 E3 G3 B3> Quarter finger 1 for note 0 (below) finger 2 for note 1 (right)"
            + " finger 3 for note 2 (right) finger 4 for note 3 (above)")]
    [TestCase(
        @"\set fingeringOrientations = #'(up right down) <c-1>4",
        "C3 Quarter finger 1 for note 0 (above)")]
    [TestCase(
        @"\set fingeringOrientations = #'(up left) <c-1 e-2 g^3>4",
        "<C3 E3 G3> Quarter finger 1 for note 0 (left) finger 2 for note 1 (left)"
            + " finger 3 for note 2 (above)")]
    // Without left and right they are only over and under the chord
    [TestCase(
        @"\set fingeringOrientations = #'(up) <c-1 e-2>4",
        "<C3 E3> Quarter finger 1 for note 0 (above) finger 2 for note 1 (above)")]
    [TestCase(
        @"\set fingeringOrientations = #'(down) <c-1 e-2>4",
        "<C3 E3> Quarter finger 1 for note 0 (below) finger 2 for note 1 (below)")]
    [TestCase(
        @"\set fingeringOrientations = #'() <c-1 e-2>4",
        "<C3 E3> Quarter finger 1 for note 0 (below) finger 2 for note 1 (below)")]
    [TestCase(
        @"\set fingeringOrientations = #'(up down) <c-1 e-2 g-3>4",
        "<C3 E3 G3> Quarter finger 1 for note 0 (below) finger 2 for note 1 (above)"
            + " finger 3 for note 2 (above)")]
    // Strings and plucking fingers go by words of their own, also at a lone note
    [TestCase(
        @"\set stringNumberOrientations = #'(right) <c\5-1 e\4>4 c\5",
        "<C3 E3> Quarter finger 1 for note 0 string 5 for note 0 (right) string 4 for"
            + " note 1 (right), C3 Quarter string 5 for note 0 (right)")]
    [TestCase(
        @"\set strokeFingerOrientations = #'(up) c4\rightHandFinger 1",
        "C3 Quarter plucked by 1 for note 0 (above)")]
    [TestCase(
        @"\set strokeFingerOrientations = #'(left) <c\rightHandFinger 1 e>4",
        "<C3 E3> Quarter plucked by 1 for note 0 (left)")]
    // Up to the end of what holds
    [TestCase(
        @"\once \set fingeringOrientations = #'(left) <c-1 e-2>4 <c-1 e-2>",
        "<C3 E3> Quarter finger 1 for note 0 (left) finger 2 for note 1 (left), <C3 E3>"
            + " Quarter finger 1 for note 0 finger 2 for note 1")]
    [TestCase(
        @"\once \set fingeringOrientations = #'(left) c4 <c-1 e-2>",
        "C3 Quarter, <C3 E3> Quarter finger 1 for note 0 finger 2 for note 1")]
    [TestCase(
        @"\set fingeringOrientations = #'(left) <c-1>4 \unset fingeringOrientations <c-1>",
        "C3 Quarter finger 1 for note 0 (left), C3 Quarter finger 1 for note 0")]
    [TestCase(
        @"\set fingeringOrientations = #'(left) \grace <c-1>8 <c-1>4",
        "{C3 Eighth finger 1 for note 0 (left)} C3 Quarter finger 1 for note 0 (left)")]
    [TestCase(
        @"\set fingeringOrientations = #'(west) c4", Words)]
    [TestCase(
        @"\set Score.fingeringOrientations = #'(left) c4",
        @"1:11: this is only supported for a voice or a staff: write \set fingeringOrientations")]
    [TestCase(
        @"\once \set Staff.fingeringOrientations = #'(left) c4",
        @"1:11: a \once is only supported for a voice: write \once \set fingeringOrientations")]
    [TestCase(
        @"\once \set fingeringOrientations = #'(left) \grace c8 c4",
        @"1:11: write this \once \set fingeringOrientations = #'(left) after the grace notes:"
            + " before"
            + " them it is only for the first of these, which is not supported yet")]
    [TestCase(
        @"<< { c'4 } \\ { \set Staff.fingeringOrientations = #'(left) c4 } >>",
        @"1:27: this is for all voices of the staff: write it before they start, or \set"
            + " fingeringOrientations in each of them")]
    public void FingersBesideHeads(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\new Staff \with { fingeringOrientations = #'(down left) } { <c'-1 e'-2>4 }",
        @"\new Staff { \set fingeringOrientations = #'(left down) <c'-1 e'-2>4 }")]
    [TestCase(
        @"\new Staff { \set Staff.fingeringOrientations = #'(left) << { <c''-1>4 }"
            + @" \\ { <a-1>4 } >> }",
        @"\new Staff { << { \set fingeringOrientations = #'(left) <c''-1>4 }"
            + @" \\ { \set fingeringOrientations = #'(left) <a-1>4 } >> }")]
    [TestCase(
        @"\new Staff { \set fingeringOrientations = #'(left) << { <c''-1>4 }"
            + @" \\ { <a-1>4 } >> <c'-1>4 }",
        @"\new Staff { << { <c''-1>4 } \\ { <a-1>4 } >>"
            + @" \set fingeringOrientations = #'(left) <c'-1>4 }",
        Description = "other voices do not go by what one voice says")]
    [TestCase(
        @"\new Staff { \set Staff.fingeringOrientations = #'(left)"
            + @" \set fingeringOrientations = #'(up)"
            + @" <c'-1>4 \unset fingeringOrientations <c'-1>"
            + @" \unset Staff.fingeringOrientations <c'-1> }",
        @"\new Staff { \once \set fingeringOrientations = #'(up) <c'-1>4"
            + @" \once \set fingeringOrientations = #'(left) <c'-1> <c'-1> }")]
    [TestCase(
        @"\new Staff { \override TupletBracket.bracket-visibility = ##f \tuplet 3/2 { c'4 d' e' }"
            + @" \revert TupletBracket.bracket-visibility \tuplet 3/2 { c'4 d' e' } }",
        @"\new Staff { \override TupletBracket #'bracket-visibility = ##f \tuplet 3/2 { c'4 d' e' }"
            + @" \revert Voice.TupletBracket.bracket-visibility \tuplet 3/2 { c'4 d' e' } }")]
    [TestCase(
        @"\new Staff { \override NoteHead.style = #'cross c'4 \revert NoteHead.style c' }",
        @"\new Staff { \xNotesOn c'4 \xNotesOff c' }")]
    [TestCase(
        @"\new Staff { \once \override NoteHead.style = #'harmonic c'4 c' }",
        @"\new Staff { \harmonicsOn c'4 \harmonicsOff c' }")]
    [TestCase(
        @"\new Staff { \override NoteHead.style = #'cross"
            + @" \once \override NoteHead.style = #'default"
            + " c'4 c' }",
        @"\new Staff { c'4 \xNotesOn c' }")]
    [TestCase(
        @"\new Staff { \time 4/2 { \once \override NoteHead.style = #'neomensural } c'\breve }",
        @"\new Staff { \time 4/2 \override NoteHead.style = #'baroque c'\breve }")]
    [TestCase(
        @"\new Staff { \once \override NoteHead.style = #'triangle \xNote c'4 }",
        @"\new Staff { \xNote c'4 }")]
    [TestCase(
        @"\new TabStaff { \override NoteHead.style = #'cross c'4 }", @"\new TabStaff { c'4 }",
        Description = "numbers on strings have no style")]
    public void TwoWaysToWriteTheSame(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [TestCase(@"\override NoteHead.style = #'slash c4", Styles)]
    [TestCase(
        @"\override NoteHead.style = #'neomensural c\breve*1/2 c1",
        @"1:11: #'neomensural is only supported for a \breve or a \longa: for shorter notes write"
            + " #'baroque, which has their usual heads")]
    [TestCase(
        @"\xNotesOn \override NoteHead.style = #'triangle c4",
        @"1:21: the \xNotesOn before this still holds here: write \xNotesOff first")]
    [TestCase(
        @"\aikenHeads \once \override NoteHead.style = #'triangle c4",
        @"1:23: the \aikenHeads before this still holds here: write \unset shapeNoteStyles first")]
    [TestCase(
        @"\override NoteHead.style = #'triangle \xNotesOn c4",
        @"1:49: the \override NoteHead.style = #'triangle before this still holds here: write"
            + @" \revert NoteHead.style first")]
    [TestCase(
        @"\once \override NoteHead.style = #'triangle \grace c8 c4",
        @"1:11: write this \once \override NoteHead.style = #'triangle after the grace notes:"
            + " before"
            + " them it is only for the first of these, which is not supported yet")]
    [TestCase(
        @"\override TupletBracket.bracket-visibility = #'sometimes c4",
        "1:11: bracket-visibility is ##t for always, ##f for never, or #'if-no-beam for where no"
            + " beam is")]
    public void OverridesThatAreNotSupported(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [Test]
    public void PlacesInTheWithOfAPianoAreForItsStaves()
    {
        Assert.That(
            TranslateScore(
                @"\new PianoStaff \with { fingeringOrientations = #'(left) } << \new Staff { c'4 }"
                    + " >>"),
            Is.EqualTo(
                @"1:36: fingeringOrientations is for a single staff: write it in the \with of that"
                    + " one"));
    }
}
