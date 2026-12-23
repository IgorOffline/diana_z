#:include common/Translator.cs

// What Luna music becomes in Rust, and the mistakes the translator finds in it

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

var note = new Regex(
    @"Event::(\w+)\((?:Pitch::(\w+)\(Letter::(\w), (-?\d+)\), )?"
    + @"Length::new\(Duration::(\w+), (\d)\)\)");

// The notes, their lengths and ties
EachMusic(
    "d fis",
    "D3 Quarter, F#3 Quarter",
    "d' d'' d, d,,",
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
    @"\repeat unfold 2 { \repeat unfold 2 { d } e }",
    "D3 Quarter, D3 Quarter, E3 Quarter, D3 Quarter, D3 Quarter, E3 Quarter");

// Relative octaves
EachMusic(
    // Up or down a fourth at most: a fifth up goes down a fourth instead
    @"\relative c' { c f b, g' }",
    "C4 Quarter, F4 Quarter, B3 Quarter, G4 Quarter",
    @"\relative c { g }",
    "G2 Quarter",
    @"\relative { d b' }",
    "D3 Quarter, B3 Quarter",
    // The octave marks are absolute again after it
    @"\relative c'' { c } c",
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
    "luna", settings => @"score s << \new Staff { " + settings + " } >>", Staff,
    "d",
    $"clef: Clef::Treble, {CMajor} {FourFour}",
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
    @"\time 3/4 d d d d |",
    "1:43: bar check failed: this | comes 1/4 into a 3/4 bar");

// Whole files
Translator.Each(
    "luna", source => source, rust => rust,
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
    @"score s << \new Staff { d r } >>",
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

// The modules in luna/module mean exactly what they should
Translator.Each(
    "luna", Module, Events,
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
var octaves = string.Join(", ", Enumerable.Repeat("D3 Quarter, D4 Quarter", 28));
Translator.Each(
    "luna", Module,
    rust => string.Join("\n", rust.Split(" Staff {").Skip(1)
        .Select(staff => $"{Staff(staff)} {Notes(staff)}")),
    "practice",
    $"{DMajor} {Tune}, {Tune}\n{DMajor} {octaves}");

return Check.Result();

string Module(string name) =>
    File.ReadAllText(Path.Combine(Project.Root, "luna", "module", name + ".luna"));

void EachMusic(params string[] musicAndExpected) =>
    Translator.Each("luna", music => "music m { " + music + " }", Events, musicAndExpected);

// The events in a music block, or the mistake in it
string Events(string rust) => rust.Contains("pub fn ") ? Notes(rust) : rust;

// The notes: F#3 Quarter. is a dotted quarter, D3 Half~ is tied to the next note, - Quarter is a rest
string Notes(string rust) =>
    string.Join(", ", note.Matches(rust).Select(match =>
    {
        string Part(int group) => match.Groups[group].Value;
        var pitch = Part(2) == "" ? "-" : Part(3) + (Part(2) == "sharp" ? "#" : "") + Part(4);
        var dots = new string('.', int.Parse(Part(6)));
        return $"{pitch} {Part(5)}{dots}{(Part(1) == "TiedNote" ? "~" : "")}";
    }));

// The clef, key and time of a staff, or the mistake in it
string Staff(string rust) =>
    string.Join(" ", rust.Split('\n').Select(line => line.Trim())
        .Where(line => Regex.IsMatch(line, @"^((clef|key|time): |\d+:\d+: )")));
