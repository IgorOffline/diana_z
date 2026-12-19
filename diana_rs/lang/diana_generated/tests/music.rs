//! The generated music must mean exactly what its .diana source says

use diana_generated::d_major::d_major_scale;
use diana_generated::practice::practice;
use diana_generated::rhythms::dotted_and_tied;
use diana_music::{Clef, Duration, Event, Key, Length, Letter, Mode, Pitch, Staff, Time};

/// One octave of D major from D3: D3 E3 F#3 G3 A3 B3 C#4
const D_MAJOR: [Pitch; 7] = [
    Pitch::natural(Letter::D, 3),
    Pitch::natural(Letter::E, 3),
    Pitch::sharp(Letter::F, 3),
    Pitch::natural(Letter::G, 3),
    Pitch::natural(Letter::A, 3),
    Pitch::natural(Letter::B, 3),
    Pitch::sharp(Letter::C, 4),
];
/// The top staff plays its seven-bar tune this often, over 84 alternating D3 and D4 quarters
const PASSES: usize = 3;
const OCTAVES: usize = 84;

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

/// The setting both staves of practice share: bass clef, D major, 4/4
fn bass_staff_in_d_major_4_4(events: Vec<Event>) -> Staff {
    Staff {
        clef: Clef::Bass,
        key: Key {
            letter: Letter::D,
            sharp: false,
            mode: Mode::Major,
        },
        time: Time {
            beats: 4,
            beat: Duration::Quarter,
        },
        events,
    }
}

/// The seven bars of the top staff's tune, which practice plays three times
fn tune() -> Vec<Event> {
    let [d3, e3, f_sharp3, g3, a3, b3, c_sharp4] = D_MAJOR;
    let d4 = Pitch::natural(Letter::D, 4);
    let note = |pitch, duration, dots| Event::Note(pitch, Length::new(duration, dots));
    let quarter = |pitch| note(pitch, Duration::Quarter, 0);
    let eighth = |pitch| note(pitch, Duration::Eighth, 0);
    vec![
        quarter(d3),
        quarter(f_sharp3),
        quarter(a3),
        quarter(f_sharp3),
        quarter(g3),
        quarter(b3),
        note(a3, Duration::Half, 0),
        eighth(b3),
        eighth(a3),
        eighth(g3),
        eighth(f_sharp3),
        note(e3, Duration::Half, 0),
        quarter(f_sharp3),
        quarter(a3),
        quarter(d4),
        quarter(c_sharp4),
        note(b3, Duration::Quarter, 1),
        eighth(a3),
        quarter(g3),
        quarter(f_sharp3),
        quarter(e3),
        quarter(g3),
        quarter(f_sharp3),
        quarter(e3),
        note(d3, Duration::Whole, 0),
    ]
}

#[test]
fn practice_is_a_tune_over_octaves_in_d_major_4_4() {
    let score = practice();
    assert_eq!(score.staves.len(), 2);

    let tune = tune().repeat(PASSES);
    let d3_d4 = [Pitch::natural(Letter::D, 3), Pitch::natural(Letter::D, 4)];
    let octaves = quarters(d3_d4.into_iter().cycle().take(OCTAVES));

    assert_eq!(score.staves[0], bass_staff_in_d_major_4_4(tune));
    assert_eq!(score.staves[1], bass_staff_in_d_major_4_4(octaves));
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
