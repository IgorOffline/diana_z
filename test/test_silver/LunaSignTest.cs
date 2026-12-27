using NUnit.Framework;

/// <summary>Signs at a note, such as dynamics, articulations, fingers and breath marks</summary>
[TestFixture]
public class LunaSignTest : LunaTranslatorTest
{
    // Tremolos: "by Sixteenth" is struck again for every sixteenth
    [TestCase(
        "c4:16 c c8:32 <c e>2:8",
        "C3 Quarter by Sixteenth, C3 Quarter, C3 Eighth by ThirtySecond, <C3 E3> Half by Eighth")]
    // With other marks in any order, spaces, and no length
    [TestCase(
        "c4-.:16~ c :64\\p", "C3 Quarter~ by Sixteenth Staccato, C3 Quarter p by SixtyFourth")]
    [TestCase("c4. : 8 c1:32", "C3 Quarter. by Eighth, C3 Whole by ThirtySecond")]
    [TestCase(
        @"\tuplet 3/2 { c4:16 d e:8 }",
        "C3 Quarter/3 by Sixteenth, D3 Quarter/3, E3 Quarter/3! by Eighth")]
    [TestCase("c8..:32 c16.:32", "C3 Eighth.. by ThirtySecond, C3 Sixteenth. by ThirtySecond")]
    [TestCase("c4:", "1:13: a : needs a number, like c4:16 for repeated sixteenths")]
    [TestCase("c4:12", "1:13: a tremolo is :8, :16, :32 or :64, not :12")]
    [TestCase("c1:4", "1:13: a tremolo is :8, :16, :32 or :64, not :4")]
    [TestCase("c4:128", "1:13: a tremolo is :8, :16, :32 or :64, not :128")]
    [TestCase("c8:8", "1:13: this :8 must be shorter than its note, like c4:16 or c8:32")]
    [TestCase("c8..:16", "1:15: this :16 does not fill its note: use a shorter one, or fewer dots")]
    [TestCase("c4:16:32", "1:16: a note has at most one :")]
    [TestCase("r4:16", "1:13: a rest cannot have a :16, only a note can")]
    [TestCase("R1:16", "1:13: a rest cannot have a :16, only a note can")]
    [TestCase(
        @"\grace c8:16 d4",
        "1:20: a grace note cannot have a :16, only a ( or beams like d16[ e]")]
    // Too short to last a whole number of ticks
    [TestCase(
        @"\tuplet 16/1 { \repeat unfold 16 { c4:64 } }",
        @"1:19: a note in this tuplet is too short: use longer ones, or fewer dots,"
            + @" in \tuplet 16/1")]
    public void Tremolos(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Arpeggios: the notes of a chord one after another
    [TestCase(
        @"<c e g>4\arpeggio <d f>8 \arpeggio\p <d f>-.\arpeggio~ <d f>",
        "<C3 E3 G3> Quarter arpeggio, <D3 F3> Eighth arpeggio p,"
            + " <D3 F3> Eighth~ arpeggio Staccato, <D3 F3> Eighth")]
    [TestCase(@"c4\arpeggio", "C3 Quarter arpeggio")]
    [TestCase(@"r4\arpeggio", @"1:13: a rest cannot have a \arpeggio, only a note can")]
    [TestCase(
        @"\grace <c e>8\arpeggio c4",
        @"1:24: a grace note cannot have a \arpeggio, only a ( or beams like d16[ e]")]
    [TestCase(@"<c e>4\arpeggio\arpeggio", @"1:26: a note has at most one \arpeggio")]
    public void Arpeggios(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Dynamics: how loud it is from a note on
    [TestCase(
        @"c4\ppp c\pp c\p c\mp", "C3 Quarter ppp, C3 Quarter pp, C3 Quarter p, C3 Quarter mp")]
    [TestCase(
        @"c4\mf c\f c\ff c\fff", "C3 Quarter mf, C3 Quarter f, C3 Quarter ff, C3 Quarter fff")]
    // With the other marks in any order, after a chord, and with spaces
    [TestCase(
        @"c4\p~( c)\f <c e>\mf~ <c e> \p",
        "C3 Quarter~( p, C3 Quarter) f, <C3 E3> Quarter~ mf, <C3 E3> Quarter p")]
    [TestCase(
        @"\repeat unfold 2 { c4\p d } \tuplet 3/2 { c8\f d e }",
        "C3 Quarter p, D3 Quarter, C3 Quarter p, D3 Quarter, C3 Eighth/3 f, D3 Eighth/3,"
            + " E3 Eighth/3!")]
    [TestCase(@"c4\p\f", @"1:15: a note has at most one dynamic, and this one has \p already")]
    // A rest can have one too, for what follows it
    [TestCase(@"r4\p c r8.\f", "- Quarter p, C3 Quarter, - Eighth. f")]
    [TestCase(@"r4\p\f", @"1:15: a rest has at most one dynamic, and this one has \p already")]
    [TestCase(@"r4\p-.", "1:15: a rest cannot have a -., only a note can")]
    // It needs a space after it too
    [TestCase(@"c4\pd", @"1:13: '\pd'" + NotInMusic)]
    [TestCase(
        @"c4\ppppp c\pppp c\ffff c\fffff c\sf c\sfz c\fz c\rfz c\fp c\sfp",
        "C3 Quarter ppppp, C3 Quarter pppp, C3 Quarter ffff, C3 Quarter fffff, C3 Quarter sf,"
            + " C3 Quarter sfz, C3 Quarter fz, C3 Quarter rfz, C3 Quarter fp, C3 Quarter sfp")]
    [TestCase(@"c4\< d\sfz\> e\!", "C3 Quarter <, D3 Quarter sfz >, E3 Quarter !")]
    [TestCase(@"c4\p\sfz", @"1:15: a note has at most one dynamic, and this one has \p already")]
    [TestCase(@"c4\sffz", @"1:13: '\sffz'" + NotInMusic)]
    public void Dynamics(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Articulations: each has a short name and a long one
    [TestCase(
        "c4-. c-! c-- c-_ c-> c-^",
        "C3 Quarter Staccato, C3 Quarter Staccatissimo, C3 Quarter Tenuto, C3 Quarter Portato,"
            + " C3 Quarter Accent, C3 Quarter Marcato")]
    [TestCase(
        @"c4\staccato c\staccatissimo c\tenuto c\portato c\accent c\marcato",
        "C3 Quarter Staccato, C3 Quarter Staccatissimo, C3 Quarter Tenuto, C3 Quarter Portato,"
            + " C3 Quarter Accent, C3 Quarter Marcato")]
    // More than one, with the other marks in any order, after a chord, and with spaces
    [TestCase(
        @"c4->~\p-. c <c e>-- ->",
        "C3 Quarter~ p Accent Staccato, C3 Quarter, <C3 E3> Quarter Tenuto Accent")]
    // After a dotted note, and next to what looks like it
    [TestCase(
        @"c4.-. <c e>8-> \tuplet 3/2 { c8-. d e-. }",
        "C3 Quarter. Staccato, <C3 E3> Eighth Accent, C3 Eighth/3 Staccato, D3 Eighth/3,"
            + " E3 Eighth/3! Staccato")]
    [TestCase("c4-.-.", "1:15: a note has at most one -.")]
    [TestCase(
        @"c4-.\staccato", @"1:15: a note has at most one \staccato, and this one has -. already")]
    [TestCase("r4-.", "1:13: a rest cannot have a -., only a note can")]
    [TestCase("c4-+", "1:14: '+'" + NotInMusic)]
    [TestCase(
        "c4-d",
        @"1:13: a - must be right in front of words or a sign, like c4-""dolce"", c4-., c4-1,"
            + @" c4-\fermata or c4-(")]
    public void Articulations(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Fermatas: on notes, chords and rests, with the other marks in any order
    [TestCase(
        @"c4\fermata <c e>\fermata r\fermata",
        "C3 Quarter fermata, <C3 E3> Quarter fermata, - Quarter fermata")]
    [TestCase(
        @"c2.-.\fermata\p~ c4 \fermata \tuplet 3/2 { c8 r\ff\fermata e }",
        "C3 Half.~ p fermata Staccato, C3 Quarter fermata, C3 Eighth/3, - Eighth/3 ff fermata,"
            + " E3 Eighth/3!")]
    [TestCase(
        @"c4\fermata\fermata",
        @"1:21: a note has at most one fermata, and this one has \fermata already")]
    [TestCase(
        @"c4\shortfermata <c e>\longfermata r\verylongfermata",
        "C3 Quarter short fermata, <C3 E3> Quarter long fermata, - Quarter verylong fermata")]
    [TestCase(
        @"c4\longfermata\shortfermata",
        @"1:25: a note has at most one fermata, and this one has \longfermata already")]
    [TestCase(
        @"r4\fermata\fermata",
        @"1:21: a rest has at most one fermata, and this one has \fermata already")]
    [TestCase(@"c4\veryshortfermata", @"1:13: '\veryshortfermata'" + NotInMusic)]
    public void Fermatas(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Words over and under notes, chords and rests, with the other marks in any order
    [TestCase(
        @"c4^""pizz."" d_""dolce"" e-""also under"" <c e>^""div."" r^""tacet""",
        "C3 Quarter over 'pizz.', D3 Quarter under 'dolce', E3 Quarter under 'also under',"
            + " <C3 E3> Quarter over 'div.', - Quarter over 'tacet'")]
    // As many as there are, in their order, and with spaces
    [TestCase(
        @"c4^""a""_""b"" ^ ""c""^""c""~\p-> c-1^""d""\trill",
        "C3 Quarter~ p over 'a' over 'c' over 'c' under 'b' Accent,"
            + " C3 Quarter finger 1 over 'd' Trill")]
    [TestCase(
        @"\tuplet 3/2 { c8^""a"" r_""b"" e }",
        "C3 Eighth/3 over 'a', - Eighth/3 under 'b', E3 Eighth/3!")]
    // Nothing in them is a comment, a brace or a note
    [TestCase(
        @"c4^""50% {c4} %{"" \tempo ""a"" d", "C3 Quarter over '50% {c4} %{', D3 Quarter 'a'")]
    // Only the first bar of several has them
    [TestCase(@"R1*2^""tacet""", "- Bar4_Quarter over 'tacet', - Bar4_Quarter")]
    [TestCase(@"\relative c' { c4^""a"" b }", "C4 Quarter over 'a', B3 Quarter")]
    // Without words these are articulations
    [TestCase(@"c4-_ d-^", "C3 Quarter Portato, D3 Quarter Marcato")]
    [TestCase(@"c4^""""", @"1:14: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(@"c4^""a", @"1:14: these words never end: close them with "" on the same line")]
    [TestCase(@"c4_""a\b""", @"1:14: words cannot have a '\'" + NotDrawable)]
    [TestCase(
        @"\grace d8^""a"" c4",
        @"1:20: a grace note cannot have a ^""a"", only a ( or beams like d16[ e]")]
    public void WordsOverAndUnderNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string NoSideOver =
        @"1:13: a ^ must be right in front of words or a sign, like c4^""dolce"", c4^., c4^1,"
        + @" c4^\fermata or c4^(";

    // With a ^ a sign is over its note, and with a _ under it, wherever it would be otherwise
    [TestCase(
        "c4^. c_! c^- c__ c_> c^^",
        "C3 Quarter Staccato (above), C3 Quarter Staccatissimo (below),"
            + " C3 Quarter Tenuto (above), C3 Quarter Portato (below),"
            + " C3 Quarter Accent (below), C3 Quarter Marcato (above)")]
    [TestCase(
        @"c4^\staccato_\accent^\fermata_\downbow^\trill",
        "C3 Quarter fermata (above) Down bow (below) Trill (above) Staccato (above) Accent"
            + " (below)")]
    [TestCase(
        @"R1^\fermata r4_\fermata", "- Bar4_Quarter fermata (above), - Quarter fermata (below)")]
    // A - says nothing about the side
    [TestCase(
        @"c4-\fermata-\staccato-(-\trill d)", "C3 Quarter( fermata Trill Staccato, D3 Quarter)")]
    // Fingers, also when they are the same, and those inside a chord
    [TestCase(
        "c4^1_1-2 <c_1 e^2 g-3>4^4",
        "C3 Quarter finger 1 (above) finger 1 (below) finger 2,"
            + " <C3 E3 G3> Quarter finger 4 (above) finger 1 for note 0 (below) finger 2 for"
            + " note 1 (above) finger 3 for note 2")]
    [TestCase("c4^( d)_( e)", "C3 Quarter( (above), D3 Quarter)( (below), E3 Quarter)")]
    [TestCase(@"c4^ \fermata^""a""^.", "C3 Quarter fermata (above) over 'a' Staccato (above)")]
    [TestCase("c4^._.", "1:15: a note has at most one _., and this one has ^. already")]
    [TestCase(@"c4^\trill_\trill", @"1:21: a note has at most one \trill")]
    [TestCase("r4^.", "1:13: a rest cannot have a ^., only a note can")]
    [TestCase(@"r4_\trill", @"1:13: a rest cannot have a _\trill, only a note can")]
    [TestCase("c4^7", "1:13: a finger is 0 to 5, like c4-1, not 7")]
    [TestCase(
        @"\grace c8^. d4", "1:20: a grace note cannot have a ^., only a ( or beams like d16[ e]")]
    [TestCase(
        @"\grace c8^( d4)", "1:20: a grace note cannot have a ^(, only a ( or beams like d16[ e]")]
    [TestCase("c4^d", NoSideOver)]
    [TestCase("c4^~ c", NoSideOver)]
    [TestCase(@"c4^\p", NoSideOver)]
    [TestCase("c8^[ d]", NoSideOver)]
    [TestCase(
        "c4_",
        @"1:13: a _ must be right in front of words or a sign, like c4_""dolce"", c4_., c4_1,"
            + @" c4_\fermata or c4_(")]
    [TestCase(@"c4_\verylongfermata", "C3 Quarter verylong fermata (below)")]
    [TestCase(@"c4^\veryshortfermata", @"1:14: '\veryshortfermata'" + NotInMusic)]
    public void SignsAboveAndBelowTheirNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Bow strokes: on notes and chords, with the other marks in any order
    [TestCase(@"c4\downbow <c e>\upbow", "C3 Quarter Down bow, <C3 E3> Quarter Up bow")]
    [TestCase(
        @"c2.-.\upbow\p~ c4 \downbow\fermata( \tuplet 3/2 { c8 d\upbow e) }",
        "C3 Half.~ p Up bow Staccato, C3 Quarter( fermata Down bow, C3 Eighth/3,"
            + " D3 Eighth/3 Up bow, E3 Eighth/3!)")]
    [TestCase(
        @"c4\downbow\downbow",
        @"1:21: a note has at most one bow stroke, and this one has \downbow already")]
    [TestCase(
        @"c4\upbow-.\downbow",
        @"1:21: a note has at most one bow stroke, and this one has \upbow already")]
    [TestCase(@"r4\downbow", @"1:13: a rest cannot have a \downbow, only a note can")]
    [TestCase(@"c4\downbows", @"1:13: '\downbows'" + NotInMusic)]
    public void BowStrokes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Ornaments and what string players do: in the order they are written
    [TestCase(
        @"c4\trill d\prall e\mordent f\turn g\reverseturn",
        "C3 Quarter Trill, D3 Quarter ShortTrill, E3 Quarter Mordent, F3 Quarter Turn,"
            + " G3 Quarter InvertedTurn")]
    [TestCase(
        @"c4\prallprall d\prallmordent e\upprall f\downprall g\prallup a\pralldown b\lineprall",
        "C3 Quarter LongerTrill, D3 Quarter TrillAndMordent, E3 Quarter TrillFromBelow,"
            + " F3 Quarter TrillFromAbove, G3 Quarter TrillThenUp, A3 Quarter TrillThenDown,"
            + " B3 Quarter TrillAfterLongNote")]
    [TestCase(
        @"c4\upmordent d\downmordent e\slashturn f\haydnturn",
        "C3 Quarter MordentFromBelow, D3 Quarter MordentFromAbove, E3 Quarter SlashedTurn,"
            + " F3 Quarter HaydnTurn")]
    [TestCase(@"c4\prallprall\prallprall", @"1:24: a note has at most one \prallprall")]
    [TestCase(@"r4\haydnturn", @"1:13: a rest cannot have a \haydnturn, only a note can")]
    [TestCase(@"c4\turnslash", @"1:13: '\turnslash'" + NotInMusic)]
    [TestCase(
        @"c4\flageolet d\open e\stopped f\snappizzicato",
        "C3 Quarter Harmonic, D3 Quarter Open, E3 Quarter LeftHandPizzicato,"
            + " F3 Quarter SnapPizzicato")]
    [TestCase(
        @"<c e>4\turn-1\p\trill-.\downbow",
        "<C3 E3> Quarter p Down bow finger 1 Turn Trill Staccato")]
    [TestCase(@"c4\trill\turn\trill", @"1:24: a note has at most one \trill")]
    [TestCase(@"r4\trill", @"1:13: a rest cannot have a \trill, only a note can")]
    [TestCase(@"c4\trillo", @"1:13: '\trillo'" + NotInMusic)]
    public void OrnamentsAndWhatStringPlayersDo(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Fingers: after a note or chord, and in a chord also after each of its notes
    [TestCase("c4-1 d-0 e -5", "C3 Quarter finger 1, D3 Quarter finger 0, E3 Quarter finger 5")]
    // Several, in the order they are written, and with the other marks in any order
    [TestCase(
        @"c4-1-3 <c e>-.-3\upbow-1 c2-2~\p( c4)",
        "C3 Quarter finger 1 finger 3, <C3 E3> Quarter Up bow finger 3 finger 1 Staccato,"
            + " C3 Half~( p finger 2, C3 Quarter)")]
    [TestCase(
        "<c-1 e g'-4>4 <c-2>-1",
        "<C3 E3 G4> Quarter finger 1 for note 0 finger 4 for note 2,"
            + " C3 Quarter finger 1 finger 2 for note 0")]
    [TestCase(
        @"\relative c' { <c-1 e-3>4 g-5 }",
        "<C4 E4> Quarter finger 1 for note 0 finger 3 for note 1, G3 Quarter finger 5")]
    [TestCase("c4-6", "1:13: a finger is 0 to 5, like c4-1, not 6")]
    [TestCase("<c-12 e>4", "1:13: a finger is 0 to 5, like c4-1, not 12")]
    [TestCase(
        "<c-1-2 e>4",
        "1:15: a note in a chord has at most one finger: write more after the chord,"
            + " like <c e>4-1-3")]
    [TestCase("r4-1", "1:13: a rest cannot have a -1, only a note can")]
    // Without a length it needs one, whatever the finger is
    [TestCase(
        "c-1 d4",
        "1:11: 'c' needs a length, like c4: it is the first in its staff or music block,"
            + " so there is no length to repeat")]
    public void Fingers(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \breathe: a breath mark after a note or rest
    [TestCase(
        @"c4 \breathe <d f>\p \breathe r2 \breathe | R1 \breathe \bar ""||"" c1",
        "C3 Quarter breath, <D3 F3> Quarter p breath, - Half breath,"
            + " - Bar4_Quarter breath then Double, C3 Whole")]
    // Also behind the bar check, and in between anything
    [TestCase(
        @"c1 | \breathe \tuplet 3/2 { c8 \breathe d e } \breathe \grace f8 g4",
        "C3 Whole breath, C3 Eighth/3 breath, D3 Eighth/3, E3 Eighth/3! breath,"
            + " {F3 Eighth} G3 Quarter")]
    [TestCase(@"\repeat volta 2 { c1 \breathe } d", "|: C3 Whole breath :| 2, D3 Whole")]
    [TestCase(@"\breathe c1", @"1:11: a \breathe comes after a note or rest, not at the start")]
    [TestCase(
        @"c1 \breathe | \breathe d", @"1:25: there is a \breathe here already: one is enough")]
    public void Breathe(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \caesura: two strokes after a note or rest, in the same places
    [TestCase(
        @"c4\fermata \caesura <d f>\p \caesura r2 \breathe | R1 \caesura \bar ""||"" c1 |"
            + @" \caesura",
        "C3 Quarter fermata caesura, <D3 F3> Quarter p caesura, - Half breath,"
            + " - Bar4_Quarter caesura then Double, C3 Whole caesura")]
    [TestCase(
        @"\repeat unfold 2 { \afterGrace c2 d8 \caesura }",
        "C3 Half caesura ends with {D3 Eighth}, C3 Half caesura ends with {D3 Eighth}")]
    [TestCase(
        @"<< { c'2 \caesura } \\ { e4 \caesura f \breathe } >> r2",
        "C4 Half caesura with {E3 Quarter caesura, F3 Quarter breath}, - Half")]
    [TestCase(@"\caesura c1", @"1:11: a \caesura comes after a note or rest, not at the start")]
    [TestCase(@"c1 \caesura \caesura", @"1:23: there is a \caesura here already: one is enough")]
    [TestCase(@"c1 \caesura \breathe", @"1:23: there is a \caesura here already: one is enough")]
    [TestCase(@"c1 \breathe \caesura", @"1:23: there is a \breathe here already: one is enough")]
    [TestCase(
        @"c1 \caesura \fermata",
        @"1:23: a \caesura cannot have a \fermata: write it at the note before,"
            + @" like c4\fermata \caesura")]
    [TestCase(
        @"c1 \breathe\p",
        @"1:22: a \breathe cannot have a \p: write it at the note before, like c4\p \breathe")]
    [TestCase(
        @"\grace { c8 \caesura d } e1",
        @"1:11: \grace can only have plain notes and chords in its { }")]
    public void Caesura(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
