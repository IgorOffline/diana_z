using System.Collections.Generic;

/// <summary>What is in the picture of some music, and where: what drawing tests share</summary>
public abstract class DrawingTest : BatchedTest
{
    protected readonly LunaMusic music = new LunaMusic();

    protected const string CMajor = @"c \major";

    protected const string DMajor = @"d \major";

    protected const string Triplet = @"\tuplet 3/2 { ";

    /// <summary>How many there are of each thing named in the text, such as "1 tie, 2 sharp"
    /// </summary>
    protected string Count(string things, string key, string meter, params string[] parts)
    {
        return Draw(new CountReader(things), key, meter, parts);
    }

    /// <summary>What the reader sees in the drawing of these parts, each on its own staff with a
    /// bass clef</summary>
    protected string Draw(IDrawingReader reader, string key, string meter, params string[] parts)
    {
        return DrawInClefs(reader, BassClefs(parts.Length), key, meter, parts);
    }

    protected string DrawInClefs(
        IDrawingReader reader, string[] clefs, string key, string meter, params string[] parts)
    {
        return DrawStaves(reader, "", clefs, key, meter, parts);
    }

    protected string DrawScore(IDrawingReader reader, string staves, string header = "")
    {
        return Read(reader, "svg_of(" + music.Score(staves, header) + ")");
    }

    /// <summary>The same for one of its pages, counted from 0</summary>
    protected string DrawPage(IDrawingReader reader, int page, string staves, string header = "")
    {
        return Read(reader, "page_of(" + music.Score(staves, header) + ", " + page + ")");
    }

    /// <summary>A piano: the music of its right hand, which can go to the "left" staff, and that of
    /// its left hand, both in C major</summary>
    protected string DrawPiano(IDrawingReader reader, string rightHand, string leftHand)
    {
        string staves = @"\new PianoStaff << \new Staff = ""right"" { \clef treble " + rightHand
            + @" } \new Staff = ""left"" { \clef bass " + leftHand + " } >>";
        staves = staves.Replace(@"\left", @"\change Staff = ""left""");
        staves = staves.Replace(@"\right", @"\change Staff = ""right""");
        return DrawScore(reader, staves);
    }

    /// <summary>Two staves, where the note of the first one is on the staff at this place</summary>
    protected string DrawNoteOnStaff(int staff)
    {
        string score = music.Score(@"\new Staff { \clef bass c1 } \new Staff { \clef bass c1 }");
        return Read(new JoinReader(), "svg_on_staff(" + score + ", " + staff + ")");
    }

    /// <summary>How staves of whole rests are joined; "(0, 1)" is a piano of the top two</summary>
    protected string JoinStaves(string pianos, int staves)
    {
        string[] parts = new string[staves];
        for (int i = 0; i < staves; i++) parts[i] = "r1";
        return DrawStaves(new JoinReader(), pianos, BassClefs(staves), CMajor, "4/4", parts);
    }

    /// <summary>How the staves of a score are joined, where {} is a staff with a whole rest
    /// </summary>
    protected string JoinScore(string staves)
    {
        string score = staves.Replace("{}", @"\new Staff { \clef bass r1 }");
        return DrawScore(new JoinReader(), score);
    }

    /// <summary>The same for four staves, the middle two of them a piano, with a group from one
    /// place to the other</summary>
    protected string JoinGroup(int first, int last)
    {
        string staff = @"\new Staff { \clef bass r1 } ";
        string score = music.Score(
            staff + @"\new PianoStaff << " + staff + staff + ">> " + staff);
        return Read(
            new JoinReader(), "svg_in_group(" + score + ", " + first + ", " + last + ")");
    }

    protected string PageStarts(string staves)
    {
        return Answer("page_starts(" + music.Score(staves) + ")");
    }

    /// <summary>How many drawings a window has for the music, and how large they are</summary>
    protected string PagesInWindow(string staves)
    {
        return Answer("in_window(" + music.Score(staves) + ")");
    }

    protected string DrawStaves(
        IDrawingReader reader, string pianos, string[] clefs, string key, string meter,
        string[] parts)
    {
        List<string> staves = new List<string>();
        foreach (string part in parts) staves.Add(music.Part(part));
        List<string> constants = new List<string>();
        foreach (string clef in clefs) constants.Add("Clef::" + clef.ToUpperInvariant());
        return Read(reader, "svg(" + LunaMusic.Key(key) + ", " + LunaMusic.Meter(meter)
            + ", &[" + string.Join(", ", constants) + "], &[" + string.Join(", ", staves) + "], &["
            + pianos + "])");
    }

    protected static string[] BassClefs(int count)
    {
        string[] clefs = new string[count];
        for (int i = 0; i < count; i++) clefs[i] = "Bass";
        return clefs;
    }

    protected string Read(IDrawingReader reader, string question)
    {
        return reader.Read(new Drawing(Answer(question)));
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string[] crates = { "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi" };
        // The projects with drawing tests run at the same time, so each builds a program of its own
        string program = GetType().Assembly.GetName().Name + "_drawing";
        return music.Ask(program, crates, Rust, questions);
    }

    /// <summary>The functions in Rust that the questions call</summary>
    private const string Rust = """
        use diana_glyph_spi::{Bounds, GlyphSource, Outline};
        use diana_music::*;

        /// Each glyph is a box whose path names its code point, so the SVG says what is drawn
        struct NamedBoxFont;

        impl GlyphSource for NamedBoxFont {
            fn outline(&self, character: char) -> Option<Outline> {
                Some(Outline {
                    svg_path: format!("M0 0 H300 V250 H0 Z glyph-{:X}", character as u32),
                    bounds: Bounds { x_min: 0.0, y_min: 0.0, x_max: 300.0, y_max: 250.0 },
                })
            }

            fn advance(&self, _: char) -> Option<f32> {
                Some(400.0)
            }

            fn units_per_em(&self) -> f32 {
                1000.0
            }
        }

        /// A staff for each clef and its music; each piano is the places of its outer staves
        fn svg(
            key: Key,
            meter: Meter,
            clefs: &[Clef],
            parts: &[&[Event]],
            pianos: &[(usize, usize)],
        ) -> String {
            let staves = clefs.iter().zip(parts).map(|(clef, events)| Staff {
                name: InstrumentName::default(),
                kind: StaffKind::Usual,
                when_empty: WhenEmpty::Kept,
                instrument: Instrument::AcousticGrand,
                clef: *clef,
                key,
                time: meter.time,
                pickup: meter.pickup,
                verses_over: 0,
                starts_at: None,
                size: 0,
                events: events.to_vec(),
            }).collect();
            let pianos = pianos.iter().map(|&(first, last)| PianoStaff {
                first,
                last,
                name: InstrumentName::default(),
                sign: GroupSign::Brace,
                stays_together: true,
            }).collect();
            svg_of(&Score {
                heading: Heading::default(),
                staves,
                pianos,
                groups: Vec::new(),
                chord_lines: Vec::new(),
                figure_lines: Vec::new(),
                staff_distances: Vec::new(),
                lyrics_places: Vec::new(),
                spacing: NoteSpacing::USUAL,
            })
        }

        /// The score with the only note of its first staff on this one
        fn svg_on_staff(score: &Score, staff: usize) -> String {
            let mut score = score.clone();
            let note = score.staves[0].events[0].clone();
            score.staves[0].events = vec![note.with_staff(staff)];
            svg_of(&score)
        }

        /// The score with a bracket from one of these staves to the other
        fn svg_in_group(score: &Score, first: usize, last: usize) -> String {
            let mut score = score.clone();
            let name = InstrumentName::default();
            let sign = GroupSign::Bracket;
            score.groups.push(StaffGroup { first, last, name, sign, joins_barlines: true });
            svg_of(&score)
        }

        const RASTRAL: diana_rastral_spi::Rastral = diana_rastral_spi::Rastral {
            staff_height_mm: 7.0,
            line_count: 5,
            line_thickness_mm: 0.15,
        };

        fn engraver() -> diana_gfx::Engraver {
            let fonts = diana_gfx::FontGroup {
                music: Box::new(NamedBoxFont),
                text: Box::new(NamedBoxFont),
                bold_text: Box::new(NamedBoxFont),
                italic_text: Box::new(NamedBoxFont),
                bold_italic_text: Box::new(NamedBoxFont),
            };
            diana_gfx::Engraver::new(fonts, 96.0)
        }

        /// A window of 600 by 300 pixels, at 96 to the inch
        const WINDOW: diana_gfx::Paper = diana_gfx::Paper {
            width_mm: 158.75,
            height_mm: 79.375,
            side_margin_mm: 8.0,
            end_margin_mm: 5.0,
        };

        fn svg_of(score: &Score) -> String {
            engraver().score(&RASTRAL, score).map(|drawing| drawing.svg).unwrap_or_default()
        }

        /// Where its pages in a window start, in quarters after its first note
        fn page_starts(score: &Score) -> String {
            let pages = engraver().window_pages(&RASTRAL, score, WINDOW).unwrap_or_default();
            let mut starts: Vec<String> = Vec::new();
            for page in &pages {
                starts.push((page.start / Duration::Quarter.ticks()).to_string());
            }
            starts.join(", ")
        }

        /// How many drawings the score has in a window, and whether they are as large as it
        fn in_window(score: &Score) -> String {
            let pages = engraver().window_pages(&RASTRAL, score, WINDOW).unwrap_or_default();
            let mut size = "as large";
            for page in &pages {
                if (page.width_px - 600.0).abs() > 0.1 || (page.height_px - 300.0).abs() > 0.1 {
                    size = if page.width_px <= 600.0 && page.height_px <= 300.0 {
                        "smaller"
                    } else {
                        "larger"
                    };
                }
            }
            format!("{}, {size}", pages.len())
        }

        /// The page at this place, from 0, on paper that is small enough for short music
        fn page_of(score: &Score, page: usize) -> String {
            let paper = diana_gfx::Paper {
                width_mm: 120.0,
                height_mm: 50.0,
                side_margin_mm: 10.0,
                end_margin_mm: 5.0,
            };
            let pages = engraver().pages(&RASTRAL, score, paper).unwrap_or_default();
            pages.get(page).map(|page| page.svg.clone()).unwrap_or_default()
        }
        """;
}
