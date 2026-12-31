using NUnit.Framework;

/// <summary>
/// Signs that are left out or hidden, slashes, arpeggios, dynamics, articulations and fermatas
/// </summary>
public partial class LunaSignTest
{
    // From there on, up to a \normalsize, or after a \once only at the next note or rest
    [TestCase(
        @"c4 \teeny d \tiny e8 r \small <c e>4 \normalsize f \large g \huge a",
        "C3 Quarter, D3 Quarter size -3, E3 Eighth size -2, - Eighth size -2, <C3 E3>"
            + " Quarter size -1, F3 Quarter, G3 Quarter size 1, A3 Quarter size 2")]
    [TestCase(
        @"\once \tiny c4 d \small e \once \huge f g",
        "C3 Quarter size -2, D3 Quarter, E3 Quarter size -1, F3 Quarter size 2, G3"
            + " Quarter size -1")]
    [TestCase(@"\once \tiny \small c4 d", "C3 Quarter size -1, D3 Quarter")]
    [TestCase(@"\tiny \once \teeny \normalsize c4 d", "C3 Quarter, D3 Quarter size -2")]
    // Also where the repeat of another voice cuts the music
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { \once \tiny \small e1 f } >>",
        "|: C4 Whole :| 2 with {E3 Whole size -1}, D4 Whole with {F3 Whole}")]
    [TestCase(
        @"<< { \repeat volta 2 { c'1 } d' } \\ { \tiny e1 f } >>",
        "|: C4 Whole :| 2 with {E3 Whole size -2}, D4 Whole with {F3 Whole size -2}")]
    [TestCase(@"\once \tiny r4 c", "- Quarter size -2, C3 Quarter")]
    [TestCase(@"\once \tiny s4 c", "s Quarter size -2, C3 Quarter")]
    [TestCase(@"\tiny s1\p R1", "s Whole size -2 p, - Bar4_Quarter size -2")]
    [TestCase(
        @"\repeat unfold 2 { c4 \tiny d }",
        "C3 Quarter, D3 Quarter size -2, C3 Quarter size -2, D3 Quarter size -2")]
    [TestCase(
        @"\tiny << { c'4 } \\ { e4 } >> g",
        "C4 Quarter with {E3 Quarter}, G3 Quarter size -2")]
    [TestCase(@"\once \tiny << { c'4 } \\ { e4 } >> g", "C4 Quarter with {E3 Quarter}, G3 Quarter")]
    [TestCase(
        @"\tiny << { \voiceOne c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice g",
        "C4 Quarter size -2 with {E3 Quarter}, G3 Quarter size -2")]
    [TestCase(
        @"<< { \voiceOne \tiny c'4 } \new Voice { \voiceTwo e4 } >> \oneVoice g",
        "C4 Quarter size -2 with {E3 Quarter}, G3 Quarter size -2")]
    [TestCase(
        @"\once \tiny << { \voiceOne c'4 d' } \new Voice { \voiceTwo e4 f } >> \oneVoice g",
        "C4 Quarter size -2 with {E3 Quarter, F3 Quarter}, D4 Quarter, G3 Quarter")]
    [TestCase(
        @"\tiny \grace d8 c4",
        @"1:11: grace notes after this \tiny are not supported yet: write \normalsize"
            + " before them")]
    [TestCase(
        @"\once \tiny \grace d8 c4",
        @"1:11: write this \once \tiny after the grace notes: before them it is only for"
            + " the first of these, which is not supported yet")]
    [TestCase(
        @"\small \afterGrace c4 { d8 }",
        @"1:11: grace notes after this \small are not supported yet: write \normalsize"
            + " before them")]
    [TestCase(
        @"\once c4",
        @"1:11: a \once is only for a size, a color, an \omit or a \hide, as in"
            + @" \once \tiny c4 or \once"
            + @" \omit Stem c4")]
    [TestCase(
        @"\once \stemUp c4",
        @"1:11: a \once is only for a size, a color, an \omit or a \hide, as in"
            + @" \once \tiny c4 or \once"
            + @" \omit Stem c4")]
    public void SizesOfNotes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    [TestCase(
        @"\omit Stem c4 r <c e> \undo \omit Stem d",
        "C3 Quarter without Stem, - Quarter, <C3 E3> Quarter without Stem, D3 Quarter")]
    [TestCase(@"\once \omit Stem c4 d", "C3 Quarter without Stem, D3 Quarter")]
    [TestCase(
        @"\omit Stem \once \omit Flag c8 d",
        "C3 Eighth without Flag without Stem, D3 Eighth without Stem")]
    [TestCase(@"\once \omit Stem \undo \omit Stem c4 d", "C3 Quarter without Stem, D3 Quarter")]
    [TestCase(
        @"\omit Dots c4. r \undo \omit Dots d",
        "C3 Quarter. without Dots, - Quarter. without Dots, D3 Quarter.")]
    [TestCase(@"\omit Accidental cis4 r", "C#3 Quarter without Accidental, - Quarter")]
    [TestCase(
        @"\omit TupletNumber \once \omit TupletBracket \tuplet 3/2 { c8 d e } f4",
        "C3 Eighth/3 without TupletBracket without TupletNumber, D3 Eighth/3 without"
            + " TupletNumber, E3 Eighth/3! without TupletNumber, F3 Quarter")]
    [TestCase(
        @"\omit Stem << { c'4 } \\ { e4 } >> g",
        "C4 Quarter with {E3 Quarter}, G3 Quarter without Stem")]
    [TestCase(@"\omit TupletNumber \grace d8 c4", "{D3 Eighth} C3 Quarter")]
    [TestCase(
        @"\omit Stem \grace d8 c4",
        @"1:11: grace notes after this \omit Stem are not supported yet: write \undo"
            + @" \omit Stem before them")]
    [TestCase(
        @"\once \omit Stem \grace d8 c4",
        @"1:11: write this \once \omit Stem after the grace notes: before them it is only"
            + " for the first of these, which is not supported yet")]
    [TestCase(
        @"\omit Arpeggio c4",
        @"1:11: an \omit Arpeggio is not supported: " + SignNames)]
    [TestCase(
        @"\omit c4",
        @"1:11: an \omit c is not supported: " + SignNames)]
    [TestCase(
        @"\omit <c e>4",
        @"1:11: an \omit needs the name of a sign: " + SignNames)]
    [TestCase(
        @"\omit Stem.Flag c4",
        @"1:11: an \omit Stem.Flag is not supported: " + SignNames)]
    [TestCase(
        @"\undo c4",
        @"1:11: an \undo is only for an \omit or a \hide, as in \undo \omit Stem")]
    [TestCase(
        @"\undo \tiny c4",
        @"1:11: an \undo is only for an \omit or a \hide, as in \undo \omit Stem")]
    public void SignsThatAreLeftOut(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // A \hide with a name leaves the room of the sign
    [TestCase(
        @"\hide Stem c4 r d \undo \hide Stem e",
        "C3 Quarter hidden Stem, - Quarter, D3 Quarter hidden Stem, E3 Quarter")]
    [TestCase(
        @"\once \hide Flag c8 \hide Dots d4. \once \hide Accidental cis4.",
        "C3 Eighth hidden Flag, D3 Quarter. hidden Dots, C#3 Quarter. hidden Accidental"
            + " hidden Dots")]
    [TestCase(
        @"\omit Stem \once \hide Flag c8 d",
        "C3 Eighth without Stem hidden Flag, D3 Eighth without Stem")]
    [TestCase(@"\hide Arpeggio c4", @"1:11: a \hide Arpeggio is not supported: " + SignNames)]
    [TestCase(
        @"\hide Stem \grace d8 c4",
        @"1:11: grace notes after this \hide Stem are not supported yet: write \undo"
            + @" \hide Stem before them")]
    public void SignsThatAreHidden(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Only those that a note or rest could have
    [TestCase(
        @"\omit NoteHead \omit Rest c4 r s d",
        "C3 Quarter without NoteHead, - Quarter without Rest, s Quarter,"
            + " D3 Quarter without NoteHead")]
    [TestCase(
        @"\omit Beam c8 d4 r8",
        "C3 Eighth without Beam, D3 Quarter, - Eighth without Beam")]
    [TestCase(
        @"\hide Slur \omit PhrasingSlur c4\(( d) e\)",
        "C3 Quarter(\\( without PhrasingSlur hidden Slur, D3 Quarter), E3 Quarter\\)")]
    [TestCase(
        @"\omit Script \hide Fingering c4-.-1 d-2 e",
        "C3 Quarter without Script hidden Fingering finger 1 Staccato,"
            + " D3 Quarter hidden Fingering finger 2, E3 Quarter")]
    [TestCase(
        @"\omit DynamicText \omit Hairpin c4\p\< d e\!",
        "C3 Quarter without DynamicText without Hairpin p <, D3 Quarter, E3 Quarter !")]
    // It is for the breath mark between two notes, also when it comes after that
    [TestCase(
        @"c4 \breathe \once \omit BreathingSign d \breathe e",
        "C3 Quarter without BreathingSign breath, D3 Quarter breath, E3 Quarter")]
    [TestCase(
        @"\hide BreathingSign c4 \breathe",
        "C3 Quarter hidden BreathingSign breath")]
    // Small notes that have no such sign are fine
    [TestCase(@"\omit Slur \omit Beam \grace d8 c4", "{D3 Eighth} C3 Quarter")]
    [TestCase(
        @"\omit Slur \acciaccatura d8 c4",
        @"1:11: grace notes after this \omit Slur are not supported yet: write \undo"
            + @" \omit Slur before them")]
    public void MoreSignsThatAreLeftOut(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    // Those of a whole staff, and the numbers of the bars
    [TestCase(
        @"\omit Staff.Clef c4 \once \hide Staff.BarLine d \undo \omit Staff.Clef e",
        "Omitted Clef FromHere C3 Quarter, Hidden BarLine Here D3 Quarter,"
            + " Omitted Clef UntilHere E3 Quarter")]
    [TestCase(
        @"\hide Staff.KeySignature \omit Staff.KeyCancellation \omit Staff.TimeSignature"
            + @" \omit Score.BarNumber c4",
        "Hidden KeySignature FromHere Omitted KeyCancellation FromHere"
            + " Omitted TimeSignature FromHere Omitted BarNumber FromHere C3 Quarter")]
    [TestCase(
        @"<< { c'4 \omit Staff.BarLine } \\ { e4 } >> d",
        "C4 Quarter with {E3 Quarter}, Omitted BarLine FromHere D3 Quarter")]
    [TestCase(
        @"c4 \stopStaff d \startStaff e",
        "C3 Quarter, Omitted Lines FromHere D3 Quarter, Omitted Lines UntilHere E3 Quarter")]
    [TestCase(
        @"c4 \stopStaff",
        @"1:14: nothing is played after this \stopStaff: a note or rest must follow")]
    [TestCase(
        @"\grace d8 \startStaff c4",
        @"1:11: a note or chord must be right after this \grace: write a \clef, for example, before"
            + " it, and all its notes in one { }")]
    [TestCase(@"\omit Clef c4", @"1:11: Clef is not for one voice: write \omit Staff.Clef")]
    [TestCase(
        @"\hide BarNumber c4",
        @"1:11: BarNumber is not for one voice: write \hide Score.BarNumber")]
    [TestCase(
        @"\omit Staff.Stem c4",
        @"1:11: Staff.Stem is only supported for one voice: write \omit Stem")]
    [TestCase(
        @"c4 \omit Staff.Clef",
        @"1:14: nothing is played after this \omit Staff.Clef: a note or rest must follow")]
    public void SignsOfAStaffThatAreLeftOut(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string SignNames =
        @"write \omit or \hide with NoteHead, Rest, Stem, Flag, Beam, Dots, Accidental,"
        + " TupletNumber, TupletBracket, Slur, PhrasingSlur, Tie, Script, Fingering, TextScript,"
        + " DynamicText, Hairpin, BreathingSign, Staff.Clef, Staff.KeySignature,"
        + " Staff.KeyCancellation, Staff.TimeSignature, Staff.BarLine or Score.BarNumber, or"
        + @" \hide c4 for a note without its head";

    [TestCase(@"\grace \hide d8 c4", 1)]
    [TestCase(@"\afterGrace \hide c4 { \hide d8 e } f", 2)]
    [TestCase(@"\repeat tremolo 4 { \hide c16 \hide e }", 2)]
    public void OtherNotesWithHiddenHeads(string music, int expected)
    {
        string rust = Answer("music m { " + music + " }");
        Assert.That(rust.Split(".with_hidden_head(0)").Length - 1, Is.EqualTo(expected));
    }

    private const string NotBothHeads =
        @"a note is an x or a diamond, not both: leave out this \harmonic, or its \xNote";

    [TestCase(@"\xNote { c4 \grace d8 e4 }", 3)]
    [TestCase(@"\grace \xNote d8 c4", 1)]
    [TestCase(@"\afterGrace \xNote c4 { d8 } e4", 1)]
    [TestCase(@"\xNote { \afterGrace c4 { d8 } } e4", 2)]
    public void SmallNotesWithCrosses(string music, int expected)
    {
        string rust = Answer("music m { " + music + " }");
        Assert.That(rust.Split(".with_heads(HeadShape::Cross)").Length - 1, Is.EqualTo(expected));
    }

    [Test]
    public void GraceNotesHaveTheHeadsOfTheNotesAroundThem()
    {
        string rust = Answer(
            @"music m { \xNotesOn \grace d8 c4 \xNotesOff \grace d8 c4 }");
        // The first grace note and the note after it
        Assert.That(rust.Split(".with_heads(HeadShape::Cross)").Length - 1, Is.EqualTo(2));
    }

    [TestCase(
        @"\improvisationOn cis4 <d f>8 r \improvisationOff e4",
        "C#3 Quarter Slash, <D3 F3> Eighth Slash, - Eighth, E3 Quarter")]
    [TestCase(
        @"\improvisationOn c4 \xNotesOn d",
        @"1:31: the \improvisationOn" + StillHolds + @"\improvisationOff first")]
    public void Slashes(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    private const string StillHolds = " before this still holds here: write ";

    private const string OneNoteOfTheChord =
        @"in a chord a \harmonic is for one note, so write it after that one, as in <c f\harmonic>4";

    // Each kind is for all arpeggios from there on, until the next one
    [TestCase(
        @"\arpeggioArrowUp c4\arpeggio d \arpeggioArrowDown e\arpeggio f\arpeggio",
        "C3 Quarter arpeggio ArrowUp, D3 Quarter, E3 Quarter arpeggio ArrowDown,"
            + " F3 Quarter arpeggio ArrowDown")]
    [TestCase(
        @"\arpeggioBracket c4\arpeggio \arpeggioParenthesis d\arpeggio \arpeggioNormal e\arpeggio f",
        "C3 Quarter arpeggio Bracket, D3 Quarter arpeggio Parenthesis, E3 Quarter arpeggio,"
            + " F3 Quarter")]
    [TestCase(
        @"\repeat unfold 2 { c4\arpeggio \arpeggioArrowDown d\arpeggio }",
        "C3 Quarter arpeggio, D3 Quarter arpeggio ArrowDown, C3 Quarter arpeggio ArrowDown,"
            + " D3 Quarter arpeggio ArrowDown")]
    // Other voices start with a wavy line, and after them it is as it was
    [TestCase(
        @"\arpeggioArrowDown << { c'4\arpeggio } \\ { \arpeggioBracket e4\arpeggio } >> d\arpeggio",
        "C4 Quarter arpeggio with {E3 Quarter arpeggio Bracket}, D3 Quarter arpeggio ArrowDown")]
    // The voice itself goes on in the first of these
    [TestCase(
        @"\arpeggioArrowDown << { \voiceOne c'4\arpeggio \arpeggioBracket } \new Voice {"
            + @" \voiceTwo e4\arpeggio } >> \oneVoice d\arpeggio",
        "C4 Quarter arpeggio ArrowDown with {E3 Quarter arpeggio}, D3 Quarter arpeggio Bracket")]
    public void KindsOfArpeggios(string music, string expected)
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
    [TestCase(@"c4\pd", @"1:13: '\pd'" + NotInMusic)]
    [TestCase(
        @"c4\ppppp c\pppp c\ffff c\fffff c\sf c\sfz c\fz c\rfz c\fp c\sfp",
        "C3 Quarter ppppp, C3 Quarter pppp, C3 Quarter ffff, C3 Quarter fffff, C3 Quarter sf,"
            + " C3 Quarter sfz, C3 Quarter fz, C3 Quarter rfz, C3 Quarter fp, C3 Quarter sfp")]
    [TestCase(
        @"c4\sp c\spp c\sff c\n", "C3 Quarter sp, C3 Quarter spp, C3 Quarter sff, C3 Quarter n")]
    [TestCase(@"r4\n", "- Quarter n")]
    [TestCase(@"\after 8 \sp c4^\n", "C3 Quarter n (above) later {s Eighth sp}")]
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
    [TestCase(
        @"c4\veryshortfermata d^\henzeshortfermata r\henzelongfermata",
        "C3 Quarter veryshort fermata, D3 Quarter henzeshort fermata (above),"
            + " - Quarter henzelong fermata")]
    [TestCase(@"c4\tinyfermata", @"1:13: '\tinyfermata'" + NotInMusic)]
    public void Fermatas(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }
}
