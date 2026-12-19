//! The generated music must mean exactly what main.rs used to hard-code

use diana_generated::d_major::d_major_scale;
use diana_generated::practice::practice;
use diana_generated::rhythms::dotted_and_tied;
use diana_music::{Clef, Duration, Event, Key, Length, Letter, Mode, Pitch, Staff, Time};

/// The scale main.rs used to build by hand: D3 E3 F#3 G3 A3 B3 C#4
const D_MAJOR: [Pitch; 7] = [
    Pitch::natural(Letter::D, 3),
    Pitch::natural(Letter::E, 3),
    Pitch::sharp(Letter::F, 3),
    Pitch::natural(Letter::G, 3),
    Pitch::natural(Letter::A, 3),
    Pitch::natural(Letter::B, 3),
    Pitch::sharp(Letter::C, 4),
];
const PASSES: usize = 12;

fn quarters(pitches: impl IntoIterator<Item = Pitch>) -> Vec<Event> {
    pitches
        .into_iter()
        .map(|pitch| Event::Note(pitch, Length::new(Duration::Quarter, 0)))
        .collect()
}

#[test]
fn d_major_scale_is_one_octave_of_d_major() {
    assert_eq!(d_major_scale(), quarters(D_MAJOR));
}

/// What main.rs used to hard-code around the parts: bass clef, D major, 7 quarter notes a bar
fn bass_staff_in_d_major_7_4(events: Vec<Event>) -> Staff {
    Staff {
        clef: Clef::Bass,
        key: Key {
            letter: Letter::D,
            sharp: false,
            mode: Mode::Major,
        },
        time: Time {
            beats: 7,
            beat: Duration::Quarter,
        },
        events,
    }
}

#[test]
fn practice_is_two_staves_scale_and_octaves() {
    let score = practice();
    assert_eq!(score.staves.len(), 2);

    let scale = quarters(D_MAJOR.iter().copied().cycle().take(D_MAJOR.len() * PASSES));
    let d3_d4 = [Pitch::natural(Letter::D, 3), Pitch::natural(Letter::D, 4)];
    let octaves = quarters(d3_d4.into_iter().cycle().take(scale.len()));

    assert_eq!(score.staves[0], bass_staff_in_d_major_7_4(scale));
    assert_eq!(score.staves[1], bass_staff_in_d_major_7_4(octaves));
}

#[test]
fn rhythms_has_dots_a_tie_across_the_bar_and_relative_octaves() {
    let d3 = Pitch::natural(Letter::D, 3);
    let e3 = Pitch::natural(Letter::E, 3);
    let f_sharp3 = Pitch::sharp(Letter::F, 3);
    let g3 = Pitch::natural(Letter::G, 3);
    let a3 = Pitch::natural(Letter::A, 3);
    let b3 = Pitch::natural(Letter::B, 3);
    let c_sharp4 = Pitch::sharp(Letter::C, 4);
    let quarter = Length::new(Duration::Quarter, 0);
    assert_eq!(
        dotted_and_tied(),
        vec![
            Event::Note(d3, Length::new(Duration::Quarter, 1)),
            Event::Note(e3, Length::new(Duration::Eighth, 0)),
            Event::TiedNote(f_sharp3, Length::new(Duration::Half, 0)),
            Event::Note(f_sharp3, quarter),
            Event::Note(g3, quarter),
            Event::Note(a3, quarter),
            Event::Note(b3, quarter),
            Event::Note(c_sharp4, Length::new(Duration::Whole, 0)),
        ]
    );
}
