using NUnit.Framework;

/// <summary>
/// Words at a note, styles of words and marks, signs above and below, bow strokes and ornaments
/// </summary>
public partial class LunaSignTest
{
    // Words over and under notes, chords and rests, with the other marks in any order
    [TestCase(
        @"c4^""pizz."" d_""dolce"" e-""also under"" <c e>^""div."" r^""tacet""",
        "C3 Quarter over 'pizz.', D3 Quarter under 'dolce', E3 Quarter under 'also under',"
            + " <C3 E3> Quarter over 'div.', - Quarter over 'tacet'")]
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
    [TestCase(@"R1*2^""tacet""", "- Bar4_Quarter over 'tacet', - Bar4_Quarter")]
    [TestCase(@"\relative c' { c4^""a"" b }", "C4 Quarter over 'a', B3 Quarter")]
    // Without words these are articulations
    [TestCase(@"c4-_ d-^", "C3 Quarter Portato, D3 Quarter Marcato")]
    [TestCase(@"c4^""""", @"1:14: there are no words between these quotes, as in ""Allegro""")]
    [TestCase(@"c4^""a", @"1:14: these words never end: close them with "" on the same line")]
    [TestCase(@"c4_""a\b""", @"1:14: words cannot have a '\'" + NotDrawable)]
    [TestCase(
        @"\grace d8^""a"" c4",
        "{D3 Eighth over 'a'} C3 Quarter")]
    public void WordsOverAndUnderNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A \markup has words with styles; those of one style are only one part
    [TestCase(
        @"c4^\markup \italic ""dolce"" d_\markup \bold solo e-\markup tutti f^\markup { a b }",
        "C3 Quarter over 'dolce'.italic(), D3 Quarter under 'solo'.bold(),"
            + " E3 Quarter under 'tutti', F3 Quarter over 'a b'")]
    [TestCase(
        @"c4^\markup { \italic { poco ""a poco"" \bold più } \dynamic f \dynamic p e }\p d",
        "C3 Quarter p over 'poco a poco'.italic() 'più'.bold().italic() 'f'.dynamic()"
            + " 'p'.dynamic() 'e', D3 Quarter")]
    // Those before the brace are for all of it, and the last one of a kind counts
    [TestCase(
        @"c4^\markup\bold\large{ a \normal-weight b \upright \small \normalsize c"
            + @" \tiny { d \huge e } }",
        "C3 Quarter over 'a'.bold().with_size(1) 'b'.with_size(1) 'c'.bold()"
            + " 'd'.bold().with_size(-2) 'e'.bold().with_size(2)")]
    [TestCase(
        "c4^\\markup { a % not } this\n %{ nor this %} b } d", "C3 Quarter over 'a b', D3 Quarter")]
    [TestCase(@"c4^\markup \bold \italic { a \normal-text b }",
        "C3 Quarter over 'a'.bold().italic() 'b'")]
    // An empty text is as if it were not there, and a space takes its room
    [TestCase(@"c4^\markup { """" a """" b }", "C3 Quarter over 'a b'")]
    [TestCase(@"c4^\markup { a "" "" b }", "C3 Quarter over 'a   b'")]
    [TestCase(@"c4^\markup { "" "" }",
        @"1:14: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \italic (x) r_\markup { y }",
        "C3 Quarter over '(x)'.italic(), - Quarter under 'y'")]
    [TestCase(@"c4^\markup { }", @"1:14: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \bold """"",
        @"1:14: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \bold",
        @"1:14: a \markup needs words after it, as in c4^\markup \italic ""dolce""")]
    [TestCase(
        @"c4^\markup", @"1:14: a \markup needs words after it, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"\markup \bold ""x"" c4",
        @"1:11: a \markup is only for the words of a \mark, \textMark or \tempo, and for those over"
            + @" or under a note, right after a ^ or _, as in c4^\markup \italic ""dolce""")]
    [TestCase(@"c4^\markup \ellipse a", @"1:14: \ellipse" + OtherCommands)]
    [TestCase(@"c4^\markup \medium a", @"1:14: \medium" + OtherCommands)]
    [TestCase(@"c4^\markup { a \vcenter { b } }", @"1:26: \vcenter" + OtherCommands)]
    [TestCase(
        @"c4^\markup { a#b }",
        @"1:24: words with a # or $ need quotes, as in ""a#b""")]
    [TestCase(
        @"c4^\markup { più \dynamic forte }",
        @"1:37: a \dynamic has only the letters f, m, n, p, r, s and z, as in \dynamic sfz")]
    [TestCase(@"c4^\markup { ""a }", @"1:24: these words never end: close them with "" on the same line")]
    [TestCase(@"c4^\markup ""a\b""", @"1:14: words cannot have a '\'" + NotDrawable)]
    public void WordsWithStyles(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string OtherCommands =
        @" is not supported in a \markup: use \bold, \italic, \dynamic, \finger, \number,"
        + @" \normal-weight, \normal-text, \upright, \smallCaps, \teeny, \tiny, \small, \normalsize,"
        + @" \large, \huge, \smaller, \larger,"
        + @" \fontsize #3, \super, \sub, \underline, \with-color ""red"", \box, \rounded-box,"
        + @" \circle, \parenthesize, \left-align, \center-align, \right-align, \halign #-1,"
        + @" \hspace #3, \raise #1, \lower #1, \translate #'(1 . 2), \line, \concat, \column,"
        + @" \left-column, \center-column or"
        + @" \right-column, or signs such as \sharp, \flat, \note { 4. } #1 and"
        + @" \musicglyph ""scripts.segno""";

    // Signs and notes are parts like words, of the size that is asked for
    [TestCase(@"c4^\markup \sharp", "'Sharp'")]
    [TestCase(@"c4^\markup { B \large \flat }", "'B' 'Flat'.with_size(1)")]
    [TestCase(
        @"c4^\markup \concat { \doubleflat \sesquisharp }",
        "'Joined(DoubleFlat | SharpAndHalf)'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.segno""", "'Segno'")]
    [TestCase(@"c4^\markup { \musicglyph #""scripts.ufermata"" x }", "'Fermata' 'x'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.prallprall""", "'LongerTrill'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.prallmordent""", "'TrillAndMordent'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.upprall""", "'TrillFromBelow'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.downprall""", "'TrillFromAbove'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.prallup""", "'TrillThenUp'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.pralldown""", "'TrillThenDown'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.lineprall""", "'TrillAfterLongNote'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.upmordent""", "'MordentFromBelow'")]
    [TestCase(@"c4^\markup \musicglyph ""scripts.downmordent""", "'MordentFromAbove'")]
    [TestCase(@"c4^\markup \note { 4. } #1", "'Quarter. up'")]
    [TestCase(
        @"c4^\markup { \note {8} #UP = \note { \breve } #-1 }",
        "'Eighth up' '=' 'DoubleWhole down'")]
    [TestCase(@"c4^\markup \center-align ""a b""", "'Centered(a b)'")]
    [TestCase(
        @"c4^\markup \parenthesize { \natural a }",
        "'Parentheses(Natural)' 'Parentheses(a)'")]
    // A small capital is two steps smaller than a large one
    [TestCase(@"c4^\markup \smallCaps ""Fine""", "'Joined(F | INE.size -2)'")]
    [TestCase(@"c4^\markup \caps \bold fine", "'FINE'.bold().with_size(-2)")]
    [TestCase(@"c4^\markup \smallCaps { A \dynamic mf }", "'A' 'mf'.dynamic()")]
    // Five steps smaller than words, from where others count
    [TestCase(@"c4^\markup \finger ""1 - 2""", "'1 - 2'.finger().with_size(-5)")]
    [TestCase(@"c4^\markup \large \bold \finger { 1 2 }",
        "'1 2'.bold().finger().with_size(-5)")]
    [TestCase(@"c4^\markup \finger \larger 1", "'1'.finger().with_size(-4)")]
    [TestCase(@"c4^\markup { \finger 1 \finger \huge 2 a }",
        "'1'.finger().with_size(-5) '2'.finger().with_size(2) 'a'")]
    [TestCase(@"c4^\markup \finger \dynamic f", "'f'.dynamic().with_size(-5)")]
    public void SignsInWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo("C3 Quarter over " + expected));
    }

    private const string OneLength =
        @"a \note has one length in its braces, and #1 after them for a stem that goes up or #-1 for"
        + @" one that goes down, as in c4^\markup \note { 4. } #1";

    [TestCase(@"c4^\markup \finger ""1a""",
        @"1:14: a \finger or \number has only digits, spaces and the signs - + . and , as in \finger ""1 - 2""")]
    [TestCase(@"c4^\markup \note { 4 }", "1:22: " + OneLength)]
    [TestCase(@"c4^\markup \note { 4 8 } #1", "1:22: " + OneLength)]
    [TestCase(@"c4^\markup \note { 4 } #0.5", "1:22: " + OneLength)]
    [TestCase(@"c4^\markup { \note 4 }",
        @"1:24: a \note has its length in braces, as in c4^\markup \note { 4. } #1")]
    [TestCase(
        @"c4^\markup \sans a",
        @"1:14: a \sans is not supported: there is only one font for words")]
    public void MistakesInSignsInWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"c4^\markup \musicglyph ""scripts.none""", "1:22: there is no such sign: use ")]
    [TestCase(
        @"c4^\markup { \musicglyph x }",
        @"1:24: a \musicglyph needs the name of a sign: use ")]
    public void UnknownSigns(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Does.StartWith(expected));
    }

    // Also the words of a \textMark, \textEndMark and \sectionLabel
    [TestCase(@"\textMark \markup \italic x c4", "C3 Quarter from 'x.italic'")]
    [TestCase(@"\sectionLabel \markup { a \flat } c4", "C3 Quarter from 'a | Flat'")]
    [TestCase(@"c4 \textEndMark \markup \bold x", "C3 Quarter until 'x.bold'")]
    public void StyledWordsAtABarline(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Boxes, columns and the like are groups of words, and can be inside each other
    [TestCase(@"c4^\markup \box ""A""", "C3 Quarter over 'Box(A)'")]
    [TestCase(@"c4^\markup \circle \bold 1", "C3 Quarter over 'Circle(1.bold)'")]
    [TestCase(@"c4^\markup \rounded-box A", "C3 Quarter over 'RoundedBox(A)'")]
    [TestCase(@"c4^\markup \bold \underline u", "C3 Quarter over 'Underline(u.bold)'")]
    [TestCase(
        @"c4^\markup \column { a ""b c"" }",
        "C3 Quarter over 'Column(a | b c)'")]
    [TestCase(
        @"c4_\markup { x \center-column { a b } \right-column { c d } y }",
        "C3 Quarter under 'x' 'CenterColumn(a | b)' 'RightColumn(c | d)' 'y'")]
    [TestCase(@"c4^\markup \left-column { a b }", "C3 Quarter over 'LeftColumn(a | b)'")]
    // Words that are together have no space between them, and are smaller when they are raised
    [TestCase(
        @"c4^\markup \concat { x \super 2 }",
        "C3 Quarter over 'Joined(x | Raised(2.size -3))'")]
    [TestCase(
        @"c4^\markup { \concat { H \sub 2 O } a }",
        "C3 Quarter over 'Joined(H | Lowered(2.size -3) | O)' 'a'")]
    [TestCase(@"c4^\markup \concat { a ""b c"" d }", "C3 Quarter over 'Joined(ab cd)'")]
    // A command before braces is for each thing in them, and braces in a list are a part of it
    [TestCase(@"c4^\markup \box { a \bold b }", "C3 Quarter over 'Box(a)' 'Box(b.bold)'")]
    [TestCase(@"c4^\markup \box \column { a b }", "C3 Quarter over 'Box(Column(a | b))'")]
    [TestCase(
        @"c4^\markup \column { a \bold { b c } }",
        "C3 Quarter over 'Column(a | b.bold | c.bold)'")]
    [TestCase(@"c4^\markup \column \bold { a b }", "C3 Quarter over 'Column(a.bold | b.bold)'")]
    [TestCase(
        @"c4^\markup \column { a \line { b c } }",
        "C3 Quarter over 'Column(a | Line(b c))'")]
    // A \fontsize adds to the size, while the names of sizes take its place
    [TestCase(@"c4^\markup \fontsize #3 ""big""", "C3 Quarter over 'big'.with_size(3)")]
    [TestCase(
        @"c4^\markup { \large { a \fontsize #-2 b } \fontsize #2 \large c }",
        "C3 Quarter over 'a'.with_size(1) 'b'.with_size(-1) 'c'.with_size(1)")]
    [TestCase(
        @"c4^\markup { \larger a \smaller b }",
        "C3 Quarter over 'a'.with_size(1) 'b'.with_size(-1)")]
    [TestCase(
        @"c4^\markup \fontsize #2 \column { a b }",
        "C3 Quarter over 'Column 2(a.size 2 | b.size 2)'")]
    [TestCase(@"c4^\markup \huge \box a", "C3 Quarter over 'Box 2(a.size 2)'")]
    [TestCase(@"c4^\markup { ""#1"" }", "C3 Quarter over '#1'")]
    [TestCase(@"c4^\markup \fontsize 3 a", "1:14: " + NoSteps)]
    [TestCase(@"c4^\markup \fontsize #2.5 a", "1:14: " + NoSteps)]
    [TestCase(@"c4^\markup { \fontsize #'x a }", "1:24: " + NoSteps)]
    [TestCase(
        @"c4^\markup \fontsize #13 a",
        "1:14: these words would be 13 steps larger than usual: at most 12 can be drawn")]
    [TestCase(
        @"c4^\markup \fontsize #-10 \super a",
        "1:14: these words would be 13 steps smaller than usual: at most 12 can be drawn")]
    [TestCase(@"c4^\markup { #3 a }", "1:24: " + NoNumber)]
    [TestCase(@"c4^\markup \bold #3 a", "1:14: " + NoNumber)]
    [TestCase(
        @"c4^\markup \column a",
        @"1:14: a \column has its words in braces right after it, as in \column { a b }")]
    [TestCase(
        @"c4^\markup \concat \line { a b }",
        @"1:14: a \concat has its words in braces right after it, as in \concat { a b }")]
    [TestCase(
        @"c4^\markup { \column { } a }",
        @"1:24: this \markup has no words, as in c4^\markup \italic ""dolce""")]
    [TestCase(
        @"c4^\markup \underline \box \underline a",
        "1:14: these words have a line under them already")]
    [TestCase(
        @"c4^\markup \box \box \box \box \box \box \box \box \box a",
        @"1:14: these are too many commands such as \box or \column inside each other: at most 8")]
    public void GroupsOfWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string NoSteps =
        @"a \fontsize needs a # and a whole number after it, as in \fontsize #3 or \fontsize #-2";

    private const string NoNumber =
        @"a # is only for the whole number after a \fontsize, as in \fontsize #3: write words that"
        + " have one between quotes";

    // A \mark or \tempo can have the same words; those of a \tempo are bold
    [TestCase(@"\mark \markup \box ""A"" c4", "C3 Quarter mark 'Box(A)'")]
    [TestCase(@"\mark \markup Solo c4", "C3 Quarter mark 'Solo'")]
    [TestCase(@"\tempo \markup \italic ""Lento"" c4", "C3 Quarter 'Lento.bold.italic'")]
    [TestCase(
        @"\tempo \markup { \box Fast \normal-weight now } 4 = 60 c4",
        "C3 Quarter at 60 Quarter 'Box(Fast.bold) | now'")]
    [TestCase(@"\tempo \markup Lento c4", "C3 Quarter 'Lento'")]
    [TestCase(
        @"c4 \tempo \markup Lento 8",
        @"1:35: a length right after the words of a \tempo is for its speed, as in \tempo"
            + @" ""Allegro"" 4 = 90: write out the note, like c4")]
    public void MarksAndTemposWithStyles(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // All staves share one \mark, so two at the same time have the same words and styles
    [TestCase(@"\box A", @"\box A", "same")]
    [TestCase(@"\box A", @"\circle A", "1:69: another \\mark is at the same time,"
        + " on line 1: all staves of a score share one")]
    public void StavesShareStyledMarks(string first, string second, string expected)
    {
        string score = TranslateScore(
            @"\new Staff { c1 \mark \markup " + first + @" d } \new Staff { c1 \mark \markup "
                + second + " d }");
        Assert.That(score.StartsWith("1:") ? score : "same", Is.EqualTo(expected));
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
        @"\grace c8^. d4", "{C3 Eighth Staccato (above)} D3 Quarter")]
    [TestCase(
        @"\grace c8^( d4) \grace { e16_( f } g4)",
        "{( C3 Eighth slur (above)} D3 Quarter),"
            + " {( E3 Sixteenth slur (below), F3 Sixteenth} G3 Quarter)")]
    [TestCase(
        @"\appoggiatura c8^( d4)", "1:28: \\appoggiatura has a slur already: leave out this (")]
    [TestCase("c4^d", NoSideOver)]
    [TestCase("c4^~ c", "C3 Quarter~ tie (above), C3 Quarter")]
    [TestCase(@"c4^\sustainOn", "C3 Quarter Sustain down", Description = "under it in any case")]
    [TestCase("c8^[ d]", "C3 Eighth stem (above) [, D3 Eighth stem (above) ]")]
    [TestCase(
        "c4_",
        @"1:13: a _ must be right in front of words or a sign, like c4_""dolce"", c4_., c4_1,"
            + @" c4_\fermata or c4_(")]
    [TestCase(@"c4_\verylongfermata", "C3 Quarter verylong fermata (below)")]
    [TestCase(@"c4^\tinyfermata", @"1:14: '\tinyfermata'" + NotInMusic)]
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
}
