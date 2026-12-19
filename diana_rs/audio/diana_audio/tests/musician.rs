use std::sync::{Arc, Mutex};
use std::time::Duration as WallClock;

use diana_audio::{MidiPlayer, Musician};
use diana_clock_spi::Waiter;
use diana_midi_spi::MidiSink;
use diana_music::{Duration, Event, Length, Letter, Pitch, Time};

const NOTE_ON: u8 = 0x90;
const NOTE_OFF: u8 = 0x80;
const D3: u8 = 50;
const E3: u8 = 52;
const F_SHARP3: u8 = 54;

/// Keeps what is sent on MIDI channel 1 as (status, note number)
#[derive(Clone, Default)]
struct Recorder(Arc<Mutex<Vec<(u8, u8)>>>);

impl MidiSink for Recorder {
    fn send(&mut self, message: &[u8]) -> Result<(), String> {
        let channel = message[0] & 0x0F;
        if channel == 0 {
            self.0.lock().unwrap().push((message[0] & 0xF0, message[1]));
        }
        Ok(())
    }
}

/// Never sleeps: keeps every moment the musician waits for, then lets it go on
#[derive(Default)]
struct Clock(Vec<WallClock>);

impl Waiter for Clock {
    fn wait_until(&mut self, since_start: WallClock) -> bool {
        self.0.push(since_start);
        true
    }
}

fn quarters(count: f32) -> WallClock {
    let quarter_at_72_per_minute = 60.0 / 72.0;
    WallClock::from_secs_f32(quarter_at_72_per_minute * count)
}

fn length(duration: Duration, dots: u8) -> Length {
    Length::new(duration, dots)
}

#[test]
fn dots_last_longer_ties_are_held_and_rests_are_silent() {
    let d3 = Pitch::natural(Letter::D, 3);
    let e3 = Pitch::natural(Letter::E, 3);
    let f_sharp3 = Pitch::sharp(Letter::F, 3);
    let events = vec![
        Event::Note(d3, length(Duration::Quarter, 1)),
        Event::Note(e3, length(Duration::Eighth, 0)),
        Event::TiedNote(f_sharp3, length(Duration::Half, 0)),
        Event::Note(f_sharp3, length(Duration::Quarter, 0)),
        Event::Rest(length(Duration::Quarter, 0)),
    ];
    let time = Time {
        beats: 4,
        beat: Duration::Quarter,
    };
    let recorder = Recorder::default();
    let musician = Musician::new(
        "test",
        events,
        time,
        MidiPlayer::new(Some(recorder.clone())),
    );
    assert!(musician.duration().abs_diff(quarters(6.0)) < WallClock::from_micros(10));

    let mut clock = Clock::default();
    musician.play(&mut clock);

    // F#3 is struck once and held through the tie, then released by the rest
    assert_eq!(
        *recorder.0.lock().unwrap(),
        vec![
            (NOTE_ON, D3),
            (NOTE_OFF, D3),
            (NOTE_ON, E3),
            (NOTE_OFF, E3),
            (NOTE_ON, F_SHARP3),
            (NOTE_OFF, F_SHARP3),
        ]
    );
    // Each event ends at its place: 1.5, 2, 4, 5 and 6 quarters in
    let expected = [1.5, 2.0, 4.0, 5.0, 6.0].map(quarters);
    assert_eq!(clock.0.len(), expected.len());
    for (waited, expected) in clock.0.iter().zip(expected) {
        assert!(
            waited.abs_diff(expected) < WallClock::from_micros(10),
            "{waited:?} vs {expected:?}"
        );
    }
}

#[test]
fn a_stopped_musician_still_releases_its_note() {
    struct Stop;
    impl Waiter for Stop {
        fn wait_until(&mut self, _: WallClock) -> bool {
            false
        }
    }
    let quarter = length(Duration::Quarter, 0);
    let events = vec![
        Event::Note(Pitch::natural(Letter::D, 3), quarter),
        Event::Note(Pitch::natural(Letter::E, 3), quarter),
    ];
    let time = Time {
        beats: 4,
        beat: Duration::Quarter,
    };
    let recorder = Recorder::default();
    Musician::new(
        "test",
        events,
        time,
        MidiPlayer::new(Some(recorder.clone())),
    )
    .play(&mut Stop);
    assert_eq!(
        *recorder.0.lock().unwrap(),
        vec![(NOTE_ON, D3), (NOTE_OFF, D3)]
    );
}
