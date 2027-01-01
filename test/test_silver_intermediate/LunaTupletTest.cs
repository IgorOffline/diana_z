using NUnit.Framework;

/// <summary>Triplets and other tuplets</summary>
[TestFixture]
public class LunaTupletTest : LunaTranslatorTest
{
    // Triplets: three notes in the time of two; here /3 is a length in a triplet, and /3! the last
    // one
    [TestCase(@"\tuplet 3/2 { c8 d e } f", "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth")]
    // The lengths may differ, and there may be rests, chords and ties, also out of it
    [TestCase(
        @"\tuplet 3/2 { c8. d16 r8 } \tuplet 3/2 { <c e>4 d8~ } d4",
        "C3 Eighth./3, D3 Sixteenth/3, - Eighth/3!, <C3 E3> Quarter/3, D3 Eighth/3~!, D3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { \tuplet 3/2 { c8 d e } }",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!")]
    [TestCase(
        @"\tuplet 3/2 { \repeat unfold 2 { c8 d e } }",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3, C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!")]
    [TestCase(
        @"\relative { \tuplet 3/2 { c4 e g } c2 | }",
        "C3 Quarter/3, E3 Quarter/3, G3 Quarter/3!, C4 Half")]
    [TestCase(
        @"\tuplet 3/2 { c64 d e } \tuplet 3/2 { c32 d64 }",
        "C3 SixtyFourth/3, D3 SixtyFourth/3, E3 SixtyFourth/3!, C3 ThirtySecond/3,"
            + " D3 SixtyFourth/3!")]
    [TestCase(
        @"\tuplet 3/2 { c2 d | e }", "1:30: bar check failed: this | comes 2/3 into a 4/4 bar")]
    [TestCase(
        @"\tuplet 3/2 { c8 d | e }", "1:30: bar check failed: this | comes 1/6 into a 4/4 bar")]
    [TestCase(
        @"c2. \tuplet 3/2 { c4 d e }",
        "C3 Half., C3 Quarter/3, D3 Quarter/3, E3 Quarter/3!")]
    [TestCase(
        @"\tuplet 3/2 { c8 d }",
        "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }")]
    [TestCase(
        @"\tuplet 3/2 { }",
        "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }")]
    // One inside another: /3/3! is the last one in the inner triplet
    [TestCase(
        @"\tuplet 3/2 { c4 \tuplet 3/2 { d8 e f } g4 } a",
        "C3 Quarter/3, D3 Eighth/3/3, E3 Eighth/3/3, F3 Eighth/3/3!, G3 Quarter/3!, A3 Quarter")]
    [TestCase(
        @"\tuplet 3/2 { c8 d \tuplet 5/4 { e32 f g f e } }",
        "C3 Eighth/3, D3 Eighth/3, E3 ThirtySecond/3/5:4, F3 ThirtySecond/3/5:4,"
            + " G3 ThirtySecond/3/5:4, F3 ThirtySecond/3/5:4, E3 ThirtySecond/3/5:4!!")]
    [TestCase(
        @"\tuplet 3/2 4 { c8 d e \tuplet 3/2 { f4 g8 } a8:32 }",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Quarter/3/3, G3 Eighth/3/3!,"
            + " A3 Eighth/3! by ThirtySecond")]
    [TestCase(
        @"\tuplet 3/2 { \tuplet 3/2 { c8 d e } \tuplet 3/2 { c4:16 d8 } f4 }",
        "C3 Eighth/3/3, D3 Eighth/3/3, E3 Eighth/3/3!, C3 Quarter/3/3 by Sixteenth,"
            + " D3 Eighth/3/3!, F3 Quarter/3!")]
    [TestCase(
        @"\tuplet 3/2 4 { c8 d \tuplet 3/2 { e8 f g } a b }",
        "1:23: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the"
            + " start of one")]
    [TestCase(
        @"\tuplet 3/2 { c8 d \tuplet 3/2 { e8 f } }",
        "1:30: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }")]
    [TestCase(
        @"\tuplet 3/2 { \tuplet 3/2 { \tuplet 3/2 { c8 d e } } }",
        @"1:39: this \tuplet is inside two others: only one around it is supported")]
    [TestCase(
        @"\tuplet 5/4 { \tuplet 5/4 { c8 d e f g } c8 }",
        "C3 Eighth/5:4/5:4, D3 Eighth/5:4/5:4, E3 Eighth/5:4/5:4, F3 Eighth/5:4/5:4,"
            + " G3 Eighth/5:4/5:4! (6452), C3 Eighth/5:4!")]
    [TestCase(
        @"\tuplet 3/2 { \tuplet 3/2 { c64 d e } c32 d }",
        "C3 SixtyFourth/3/3, D3 SixtyFourth/3/3, E3 SixtyFourth/3/3!, C3 ThirtySecond/3,"
            + " D3 ThirtySecond/3!")]
    [TestCase(
        @"c2. \tuplet 3/2 { c4 \tuplet 3/2 { d8 e f } g4 }",
        "C3 Half., C3 Quarter/3, D3 Eighth/3/3, E3 Eighth/3/3, F3 Eighth/3/3!, G3 Quarter/3!")]
    public void Triplets(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\tuplet 3/2 { << { c'4 d' e' } \\ { e4 f g } >> }",
        "C4 Quarter/3part with {E3 Quarter/3part, F3 Quarter/3part, G3 Quarter/3!part},"
            + " D4 Quarter/3part, E4 Quarter/3!part")]
    [TestCase(
        @"\tuplet 3/2 { c4 << { d'4 e' } \\ { e4 f } >> }",
        "C3 Quarter/3, D4 Quarter/3part with {E3 Quarter/3part, F3 Quarter/3!part},"
            + " E4 Quarter/3!part")]
    [TestCase(
        @"\tuplet 3/2 { << { c'4 } \\ { e8 f } \\ { g4 } >> d << { c'4 } \\ { e4 } >> }",
        "C4 Quarter/3part with {E3 Eighth/3part, F3 Eighth/3!part} with {G3 Quarter/3!part},"
            + " D3 Quarter/3, C4 Quarter/3!part with {E3 Quarter/3!part}")]
    [TestCase(
        @"\tuplet 3/2 4 { c8 << { d'8 e' f' g' a' } \\ { f8 g a4 b8 } >> }",
        "C3 Eighth/3, D4 Eighth/3part with {F3 Eighth/3part, G3 Eighth/3!part,"
            + " A3 Quarter/3part, B3 Eighth/3!part}, E4 Eighth/3!part, F4 Eighth/3part,"
            + " G4 Eighth/3part, A4 Eighth/3!part")]
    [TestCase(
        @"\tuplet 3/2 { << { \tuplet 3/2 { c'8 d' e' } } \\ { e4 } >> e4 f }",
        "C4 Eighth/3/3part with {E3 Quarter/3!part}, D4 Eighth/3/3part, E4 Eighth/3/3!part,"
            + " E3 Quarter/3, F3 Quarter/3!")]
    [TestCase(
        @"\tuplet 3/2 { c4 \tuplet 3/2 { d8 << { e'8 f' } \\ { g8 a } >> } d4 }",
        "C3 Quarter/3, D3 Eighth/3/3, E4 Eighth/3/3partpart with {G3 Eighth/3/3partpart,"
            + " A3 Eighth/3/3!part!part}, F4 Eighth/3/3!partpart, D3 Quarter/3!")]
    [TestCase(
        @"\tuplet 3/2 4 { << { c'8 d' e' f' g' a' } \\ { e4 f4 g4 } >> }",
        "1:23: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the"
            + " start of one")]
    [TestCase(
        @"\tuplet 3/2 { << { c'4 d' e' } \\ { e4 f } >> }",
        "C4 Quarter/3part with {E3 Quarter/3part, F3 Quarter/3part, s Quarter/3!part},"
            + " D4 Quarter/3part, E4 Quarter/3!part")]
    [TestCase(
        @"\tuplet 3/2 { << { c4 } \\ { e4 } >> }",
        "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }")]
    [TestCase(
        @"\tuplet 3/2 { << { c'4 \repeat volta 2 { d' } e' } \\ { e2. } >> }",
        @"1:34: \repeat volta inside \tuplet is not supported")]
    [TestCase(
        @"\tuplet 64/1 { << { \tuplet 64/1 { \repeat unfold 64 { c'256 } }"
            + @" \repeat unfold 63 { c'256 } } \\ { \repeat unfold 64 { c256 } } >> }",
        @"1:19: a note in this tuplet is too short: use longer ones in \tuplet 64/1")]
    [TestCase(
        @"<< { \tuplet 3/2 { << { c'4 d' e' } \\ { e2. } >> } } \\ { c2 } >>",
        "s Half with {E3 Half./3!part} with {C4 Quarter/3 shift 0, D4 Quarter/3 shift 0,"
            + " E4 Quarter/3! shift 0} with {C3 Half shift 0}")]
    // These voices start and end inside the tuplet, and the silence next to them does too
    [TestCase(
        @"<< { \tuplet 3/2 { << { c'4 } \\ { e4 } >> d'4 e' } } \\ { c2 } >>",
        "s Quarter (13440) with {E3 Quarter/3!part, s Quarter (26880)}"
            + " with {C4 Quarter/3 shift 0, D4 Quarter/3, E4 Quarter/3!} with {C3 Half shift 0},"
            + " s Quarter (26880)")]
    // The same voice goes on inside: the second of two in the second of two, or that of the staff
    [TestCase(
        @"<< { c'2 } \\ { \tuplet 3/2 { << { c'4 d' e' } \\ { e2. } >> } } >>",
        "C4 Quarter/3part with {s Half} with {C4 Half shift 0} with {E3 Half./3! shift 0},"
            + " D4 Quarter/3part, E4 Quarter/3!part")]
    [TestCase(
        @"c4 \tuplet 3/2 { << { \voiceOne c'4 d' e' } \new Voice { \voiceTwo e2. } >> \oneVoice }",
        "C3 Quarter, C4 Quarter/3 with {E3 Half./3!part}, D4 Quarter/3,"
            + " E4 Quarter/3!")]
    [TestCase(
        @"\tuplet 3/2 { << { \voiceOne c'4 d' e' } \new Voice { \voiceTwo e2. } >> \oneVoice }",
        "C4 Quarter/3part with {E3 Half./3!part}, D4 Quarter/3part,"
            + " E4 Quarter/3!part")]
    public void SeveralVoicesMayBeInATuplet(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Other tuplets: /5:4 is a length of five in the time of four
    private static readonly TestCaseData[] OtherTupletsCases =
    {
        new TestCaseData(
            @"\tuplet 5/4 { c16 d e f g } a",
            "C3 Sixteenth/5:4, D3 Sixteenth/5:4, E3 Sixteenth/5:4, F3 Sixteenth/5:4,"
                + " G3 Sixteenth/5:4!, A3 Sixteenth"),
        new TestCaseData(
            @"\tuplet 7/4 { c8. d16 r8 e16 } c4",
            "C3 Eighth./7:4, D3 Sixteenth/7:4, - Eighth/7:4, E3 Sixteenth/7:4!, C3 Quarter"),
        new TestCaseData(
            @"\time 6/8 \tuplet 2/3 { c8 d } \tuplet 4/3 { c4 d } |",
            "C3 Eighth/2:3 in 6/8, D3 Eighth/2:3!, C3 Quarter/4:3, D3 Quarter/4:3!"),
        new TestCaseData(
            @"\tuplet 9/8 { c32 d }",
            @"1:11: \tuplet 9/8 must fill 9 equal parts, such as 9 eighths"),
        new TestCaseData(
            @"\tuplet 5/4 { c4 d e f } g",
            @"1:11: \tuplet 5/4 must fill 5 equal parts, such as 5 eighths"),
        new TestCaseData(
            @"c2. \tuplet 5/4 { c8 d e f g }",
            "C3 Half., C3 Eighth/5:4, D3 Eighth/5:4, E3 Eighth/5:4, F3 Eighth/5:4, G3 Eighth/5:4!"),
        new TestCaseData(
            @"\tuplet 5/4 { c8 d | e f g }",
            "1:30: bar check failed: this | comes 1/5 into a 4/4 bar"),
        new TestCaseData(
            @"\tuplet 7/4 { c16 | d e f g a b }",
            "1:29: bar check failed: this | comes 1/28 into a 4/4 bar"),
        // With a length after the fraction, a new tuplet starts that often; the notes do not repeat
        // it
        new TestCaseData(
            @"\tuplet 3/2 4 { c8 d e f4 g8 } a",
            "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Quarter/3, G3 Eighth/3!, A3 Eighth"),
        new TestCaseData(
            @"c2 \tuplet 3/2 8 { c16 d e } f",
            "C3 Half, C3 Sixteenth/3, D3 Sixteenth/3, E3 Sixteenth/3!, F3 Sixteenth"),
        new TestCaseData(
            @"c8 \tuplet 3/2 4 { d e f }", "C3 Eighth, D3 Eighth/3, E3 Eighth/3, F3 Eighth/3!"),
        new TestCaseData(
            @"\time 3/8 \tuplet 2/3 4. { c8 d | e f }",
            "C3 Eighth/2:3 in 3/8, D3 Eighth/2:3!, E3 Eighth/2:3, F3 Eighth/2:3!"),
        // The last one may be shorter, and one that is longer than all of the notes changes nothing
        new TestCaseData(
            @"\tuplet 3/2 2 { \repeat unfold 3 { c4 d8 } }",
            "C3 Quarter/3, D3 Eighth/3, C3 Quarter/3, D3 Eighth/3!, C3 Quarter/3, D3 Eighth/3!"),
        new TestCaseData(@"\tuplet 3/2 1 { c8 d e }", "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!"),
        new TestCaseData(
            @"c2. \tuplet 3/2 4 { c8 d e | f g a }",
            "C3 Half., C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth/3, G3 Eighth/3,"
                + " A3 Eighth/3!"),
        new TestCaseData(
            @"c2. \tuplet 3/2 2 { c4 d e }",
            "C3 Half., C3 Quarter/3, D3 Quarter/3, E3 Quarter/3!"),
        new TestCaseData(
            @"\tuplet 3/2 4 { c8 d e4 f8 g }",
            "1:23: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the"
                + " start of one"),
        new TestCaseData(
            @"\tuplet 3/2 4 { c8 d e f }",
            "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }"),
        new TestCaseData(
            @"\tuplet 3/2 3 { c8 d e }",
            @"1:23: duration 3 is not supported: use \longa, \breve, 1, 2, 4, 8, 16, 32,"
            + " 64, 128 or 256"),
        // Notes too short to last a whole number of ticks
        new TestCaseData(
            @"\tuplet 64/1 { \tuplet 64/1 { \repeat unfold 64 { c256 } }"
                + @" \repeat unfold 63 { c256 } }",
            @"1:19: a note in this tuplet is too short: use longer ones in \tuplet 64/1"),
        new TestCaseData(@"\tuplet 65/8 { c8 }", Unsupported("65/8")),
        new TestCaseData(@"\tuplet 1/1 { c8 }", Unsupported("1/1")),
        new TestCaseData(@"\tuplet 3/0 { c8 }", Unsupported("3/0")),
        new TestCaseData(@"\tuplet 3/65 { c8 }", Unsupported("3/65")),
        new TestCaseData(@"\tuplet 99999/4 { c8 }", Unsupported("99999/4")),
        // The ticks of all that is played must fit in a number
        new TestCaseData(
            @"R1*9999 R1*9999 R1*3",
            "1:7: this music is too long: it may last 20000 whole notes, with repeats"),
        new TestCaseData(
            @"\repeat volta 3 { R1*9999 }",
            "1:7: this music is too long: it may last 20000 whole notes, with repeats"),
    };

    // A \tupletSpan is for all tuplets after it that do not say it themselves
    [TestCase(
        @"\tupletSpan 4 \tuplet 3/2 { c8 d e f g a } \tupletSpan \default"
            + @" \tuplet 3/2 { c d e f g a }",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth/3, G3 Eighth/3, A3 Eighth/3!,"
            + " C3 Eighth/3, D3 Eighth/3, E3 Eighth/3, F3 Eighth/3, G3 Eighth/3, A3 Eighth/3!")]
    [TestCase(
        @"\tupletSpan 4 \tuplet 3/2 2 { c8 d e f g a } \times 2/3 { c d e f g a }",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3, F3 Eighth/3, G3 Eighth/3, A3 Eighth/3!,"
            + " C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth/3, G3 Eighth/3, A3 Eighth/3!")]
    // Each new voice starts without it
    [TestCase(
        @"\tupletSpan 4 << { \tuplet 3/2 { c'8 d' e' f' g' a' } } \\ { c2 } >>"
            + @" \tuplet 3/2 { c8 d e f g a }",
        "C4 Eighth/3 with {C3 Half}, D4 Eighth/3, E4 Eighth/3, F4 Eighth/3, G4 Eighth/3,"
            + " A4 Eighth/3!, C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth/3, G3 Eighth/3,"
            + " A3 Eighth/3!")]
    [TestCase(
        @"\tupletSpan 4 \tuplet 3/2 { c4 d e }",
        "1:25: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the"
            + " start of one")]
    [TestCase(
        @"\repeat unfold 2 { \tupletSpan 4 c4 }",
        @"1:30: write this \tupletSpan before the repeat that it is in: it holds from there on")]
    public void TupletSpan(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // \times 2/3 is the same as \tuplet 3/2
    [TestCase(@"\times 2/3 { c8 d e } f4", "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Quarter")]
    [TestCase(
        @"\times 4/5 { c8 d e f g }",
        "C3 Eighth/5:4, D3 Eighth/5:4, E3 Eighth/5:4, F3 Eighth/5:4, G3 Eighth/5:4!")]
    [TestCase(
        @"\times 2/3 { c4 }",
        "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }")]
    [TestCase(
        @"\times 4/5 { c4 }",
        @"1:11: \times 4/5 must fill 5 equal parts, such as 5 eighths")]
    [TestCase(
        @"\times 3/1 { c4 }",
        @"1:18: \times 3/1 is not supported: use 2 to 64 notes in the time of 1"
            + @" to 64, like \times 2/3 or \times 4/5")]
    [TestCase(
        @"\times 2/3 4 { c8 d e }",
        @"1:22: a \times has no length after its fraction: use \tuplet, as in \tuplet 3/2 4"
            + " { c8 d e f g a }")]
    public void Times(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCaseSource(nameof(OtherTupletsCases))]
    public void OtherTuplets(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
