use diana_gfx::Engraver;
use diana_glyph_spi::{Bounds, GlyphSource, Outline};
use diana_music::{Duration, Event, Key, Length, Letter, Mode, Pitch, Time};
use diana_rastral_spi::Rastral;

/// Every glyph is a small box whose path names its code point, so the SVG says what was drawn
struct NamedBoxes;

impl GlyphSource for NamedBoxes {
    fn outline(&self, character: char) -> Option<Outline> {
        Some(Outline {
            svg_path: format!("M0 0 H300 V250 H0 Z glyph-{:X}", character as u32),
            bounds: Bounds {
                x_min: 0.0,
                y_min: 0.0,
                x_max: 300.0,
                y_max: 250.0,
            },
        })
    }

    fn units_per_em(&self) -> f32 {
        1000.0
    }
}

const RASTRAL: Rastral = Rastral {
    staff_height_mm: 7.0,
    line_count: 5,
    line_thickness_mm: 0.15,
};
const FOUR_FOUR: Time = Time {
    beats: 4,
    beat: Duration::Quarter,
};
const C_MAJOR: Key = Key {
    letter: Letter::C,
    sharp: false,
    mode: Mode::Major,
};
const D_MAJOR: Key = Key {
    letter: Letter::D,
    sharp: false,
    mode: Mode::Major,
};
const SHARP: &str = "glyph-E262";
const FLAT: &str = "glyph-E260";
const NATURAL: &str = "glyph-E261";
const DOT: &str = "glyph-E1E7";
const DOTTED_HALF_DOWN: &str = "glyph-E1D4";

fn svg(parts: &[&[Event]]) -> String {
    svg_in(C_MAJOR, parts)
}

fn svg_in(key: Key, parts: &[&[Event]]) -> String {
    svg_in_time(key, FOUR_FOUR, parts)
}

fn svg_in_time(key: Key, time: Time, parts: &[&[Event]]) -> String {
    Engraver::new(NamedBoxes)
        .bass_score(&RASTRAL, parts, key, time)
        .expect("the score can be drawn")
        .svg
}

fn ties(svg: &str) -> usize {
    svg.matches(" Q ").count() / 2
}

fn length(duration: Duration, dots: u8) -> Length {
    Length::new(duration, dots)
}

#[test]
fn a_dotted_note_has_its_dots_and_its_own_glyph() {
    let d3 = Pitch::natural(Letter::D, 3);
    let part = [
        Event::Note(d3, length(Duration::Half, 2)),
        Event::Rest(length(Duration::Eighth, 0)),
    ];
    let svg = svg(&[&part]);
    assert_eq!(svg.matches(DOT).count(), 2);
    assert_eq!(svg.matches(DOTTED_HALF_DOWN).count(), 1);
    assert_eq!(svg.matches("glyph-E4E6").count(), 1, "an eighth rest");
}

#[test]
fn a_tie_is_drawn_once_and_the_sharp_is_not_written_again() {
    let f_sharp3 = Pitch::sharp(Letter::F, 3);
    let half = length(Duration::Half, 0);
    let part = [
        Event::Note(f_sharp3, half),
        Event::TiedNote(f_sharp3, half),
        Event::Note(f_sharp3, half),
    ];
    let svg = svg(&[&part]);
    assert_eq!(ties(&svg), 1);
    assert_eq!(
        svg.matches(SHARP).count(),
        1,
        "the bar keeps the first sharp, then the tie carries it into the next bar"
    );
}

#[test]
fn a_tie_across_two_systems_is_drawn_in_two_halves() {
    let d3 = Pitch::natural(Letter::D, 3);
    let whole = length(Duration::Whole, 0);
    // Four bars fill the first system, so the tie from bar 4 ends in bar 5 on the next one
    let mut part = vec![Event::Note(d3, whole); 3];
    part.push(Event::TiedNote(d3, whole));
    part.push(Event::Note(d3, whole));
    assert_eq!(ties(&svg(&[&part])), 2);
}

#[test]
fn notes_that_start_together_share_a_column() {
    let d3 = Pitch::natural(Letter::D, 3);
    let a3 = Pitch::natural(Letter::A, 3);
    let quarter = length(Duration::Quarter, 0);
    let upper = [Event::Note(a3, length(Duration::Half, 0))];
    let lower = [Event::Note(d3, quarter), Event::Note(d3, quarter)];
    let svg = svg(&[&upper, &lower]);
    let x_of = |glyph: &str| -> Vec<String> {
        svg.split("<path ")
            .filter(|path| path.contains(glyph))
            .map(|path| {
                path.split(['(', ' '])
                    .nth(1)
                    .unwrap_or_default()
                    .to_string()
            })
            .collect()
    };
    let half_x = x_of("glyph-E1D4");
    let quarter_x = x_of("glyph-E1D6");
    assert_eq!(half_x.len(), 1);
    assert_eq!(quarter_x.len(), 2);
    assert_eq!(
        half_x[0], quarter_x[0],
        "the half and the first quarter start together"
    );
    assert_ne!(quarter_x[0], quarter_x[1]);
}

#[test]
fn the_key_signature_is_drawn_on_every_staff_of_every_system() {
    let d3 = Pitch::natural(Letter::D, 3);
    let whole = length(Duration::Whole, 0);
    // Five bars: two systems of two staves, each with D major's two sharps
    let part = vec![Event::Rest(whole); 5];
    assert_eq!(
        svg_in(D_MAJOR, &[&part, &part]).matches(SHARP).count(),
        2 * 2 * 2
    );
    let f_major = Key {
        letter: Letter::F,
        sharp: false,
        mode: Mode::Major,
    };
    let one_bar = [Event::Note(d3, whole)];
    assert_eq!(svg_in(f_major, &[&one_bar]).matches(FLAT).count(), 1);
}

#[test]
fn accidentals_are_written_only_against_the_key_and_last_until_the_barline() {
    let quarter = length(Duration::Quarter, 0);
    let f3 = Pitch::natural(Letter::F, 3);
    let f_sharp3 = Pitch::sharp(Letter::F, 3);
    let part = [
        // Bar 1: F sharp is in D major, F needs a natural once, F sharp then needs its sharp back
        Event::Note(f_sharp3, quarter),
        Event::Note(f3, quarter),
        Event::Note(f3, quarter),
        Event::Note(f_sharp3, quarter),
        // Bar 2: the barline cancels them, so F needs its natural again
        Event::Note(f3, quarter),
    ];
    let svg = svg_in(D_MAJOR, &[&part]);
    let key_signature_sharps = 2;
    assert_eq!(svg.matches(NATURAL).count(), 2);
    assert_eq!(svg.matches(SHARP).count(), key_signature_sharps + 1);
}

#[test]
fn the_time_signature_is_drawn_on_every_staff_of_the_first_system_only() {
    let whole = length(Duration::Whole, 0);
    let four = "glyph-E084";
    // Five bars of 4/4: two systems of two staves, the 4 over 4 only on the first
    let part = vec![Event::Rest(whole); 5];
    assert_eq!(svg(&[&part, &part]).matches(four).count(), 2 * 2);

    let twelve_eight = Time {
        beats: 12,
        beat: Duration::Eighth,
    };
    let dotted_whole = length(Duration::Whole, 1);
    let svg = svg_in_time(C_MAJOR, twelve_eight, &[&[Event::Rest(dotted_whole)]]);
    assert_eq!(svg.matches("glyph-E081").count(), 1, "the 1 of 12");
    assert_eq!(svg.matches("glyph-E082").count(), 1, "the 2 of 12");
    assert_eq!(svg.matches("glyph-E088").count(), 1, "the 8 below");
}

/// Each tie as (start y, control point y): the control point is above the start when it bulges up
fn tie_bulges(svg: &str) -> Vec<(f32, f32)> {
    svg.split("<path d=\"M ")
        .skip(1)
        .filter(|path| path.contains(" Q "))
        .map(|path| {
            let numbers: Vec<f32> = path
                .split([' ', 'Q'])
                .filter_map(|word| word.parse().ok())
                .collect();
            (numbers[1], numbers[3])
        })
        .collect()
}

#[test]
fn stems_go_up_below_the_middle_line_and_down_from_it() {
    let quarter = length(Duration::Quarter, 0);
    let part = [
        Event::Note(Pitch::natural(Letter::C, 3), quarter),
        Event::Note(Pitch::natural(Letter::D, 3), quarter),
        Event::Note(Pitch::natural(Letter::E, 3), quarter),
        Event::Note(Pitch::natural(Letter::F, 3), quarter),
        // Starts bar 2, so it is not cut at a barline
        Event::Note(Pitch::natural(Letter::C, 3), length(Duration::Whole, 0)),
    ];
    let svg = svg(&[&part]);
    assert_eq!(
        svg.matches("glyph-E1D5").count(),
        1,
        "C3 below the middle: stem up"
    );
    assert_eq!(
        svg.matches("glyph-E1D6").count(),
        3,
        "D3 on it, E3 and F3 above: stem down"
    );
    assert_eq!(
        svg.matches("glyph-E1D2").count(),
        1,
        "a whole note has no stem"
    );
}

#[test]
fn ties_curve_away_from_the_stems() {
    let half = length(Duration::Half, 0);
    let low = Pitch::natural(Letter::B, 2);
    let high = Pitch::natural(Letter::F, 3);
    let below = svg(&[&[Event::TiedNote(low, half), Event::Note(low, half)]]);
    let above = svg(&[&[Event::TiedNote(high, half), Event::Note(high, half)]]);
    let [(start, control)] = tie_bulges(&below)[..] else {
        panic!("one tie between the low notes")
    };
    assert!(control < start, "stems up: the tie bulges down");
    let [(start, control)] = tie_bulges(&above)[..] else {
        panic!("one tie between the high notes")
    };
    assert!(control > start, "stems down: the tie bulges up");
}

#[test]
fn a_note_across_the_barline_is_drawn_as_two_tied_notes() {
    let f3 = Pitch::natural(Letter::F, 3);
    let part = [
        Event::Rest(length(Duration::Half, 0)),
        Event::Note(f3, length(Duration::Whole, 0)),
        Event::Rest(length(Duration::Half, 0)),
    ];
    let svg = svg(&[&part]);
    assert_eq!(
        svg.matches("glyph-E1D4").count(),
        2,
        "two half notes, stems down"
    );
    assert_eq!(svg.matches("glyph-E1D2").count(), 0, "no whole note");
    assert_eq!(ties(&svg), 1);
}

/// Each beam as the y of its first corner; beams are the only paths drawn with straight lines
fn beams(svg: &str) -> Vec<f32> {
    svg.split("<path d=\"M ")
        .skip(1)
        .filter(|path| path.contains(" L "))
        .filter_map(|path| path.split(' ').nth(1)?.parse().ok())
        .collect()
}

/// The y of every glyph `code` drawn, from its `translate(x y)`
fn glyph_heights(svg: &str, code: &str) -> Vec<f32> {
    svg.split("<path transform=\"translate(")
        .skip(1)
        .filter(|path| path.contains(code))
        .filter_map(|path| path.split([' ', ')']).nth(1)?.parse().ok())
        .collect()
}

#[test]
fn eighths_in_the_same_beat_are_beamed_and_a_lone_one_keeps_its_flag() {
    let d3 = Pitch::natural(Letter::D, 3);
    let eighth = length(Duration::Eighth, 0);
    let part = [
        Event::Note(d3, eighth),
        Event::Note(d3, eighth),
        Event::Rest(length(Duration::Quarter, 0)),
        // Alone in beat 3, after a rest that breaks the beat
        Event::Rest(eighth),
        Event::Note(d3, eighth),
        Event::Rest(length(Duration::Quarter, 0)),
    ];
    let svg = svg(&[&part]);
    assert_eq!(beams(&svg).len(), 1, "one beam over the first beat");
    assert_eq!(
        svg.matches("glyph-E0A4").count(),
        2,
        "beamed notes are bare noteheads"
    );
    assert_eq!(
        svg.matches("glyph-E1D8").count(),
        1,
        "the lone eighth keeps its flag"
    );
}

#[test]
fn sixteenths_get_a_second_beam_and_a_lone_one_a_short_one() {
    let d3 = Pitch::natural(Letter::D, 3);
    let sixteenth = length(Duration::Sixteenth, 0);
    let four = [Event::Note(d3, sixteenth); 4];
    assert_eq!(beams(&svg(&[&four])).len(), 2, "primary and secondary");
    let dotted = [
        Event::Note(d3, length(Duration::Eighth, 1)),
        Event::Note(d3, sixteenth),
    ];
    assert_eq!(
        beams(&svg(&[&dotted])).len(),
        2,
        "primary and a partial beam"
    );
}

#[test]
fn a_beamed_group_turns_its_stems_by_its_farthest_note() {
    let eighth = length(Duration::Eighth, 0);
    let b2 = Pitch::natural(Letter::B, 2);
    let e3 = Pitch::natural(Letter::E, 3);
    let g3 = Pitch::natural(Letter::G, 3);
    // B2 is two steps below the middle line, E3 one above: stems up, beam above the heads
    let up = svg(&[&[Event::Note(b2, eighth), Event::Note(e3, eighth)]]);
    let heads = glyph_heights(&up, "glyph-E0A4");
    let beam = beams(&up)[0];
    assert!(
        heads.iter().all(|&head| beam > head),
        "{beam} above {heads:?}"
    );
    // G3 is three steps above: stems down, beam below the heads
    let down = svg(&[&[Event::Note(b2, eighth), Event::Note(g3, eighth)]]);
    let heads = glyph_heights(&down, "glyph-E0A4");
    let beam = beams(&down)[0];
    assert!(
        heads.iter().all(|&head| beam < head),
        "{beam} below {heads:?}"
    );
}

fn eighths(count: usize) -> Vec<Event> {
    vec![Event::Note(Pitch::natural(Letter::D, 3), length(Duration::Eighth, 0)); count]
}

#[test]
fn four_eighths_filling_half_a_bar_share_one_beam() {
    let half = |duration| Event::Note(Pitch::natural(Letter::D, 3), length(duration, 0));
    // Beats 1-2 and 3-4 of 4/4
    assert_eq!(beams(&svg(&[&eighths(8)])).len(), 2);
    // A whole bar of 2/4
    let two_four = Time {
        beats: 2,
        beat: Duration::Quarter,
    };
    assert_eq!(
        beams(&svg_in_time(C_MAJOR, two_four, &[&eighths(4)])).len(),
        1
    );
    // From beat 2 the four would cross the middle of the bar: a beam per beat
    let mut from_beat_two = vec![half(Duration::Quarter)];
    from_beat_two.extend(eighths(4));
    from_beat_two.push(half(Duration::Quarter));
    assert_eq!(beams(&svg(&[&from_beat_two])).len(), 2);
}

#[test]
fn only_plain_eighths_are_beamed_across_the_beat() {
    let d3 = Pitch::natural(Letter::D, 3);
    let eighth = length(Duration::Eighth, 0);
    let sixteenth = length(Duration::Sixteenth, 0);
    let mixed = [
        Event::Note(d3, eighth),
        Event::Note(d3, eighth),
        Event::Note(d3, sixteenth),
        Event::Note(d3, sixteenth),
        Event::Note(d3, eighth),
        Event::Rest(length(Duration::Half, 0)),
    ];
    // A beam over beat 1; over beat 2 a primary and a second beam
    assert_eq!(beams(&svg(&[&mixed])).len(), 3);
    let three_four = Time {
        beats: 3,
        beat: Duration::Quarter,
    };
    assert_eq!(
        beams(&svg_in_time(C_MAJOR, three_four, &[&eighths(6)])).len(),
        3
    );
}
