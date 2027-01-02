//! Shows and plays luna/module/rhythm.luna: dots and ties, by eye and by ear

use diana_app::show_and_play;
use diana_env_logger::EnvLogger;
use diana_music::{
    Accidental, Clef, Duration, Event, Heading, Instrument, InstrumentName, Key, Letter, Mode,
    NoteSpacing, Score, Staff, StaffKind, Time, WhenEmpty,
};
use luna_generated::rhythm::dotted_and_tied;

fn main() -> Result<(), String> {
    EnvLogger::install();
    let score = Score {
        heading: Heading::default(),
        staves: vec![bass_staff(dotted_and_tied())],
        pianos: Vec::new(),
        groups: Vec::new(),
        chord_lines: Vec::new(),
        figure_lines: Vec::new(),
        staff_distances: Vec::new(),
        lyrics_places: Vec::new(),
        spacing: NoteSpacing::USUAL,
    };
    show_and_play(&score, &["rhythm"])
}

/// A music block gives only its events: they are low, so the staff starts in the bass clef,
/// and in 4/4 and C major, as Luna takes them when nothing else is said
fn bass_staff(events: Vec<Event>) -> Staff {
    Staff {
        name: InstrumentName::default(),
        kind: StaffKind::Usual,
        when_empty: WhenEmpty::Kept,
        instrument: Instrument::AcousticGrand,
        clef: Clef::BASS,
        key: Key {
            letter: Letter::C,
            accidental: Accidental::Natural,
            mode: Mode::Major,
        },
        time: Time {
            beats: 4,
            beat: Duration::Quarter,
            groups: &[],
        },
        pickup: None,
        verses_over: 0,
        starts_at: None,
        size: 0,
        events,
    }
}
