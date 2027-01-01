using NUnit.Framework;

/// <summary>Signs with colors, and heads that show the places of notes in the scale</summary>
[TestFixture]
public class ColorDrawingTest : DrawingTest
{
    // Only the sign that it is for: a colored head has a black stem, dot and ledger line
    [TestCase(@"\override NoteHead.color = ""red"" d4. c,8 r2", "ff0000: 2 head")]
    [TestCase(@"\override NoteHead.color = ""red"" d2 r", "ff0000: 1 half head")]
    [TestCase(@"\override Stem.color = ""red"" d4 g, r2", "ff0000: 2 stem")]
    // A flag goes by its stem, unless it has a color of its own
    [TestCase(@"\override Stem.color = ""red"" d8 r r4 r2", "ff0000: 1 stem, 1 eighth flag down")]
    [TestCase(
        @"\override Stem.color = ""red"" \override Flag.color = ""blue"" d8 r r4 r2",
        "ff0000: 1 stem; 0000ff: 1 eighth flag down")]
    [TestCase(@"\override Dots.color = ""red"" d4. e8 r4. e8", "ff0000: 2 dot")]
    [TestCase(@"\override Rest.color = ""red"" r4. d8 r2", "ff0000: 1 quarter rest, 1 half rest")]
    [TestCase(@"\override Accidental.color = ""red"" cis4 dis2 e4", "ff0000: 2 sharp")]
    // The first note decides for its beam
    [TestCase(@"\once \override Beam.color = ""red"" d8 e r4 d8 e r4", "ff0000: 1 line")]
    [TestCase(@"d8 \override Beam.color = ""red"" e r4 r2", "")]
    [TestCase(@"\override Tie.color = ""red"" d2~ d", "ff0000: 1 line")]
    [TestCase(@"\override Slur.color = ""red"" d2( d)", "ff0000: 1 line")]
    [TestCase(
        @"\override Script.color = ""red"" d2-. d\fermata",
        "ff0000: 1 staccato above, 1 fermata")]
    [TestCase(@"\override DynamicText.color = ""red"" d2\p d\<^""a"" d1\f", "ff0000: 1 p, 1 f")]
    [TestCase(@"\override Hairpin.color = ""red"" d2\< d\!", "ff0000: 1 line")]
    [TestCase(@"\override TextScript.color = ""red"" d1^""ab""", "ff0000: 2 letter")]
    [TestCase(
        @"\override TupletNumber.color = ""red"" \tuplet 3/2 { d8 e f } r4 r2",
        "ff0000: 1 triplet")]
    // What is hidden stays so
    [TestCase(@"\override Stem.color = ""red"" \hide Stem d4 r r2", "")]
    [TestCase(@"\override NoteHead.color = ""red"" \hideNotes d4 r r2", "")]
    public void SignsWithColors(string notes, string expected)
    {
        Assert.That(Draw(new ColorReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\tweak color ""red"" d4 d r2", "ff0000: 1 head")]
    [TestCase(@"\tweak color ""red"" r4 r r2", "ff0000: 1 quarter rest")]
    [TestCase(
        @"\tweak color ""red"" <d \tweak color ""blue"" f a>4 r r2",
        "ff0000: 2 head; 0000ff: 1 head")]
    // Each piece of a note that is cut at a barline has it
    [TestCase(@"r2. \tweak color ""red"" d2 r2.", "ff0000: 1 half head")]
    [TestCase(
        @"\override Stem.color = ""red"" \override NoteHead.color = ""blue"" \grace d8 d4 r r2",
        "0000ff: 2 head; ff0000: 2 stem, 1 eighth flag up")]
    public void HeadsWithColors(string notes, string expected)
    {
        Assert.That(Draw(new ColorReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }

    [TestCase(@"\with-color ""red"" ab", "ff0000: 2 letter")]
    [TestCase(
        @"\with-color ""red"" { a \with-color ""blue"" b }",
        "ff0000: 1 letter; 0000ff: 1 letter")]
    [TestCase(@"\with-color ""red"" \box a", "ff0000: 1 letter, 1 line")]
    [TestCase(@"\box \with-color ""red"" a", "ff0000: 1 letter")]
    public void WordsWithColors(string markup, string expected)
    {
        Assert.That(
            Draw(new ColorReader(), CMajor, "4/4", @"d1^\markup " + markup),
            Is.EqualTo(expected));
    }

    // A color changes nothing else, such as the place of a sign
    [TestCase("")]
    [TestCase(@"\override NoteHead.color = ""red"" \override Stem.color = ""red""")]
    [TestCase(@"\override Accidental.color = ""red"" \override Hairpin.color = ""red""")]
    public void ColorsMoveNothing(string colors)
    {
        string notes = @" cis8( d) \tuplet 3/2 { e4\p\< f-. <g b> } a4\!";
        Assert.That(
            Draw(new StepReader("sharp", "p", "staccato above"), CMajor, "4/4", colors + notes),
            Is.EqualTo("sharp: 3, p: -7.4375, staccato above: 8.6"));
    }

    // Sol has a usual head, so it is not here
    [TestCase(@"\aikenHeads c4 d e f g a b r", "do re mi fa down la ti")]
    [TestCase(@"\aikenHeads c2 d e f g a b r", "do* re* mi* fa down* la* ti*")]
    [TestCase(@"\stemDown \aikenHeads f4 c r2", "fa down do")]
    [TestCase(@"\sacredHarpHeads c4 d e f g a b r", "fa up la fa down la mi")]
    [TestCase(@"\aikenHeadsMinor \key a \minor a4 b c d", "la ti do re")]
    [TestCase(@"\aikenHeadsMinor \key a \minor e4 f g r", "mi fa down")]
    [TestCase(@"\sacredHarpHeadsMinor \key a \minor a4 b c d", "la mi fa up")]
    [TestCase(@"\sacredHarpHeadsMinor \key a \minor e4 f g r", "la fa down")]
    // They go by the tonic of the key in force, in whatever voice it is written, and not by
    // accidentals
    [TestCase(@"\aikenHeads \key g \major g4 fis f gis", "do ti ti do")]
    [TestCase(@"\aikenHeads g4 a \key d \major d a", "la do")]
    [TestCase(@"\aikenHeads c4 r << { r2 } \\ { \key d \major r2 } >> d1", "do do*")]
    [TestCase(@"\aikenHeads \grace e8 c4 r r2", "mi do")]
    [TestCase(@"\aikenHeads c4 \unset shapeNoteStyles c r2", "do")]
    [TestCase(@"\aikenHeads \tweak color ""red"" c4 r r2", "do")]
    public void HeadsThatGoByTheKey(string notes, string expected)
    {
        Assert.That(Draw(new ShapeNoteReader(), CMajor, "4/4", notes), Is.EqualTo(expected));
    }
}
