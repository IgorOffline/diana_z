using NUnit.Framework;

/// <summary>What goes from one note to another: ties, slurs, beams, hairpins and pedals</summary>
[TestFixture]
public class LunaLineTest : LunaTranslatorTest
{
    // A tie to nothing, and one from nothing
    [TestCase(
        @"c4\laissezVibrer <c e>\p\repeatTie\laissezVibrer 8 r",
        "C3 Quarter rings, <C3 E3> Quarter rings tied from nothing p, <C3 E3> Eighth, - Eighth")]
    [TestCase(
        @"\repeat volta 2 { c1~ } \alternative { { c } { c\repeatTie } }",
        "|: C3 Whole~, [1/2 C3 Whole ], [2/2 C3 Whole tied from nothing ]")]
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

    // Slides go to the next note or chord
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
    [TestCase(
        "c4(( d)",
        @"1:14: a note has at most one (; overlapping ones need labels, like \=1( and \=2(")]
    [TestCase("c4~~ c", "1:14: a note has at most one ~")]
    [TestCase("c4( r)", "1:16: a rest cannot have a ), only a note can")]
    public void Slurs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The pedals: down from \sustainOn to \sustainOff, or to the end
    [TestCase(
        @"c4\sustainOn d <e g>\sustainOff\sustainOn f\sustainOff",
        "C3 Quarter Sustain down, D3 Quarter, <E3 G3> Quarter Sustain up Sustain down,"
            + " F3 Quarter Sustain up")]
    // In any order, and also on rests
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
    // With the other marks in any order, over chords and rests, and with spaces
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
    // From a rest, to a rest, and in a triplet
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
            @"\voiceOne c4 \stemNeutral d",
            @"1:24: a \stemNeutral after this \voiceOne is not supported yet: write a \oneVoice"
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
        new TestCaseData(@"\slurDown \acciaccatura d8 c1", "{/( D3 Eighth} C3 Whole"),
        new TestCaseData(@"\slurUp \grace d8 c1", "{D3 Eighth} C3 Whole"),
        new TestCaseData(
            @"c4 \stemDown \grace d8 c2.", "1:14: " + NotBeforeGrace(@"\stemDown", "stems")),
        new TestCaseData(
            @"\stemUp c4 \stemNeutral \grace d8 c2.",
            "1:22: " + NotBeforeGrace(@"\stemNeutral", "stems")),
        new TestCaseData(
            @"c4 \slurUp \acciaccatura d8 c2.", "1:14: " + NotBeforeGrace(@"\slurUp", "slur")),
        new TestCaseData(
            @"<< { c'2 } \\ { \stemDown \grace d8 c2 } >> r2",
            "1:27: " + NotBeforeGrace(@"\stemDown", "stems")),
        new TestCaseData(
            @"\grace { \stemDown d8 } c1",
            @"1:11: \grace can only have plain notes and chords in its { }"),
        new TestCaseData(
            @"<< { \stemNeutral c'2 } \\ { c2 } >> r2",
            @"1:16: a \stemNeutral in one of several voices is not supported yet: write \stemUp"
                + @" or \stemDown"),
        new TestCaseData(
            @"<< { c'2 } \\ { c2 \tieNeutral } >> r2",
            @"1:30: a \tieNeutral in one of several voices is not supported yet: write \tieUp or"
                + @" \tieDown"),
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

    // With labels they can overlap: each one ends at the next ) with the same label, and one
    // without a label is another one again
    [TestCase(
        @"c4\=1( d\=2( e\=1) f\=2)",
        @"C3 Quarter \=1(, D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(@"c4( d\=2( e) f\=2)", @"C3 Quarter(, D3 Quarter \=2(, E3 Quarter), F3 Quarter \=2)")]
    [TestCase(
        @"c4\=1(\=2( d e\=1) f\=2)",
        @"C3 Quarter \=1( \=2(, D3 Quarter, E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"c4\=1( d\=1)\=1( e f\=1)",
        @"C3 Quarter \=1(, D3 Quarter \=1) \=1(, E3 Quarter, F3 Quarter \=1)")]
    [TestCase(@"c4\= 01 ( d\=1 )", @"C3 Quarter \=1(, D3 Quarter \=1)")]
    [TestCase(
        @"c4\=1\( d\=1( e\=1\) f\=1)",
        @"C3 Quarter \=1\(, D3 Quarter \=1(, E3 Quarter \=1\), F3 Quarter \=1)")]
    [TestCase(
        @"c4\=1^( d_\=2( e\=1) f\=2)",
        @"C3 Quarter \=1( (above), D3 Quarter \=2( (below), E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"\slurUp c4\=1( \slurDashed d\=2_( e\=1) f\=2)",
        @"C3 Quarter \=1( (above), D3 Quarter \=2( (below) Dashed,"
            + @" E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"<c\=1( e\=2(>4 <d\=1) f\=2)> r2",
        @"<C3 E3> Quarter \=1( 0 \=2( 1, <D3 F3> Quarter \=1) 0 \=2) 1, - Half")]
    [TestCase(@"\grace c8\=1( d4\=1) r2.", @"{( C3 Eighth} D3 Quarter \=1), - Half.")]
    [TestCase(
        @"\grace c8\=1( d4\=2( e\=1) f\=2) r",
        @"{C3 Eighth \=1(} D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2), - Quarter")]
    [TestCase(
        @"\grace c8\=1(\=2( d4\=1) e\=2) r2",
        @"{C3 Eighth \=1( \=2(} D3 Quarter \=1), E3 Quarter \=2), - Half")]
    [TestCase(
        @"\repeat unfold 2 { c4\=1( d\=2( e\=1) f\=2) }",
        @"C3 Quarter \=1(, D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2)"
            + @", C3 Quarter \=1(, D3 Quarter \=2(, E3 Quarter \=1), F3 Quarter \=2)")]
    [TestCase(
        @"c4\=1( d\=1( e\=1) f",
        @"1:22: this \=1( starts a slur inside the one from line 1:"
            + @" that one must end with a \=1) first")]
    [TestCase(
        @"c4\=1\( d\=1\( e\=1\) f",
        @"1:23: this \=1\( is inside the one from line 1: that one must end with a \=1\) first")]
    [TestCase(@"c4\=1(\=1( d\=1)", @"1:20: a note has at most one \=1(")]
    [TestCase(
        @"<c\=1( e\=1(>4 d\=1)",
        @"1:22: a chord has at most one \=1(, whether it is inside its < > or after them")]
    [TestCase(
        @"c4\=1( d",
        @"1:16: this slur never ends: a later note needs a \=1), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1( d\=2)",
        @"1:16: this slur never ends: a later note needs a \=1), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1\( d\=1)",
        @"1:23: this \=1) ends no slur: an earlier note needs a \=1(, like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1( << { d'4\=1) } \\ { c4 } >>",
        "1:29: a ) cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"\acciaccatura c8\=1( d4\=1)",
        @"1:30: \acciaccatura has a slur already: leave out this \=1(")]
    [TestCase(@"r4\=1( d\=1)", @"1:13: a rest cannot have a \=1(, only a note can")]
    // Only slurs have them, and they are numbers
    [TestCase(
        @"c4\=1~ c",
        @"1:13: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"<c\=1 e>4",
        @"1:13: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"\grace c8\=1 d4",
        @"1:20: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1\=2( d\=2)",
        @"1:13: a \=1 is only for slurs, right in front of them: ( ) \( or \), like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=""a""( d\=""a"")",
        @"1:13: the label of a slur is a number from 0 to 999, like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=( d\=)",
        @"1:13: the label of a slur is a number from 0 to 999, like d4\=1( e\=1)")]
    [TestCase(
        @"c4\=1000( d\=1000)",
        @"1:13: the label of a slur is a number from 0 to 999, like d4\=1( e\=1)")]
    public void SlursWithLabelsCanOverlap(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // How they are drawn, until a solid one: what counts is where a slur or tie starts
    [TestCase(
        @"\slurDashed c4( d) \slurSolid c( d)",
        "C3 Quarter( Dashed, D3 Quarter), C3 Quarter(, D3 Quarter)")]
    [TestCase(
        @"\slurDotted c4( \slurHalfDashed d)( \slurHalfSolid e)( f)",
        "C3 Quarter( Dotted, D3 Quarter)( HalfDashed, E3 Quarter)( HalfSolid, F3 Quarter)")]
    [TestCase(
        @"\slurDashed c4\( d( e) f\)",
        @"C3 Quarter\(, D3 Quarter( Dashed, E3 Quarter), F3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurDotted c4\( d( e) f\)",
        @"C3 Quarter\( Dotted, D3 Quarter(, E3 Quarter), F3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurDashed \phrasingSlurSolid c4\( d e f\)",
        @"C3 Quarter\(, D3 Quarter, E3 Quarter, F3 Quarter\)")]
    [TestCase(
        @"\tieDashed c4~ c \tieSolid c~ c",
        "C3 Quarter~ tie Dashed, C3 Quarter tie Dashed, C3 Quarter~, C3 Quarter")]
    [TestCase(
        @"\tieDotted <c~ e>4 <c e> r2",
        "<C3~ E3> Quarter tie Dotted, <C3 E3> Quarter tie Dotted, - Half")]
    // The side is another thing, and stays as it was
    [TestCase(
        @"\slurUp \slurDashed c4( d) \slurNeutral c( d)",
        "C3 Quarter( (above) Dashed, D3 Quarter), C3 Quarter( Dashed, D3 Quarter)")]
    [TestCase(
        @"\slurDashed <c^( e>4 <d) f> r2",
        "<C3 E3> Quarter( 0 (above) Dashed, <D3 F3> Quarter) 0, - Half")]
    // For the slurs of grace notes too
    [TestCase(@"\slurDashed \grace c8( d4) r2.", "{( C3 Eighth slur Dashed} D3 Quarter), - Half.")]
    [TestCase(
        @"\slurDashed \appoggiatura { c16 d } e4 r2.",
        "{( C3 Sixteenth slur Dashed, D3 Sixteenth} E3 Quarter, - Half.")]
    [TestCase(
        @"\tieDotted \grace { c16~ c d } e4 r2.",
        "{C3 Sixteenth~ tie Dotted, C3 Sixteenth, D3 Sixteenth} E3 Quarter tie Dotted, - Half.")]
    // Several voices start with solid ones, but one that goes on keeps its style
    [TestCase(
        @"\slurDashed << { e'4( f') } \\ { c4( d) } >> e( f)",
        "E4 Quarter( with {C3 Quarter(, D3 Quarter)}, F4 Quarter),"
            + " E3 Quarter( Dashed, F3 Quarter)")]
    [TestCase(
        @"<< { \slurDashed e'4( f') } \\ { c4( d) } >> e( f)",
        "E4 Quarter( Dashed with {C3 Quarter(, D3 Quarter)}, F4 Quarter),"
            + " E3 Quarter(, F3 Quarter)")]
    [TestCase(
        @"\slurDashed << { \voiceOne e'4( f') } \new Voice { \voiceTwo c4( d) } >> \oneVoice e( f)",

        "E4 Quarter( Dashed with {C3 Quarter(, D3 Quarter)}, F4 Quarter),"
            + " E3 Quarter( Dashed, F3 Quarter)")]
    [TestCase(
        @"\repeat volta 2 { \slurDashed \slurUp c4( d) } e( f)",
        "|: C3 Quarter( (above) Dashed, D3 Quarter) :| 2, E3 Quarter( (above) Dashed, F3 Quarter)")]
    [TestCase(
        @"\repeat unfold 2 { c4( d) \slurDashed }",
        "C3 Quarter(, D3 Quarter), C3 Quarter( Dashed, D3 Quarter)")]
    [TestCase(@"\slurdashed c1", @"1:11: '\slurdashed'" + NotInMusic)]
    // One with numbers of its own
    [TestCase(@"\slurDashPattern c1", @"1:11: '\slurDashPattern'" + NotInMusic)]
    public void CurvesCanBeDashedOrDotted(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Longer slurs, which can have others inside; a note ends one before it starts the next,
    // whichever is written first
    [TestCase(@"c4\( d( e) f\)", @"C3 Quarter\(, D3 Quarter(, E3 Quarter), F3 Quarter\)")]
    [TestCase(@"c4(\( d e)\) f", @"C3 Quarter(\(, D3 Quarter, E3 Quarter)\), F3 Quarter")]
    [TestCase(@"c4\( d\(\) e\) f", @"C3 Quarter\(, D3 Quarter\)\(, E3 Quarter\), F3 Quarter")]
    [TestCase(
        @"c4^\( d\) e_\( f\)",
        @"C3 Quarter\( (above), D3 Quarter\), E3 Quarter\( (below), F3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurDown c4\( d(\) \phrasingSlurNeutral e)\( f\)",
        @"C3 Quarter\( (below), D3 Quarter(\), E3 Quarter)\(, F3 Quarter\)")]
    [TestCase(
        @"c4\( << { d'4 } \\ { e } >> f2\)",
        @"C3 Quarter\(, D4 Quarter with {E3 Quarter}, F3 Half\)")]
    [TestCase(
        @"c4\(\( d\)",
        @"1:15: a note has at most one \(; overlapping ones need labels, like \=1\( and \=2\(")]
    [TestCase(
        @"c4\( d\( e\) f\)",
        @"1:17: this \( is inside the one from line 1: that one must end with a \) first"
            + @"; overlapping ones need labels, like \=1\( and \=2\(")]
    [TestCase(@"c4\( d", @"1:13: this \( never ends: a later note needs a \), like d4\( e\)")]
    [TestCase(@"c4 d\)", @"1:15: this \) ends nothing: an earlier note needs a \(, like d4\( e\)")]
    [TestCase(@"r4\( c\)", @"1:13: a rest cannot have a \(, only a note can")]
    [TestCase(@"c4\( r\)", @"1:17: a rest cannot have a \), only a note can")]
    [TestCase(
        @"\grace c8\( d4\) \grace { e16_\( f( } g4) a\)",
        @"{C3 Eighth\(} D3 Quarter\), {E3 Sixteenth\( (below), F3 Sixteenth(} G3 Quarter),"
            + @" A3 Quarter\)")]
    [TestCase(
        @"\phrasingSlurUp \grace c8\( d4\) \afterGrace e4\( { f16\) }",
        @"{C3 Eighth\( (above)} D3 Quarter\), E3 Quarter\( (above) ends with {F3 Sixteenth\)}")]
    [TestCase(
        @"\acciaccatura { c16\( d\) } e4", @"{/( C3 Sixteenth\(, D3 Sixteenth\)} E3 Quarter")]
    [TestCase(
        @"\grace c8\( d4", @"1:20: this \( never ends: a later note needs a \), like d4\( e\)")]
    [TestCase(
        @"c4\( \grace d8\( e4\)",
        @"1:25: this \( is inside the one from line 1: that one must end with a \) first"
            + @"; overlapping ones need labels, like \=1\( and \=2\(")]
    [TestCase(
        @"<< { c'2\( } \\ { c2 } >> d'2\)",
        @"1:19: a \( cannot go into or out of the voices of a << >>")]
    [TestCase(
        @"c4\( << { d4 e\) } \\ { d4 e } >> f4",
        @"1:25: a \) cannot go into or out of the voices of a << >>")]
    public void LongerSlurs(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Trills over several notes; the end may be at a rest
    [TestCase(
        @"c4\startTrillSpan d e\stopTrillSpan f",
        "C3 Quarter wave, D3 Quarter, E3 Quarter wave ends, F3 Quarter")]
    [TestCase(
        @"c4_\startTrillSpan d^\startTrillSpan\stopTrillSpan r2\stopTrillSpan",
        "C3 Quarter wave (below), D3 Quarter wave ends wave (above), - Half wave ends")]
    [TestCase(@"c1\startTrillSpan R1\stopTrillSpan", "C3 Whole wave, - Bar4_Quarter wave ends")]
    [TestCase(
        @"c4\startTrillSpan d",
        @"1:13: this \startTrillSpan never ends: a later note needs a \stopTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    // One note is not enough
    [TestCase(
        @"c4\startTrillSpan\stopTrillSpan d",
        @"1:28: this \stopTrillSpan ends nothing: an earlier note needs a \startTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    [TestCase(
        @"r4\startTrillSpan d\stopTrillSpan",
        @"1:13: a rest cannot have a \startTrillSpan, only a note can")]
    [TestCase(
        @"c4 d^\stopTrillSpan",
        @"1:15: a ^ must be right in front of words or a sign, like c4^""dolce"", c4^., c4^1,"
            + @" c4^\fermata or c4^(")]
    public void TrillsOverSeveralNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // The second note of a trill is only a pitch; inside \relative it is near its own note, or the
    // last one inside the < > of a chord, and what follows is near its own note
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es d\stopTrillSpan",
        "C3 Quarter wave with Eb3, D3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es! d\stopTrillSpan",
        "C3 Quarter wave with Eb3!, D3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill <c e>4\startTrillSpan f? d\stopTrillSpan",
        "<C3 E3> Quarter wave with F3!, D3 Quarter wave ends")]
    [TestCase(
        @"c4 \pitchedTrill 8\startTrillSpan es d\stopTrillSpan",
        "C3 Quarter, C3 Eighth wave with Eb3, D3 Eighth wave ends")]
    [TestCase(
        @"<c e>4 \pitchedTrill q8\startTrillSpan es d\stopTrillSpan",
        "<C3 E3> Quarter, <C3 E3> Eighth wave with Eb3, D3 Eighth wave ends")]
    [TestCase(
        @"\relative c' { \pitchedTrill c4\startTrillSpan g' f\stopTrillSpan }",
        "C4 Quarter wave with G4, F4 Quarter wave ends")]
    [TestCase(
        @"\relative c' { \pitchedTrill <c g'>4\startTrillSpan a' f\stopTrillSpan }",
        "<C4 G4> Quarter wave with A5, F4 Quarter wave ends")]
    [TestCase(
        @"\transpose c d { \pitchedTrill c4\startTrillSpan es d\stopTrillSpan }",
        "D3 Quarter wave with F3, E3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill \parenthesize c4\startTrillSpan es d\stopTrillSpan",
        "C3 Quarter wave with Eb3 in parentheses, D3 Quarter wave ends")]
    [TestCase(
        @"\afterGrace \pitchedTrill c2\startTrillSpan es { b,16 c } d2\stopTrillSpan",
        "C3 Half wave with Eb3 ends with {B2 Sixteenth, C3 Sixteenth}, D3 Half wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es \pitchedTrill d\stopTrillSpan\startTrillSpan e"
            + @" f\stopTrillSpan",
        "C3 Quarter wave with Eb3, D3 Quarter wave ends wave with E3, F3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es d",
        @"1:27: this \startTrillSpan never ends: a later note needs a \stopTrillSpan,"
            + @" like d4\startTrillSpan e\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4 es d",
        @"1:11: a \pitchedTrill needs a note with a \startTrillSpan"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\trill es d",
        @"1:11: a \pitchedTrill needs a note with a \startTrillSpan"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan | es d\stopTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es8 d\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es 8\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es-. d\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es\stopTrillSpan d",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan <d f> d\stopTrillSpan",
        @"1:43: the second note of a \pitchedTrill is only a pitch, without a length or signs"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan r d\stopTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill r4\startTrillSpan es d\stopTrillSpan",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill \parenthesize r4\startTrillSpan es d\stopTrillSpan",
        @"1:41: a rest cannot have a \startTrillSpan, only a note can")]
    [TestCase(
        @"\pitchedTrill { c4\startTrillSpan } es d\stopTrillSpan",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\pitchedTrill \pitchedTrill c4\startTrillSpan es d\stopTrillSpan",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\grace { \pitchedTrill c8\startTrillSpan es } d4\stopTrillSpan",
        @"1:36: a grace note cannot have a \startTrillSpan, only signs like d16-. or d16\p, slurs"
            + " like d16( e) or beams like d16[ e]")]
    [TestCase(
        @"\pitchedTrill es c4\startTrillSpan d\stopTrillSpan",
        "1:25: 'es' needs a length, like es4: it is the first in its staff or music block, so there"
            + " is no length to repeat")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan es!! d\stopTrillSpan",
        "1:46: a note has at most one ! or ?")]
    [TestCase(
        @"\pitchedTrill",
        @"1:25: a \pitchedTrill goes in front of a note or chord"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\tuplet 3/2 { \pitchedTrill c8\startTrillSpan es d e\stopTrillSpan }",
        "C3 Eighth/3 wave with Eb3, D3 Eighth/3, E3 Eighth/3! wave ends")]
    [TestCase(
        @"\pitchedTrill c4\startTrillSpan \pitchedTrill es d\stopTrillSpan",
        @"1:11: a \pitchedTrill needs the second note of its trill after the first one"
            + @", as in \pitchedTrill c4\startTrillSpan es d\stopTrillSpan")]
    [TestCase(
        @"\relative c' { \pitchedTrill c4\startTrillSpan es g\stopTrillSpan }",
        "C4 Quarter wave with Eb4, G3 Quarter wave ends")]
    [TestCase(
        @"\relative c' { <c g'>4 \pitchedTrill q\startTrillSpan a b\stopTrillSpan }",
        "<C4 G4> Quarter, <C4 G4> Quarter wave with A3, B3 Quarter wave ends")]
    [TestCase(
        @"\pitchedTrill c4\rest\startTrillSpan es d\stopTrillSpan",
        @"1:32: a rest cannot have a \startTrillSpan, only a note can")]
    [TestCase(
        @"\relative c' { \pitchedTrill c4\startTrillSpan es \pitchedTrill d\stopTrillSpan"
            + @"\startTrillSpan es' f\stopTrillSpan }",
        @"1:106: inside \relative this second note cannot have a ' or ,, as its trill starts where"
            + " another one ends: write these notes in absolute octaves, after the }")]
    public void TrillsWithASecondNote(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string Rit = @"\tweak bound-details.left.text ""rit."" \startTextSpan";

    // Words with a dashed line, also at rests, and over the end of a line
    private static readonly TestCaseData[] WordsWithADashedLineCases =
    {
        new TestCaseData(
            "c4" + Rit + @" d e\stopTextSpan f",
            "C3 Quarter 'rit.' - - -, D3 Quarter, E3 Quarter dashes end, F3 Quarter"),
        new TestCaseData(
            "c4_" + Rit + " r" + Rit + @"\stopTextSpan s2\stopTextSpan",
            "C3 Quarter 'rit.' - - - (below), - Quarter dashes end 'rit.' - - -,"
                + " s Half dashes end"),
        new TestCaseData(
            @"\textSpannerDown c2" + Rit.Replace(" ", "\n") + @" d\stopTextSpan",
            "C3 Half 'rit.' - - - (below), D3 Half dashes end"),
        new TestCaseData(
            "c1" + Rit + @" R1\stopTextSpan", "C3 Whole 'rit.' - - -, - Bar4_Quarter dashes end"),
        new TestCaseData(
            "R1" + Rit + @" c1\stopTextSpan",
            @"1:51: an R cannot have a \startTextSpan: write it after a note, or after an r or s"),
        new TestCaseData(
            @"c4\startTextSpan d\stopTextSpan",
            @"1:13: a \startTextSpan needs words in front of it, like c4\tweak bound-details.left.text "
            + @"""rit."" \startTextSpan"),
        new TestCaseData(
            @"c4 \tweak bound-details.left.text ""rit."" d",
            @"1:14: these words need a \startTextSpan after them, like c4\tweak bound-details.left.text "
            + @"""rit."" \startTextSpan"),
        new TestCaseData(
            @"c4\tweak bound-details.left.text """" \startTextSpan d\stopTextSpan",
            @"1:44: there are no words between these quotes, as in ""Allegro"""),
        new TestCaseData(
            "c4" + Rit + " d",
            @"1:51: this \startTextSpan never ends: a later note needs a \stopTextSpan,"
                + @" like d4\tweak bound-details.left.text ""rit."" \startTextSpan"
                + @" e\stopTextSpan"),
        new TestCaseData(
            @"c4\stopTextSpan",
            @"1:13: this \stopTextSpan ends nothing: an earlier note needs a \startTextSpan,"
                + @" like d4\tweak bound-details.left.text ""rit."" \startTextSpan"
                + @" e\stopTextSpan"),
        new TestCaseData(@"c4\tweak color ""red"" \startTextSpan", @"1:13: '\tweak'" + NotInMusic),
    };

    [TestCaseSource(nameof(WordsWithADashedLineCases))]
    public void WordsWithADashedLine(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase("c8[ d] e [ r f ]", "C3 Eighth [, D3 Eighth ], E3 Eighth [, - Eighth, F3 Eighth ]")]
    [TestCase(@"c8-.[ d]\p e\noBeam", "C3 Eighth [ Staccato, D3 Eighth ] p, E3 Eighth no beam")]
    [TestCase(
        @"\tuplet 3/2 { c8[ d e } f]", "C3 Eighth/3 [, D3 Eighth/3, E3 Eighth/3!, F3 Eighth ]")]
    [TestCase("c8 d]", "1:15: this ] ends no beam: an earlier note needs a [, like d8[ e]")]
    [TestCase("c8[]", "1:14: this ] ends no beam: an earlier note needs a [, like d8[ e]")]
    [TestCase("c8[ d", "1:13: this beam never ends: a later note needs a ], like d8[ e]")]
    [TestCase(
        "c8[ d[ e]",
        "1:16: this [ starts a beam inside the one from line 1: that one must end with a ] on an"
            + " earlier note")]
    [TestCase(
        "c8[ d][ e]",
        "1:17: this [ starts a beam inside the one from line 1: that one must end with a ] on an"
            + " earlier note")]
    [TestCase(
        "c8[ d4 e8]",
        "1:13: a beam joins only eighths and shorter notes: something under this one is longer")]
    [TestCase(
        "c8[ r4 e8]",
        "1:13: a beam joins only eighths and shorter notes: something under this one is longer")]
    [TestCase("r8[ d]", "1:13: a rest cannot have a [, only a note can")]
    [TestCase(
        "d2. c8 d[ e f]", "1:19: this beam crosses a barline: it must stay within one 4/4 bar")]
    [TestCase(@"c8[ d\noBeam e]", @"1:16: a note under a beam cannot have a \noBeam")]
    [TestCase("c8[[ d]", "1:14: a note has at most one [")]
    public void BeamsSetByHand(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(@"\grace c8~ c4", "{C3 Eighth~} C3 Quarter")]
    [TestCase(@"\grace <c~ e>8 <c g>4", "{<C3~ E3> Eighth} <C3 G3> Quarter")]
    [TestCase(
        @"\grace { <c~ e>16 <c f> } d4", "{<C3~ E3> Sixteenth, <C3 F3> Sixteenth} D3 Quarter")]
    [TestCase(
        @"\grace <c~ e>8 <d g>4",
        "1:20: this ~ ties C3 to <D3 G3>: a tie needs the same pitch on both sides")]
    [TestCase(@"\grace { c16~ c } d4", "{C3 Sixteenth~, C3 Sixteenth} D3 Quarter")]
    [TestCase(
        @"\afterGrace c4 { d16~ } d4", "C3 Quarter ends with {D3 Sixteenth~}, D3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { \grace c8~ c4 }",
        "{C3 Eighth~} C3 Quarter, {C3 Eighth~} C3 Quarter")]
    [TestCase(
        @"\grace c8~ d4",
        "1:20: this ~ ties C3 to D3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"\grace { c16~ d } c4",
        "1:23: this ~ ties C3 to D3: a tie needs the same pitch on both sides")]
    [TestCase(
        @"\afterGrace c4 { d16~ } r4",
        "1:31: this ~ ties to a rest: a note of the same pitch must follow")]
    [TestCase(
        @"\afterGrace c4 { d16~ }",
        "1:31: this ~ ties to nothing: a note of the same pitch must follow")]
    [TestCase(
        @"\afterGrace c4 { d16~ } \grace d8 d4",
        "1:31: a ~ from one group of grace notes to another is not supported")]
    public void TiesOfGraceNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
