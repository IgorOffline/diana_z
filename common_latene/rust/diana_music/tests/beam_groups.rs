use diana_music::{Duration, Event, Length, Letter, Pitch, Time, beam_groups};

const D3: Pitch = Pitch::natural(Letter::D, 3);

fn time(beats: u32, beat: Duration) -> Time {
    Time { beats, beat }
}

fn note(duration: Duration, dots: u8) -> Event {
    Event::Note(D3, Length::new(duration, dots))
}

fn eighths(count: usize) -> Vec<Event> {
    vec![note(Duration::Eighth, 0); count]
}

#[test]
fn eighths_in_one_beat_are_grouped_and_a_rest_or_lone_one_is_not() {
    let part = [
        note(Duration::Eighth, 0),
        note(Duration::Eighth, 0),
        note(Duration::Quarter, 0),
        Event::Rest(Length::new(Duration::Eighth, 0)),
        note(Duration::Eighth, 0),
        note(Duration::Quarter, 0),
    ];
    assert_eq!(beam_groups(&part, time(4, Duration::Quarter)), vec![0..2]);
}

#[test]
fn four_plain_eighths_fill_a_half_bar_of_four_four_or_a_bar_of_two_four() {
    assert_eq!(
        beam_groups(&eighths(8), time(4, Duration::Quarter)),
        vec![0..4, 4..8]
    );
    assert_eq!(
        beam_groups(&eighths(4), time(2, Duration::Quarter)),
        vec![0..4]
    );
    let mut from_beat_two = vec![note(Duration::Quarter, 0)];
    from_beat_two.extend(eighths(4));
    assert_eq!(
        beam_groups(&from_beat_two, time(4, Duration::Quarter)),
        vec![1..3, 3..5]
    );
}

#[test]
fn sixteenths_and_dotted_notes_stay_within_their_beat() {
    let part = [
        note(Duration::Eighth, 1),
        note(Duration::Sixteenth, 0),
        note(Duration::Sixteenth, 0),
        note(Duration::Sixteenth, 0),
        note(Duration::Eighth, 0),
    ];
    assert_eq!(
        beam_groups(&part, time(4, Duration::Quarter)),
        vec![0..2, 2..5]
    );
}

#[test]
fn compound_and_odd_meters_group_by_their_own_beat() {
    // 6/8: a dotted quarter at a time
    assert_eq!(
        beam_groups(&eighths(6), time(6, Duration::Eighth)),
        vec![0..3, 3..6]
    );
    // 3/4: a quarter at a time, never across the bar's three beats
    assert_eq!(
        beam_groups(&eighths(6), time(3, Duration::Quarter)),
        vec![0..2, 2..4, 4..6]
    );
}

#[test]
fn a_note_that_runs_out_of_its_beat_is_not_beamed() {
    // The dotted eighth starts on the off-beat and runs into beat 2:
    // it and the eighth before it stand alone,
    // and the sixteenth and eighth after it share beat 2
    let part = [
        note(Duration::Eighth, 0),
        note(Duration::Eighth, 1),
        note(Duration::Sixteenth, 0),
        note(Duration::Eighth, 0),
    ];
    assert_eq!(beam_groups(&part, time(2, Duration::Quarter)), vec![2..4]);
}
