#:include common/Translator.cs

// What Luna music becomes in Rust, and the mistakes the translator finds in it

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

// The notes, their lengths and ties
EachMusic(
    "d4 fis",
    "D3 Quarter, F#3 Quarter",
    "d'4 d'' d, d,,",
    "D4 Quarter, D5 Quarter, D2 Quarter, D1 Quarter",
    "c1 c2 c4 c8 c16",
    "C3 Whole, C3 Half, C3 Quarter, C3 Eighth, C3 Sixteenth",
    // A missing length repeats the one before, dots included
    "c4. d r e2.. f",
    "C3 Quarter., D3 Quarter., - Quarter., E3 Half.., F3 Half..",
    "d2~ d4",
    "D3 Half~, D3 Quarter",
    "d2~ | d4",
    "1:15: bar check failed: this | comes 2/4 into a 4/4 bar",
    @"\repeat unfold 2 { d8 r }",
    "D3 Eighth, - Eighth, D3 Eighth, - Eighth",
    @"\repeat unfold 2 { \repeat unfold 2 { d4 } e }",
    "D3 Quarter, D3 Quarter, E3 Quarter, D3 Quarter, D3 Quarter, E3 Quarter");

// The first note or rest of every staff and music block needs a length, even inside \repeat or
// \relative
const string NoLength =
    ": it is the first in its staff or music block, so there is no length to repeat";
EachMusic(
    "d e4",
    "1:11: 'd' needs a length, like d4" + NoLength,
    "fis'~ fis'",
    "1:11: 'fis'' needs a length, like fis'4" + NoLength,
    "r d4",
    "1:11: 'r' needs a length, like r4" + NoLength,
    @"\repeat unfold 2 { d } e4",
    "1:30: 'd' needs a length, like d4" + NoLength,
    @"\relative c' { d } e4",
    "1:26: 'd' needs a length, like d4" + NoLength);

// Relative octaves
EachMusic(
    // Up or down a fourth at most: a fifth up goes down a fourth instead
    @"\relative c' { c4 f b, g' }",
    "C4 Quarter, F4 Quarter, B3 Quarter, G4 Quarter",
    @"\relative c { g4 }",
    "G2 Quarter",
    @"\relative { d4 b' }",
    "D3 Quarter, B3 Quarter",
    // The octave marks are absolute again after it
    @"\relative c'' { c4 } c",
    "C5 Quarter, C3 Quarter",
    @"\relative { \relative { d } }",
    @"1:23: \relative inside \relative is not supported");

// Mistakes in music
const string Flats =
    ": only naturals and sharps (like fis) for now, diana_music has no flats or double sharps yet";
EachMusic(
    "des",
    "1:11: 'des'" + Flats,
    "fisis",
    "1:11: 'fisis'" + Flats,
    "d3",
    "1:12: duration 3 is not supported: use 1, 2, 4, 8 or 16",
    "d4...",
    "1:15: at most 2 dots, like d4..",
    "d4 e f |",
    "1:18: bar check failed: this | comes 3/4 into a 4/4 bar",
    "d8 |",
    "1:14: bar check failed: this | comes 2/16 into a 4/4 bar",
    "d16. |",
    "1:16: bar check failed: this | comes 6/64 into a 4/4 bar",
    "d4~",
    "1:13: this ~ ties to nothing: a note of the same pitch must follow",
    "d4~ r",
    "1:13: this ~ ties to a rest: a note of the same pitch must follow",
    "d4~ d'",
    "1:13: this ~ ties D3 to D4: a tie needs the same pitch on both sides",
    @"\repeat unfold 0 { d }",
    "1:26: a repeat needs 1 to 9999 passes, not 0",
    @"\repeat unfold 10000 { d }",
    "1:26: a repeat needs 1 to 9999 passes, not 10000",
    "d4 X",
    "1:14: 'X' is not allowed in music: write notes like d4 fis8. cis'2~, rests like r4, bar"
    + @" checks |, \repeat unfold 2 { } or \relative { }, and close with }");

// Staves
const string CMajor = "key: Key { letter: Letter::C, sharp: false, mode: Mode::Major },";
const string FourFour = "time: Time { beats: 4, beat: Duration::Quarter },";
Translator.Each(
    "luna", new StaffKind(),
    "d4",
    "clef: Clef::Treble, " + CMajor + " " + FourFour,
    @"\clef bass \key fis \minor \time 6/8 d4. d |",
    "clef: Clef::Bass, key: Key { letter: Letter::F, sharp: true, mode: Mode::Minor },"
    + " time: Time { beats: 6, beat: Duration::Eighth },",
    @"\clef alto d",
    "1:31: 'alto': only treble and bass clefs for now, diana_music has no alto clef yet",
    @"\clef bass \clef bass d",
    @"1:36: \clef given twice in one staff, first on line 1",
    @"\time 0/4 d",
    "1:31: a time signature needs 1 to 64 beats, not 0",
    @"\time 4/3 d",
    @"1:33: \time 4/3: the beat must be 1, 2, 4, 8 or 16",
    @"\time 3/4 d4 d d d |",
    "1:44: bar check failed: this | comes 1/4 into a 3/4 bar");

// Whole files
Translator.Each(
    "luna", new WholeFileKind(),
    "music loop { d1 }",
    """
    use diana_music::{Duration, Event, Length, Letter, Pitch};

    pub fn _loop() -> Vec<Event> {
        vec![
            Event::Note(Pitch::natural(Letter::D, 3), Length::new(Duration::Whole, 0)),
        ]
    }

    """,
    "music a { d }\nmusic a { d }",
    "2:1: 'a' already defined on line 1",
    "main",
    "1:1: extraneous input 'main' expecting {<EOF>, 'music', 'score'}",
    @"score s << \new Staff { d4 r } >>",
    """
    use diana_music::{Clef, Duration, Event, Key, Length, Letter, Mode, Pitch, Score, Staff, Time};

    pub fn s() -> Score {
        Score {
            staves: vec![
                Staff {
                    clef: Clef::Treble,
                    key: Key { letter: Letter::C, sharp: false, mode: Mode::Major },
                    time: Time { beats: 4, beat: Duration::Quarter },
                    events: vec![
                        Event::Note(Pitch::natural(Letter::D, 3), Length::new(Duration::Quarter, 0)),
                        Event::Rest(Length::new(Duration::Quarter, 0)),
                    ],
                },
            ],
        }
    }

    """);

// A length is not carried over into the next staff or music block
Translator.Each(
    "luna", new WholeFileKind(),
    @"score s << \new Staff { d2 e } \new Staff { d e } >>",
    "1:45: 'd' needs a length, like d4" + NoLength,
    "music a { d2 e }\nmusic b { d e }",
    "2:11: 'd' needs a length, like d4" + NoLength);

// The modules in luna/module mean exactly what they should
Translator.Each(
    "luna", new ModuleKind(),
    "d_major",
    "D3 Quarter, E3 Quarter, F#3 Quarter, G3 Quarter, A3 Quarter, B3 Quarter, C#4 Quarter",
    // Dots, a tie across the bar and relative octaves
    "rhythm",
    "D3 Quarter., E3 Eighth, F#3 Half~, F#3 Quarter, G3 Quarter, A3 Quarter, B3 Quarter, C#4 Whole");

// A tune of seven bars, played twice, over D3 and D4 in turn
const string DMajor = "clef: Clef::Bass, key: Key { letter: Letter::D, sharp: false, mode:"
    + " Mode::Major }, " + FourFour;
const string Tune =
    "D3 Quarter, F#3 Quarter, A3 Quarter, F#3 Quarter, G3 Quarter, B3 Quarter, A3 Half,"
    + " B3 Eighth, A3 Eighth, G3 Eighth, F#3 Eighth, E3 Half,"
    + " F#3 Quarter, A3 Quarter, D4 Quarter, C#4 Quarter,"
    + " B3 Quarter., A3 Eighth, G3 Quarter, F#3 Quarter,"
    + " E3 Quarter, G3 Quarter, F#3 Quarter, E3 Quarter, D3 Whole";
string octaves = Text.Repeat("D3 Quarter, D4 Quarter, ", 27) + "D3 Quarter, D4 Quarter";
Translator.Each(
    "luna", new ScoreKind(),
    "practice",
    DMajor + " " + Tune + ", " + Tune + "\n" + DMajor + " " + octaves);

return Check.Result();

static void EachMusic(params string[] musicAndExpected)
{
    Translator.Each("luna", new MusicKind(), musicAndExpected);
}

/// <summary>What is in a music block, compared by its notes</summary>
class MusicKind : ISourceKind
{
    public string Wrap(string music)
    {
        return "music m { " + music + " }";
    }

    public string Read(string rust)
    {
        return LunaRust.Events(rust);
    }
}

/// <summary>What is in a staff, compared by its clef, key and time</summary>
class StaffKind : ISourceKind
{
    public string Wrap(string staff)
    {
        return @"score s << \new Staff { " + staff + " } >>";
    }

    public string Read(string rust)
    {
        return LunaRust.Staff(rust);
    }
}

/// <summary>The name of a module in luna/module, compared by its notes</summary>
class ModuleKind : ISourceKind
{
    public string Wrap(string name)
    {
        return LunaRust.Module(name);
    }

    public string Read(string rust)
    {
        return LunaRust.Events(rust);
    }
}

/// <summary>The name of a module with a score, compared by the settings and notes of each staff,
/// one staff a line</summary>
class ScoreKind : ISourceKind
{
    public string Wrap(string name)
    {
        return LunaRust.Module(name);
    }

    public string Read(string rust)
    {
        string[] parts = rust.Split(" Staff {");
        List<string> staves = new List<string>();
        // The first part is what comes before the first staff
        for (int i = 1; i < parts.Length; i++)
        {
            staves.Add(LunaRust.Staff(parts[i]) + " " + LunaRust.Notes(parts[i]));
        }
        return string.Join("\n", staves);
    }
}

/// <summary>Sums up the Rust that Luna becomes in a few words</summary>
static class LunaRust
{
    static readonly Regex note = new Regex(
        @"Event::(\w+)\((?:Pitch::(\w+)\(Letter::(\w), (-?\d+)\), )?"
        + @"Length::new\(Duration::(\w+), (\d)\)\)");

    // A line with a clef, key or time, or one that starts with the place of a mistake, as in 1:31:
    static readonly Regex setting = new Regex(@"^((clef|key|time): |\d+:\d+: )");

    /// <summary>The source of a module in luna/module</summary>
    public static string Module(string name)
    {
        return File.ReadAllText(Path.Combine(Project.Root, "luna", "module", name + ".luna"));
    }

    /// <summary>The events in a music block, or the mistake in it</summary>
    public static string Events(string rust)
    {
        return rust.Contains("pub fn ") ? Notes(rust) : rust;
    }

    /// <summary>The notes: F#3 Quarter. is a dotted quarter, D3 Half~ is tied to the next note,
    /// - Quarter is a rest</summary>
    public static string Notes(string rust)
    {
        List<string> notes = new List<string>();
        foreach (Match match in note.Matches(rust)) notes.Add(Note(match));
        return string.Join(", ", notes);
    }

    static string Note(Match match)
    {
        string kind = match.Groups[1].Value;
        string sharpOrNatural = match.Groups[2].Value;
        string letter = match.Groups[3].Value;
        string octave = match.Groups[4].Value;
        string duration = match.Groups[5].Value;
        int dots = int.Parse(match.Groups[6].Value);

        string pitch = letter + octave;
        if (sharpOrNatural == "sharp") pitch = letter + "#" + octave;
        // A rest has no pitch
        if (sharpOrNatural == "") pitch = "-";
        string tie = kind == "TiedNote" ? "~" : "";
        return pitch + " " + duration + Text.Repeat(".", dots) + tie;
    }

    /// <summary>The clef, key and time of a staff, or the mistake in it</summary>
    public static string Staff(string rust)
    {
        List<string> settings = new List<string>();
        foreach (string line in rust.Split('\n'))
        {
            string trimmed = line.Trim();
            if (setting.IsMatch(trimmed)) settings.Add(trimmed);
        }
        return string.Join(" ", settings);
    }
}
