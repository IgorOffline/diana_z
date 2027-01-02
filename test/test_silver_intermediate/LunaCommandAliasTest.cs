using NUnit.Framework;

/// <summary>Longer ways to write a command, such as \override Stem.direction = #UP for \stemUp, and
/// each \set that is for a whole piano, or for the words of a \partCombine</summary>
[TestFixture]
public class LunaCommandAliasTest : LunaTranslatorTest
{
    private const string Notes = " c'8 d' e'4 \\tuplet 3/2 { c'8 d' e' } f'4( g'2.) a'4~ a'1 }";

    private const string OnlyOverrides = @"this \override is not supported: there are only those"
        + @" for a color, as in \override NoteHead.color = ""red"", for a sign that is not there,"
        + @" as in \override TupletBracket.stencil = ##f, one that is not seen, as in \override"
        + @" Stem.transparent = ##t, a side, as in \override Stem.direction = #UP, the style of"
        + @" heads, as in \override NoteHead.style = #'cross, the brackets of tuplets, as in"
        + @" \override TupletBracket.bracket-visibility = ##f, a sign at another place, as in"
        + @" \override TextScript.extra-offset = #'(1 . -0.5), the line after words, as in"
        + @" \override TextSpanner.style = #'none, its dashes, as in"
        + @" TextSpanner.dash-fraction = #0.5, its words, as in"
        + @" TextSpanner.bound-details.left.text = ""rit."", its dash-period, font-size,"
        + @" font-shape, staff-padding, bound-details.left.padding and"
        + @" bound-details.right.padding, Hairpin.to-barline, TextScript.padding,"
        + @" DynamicLineSpanner.padding, Hairpin.minimum-length,"
        + @" Stem.length-fraction, Stem.details.beamed-lengths, NoteColumn.force-hshift,"
        + @" Fingering.padding, Fingering.font-size,"
        + @" DynamicText.self-alignment-X, DynamicText.X-offset, Script.script-priority,"
        + " SustainPedal.self-alignment-X, UnaCordaPedal.self-alignment-X,"
        + " Script.avoid-slur,"
        + @" Rest.staff-position, Beam.positions, Beam.gap, Beam.gap-count,"
        + @" TupletNumber.Y-offset, Slur.positions, Slur.height-limit,"
        + @" TrillSpanner.bound-details.right.padding,"
        + @" Score.RehearsalMark.self-alignment-X, Score.RehearsalMark.break-visibility,"
        + @" Score.RehearsalMark.break-align-symbols, Score.SpacingSpanner.spacing-increment, or"
        + @" Score.SpacingSpanner.shortest-duration-space";

    [TestCase(@"\override TupletBracket.stencil = ##f", @"\omit TupletBracket")]
    [TestCase(@"\override TupletBracket #'stencil = ##f", @"\omit TupletBracket")]
    [TestCase(@"\override Voice.Beam.stencil=##f", @"\omit Beam")]
    [TestCase(@"\once \override Stem.stencil = ##f", @"\once \omit Stem")]
    [TestCase(@"\omit Stem c'4 \revert Stem.stencil", @"\omit Stem c'4 \undo \omit Stem")]
    [TestCase(@"\override Staff.TimeSignature.stencil = ##f", @"\omit Staff.TimeSignature")]
    [TestCase(@"\override Score.BarNumber.stencil = ##f", @"\omit Score.BarNumber")]
    [TestCase(@"\override TupletNumber.transparent = ##t", @"\hide TupletNumber")]
    [TestCase(
        @"\hide Stem c'4 \override Stem.transparent = ##f", @"\hide Stem c'4 \undo \hide Stem")]
    [TestCase(@"\override NoteColumn.horizontal-shift = #1", @"\shiftOn")]
    [TestCase(@"\once \override NoteColumn #'horizontal-shift = #2", @"\once \shiftOnn")]
    [TestCase(@"\shiftOn c'4 \override NoteColumn.horizontal-shift = #0", @"\shiftOn c'4 \shiftOff")]
    [TestCase(@"\override Stem.direction = #DOWN", @"\stemDown")]
    [TestCase(@"\override Stem.direction = #-1", @"\stemDown")]
    [TestCase(@"\stemDown c'4 \revert Stem.direction", @"\stemDown c'4 \stemNeutral")]
    [TestCase(@"\override Slur.direction = #up", @"\slurUp")]
    [TestCase(@"\override Tie.direction = #UP", @"\tieUp")]
    [TestCase(@"\override TupletBracket.direction = #1", @"\tupletUp")]
    [TestCase(
        @"\override Staff.NoteCollision.merge-differently-headed = ##t",
        @"\mergeDifferentlyHeadedOn")]
    [TestCase(
        @"\revert Staff.NoteCollision.merge-differently-dotted", @"\mergeDifferentlyDottedOff")]
    [TestCase(@"\override Timing.TimeSignature.style = #'numbered", @"\numericTimeSignature")]
    [TestCase(@"\override Score.TimeSignature.style = #'()", @"\numericTimeSignature")]
    [TestCase(@"\override Score.TimeSignature.style = #'C", @"\defaultTimeSignature")]
    [TestCase(@"\set autoBeaming = ##f", @"\autoBeamOff")]
    [TestCase(@"\set Voice.autoBeaming = ##f", @"\autoBeamOff")]
    [TestCase(@"\set Staff.autoBeaming = ##f", @"\autoBeamOff")]
    [TestCase(@"\autoBeamOff c'8 c' \set autoBeaming = ##t", @"\autoBeamOff c'8 c' \autoBeamOn")]
    [TestCase(@"\set Score.skipBars = ##t R1*2", @"\compressEmptyMeasures R1*2")]
    [TestCase(
        @"\set Score.skipBars = ##t R1*2 \set Score.skipBars = ##f R1*2",
        @"\compressEmptyMeasures R1*2 \expandEmptyMeasures R1*2")]
    [TestCase(@"\mark #""A""", @"\mark ""A""")]
    [TestCase(@"\override Flag.style = #'no-flag", @"\omit Flag")]
    [TestCase(@"\omit Flag c'8 \revert Flag.style", @"\omit Flag c'8 \undo \omit Flag")]
    [TestCase(@"\set Staff.midiInstrument = #""flute""", @"\set Staff.midiInstrument = ""flute""")]
    public void LongerWayToWriteACommand(string longer, string command)
    {
        string start = @"\new Staff { ";
        string[] both = TranslateTwo(start + longer + Notes, start + command + Notes);
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [TestCase(
        @"\new Staff { \set Staff.autoBeaming = ##f << { c''8 d'' } \\ { a' b' } >> c'8 d' }",
        @"\new Staff { \autoBeamOff << { \autoBeamOff c''8 d'' } \\ { \autoBeamOff a' b' } >>"
            + " c'8 d' }")]
    [TestCase(
        @"\new Staff { \set Staff.autoBeaming = ##f << { c''8 d'' } \\ { \autoBeamOn a' b' } >> }",
        @"\new Staff { << { \autoBeamOff c''8 d'' } \\ { a' b' } >> }")]
    [TestCase(
        @"\new Staff { \autoBeamOff c'8 d' \set Staff.autoBeaming = ##t c' d' }",
        @"\new Staff { \autoBeamOff c'8 d' c' d' }",
        Description = "what the voice says itself counts")]
    [TestCase(
        @"\new PianoStaff << \set PianoStaff.instrumentName = ""Piano"""
            + @" \set PianoStaff.shortInstrumentName = ""P."" \new Staff { c'1 }"
            + @" \new Staff { a1 } >>",
        @"\new PianoStaff \with { instrumentName = ""Piano"" shortInstrumentName = ""P."" }"
            + @" << \new Staff { c'1 } \new Staff { a1 } >>")]
    [TestCase(
        @"\new PianoStaff << \set PianoStaff.midiInstrument = #""harpsichord"" \new Staff { c'1 }"
            + @" \new Staff \with { midiInstrument = ""violin"" } { a1 } >>",
        @"\new PianoStaff \with { midiInstrument = ""harpsichord"" } << \new Staff { c'1 }"
            + @" \new Staff \with { midiInstrument = ""violin"" } { a1 } >>")]
    [TestCase(
        @"\new StaffGroup << \set StaffGroup.instrumentName = #""All"" \new Staff { c'1 } >>",
        @"\new StaffGroup \with { instrumentName = #""All"" } << \new Staff { c'1 } >>")]
    public void SetForMoreThanOneVoiceOrStaff(string longer, string usual)
    {
        string[] both = TranslateTwo(longer, usual);
        Assert.That(both[0], Is.EqualTo(both[1]));
    }

    [TestCase(
        @"\new Staff { \set Staff.printPartCombineTexts = ##f \partCombine { c''4 d'' } { r d'' }"
            + @" \set Staff.printPartCombineTexts = ##t \partCombine { c''4 d'' } { r d'' } }",
        InC + "C5 Quarter, D5 Quarter, C5 Quarter over 'Solo'.bold(), D5 Quarter over 'a2'.bold()")]
    [TestCase(
        @"\new Staff << \set Staff.printPartCombineTexts = ##f \clef treble"
            + @" \partCombine { c''4 d'' } { r d'' } >> \new Staff \partCombine { c''4 } { r }",
        InC + "C5 Quarter, D5 Quarter\n" + InC + "C5 Quarter over 'Solo'.bold()",
        Description = "only for its own staff")]
    public void PartCombineWithoutWords(string staves, string expected)
    {
        Assert.That(TranslateScore(staves), Is.EqualTo(expected));
    }

    [TestCase(@"\override NoteHead.no-ledgers = ##t c'4", "1:25: " + OnlyOverrides)]
    [TestCase(@"\override Staff.Stem.direction = #UP c'4", "1:25: " + OnlyOverrides)]
    [TestCase(@"\override Stem.direction = #CENTER c'4", "1:25: " + OnlyOverrides)]
    [TestCase(
        @"\once \override Staff.TimeSignature.style = #'numbered c'4",
        @"1:25: a \once is not supported for the style of a time: write it without the \once, and"
            + @" \revert Staff.TimeSignature.style after the \time")]
    [TestCase(
        @"\override Staff.TimeSignature.style = #'mensural c'4",
        "1:25: this style of a time is not supported: write #'C for a C, #'numbered for only"
            + " numbers or #'single-number for only the number of beats, as in \\override"
            + " Staff.TimeSignature.style = #'numbered")]
    [TestCase(
        @"c'4 \override Staff.TimeSignature.style = #'C",
        "1:29: nothing is played after this \\override Staff.TimeSignature.style = #'C: a note or"
            + " rest must follow")]
    [TestCase(
        @"\set Score.autoBeaming = ##f c'8",
        @"1:25: this is only supported for a voice or a staff: write \set autoBeaming = ##f")]
    [TestCase(
        @"\set printPartCombineTexts = ##f c'8",
        @"1:25: this is only supported for a staff: write \set Staff.printPartCombineTexts = ##f")]
    [TestCase(
        @"c'8 d' \set autoBeaming = ##f e' f'",
        @"1:32: a beam from the note before this could go on after it: write \autoBeamOff, which"
            + " ends it here")]
    [TestCase(
        @"<< { \set Staff.autoBeaming = ##f c''8 } \\ { a' } >>",
        @"1:30: this is for all voices of the staff: write it before they start, or \autoBeamOff"
            + " in each of them")]
    [TestCase(
        @"\set PianoStaff.midiInstrument = ""violin"" c'4",
        "1:25: this is for all staves of a piano or group: write it in its << >>, before the"
            + " first staff")]
    public void CommandsWithoutAShorterOne(string music, string expected)
    {
        Assert.That(TranslateScore(@"\new Staff { " + music + " }"), Is.EqualTo(expected));
    }

    [Test]
    public void OnlyWhatIsForAllOfAPianoIsBeforeItsStaves()
    {
        Assert.That(
            TranslateScore(
                @"\new PianoStaff << \set Staff.midiInstrument = ""violin"" \new Staff { c'4 } >>"),
            Is.EqualTo(
                @"1:31: before the staves of a \new PianoStaff there can only be a \set for all of"
                    + @" it, as in \set PianoStaff.instrumentName = ""Piano"""));
    }

    // The style of the times of only one staff, up to a \revert
    [TestCase("\\override Staff.TimeSignature.style = #'numbered", "Some(TimeStyle::Numbers)")]
    [TestCase("\\override Staff.TimeSignature.style = #'()", "Some(TimeStyle::Numbers)")]
    [TestCase("\\override Staff.TimeSignature #'style = #'C", "Some(TimeStyle::Letters)")]
    [TestCase(
        "\\override Staff.TimeSignature.style = #'single-number", "Some(TimeStyle::BeatsOnly)")]
    [TestCase("\\revert Staff.TimeSignature.style", "None")]
    public void TimesOfOneStaff(string change, string expected)
    {
        Assert.That(TranslateFile("music m { " + change + " c4 }"),
            Does.Contain(".with_staff_time_style(" + expected + ")"));
    }

    // What a \repeat is can be in quotes, in music, figured bass and lyrics
    [TestCase(
        @"\new Staff { \repeat ""volta"" 2 { c'2 d' } \repeat ""unfold"" 2 { e'4 } \repeat"
            + @" ""percent"" 2 { f'4 } \repeat ""tremolo"" 4 { c'16 e' } r2 }",
        @"\new Staff { \repeat volta 2 { c'2 d' } \repeat unfold 2 { e'4 } \repeat"
            + @" percent 2 { f'4 } \repeat tremolo 4 { c'16 e' } r2 }")]
    [TestCase(
        @"\new Staff { \repeat #""segno"" 2 { c'1 } } \addlyrics { \repeat ""unfold"" 1 { la } }",
        @"\new Staff { \repeat segno 2 { c'1 } } \addlyrics { \repeat unfold 1 { la } }")]
    [TestCase(
        @"\new Staff { c'2 d' } \new FiguredBass \figuremode { \repeat ""unfold"" 2 { <6>2 } }",
        @"\new Staff { c'2 d' } \new FiguredBass \figuremode { \repeat unfold 2 { <6>2 } }")]
    public void RepeatsInQuotes(string one, string other)
    {
        string[] both = TranslateTwo(one, other);
        Assert.That(both[0], Is.EqualTo(both[1]));
        Assert.That(both[0], Does.Contain("Event::"));
    }
}
