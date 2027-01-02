using NUnit.Framework;

/// <summary>What goes from one note to another: ties, slurs, beams, hairpins and pedals</summary>
[TestFixture]
public partial class LunaLineTest : LunaTranslatorTest
{
    [TestCase(
        @"c4\laissezVibrer <c e>\p\repeatTie\laissezVibrer 8 r",
        "C3 Quarter rings, <C3 E3> Quarter rings tied from nothing p, <C3 E3> Eighth, - Eighth")]
    [TestCase(
        @"\repeat volta 2 { c1~ } \alternative { { c } { c\repeatTie } }",
        "|: C3 Whole~, [1/2 C3 Whole ], [2/2 C3 Whole tied from nothing ]")]
    // A ~ that goes to no note of the same pitch is left out
    [TestCase("d4~", "D3 Quarter")]
    [TestCase("d4~ r", "D3 Quarter, - Quarter")]
    [TestCase("d4^~ d'", "D3 Quarter, D4 Quarter")]
    [TestCase(@"<< { c4 } \\ { e4~ } >> e4", "C3 Quarter with {E3 Quarter}, E3 Quarter")]
    [TestCase(@"<< { c2 } \\ { e4~ } >>", "C3 Half with {E3 Quarter, s Quarter}")]
    [TestCase(@"r4\laissezVibrer", @"1:13: a rest cannot have a \laissezVibrer, only a note can")]
    [TestCase(
        @"\grace c8\repeatTie d4",
        @"1:20: a grace note cannot have a \repeatTie" + GraceNoteMarks)]
    [TestCase(
        @"\grace <c e\laissezVibrer>8 d4",
        @"1:22: a grace note cannot have a \laissezVibrer" + GraceNoteMarks)]
    [TestCase(@"c4\repeatTie\repeatTie", @"1:23: a note has at most one \repeatTie")]
    [TestCase(
        @"c4~\laissezVibrer c",
        @"1:14: a \laissezVibrer is a tie to nothing, but this note is tied to the next one"
            + @" already")]
    [TestCase(
        @"c4~ c\repeatTie",
        @"1:16: a \repeatTie is a tie from nothing, but this note is tied to the one before"
            + @" already")]
    public void TieToNothing(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Falls and rises to nothing, by so many steps of the staff
    [TestCase(
        @"c4\bendAfter -4 <c e>\p\bendAfter #+3 8.\bendAfter 12 c\bendAfter #-12 d~\bendAfter 1 d",
        "C3 Quarter bends -4, <C3 E3> Quarter bends 3 p, <C3 E3> Eighth. bends 12,"
            + " C3 Eighth. bends -12, D3 Eighth.~ bends 1, D3 Eighth.")]
    [TestCase(@"c4\bendAfter d", "1:13: " + BendNeedsSteps)]
    [TestCase(@"c4\bendAfter", "1:13: " + BendNeedsSteps)]
    [TestCase(@"c4\bendAfter 0", "1:13: " + StepsOfABend + "0")]
    [TestCase(@"c4\bendAfter -13", "1:13: " + StepsOfABend + "-13")]
    [TestCase(@"c4\bendAfter +99999", "1:13: " + StepsOfABend + "99999")]
    [TestCase(@"r4\bendAfter -4", @"1:13: a rest cannot have a \bendAfter -4, only a note can")]
    [TestCase(
        @"\grace c8\bendAfter -4 d4",
        @"1:20: a grace note cannot have a \bendAfter -4" + GraceNoteMarks)]
    [TestCase(
        @"c4\bendAfter -4\bendAfter 3",
        @"1:26: a note has at most one \bendAfter, and this one has \bendAfter -4 already")]
    [TestCase(
        @"c4\bendAfter -4\glissando d",
        @"1:13: a note has only one line after it: a \bendAfter or a \glissando")]
    [TestCase(
        @"c4\laissezVibrer\bendAfter -4",
        @"1:27: a note has only one line after it: a \bendAfter or a \laissezVibrer")]
    public void FallsAndRises(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string BendNeedsSteps =
        @"a \bendAfter needs how far it goes, in steps of the staff: c4\bendAfter -4 falls and"
        + @" c4\bendAfter 4 rises";

    private const string StepsOfABend =
        @"a \bendAfter falls by -1 to -12 steps of the staff or rises by 1 to 12, not ";

    [TestCase(
        @"c4\glissando g8 \glissando <a c'>\glissando <b d'>",
        "C3 Quarter slides, G3 Eighth slides, <A3 C4> Eighth slides, <B3 D4> Eighth")]
    // With other marks, over a barline, and in tuplets and repeats
    [TestCase(@"c1~\glissando\p | <c e>", "C3 Whole~ slides p, <C3 E3> Whole")]
    [TestCase(
        @"\tuplet 3/2 { c8 d e\glissando } f",
        "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3! slides, F3 Eighth")]
    [TestCase(
        @"\repeat unfold 2 { c4\glissando } d",
        "C3 Quarter slides, C3 Quarter slides, D3 Quarter")]
    [TestCase(@"c4\glissando", @"1:13: this \glissando slides to nothing: a note must follow")]
    [TestCase(@"c4\glissando r d", @"1:13: this \glissando slides to a rest: a note must follow")]
    [TestCase(@"c4\glissando \grace d8 e4", "C3 Quarter slides, {D3 Eighth} E3 Quarter")]
    [TestCase(@"\grace c8\glissando e4", "{C3 Eighth slides} E3 Quarter")]
    [TestCase(
        @"\grace { c16\glissando d\glissando } e4",
        "{C3 Sixteenth slides, D3 Sixteenth slides} E3 Quarter")]
    [TestCase(
        @"\afterGrace c4 { d16\glissando } e4",
        "C3 Quarter ends with {D3 Sixteenth slides}, E3 Quarter")]
    [TestCase(
        @"\afterGrace c4 { d16\glissando }",
        @"1:31: this \glissando slides to nothing: a note must follow")]
    [TestCase(
        @"\afterGrace c4 { d16\glissando } r4",
        @"1:31: this \glissando slides to a rest: a note must follow")]
    [TestCase(@"r4\glissando c", @"1:13: a rest cannot have a \glissando, only a note can")]
    [TestCase(@"c4\glissando\glissando d", @"1:23: a note has at most one \glissando")]
    public void SlidesGoToTheNextNoteOrChord(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Slurs: ( starts one after its note, and ) ends it
    [TestCase("c4( d e)", "C3 Quarter(, D3 Quarter, E3 Quarter)")]
    // One can end where the next one starts, whichever is written first
    [TestCase("c4( d)( e)", "C3 Quarter(, D3 Quarter)(, E3 Quarter)")]
    [TestCase("c4( d() e)", "C3 Quarter(, D3 Quarter)(, E3 Quarter)")]
    // With ties in any order, over chords and rests, and with spaces
    [TestCase("c4~( c d)~ d", "C3 Quarter~(, C3 Quarter, D3 Quarter~), D3 Quarter")]
    [TestCase(
        "<c e>4 (~ <c e> r d )", "<C3 E3> Quarter~(, <C3 E3> Quarter, - Quarter, D3 Quarter)")]
    // Into, out of and through anything in between
    [TestCase(
        @"c4( \tuplet 3/2 { d8 e) f( } \relative { g4) }",
        "C3 Quarter(, D3 Eighth/3, E3 Eighth/3), F3 Eighth/3!(, G3 Quarter)")]
    [TestCase(@"\repeat unfold 2 { c4( d) }", "C3 Quarter(, D3 Quarter), C3 Quarter(, D3 Quarter)")]
    [TestCase("c4( d", "1:13: this slur never ends: a later note needs a ), like d4( e)")]
    [TestCase("c4 d)", "1:15: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase("c4()", "1:14: this ) ends no slur: an earlier note needs a (, like d4( e)")]
    [TestCase(
        "c4( d( e)",
        "1:16: this ( starts a slur inside the one from line 1: that one must end with a ) first"
            + @"; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase(
        @"\repeat unfold 2 { c4( d }",
        "1:32: this ( starts a slur inside the one from line 1: that one must end with a ) first"
            + @"; overlapping ones need labels, like \=1( and \=2(")]
    // The second ( of two does nothing, unless they are on both sides
    [TestCase("c4(( d)", "C3 Quarter(, D3 Quarter)")]
    [TestCase(@"c4(_\>( d)\!", "C3 Quarter( > (below), D3 Quarter) !")]
    [TestCase("c4(_( d)", "C3 Quarter( (below), D3 Quarter)")]
    [TestCase("c4_(( d)", "C3 Quarter( (below), D3 Quarter)")]
    [TestCase(
        "c4_(^( d)",
        @"1:16: a note has at most one (; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase(
        "c4( d))",
        @"1:17: a note has at most one ); overlapping ones need labels, like \=1) and \=2)")]
    [TestCase("c4~~ c", "1:14: a note has at most one ~")]
    public void Slurs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A slur can start and end at an r; at an s or R nothing is seen, so that it starts at the next
    // note or r, and ends at the last one
    [TestCase("c4( r)", "C3 Quarter(, - Quarter)")]
    [TestCase("r4( r)", "- Quarter(, - Quarter)")]
    [TestCase("<>( r4 c)", "- Quarter(, C3 Quarter)")]
    [TestCase("c4( d s)", "C3 Quarter(, D3 Quarter), s Quarter")]
    [TestCase("c4( r s s)", "C3 Quarter(, - Quarter), s Quarter, s Quarter")]
    [TestCase("s4( c d)", "s Quarter, C3 Quarter(, D3 Quarter)")]
    [TestCase("s4( s r c)", "s Quarter, s Quarter, - Quarter(, C3 Quarter)")]
    [TestCase(@"s4( \grace e8 c4 d)", "s Quarter, {E3 Eighth} C3 Quarter(, D3 Quarter)")]
    [TestCase("c4( d)( e s)", "C3 Quarter(, D3 Quarter)(, E3 Quarter), s Quarter")]
    [TestCase("c4( s)", "1:16: " + OneNote)]
    [TestCase("s4( c)", "1:13: nothing is seen where this ( is" + OneNoteEnd)]
    [TestCase("c4( d)( s)", "1:20: " + OneNote)]
    [TestCase(
        @"s4( << { c'4 } \\ { e4 } >> f)",
        "1:13: a ( cannot go into or out of the voices of a << >>")]
    public void SlursAtRests(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string OneNote = "nothing is seen where this ) is" + OneNoteEnd;

    private const string OneNoteEnd =
        ", and without that its slur has only one note: write it at a note or r";

    // The pedals: down from \sustainOn to \sustainOff, or to the end
    [TestCase(
        @"c4\sustainOn d <e g>\sustainOff\sustainOn f\sustainOff",
        "C3 Quarter Sustain down, D3 Quarter, <E3 G3> Quarter Sustain up Sustain down,"
            + " F3 Quarter Sustain up")]
    [TestCase(
        @"r4\p\sustainOn s\sustainOn\sustainOff c2 R1\sustainOff",
        "- Quarter p Sustain down, s Quarter Sustain up Sustain down, C3 Half,"
            + " - Bar4_Quarter Sustain up")]
    [TestCase(
        @"\repeat unfold 2 { c4\sustainOn }", "C3 Quarter Sustain down, C3 Quarter Sustain down")]
    [TestCase(
        @"c4\sustainOff",
        @"1:13: this pedal is not down here: an earlier note or rest needs a \sustainOn,"
            + @" like d4\sustainOn e\sustainOff")]
    [TestCase(
        @"c4\sustainOn\sustainOff",
        @"1:23: this pedal is not down here: an earlier note or rest needs a \sustainOn,"
            + @" like d4\sustainOn e\sustainOff")]
    [TestCase(
        @"c4\sostenutoOn d e\sostenutoOff\sostenutoOn f\sostenutoOff",
        "C3 Quarter Sostenuto down, D3 Quarter, E3 Quarter Sostenuto up Sostenuto down,"
            + " F3 Quarter Sostenuto up")]
    // All three have nothing to do with each other
    [TestCase(
        @"c4\unaCorda\sustainOn\sostenutoOn r\treCorde s\sustainOff\unaCorda",
        "C3 Quarter Soft down Sustain down Sostenuto down, - Quarter Soft up,"
            + " s Quarter Sustain up Soft down")]
    [TestCase(
        @"c4\unaCorda d\sustainOff",
        @"1:24: this pedal is not down here: an earlier note or rest needs a \sustainOn,"
            + @" like d4\sustainOn e\sustainOff")]
    [TestCase(
        @"c4\sostenutoOff",
        @"1:13: this pedal is not down here: an earlier note or rest needs a \sostenutoOn,"
            + @" like d4\sostenutoOn e\sostenutoOff")]
    [TestCase(
        @"c4\unaCorda\treCorde",
        @"1:22: this pedal is not down here: an earlier note or rest needs a \unaCorda,"
            + @" like d4\unaCorda e\treCorde")]
    [TestCase(@"c4\unaCorda\unaCorda", @"1:22: a note has at most one \unaCorda")]
    [TestCase(@"c4\sustainOn\sustainOn", @"1:23: a note has at most one \sustainOn")]
    [TestCase(
        @"\grace c8\sustainOn d4",
        @"1:20: a grace note cannot have a \sustainOn" + GraceNoteMarks)]
    public void Pedals(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Hairpins: \< gets louder and \> softer, until a \!, a dynamic or the next hairpin
    [TestCase(@"c4\< d e\!", "C3 Quarter <, D3 Quarter, E3 Quarter !")]
    [TestCase(
        @"c4\p\< d\f\> e\< f\!", "C3 Quarter p <, D3 Quarter f >, E3 Quarter <, F3 Quarter !")]
    [TestCase(
        @"<c e>4\>~( <c e> r d \! )",
        "<C3 E3> Quarter~( >, <C3 E3> Quarter, - Quarter, D3 Quarter) !")]
    [TestCase(
        @"c4\<\p d\<\! \repeat unfold 2 { e\> f\! }",
        "C3 Quarter p <, D3 Quarter ! <, E3 Quarter >, F3 Quarter !, E3 Quarter >, F3 Quarter !")]
    [TestCase(
        @"c4\< d",
        @"1:13: this \< never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f")]
    [TestCase(
        @"c4\< d\>\!",
        @"1:17: this \> never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f")]
    [TestCase(
        @"c4\!",
        @"1:13: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    [TestCase(
        @"c4\< d\f e\!",
        @"1:21: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    [TestCase(
        @"c4\<\> d\!",
        @"1:15: a note has at most one \<, \>, \cresc, \decresc or \dim,"
            + @" and this one has \< already")]
    [TestCase(@"c4\< d\!\!", @"1:19: a note has at most one \!")]
    [TestCase(@"r4\p\< c r\!\> r\pp", "- Quarter p <, C3 Quarter, - Quarter ! >, - Quarter pp")]
    [TestCase(@"\tuplet 3/2 { r8\< c r\! }", "- Eighth/3 <, C3 Eighth/3, - Eighth/3! !")]
    [TestCase(
        @"r4\!",
        @"1:13: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    public void Hairpins(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"c4\cresc d e\!", "C3 Quarter cresc., D3 Quarter, E3 Quarter !")]
    [TestCase(
        @"c4\p\cresc d\decresc e\dim f\pp",
        "C3 Quarter p cresc., D3 Quarter decresc., E3 Quarter dim., F3 Quarter pp")]
    [TestCase(
        @"r4\cresc s\> c\dim R1\!",
        @"1:30: an R rests for whole bars, like R1 in 4/4: write r for any other rest")]
    [TestCase(
        @"r4\cresc s\> c2\dim R1\!",
        "- Quarter cresc., s Quarter >, C3 Half dim., - Bar4_Quarter !")]
    [TestCase(
        @"c4\cresc d",
        @"1:13: this \cresc never ends: a later note or rest needs a \! or a dynamic,"
            + @" like d4\< e\f")]
    [TestCase(
        @"c4\dim\!",
        @"1:17: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!")]
    [TestCase(
        @"c4\cresc\< d\!",
        @"1:19: a note has at most one \<, \>, \cresc, \decresc or \dim,"
            + @" and this one has \cresc already")]
    [TestCase(
        @"\grace c8\cresc d4\!", "{C3 Eighth cresc.} D3 Quarter !")]
    public void HairpinsWrittenAsWords(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Other names for the same: any end is for any of them
    [TestCase(
        @"c4\cr d\endcr e\decr f\enddecr",
        "C3 Quarter <, D3 Quarter !, E3 Quarter >, F3 Quarter !")]
    [TestCase(
        @"c4\cresc d\endcresc e\dim f\enddim",
        "C3 Quarter cresc., D3 Quarter !, E3 Quarter dim., F3 Quarter !")]
    [TestCase(
        @"c4\decresc d\enddecresc e\< f\enddim",
        "C3 Quarter decresc., D3 Quarter !, E3 Quarter <, F3 Quarter !")]
    [TestCase(
        @"\after 8 \cr c4 \after 8 \endcr d",
        "C3 Quarter later {s Eighth <}, D3 Quarter later {s Eighth !}")]
    [TestCase(
        @"c4\cr d",
        @"1:13: this \cr never ends: a later note or rest needs a \! or a dynamic,"
            + @" like d4\< e\f")]
    [TestCase(
        @"c4\endcresc",
        @"1:13: this \endcresc ends no hairpin: an earlier note or rest needs a \< or \>,"
            + @" like d4\< e\!")]
    public void HairpinsByTheirNames(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // From a \crescTextCresc on, each \< is written as a word, and from a \dimTextDim on each \>
    [TestCase(
        @"\crescTextCresc c4\< d\! e\> f\!",
        "C3 Quarter cresc., D3 Quarter !, E3 Quarter >, F3 Quarter !")]
    [TestCase(
        @"\dimTextDim c4\< d\! e\> f\!",
        "C3 Quarter <, D3 Quarter !, E3 Quarter dim., F3 Quarter !")]
    [TestCase(
        @"\dimTextDecresc c4\> d\! \dimTextDecr e\decr f\!",
        "C3 Quarter decresc., D3 Quarter !, E3 Quarter decr., F3 Quarter !")]
    // One that has started stays as it is
    [TestCase(
        @"c4\< \crescTextCresc d\! e\cr f\!",
        "C3 Quarter <, D3 Quarter !, E3 Quarter cresc., F3 Quarter !")]
    [TestCase(
        @"\crescTextCresc \dimTextDim c4\< d\! \crescHairpin e\< f\> r1\!",
        "C3 Quarter cresc., D3 Quarter !, E3 Quarter <, F3 Quarter dim., - Whole !")]
    [TestCase(
        @"\dimTextDim c4\> d\! \dimHairpin e\> f\!",
        "C3 Quarter dim., D3 Quarter !, E3 Quarter >, F3 Quarter !")]
    // The words of their own stay
    [TestCase(
        @"\dimTextDim c4\decresc d\! \dimHairpin e\dim f\!",
        "C3 Quarter decresc., D3 Quarter !, E3 Quarter dim., F3 Quarter !")]
    [TestCase(@"\crescTextCresc \dynamicUp c4\< d\!", "C3 Quarter cresc. (above), D3 Quarter !")]
    [TestCase(@"\crescTextCresc r4\< d\!", "- Quarter cresc., D3 Quarter !")]
    [TestCase(@"\crescTextCresc \grace c8\< d4\!", "{C3 Eighth cresc.} D3 Quarter !")]
    [TestCase(
        @"\dimTextDecr \afterGrace c4 { d16\> } e4\!",
        "C3 Quarter ends with {D3 Sixteenth decr.}, E3 Quarter !")]
    [TestCase(
        @"\dimTextDecr \after 8 \> c4 d\!",
        "C3 Quarter later {s Eighth decr.}, D3 Quarter !")]
    // It is only for its own voice, which may go on after the others
    [TestCase(
        @"<< { \crescTextCresc c'4\< d'\! } \\ { e4\< f\! } >> c4\< d\!",
        "C4 Quarter cresc. with {E3 Quarter <, F3 Quarter !}, D4 Quarter !, C3 Quarter <,"
            + " D3 Quarter !")]
    [TestCase(
        @"\crescTextCresc << { c'4\< d'\! } \\ { e4 f } >> c4\< d\!",
        "C4 Quarter < with {E3 Quarter, F3 Quarter}, D4 Quarter !, C3 Quarter cresc.,"
            + " D3 Quarter !")]
    [TestCase(
        @"\crescTextCresc << { \voiceOne c'4\< d'\! } \new Voice { \voiceTwo e4\< f\! } >>"
            + @" \oneVoice c4\< d\!",
        "C4 Quarter cresc. with {E3 Quarter <, F3 Quarter !}, D4 Quarter !, C3 Quarter cresc.,"
            + " D3 Quarter !")]
    [TestCase(
        @"\repeat unfold 2 { c4\< d\! \crescTextCresc }",
        "C3 Quarter <, D3 Quarter !, C3 Quarter cresc., D3 Quarter !")]
    public void HairpinStyles(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Stems, slurs and ties by hand, until a neutral one; two voices have their own, and what was
    // before them holds again after them
    private static readonly TestCaseData[] StemsSlursAndTiesByHandCases =
    {
        new TestCaseData(
            @"\stemUp c4 d8 r \stemNeutral e2",
            "C3 Quarter stem (above), D3 Eighth stem (above), - Eighth stem (above), E3 Half"),
        new TestCaseData(
            @"\slurUp c4( \slurDown d) e( f) \slurNeutral c( d) e2",
            "C3 Quarter( (above), D3 Quarter), E3 Quarter( (below), F3 Quarter), C3 Quarter(,"
                + " D3 Quarter), E3 Half"),
        new TestCaseData(
            @"\slurUp c4_( d) \tieUp e~ \tieNeutral e",
            "C3 Quarter( (below), D3 Quarter), E3 Quarter~ tie (above), E3 Quarter"),
        new TestCaseData(
            @"\stemDown <c e>4 s r q",
            "<C3 E3> Quarter stem (below), s Quarter, - Quarter, <C3 E3> Quarter stem (below)"),
        new TestCaseData(
            @"\repeat unfold 2 { c4 \stemUp d }",
            "C3 Quarter, D3 Quarter stem (above), C3 Quarter stem (above),"
                + " D3 Quarter stem (above)"),
        new TestCaseData(
            @"\stemUp << { \slurDown c'4( d') } \\ { \stemUp e4 \stemDown f } >> c'2",
            "C4 Quarter( (below) with {E3 Quarter stem (above), F3 Quarter stem (below)},"
                + " D4 Quarter), C4 Half stem (above)"),
        new TestCaseData(
            @"\dotsUp c4. d8 \dotsDown r4. d4. \dotsNeutral d8 d4.",
            "C3 Quarter. dots (above), D3 Eighth, - Quarter., D3 Quarter. dots (below),"
                + " D3 Eighth, D3 Quarter."),
        new TestCaseData(
            @"\shiftOn c4 r \shiftOnn d \shiftOnnn e \shiftOff f",
            "C3 Quarter shift 1, - Quarter, D3 Quarter shift 2, E3 Quarter shift 3,"
                + " F3 Quarter shift 0"),
        // A \voiceOne in a voice of its own has everything on one side
        new TestCaseData(
            @"c4 \voiceOne d r \voiceTwo e \voiceThree f \voiceFour g \oneVoice a",
            "C3 Quarter, D3 Quarter voice (above), - Quarter voice (above),"
                + " E3 Quarter voice (below), F3 Quarter voice (above), G3 Quarter voice (below), A3 Quarter"),
        // It ends the directions before it, and those after it win
        new TestCaseData(
            @"\stemDown \shiftOn c4 \voiceOne d \stemDown e \oneVoice f",
            "C3 Quarter stem (below) shift 1, D3 Quarter voice (above),"
                + " E3 Quarter stem (below) voice (above), F3 Quarter"),
        new TestCaseData(
            @"\voiceOne c4 \stemNeutral d \stemUp e \stemNeutral \oneVoice f",
            "C3 Quarter voice (above), D3 Quarter voice (above) free stem,"
                + " E3 Quarter stem (above) voice (above), F3 Quarter"),
        new TestCaseData(
            @"\voiceOne c4 \slurNeutral d",
            @"1:24: a \slurNeutral after this \voiceOne is not supported yet: write a \oneVoice"
                + " before it"),
        // At the end there is nothing left for it to change
        new TestCaseData(@"c1 \stemUp", "C3 Whole"),
        new TestCaseData(@"<< { c'2 \stemDown } \\ { e } >> c'", "C4 Half with {E3 Half}, C4 Half"),
        // One for tuplets is at each note in them, of which the first one counts
        new TestCaseData(
            @"\tupletUp c4 \tuplet 3/2 { c8 r \tupletDown e }"
                + @" \tupletNeutral \tuplet 3/2 { c8 d e }",
            "C3 Quarter, C3 Eighth/3 (above), - Eighth/3 (above), E3 Eighth/3! (below),"
                + " C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!"),
        new TestCaseData(
            @"\tupletUp << { c'4 } \\ { \tupletDown \tuplet 3/2 { c8 d e } } >>"
                + @" \tuplet 3/2 { c8 d e }",
            "C4 Quarter with {C3 Eighth/3 (below), D3 Eighth/3 (below), E3 Eighth/3! (below)},"
                + " C3 Eighth/3 (above), D3 Eighth/3 (above), E3 Eighth/3! (above)"),
        // Right before grace notes it is for them too, but only sometimes
        new TestCaseData(@"\stemUp \grace d8 c1", "{D3 Eighth} C3 Whole stem (above)"),
        new TestCaseData(@"\slurDown \acciaccatura d8 c1", "{/( D3 Eighth slur (below)} C3 Whole"),
        new TestCaseData(@"\slurUp \grace d8 c1", "{D3 Eighth} C3 Whole"),
        new TestCaseData(
            @"c4 \stemDown \grace d8 c2.", "1:14: " + NotBeforeGrace(@"\stemDown", "stems")),
        new TestCaseData(
            @"\stemUp c4 \stemNeutral \grace d8 c2.",
            "1:22: " + NotBeforeGrace(@"\stemNeutral", "stems")),
        new TestCaseData(
            @"c4 \slurUp \acciaccatura d8 c2.", "C3 Quarter, {/( D3 Eighth slur (above)} C3 Half."),
        new TestCaseData(
            @"\slurUp c4 \acciaccatura d8 c2.", "C3 Quarter, {/( D3 Eighth} C3 Half."),
        new TestCaseData(
            @"<< { c'2 } \\ { \stemDown \grace d8 c2 } >> r2",
            "1:27: " + NotBeforeGrace(@"\stemDown", "stems")),
        new TestCaseData(
            @"\grace { \stemDown d8 } c1",
            @"1:11: \grace can only have plain notes and chords in its { }"),
        new TestCaseData(
            @"<< { \stemNeutral c'2 } \\ { c2 } >> r2",
            "C4 Half free stem with {C3 Half}, - Half"),
        new TestCaseData(
            @"<< { c'4 d' } \\ { \stemUp c \stemNeutral d } >> r2",
            "C4 Quarter with {C3 Quarter stem (above), D3 Quarter free stem}, D4 Quarter,"
                + " - Half"),
        new TestCaseData(
            @"<< { c'2 } \\ { c2 \tieNeutral } >> r2",
            "C4 Half with {C3 Half}, - Half"),
        new TestCaseData(
            @"<< { c'2 } \\ { \tieNeutral c2 } >> r2",
            "C4 Half with {C3 Half free ties}, - Half"),
        new TestCaseData(@"\voiceTwo \tieNeutral c1", "C3 Whole voice (below) free ties"),
        new TestCaseData(
            @"<< { \tupletNeutral c'2 } \\ { c2 } >> r2",
            @"1:16: a \tupletNeutral in one of several voices is not supported yet: write"
                + @" \tupletUp or \tupletDown"),
        new TestCaseData(@"\stemup c1", @"1:11: '\stemup'" + NotInMusic),
    };

    [TestCaseSource(nameof(StemsSlursAndTiesByHandCases))]
    public void StemsSlursAndTiesByHand(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
