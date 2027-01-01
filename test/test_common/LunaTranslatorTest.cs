/// <summary>What Luna music becomes in Rust, and the mistakes the translator finds in it:
/// what the tests of Luna share</summary>
public abstract class LunaTranslatorTest : BatchedTest
{
    // The first note or rest of every staff and music block needs a length, even inside \repeat or
    // \relative
    protected const string NoLength =
        ": it is the first in its staff or music block, so there is no length to repeat";

    protected const string UnknownClef =
        " is not supported: use treble, french, soprano, mezzosoprano, alto, tenor, baritone,"
        + " varbaritone, bass, subbass, percussion, varpercussion, \"GG\" or tenorG, or one of"
        + " them with _8, ^8, _15 or ^15 between quotes, like \\clef \"treble_8\", or with _(8) or"
        + " _[8]";

    protected const string NotInMusic =
        " is not allowed in music: write notes like d4 fis8. bes'2~,"
        + @" accidentals to show in any case like cis!4 or cis?4, slurs like d4( e) or d4\( e\),"
        + @" overlapping ones like d4\=1( e\=2( f\=1) g\=2),"
        + @" open ties like d4\laissezVibrer or d4\repeatTie,"
        + @" beams like d8[ e], slides like d4\glissando e, dynamics like d4\p, d4\sfz, d4\< e\!"
        + @" or d4\cresc e\!,"
        + @" articulations like d4-. or d4->,"
        + @" fermatas like d4\fermata or d4\longfermata, bow strokes like d4\downbow or"
        + @" d4\upbow,"
        + @" ornaments like d4\trill, d4\startTrillSpan e\stopTrillSpan or"
        + @" \pitchedTrill d4\startTrillSpan es c\stopTrillSpan, tremolos like d4:16, "
        + @"pedals like"
        + @" d4\sustainOn e\sustainOff or d4\unaCorda e\treCorde,"
        + @" fingers like d4-1 or <c-1 e-3>4,"
        + @" strings like d4\4 or <c\5 e\4>4,"
        + @" words like d4^""pizz."", d4_""dolce"" or d4^\markup \italic ""dolce"", or with a line like"
        + @" d4\tweak bound-details.left.text ""rit."" \startTextSpan e\stopTextSpan,"
        + @" chords like <c e g>4, <c e g>4\arpeggio or <c~ e>4 <c f>,"
        + @" or with signs for one note like <c-. e>4, q for the last chord again,"
        + @" 8 for the last note or chord again, d4*2/3 for a shorter one,"
        + @" \xNote d4 for an x as its head,"
        + @" \hide d4 for an empty place there, rests like r4, R1 or a'4\rest, s4 or"
        + @" \skip 4 for silence without a rest,"
        + @" bar checks |,"
        + @" barlines like \bar ""||"", \breathe, \caesura, \break, \pageBreak,"
        + @" \tempo ""Allegro"" 4 = 90, \mark \default, \segnoMark \default, \codaMark \default,"
        + @" \textMark ""Trio"", \textEndMark ""Fine"", \jump ""D.S."", \key d \major, \clef bass,"
        + @" \ottava 1, directions like \stemUp, \slurDown or \tieNeutral, \slurDashed, \tieDotted, \crescTextCresc, \autoBeamOff, \arpeggioArrowDown, \xNotesOn, \harmonicsOff, \improvisationOn, \hideNotes,"
        + @" \tiny, \normalsize, \omit Stem, \override NoteHead.color = ""red"", \tweak color ""red"" c4, \time 3/4, \time 2,2,3 7/8,"
        + @" \partial 4,"
        + @" \numericTimeSignature, \accidentalStyle modern, \set Staff.midiInstrument = ""violin"","
        + @" \set Staff.shortInstrumentName = ""Vln."", \set Timing.beatStructure = 3,2,2,"
        + @" \set subdivideBeams = ##t, \transposition bes, \cadenzaOn, \repeat unfold 2 { },"
        + @" \repeat volta 2 { } \alternative { { } { } },"
        + @" \repeat percent 2 { }, \repeat tremolo 4 { c16 e },"
        + @" \repeat segno 2 { c d \volta 2 \fine \volta 1 { e } }, \unfoldRepeats { }, \chordmode { c4 g:7 }, \fine, \section,"
        + @" \sectionLabel ""Trio"","
        + @" \tuplet 3/2 { }, \scaleDurations 2/3 { }, \grace d8 c4, \afterGrace c2 { d16 e },"
        + @" \after 4 \f c2,"
        + @" << { c'4 } \\ { e4 } >>,"
        + @" \relative { }, \fixed c' { }, \transpose c d { },"
        + @" \inversion c' c' { }, \modalTranspose c d { c d e f g a b } { }, \retrograde { },"
        + @" \tag ""part"" c4, \keepWithTag ""part"" { }, \octaveCheck c',"
        + @" \change Staff = ""left"","
        + @" \drummode { bd4 sn hh } for drums on a \new DrumStaff, or \melody for what is in melody = { }, and close with }";

    // What words cannot have
    protected const string GraceNoteMarks =
        @", only signs like d16-. or d16\p, slurs like d16( e) or beams like d16[ e]";

    protected const string NotDrawable = ": only letters, digits and punctuation can be drawn";

    protected const string CMajor =
        "key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },";

    protected const string FourFour = "time: Time { beats: 4, beat: Duration::Quarter, groups: &[] },"
        + " pickup: None,";

    protected const string InC = "clef: Clef::TREBLE, " + CMajor + " " + FourFour + " ";

    protected static string Unsupported(string fraction)
    {
        return @"1:19: \tuplet " + fraction + " is not supported: use 2 to 64"
            + @" notes in the time of 1 to 64, like \tuplet 3/2 or \tuplet 5/4";
    }

    protected static string NotBeforeGrace(string direction, string what)
    {
        return "write this " + direction + " after the grace notes: before them it is for their "
            + what + " too, which is not supported yet";
    }

    /// <summary>What is in a music block, as its notes</summary>
    protected string TranslateMusic(string music)
    {
        return LunaRust.Events(Answer("music m { " + music + " }"));
    }

    /// <summary>What is in a staff, as its clef, key, time and pickup</summary>
    protected string TranslateStaff(string staff)
    {
        return LunaRust.Staff(Answer(@"score s << \new Staff { " + staff + " } >>"));
    }

    /// <summary>The staves of a score, as the settings and notes of each, one staff a
    /// line</summary>
    protected string TranslateScore(string staves)
    {
        return LunaRust.Score(Answer("score s << " + staves + " >>"));
    }

    /// <summary>The same for a file that has variables before these staves</summary>
    protected string TranslateWith(string variables, string staves)
    {
        return LunaRust.Score(Answer(variables + "\nscore s << " + staves + " >>"));
    }

    /// <summary>What is written around the music of a score</summary>
    protected string TranslateHeadings(string score)
    {
        return LunaRust.Headings(Answer("score s " + score));
    }

    /// <summary>A whole file, as its last block: the notes of music, or the staves of a score
    /// </summary>
    protected string TranslateLastBlock(string file)
    {
        return LunaRust.LastBlock(Answer(file));
    }

    /// <summary>A whole file, as all of its Rust</summary>
    protected string TranslateFile(string file)
    {
        return Answer(file);
    }

    /// <summary>A module in luna/module, as its notes</summary>
    protected string TranslateModule(string module)
    {
        return LunaRust.Events(Answer(LunaRust.Module(module)));
    }

    /// <summary>A module in luna/module with a score, as the settings and notes of each staff
    /// </summary>
    protected string TranslateScoreModule(string module)
    {
        return LunaRust.Staves(Answer(LunaRust.Module(module)));
    }

    protected override string[] AnswerAll(string[] questions)
    {
        return Translator.Translate("luna", questions);
    }

    /// <summary>Both as Rust, which are scores of one file and have the same name here; the error
    /// instead of the first one when there is one</summary>
    protected string[] TranslateTwo(string one, string other)
    {
        string file = "score one << " + one + " >>\nscore other << " + other + " >>";
        string[] scores = TranslateFile(file).Split("\npub fn ");
        if (scores.Length != 3) return new string[] { scores[0], "" };
        return new string[] { scores[1].Trim(), scores[2].Trim().Replace("other()", "one()") };
    }
}
