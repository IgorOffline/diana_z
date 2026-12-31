using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>Two parts, such as those of two flutes, that a \partCombine puts on one staff</summary>
[TestFixture]
public class LunaPartCombineTest : LunaTranslatorTest
{
    const string AsVoices = @": write the two parts as << { } \\ { } >>";

    /// <summary>The events in short: a chord is A4+C5, a "/" starts another voice, and what the
    /// second of two voices has is in brackets; or the mistake in the music</summary>
    string Parts(string music)
    {
        string rust = TranslateFile("music m { " + music + " }");
        int start = rust.IndexOf("vec![");
        if (start < 0) return rust;
        rust = rust.Substring(start + 5, rust.LastIndexOf(']') - start - 5);
        string[,] shorter =
        {
            { @"Pitch::new\(Letter::(\w), Accidental::Natural, (\d)\)", "$1$2" },
            { @"Pitch::new\(Letter::(\w), Accidental::Sharp, (\d)\)", "$1#$2" },
            { @", Length::new\(Duration::(\w+), (\d)\)(\.in_tuplet\([^)]*\)|\.lasting\(\d+\))*",
                "" },
            { @"Length::new\(Duration::(\w+), (\d)\)(\.lasting\(\d+\))?", "" },
            { @"Event::chord\(vec!\[(\w#?\d), (\w#?\d)\]\)", "$1+$2" },
            { @"Event::note\((\w#?\d)\)", "$1" },
            { @"Event::(\w+)\(\)", "$1" },
            { @"\.with_styled_text_over\(vec!\[TextPart::new\(""([^""]*)""\)\.bold\(\)\]\)",
                " \"$1\"" },
            { @"\.with_voice_start\(\)", " /" },
            { @"\.alone\(\)", " alone" },
            { @"\.with_voice\(vec!\[([^\]]*)\]\)", " [$1]" },
            { @"Event::bar_rest\(Time \{[^}]*\}\)", "bar rest" },
            { @"\s+", " " },
        };
        for (int i = 0; i < shorter.GetLength(0); i++)
        {
            rust = Regex.Replace(rust, shorter[i, 0], shorter[i, 1]);
        }
        return rust.Trim().TrimEnd(',');
    }

    // Two notes share a stem up to a ninth apart, when the first part has the upper one
    [TestCase("{ c''4 } { a'4 }", "A4+C5 /")]
    [TestCase("{ d''4 } { c'4 }", "C4+D5 /")]
    [TestCase("{ e''4 } { c'4 }", "E5 [C4] /")]
    [TestCase("{ a'4 } { c''4 }", "A4 [C5] /")]
    [TestCase("{ c''4 r } { a'2 }", "C5 [A4] /, rest")]
    [TestCase("{ <c'' e''>4 } { a'4 }", "C5+E5 [A4] /")]
    // The same notes are written once
    [TestCase("{ c''4 d'' e'' } { c''4 d'' c'' }", "C5 / \"a2\", D5, C5+E5")]
    [TestCase("{ <c'' e''>4 } { <e'' c''>4 }", "C5+E5 / \"a2\"")]
    // The words are only where something else starts, and rests do not end it
    [TestCase("{ c''4 r c'' d'' } { c''4 r c'' b' }", "C5 / \"a2\", rest, C5, B4+D5")]
    [TestCase("{ c''4 d'' r2 } { r2 a'4 b' }", "C5 / \"Solo\", D5, A4 \"Solo II\", B4")]
    [TestCase("{ c''1 } { R1 }", "C5 / \"Solo\"")]
    [TestCase("{ R1 } { R1 }", "bar rest")]
    [TestCase("{ R1*2 } { R1 c''1 }", "bar rest, C5 / \"Solo II\"")]
    [TestCase("{ r4 c'' } { r8 r a'4 }", "rest [rest, rest] /, A4+C5 /")]
    // A slur in only one part keeps the parts apart up to its end
    [TestCase(
        "{ c''4( d'') e'' } { a'4 b' c'' }",
        "C5 [A4, B4] /.slur_start(), D5.slur_end(), C5+E5 /")]
    [TestCase(
        "{ c''4( d'') e'' } { a'4( b') c'' }",
        "A4+C5 /.slur_start(), B4+D5.slur_end(), C5+E5")]
    [TestCase(
        @"{ c''4\< d''\! } { a'4 b' }",
        "C5 [A4, B4] /.hairpin_start(Hairpin::Crescendo).on_side(Sign::Hairpin,"
            + " Side::Above), D5.hairpin_end()")]
    // The first one goes on while the second starts something else
    [TestCase("{ c''2 } { r4 e' }", "C5 [skip, E4 /] / alone \"Solo\"")]
    // Signs that both notes have are for the chord once
    [TestCase(
        @"{ c''4-.\p-1 } { a'4-.->\p-2 }",
        "A4+C5 /.with_dynamic(Dynamic::P).with_note_finger(0, 2).with_note_finger(1,"
            + " 1).articulated(Articulation::Staccato).articulated(Articulation::Accent)")]
    [TestCase(
        @"{ \key d \major c''4 } { \key d \major a'4 }",
        "A4+C5.with_key(Key { letter: Letter::D, accidental: Accidental::Natural, mode:"
            + " Mode::Major }) /")]
    [TestCase(
        @"{ c''4 \bar ""||"" d'' } { a'2 }",
        "C5 [A4].with_barline_after(Barline::Double) /, D5")]
    public void TwoPartsOnOneStaff(string parts, string expected)
    {
        Assert.That(Parts(@"\partCombine " + parts), Is.EqualTo(expected));
    }

    [TestCase(
        @"\partCombine \relative { c''4 d } \relative { a'4 b }",
        "A4+C5 /, B4+D5")]
    [TestCase(@"\transpose c d { \partCombine { c''4 } { a'4 } }", "B4+D5 /")]
    // Beams go on from one to the next, but not from what is before or after them
    [TestCase(@"a'8 \partCombine { c''8 } { r8 } a'", "A4, C5 / \"Solo\", A4 /")]
    [TestCase(
        @"\stemUp a'8 \partCombine { c''8 } { a'8 } a'",
        "A4.on_side(Sign::Stem, Side::Above), A4+C5 /, A4 /.on_side(Sign::Stem,"
            + " Side::Above)")]
    public void AroundThem(string music, string expected)
    {
        Assert.That(Parts(music), Is.EqualTo(expected));
    }

    [TestCase(
        "{ c''4 }",
        @"1:11: a \partCombine has two parts, like \partCombine { c''4 } { a'4 }")]
    [TestCase(
        "{ c''4 } { a' } { f' }",
        @"1:11: a \partCombine has two parts, like \partCombine { c''4 } { a'4 }")]
    [TestCase(
        "{ c''4 } { a'2 }",
        @"1:33: both parts of a \partCombine must be equally long, but this one is longer than the"
            + " first: fill the shorter one with rests")]
    [TestCase(
        "{ c''4 } { }", "1:33: nothing is played in this part: write R1 or s1, for example")]
    [TestCase(
        @"{ c''4 \stemUp d'' } { a'2 }",
        @"1:31: a \stemUp cannot be in a part of a \partCombine, only notes, rests, and signs such"
            + @" as \key and \bar" + AsVoices)]
    [TestCase(
        @"{ \grace d''8 c''4 } { a' }",
        @"1:26: a \grace cannot be in a part of a \partCombine, only notes, rests, and signs such"
            + @" as \key and \bar" + AsVoices)]
    [TestCase(
        @"{ \repeat volta 2 { c''1 } } { a'1 }",
        @"1:11: a \repeat with repeat signs is for both parts of a \partCombine: write it around"
            + @" the \partCombine, as in \repeat volta 2 { \partCombine { c''1 } { a'1 } }")]
    [TestCase(
        @"{ << { c''4 } \\ { a' } >> } { a'4 }",
        @"1:11: each part of a \partCombine is one voice, without a << >> of voices in it")]
    [TestCase(
        "", @"1:11: a \partCombine has two parts, like \partCombine { c''4 } { a'4 }")]
    [TestCase(
        @"{ c''4 d'' } { a' \key d \major b' }",
        @"1:42: a \key is for both parts of a \partCombine: write the same one at this place of"
            + " the first part, where it is enough")]
    [TestCase(
        @"{ c''4\p } { a'\f }",
        @"1:39: this note has one stem with the note of the other part in its \partCombine, which"
            + @" has a \p: write that one here too, not a \f")]
    [TestCase(
        @"{ c''4\sustainOn d'' } { a'2 }",
        @"1:30: a part of a \partCombine cannot have a \sustainOn" + AsVoices)]
    [TestCase(
        @"{ c''4 \after 8 \p d'' } { a'2 }",
        @"1:43: a part of a \partCombine cannot have an \after: write its dynamics at a note")]
    [TestCase(
        @"{ \repeat tremolo 4 { c''16 d'' } } { a'2 }",
        @"1:26: a part of a \partCombine cannot have this repeat: write its notes out")]
    [TestCase(
        @"{ c''4\glissando d'' } { a'4 b' }",
        @"1:30: this note has one stem with the note of the other part in its \partCombine, and"
            + @" cannot have a \glissando there" + AsVoices)]
    [TestCase(
        @"{ c''4\startTrillSpan d''\stopTrillSpan } { r4 b' }",
        @"1:30: this \startTrillSpan goes on where the \partCombine puts the parts together or"
            + " apart" + AsVoices)]
    [TestCase(
        @"{ \tuplet 3/2 { r8 c'' d'' } } { r4 }",
        @"1:26: the \partCombine puts the parts together or apart inside this tuplet" + AsVoices)]
    [TestCase(
        "{ c''4( d'' } { a'2 }", "1:30: this slur never ends: a later note needs a ), like d4( e)")]
    public void PartsThatDoNotGoTogether(string parts, string expected)
    {
        Assert.That(Parts(@"\partCombine " + parts), Is.EqualTo(expected));
    }

    [TestCase(
        @"\partCombineUp { c''4 } { a' }",
        @"1:11: a \partCombineUp is not supported: a plain \partCombine chooses by itself where"
            + @" its parts are together, and to choose it yourself write the two parts as << { }"
            + @" \\ { } >>")]
    [TestCase(
        @"\partCombineApart c''4",
        @"1:11: a \partCombineApart is not supported: a plain \partCombine chooses by itself"
            + @" where its parts are together, and to choose it yourself write the two parts as <<"
            + @" { } \\ { } >>")]
    [TestCase(
        @"\relative { \partCombine { c''4 } { a } }",
        @"1:23: write the \relative, \tuplet or the like that this \partCombine is in inside of it,"
            + @" for each part, as in \partCombine \relative { c''4 d } \relative { a'4 b }")]
    [TestCase(
        @"<< { \partCombine { c''4 } { a' } } \\ { a4 } >>",
        @"1:16: a \partCombine is for all of its staff, so it cannot be in one of its voices")]
    [TestCase(
        @"c''4~ \partCombine { c''4 } { a' }",
        @"1:15: this ~ goes on into a \partCombine, whose voices are its own: end it before, or"
            + " write its first note in both parts too")]
    public void PartsInOtherMusic(string music, string expected)
    {
        Assert.That(Parts(music), Is.EqualTo(expected));
    }

    [Test]
    public void PartsWithLyrics()
    {
        string score =
            @"score m << \new Staff { \partCombine { c''4 } { a' } } \addlyrics { la } >>";
        Assert.That(
            TranslateFile(score),
            Is.EqualTo(
                @"1:25: a staff with an \addlyrics cannot have a \partCombine, as it would not be"
                    + " clear which part has the words" + AsVoices));
    }

    [Test]
    public void PartsOfDrums()
    {
        string score =
            @"score m << \new DrumStaff { \drummode { \partCombine { sn4 } { bd4 } } } >>";
        Assert.That(
            TranslateFile(score),
            Is.EqualTo(@"1:41: a \partCombine is only for the notes of a \new Staff"));
    }
}
