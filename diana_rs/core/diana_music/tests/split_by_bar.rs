use diana_music::{Duration, Event, Length, Letter, Pitch, Time, split_by_bar};

const D3: Pitch = Pitch::natural(Letter::D, 3);
const FOUR_FOUR: Time = Time {
    beats: 4,
    beat: Duration::Quarter,
};

fn length(duration: Duration, dots: u8) -> Length {
    Length::new(duration, dots)
}

#[test]
fn notes_inside_their_bar_are_left_alone() {
    let quarter = length(Duration::Quarter, 0);
    let part = vec![Event::Note(D3, quarter); 8];
    assert_eq!(split_by_bar(&part, FOUR_FOUR), part);
}

#[test]
fn a_note_across_the_barline_becomes_tied_notes() {
    let half = length(Duration::Half, 0);
    let part = [
        Event::Note(D3, half),
        Event::Note(D3, length(Duration::Whole, 0)),
    ];
    assert_eq!(
        split_by_bar(&part, FOUR_FOUR),
        vec![
            Event::Note(D3, half),
            Event::TiedNote(D3, half),
            Event::Note(D3, half),
        ]
    );
}

#[test]
fn each_piece_uses_the_fewest_written_lengths() {
    // A dotted half on beat 3: half in this bar, quarter in the next
    let quarter = length(Duration::Quarter, 0);
    let part = [
        Event::Rest(length(Duration::Half, 0)),
        Event::Note(D3, length(Duration::Half, 1)),
        Event::Rest(quarter),
        Event::Rest(length(Duration::Half, 0)),
    ];
    assert_eq!(
        split_by_bar(&part, FOUR_FOUR)[1..3],
        [
            Event::TiedNote(D3, length(Duration::Half, 0)),
            Event::Note(D3, quarter),
        ]
    );
}

#[test]
fn a_note_longer_than_a_bar_is_cut_at_every_barline() {
    let two_four = Time {
        beats: 2,
        beat: Duration::Quarter,
    };
    let half = length(Duration::Half, 0);
    let part = [Event::Note(D3, length(Duration::Whole, 1))];
    assert_eq!(
        split_by_bar(&part, two_four),
        vec![
            Event::TiedNote(D3, half),
            Event::TiedNote(D3, half),
            Event::Note(D3, half),
        ]
    );
}

#[test]
fn a_tied_note_stays_tied_on_and_rests_split_without_ties() {
    let quarter = length(Duration::Quarter, 0);
    let half = length(Duration::Half, 0);
    let whole = length(Duration::Whole, 0);
    let part = [
        Event::Rest(half),
        Event::TiedNote(D3, whole),
        Event::Note(D3, quarter),
        // Starts on beat 4 of bar 2: a quarter rest there, a dotted half rest in bar 3
        Event::Rest(whole),
    ];
    assert_eq!(
        split_by_bar(&part, FOUR_FOUR),
        vec![
            Event::Rest(half),
            Event::TiedNote(D3, half),
            Event::TiedNote(D3, half),
            Event::Note(D3, quarter),
            Event::Rest(quarter),
            Event::Rest(length(Duration::Half, 1)),
        ]
    );
}

#[test]
fn a_piece_that_cannot_be_written_keeps_the_event_whole() {
    // Nine double-dotted sixteenths (7/64 each) end 1/64 before the barline
    let double_dotted_sixteenth = length(Duration::Sixteenth, 2);
    let mut part = vec![Event::Note(D3, double_dotted_sixteenth); 10];
    part.push(Event::Rest(length(Duration::Whole, 0)));
    let split = split_by_bar(&part, FOUR_FOUR);
    assert_eq!(
        split[..10],
        part[..10],
        "the tenth one would need a 1/64 piece"
    );
}

#[test]
fn a_note_across_the_middle_of_a_four_four_bar_is_cut_there() {
    let quarter = length(Duration::Quarter, 0);
    let part = [
        Event::Note(D3, quarter),
        Event::Note(D3, length(Duration::Half, 0)),
        Event::Note(D3, quarter),
    ];
    assert_eq!(
        split_by_bar(&part, FOUR_FOUR),
        vec![
            Event::Note(D3, quarter),
            Event::TiedNote(D3, quarter),
            Event::Note(D3, quarter),
            Event::Note(D3, quarter),
        ]
    );
}

#[test]
fn a_note_that_starts_the_bar_may_pass_its_middle() {
    let part = [
        Event::Note(D3, length(Duration::Half, 1)),
        Event::Rest(length(Duration::Quarter, 0)),
        Event::Note(D3, length(Duration::Whole, 0)),
    ];
    assert_eq!(split_by_bar(&part, FOUR_FOUR), part);
}

#[test]
fn the_middle_of_two_four_and_six_eight_is_kept_clear_too() {
    let eighth = length(Duration::Eighth, 0);
    let quarter = length(Duration::Quarter, 0);
    let two_four = Time {
        beats: 2,
        beat: Duration::Quarter,
    };
    let syncopated = [
        Event::Note(D3, eighth),
        Event::Note(D3, quarter),
        Event::Note(D3, eighth),
    ];
    assert_eq!(
        split_by_bar(&syncopated, two_four),
        vec![
            Event::Note(D3, eighth),
            Event::TiedNote(D3, eighth),
            Event::Note(D3, eighth),
            Event::Note(D3, eighth),
        ]
    );

    let six_eight = Time {
        beats: 6,
        beat: Duration::Eighth,
    };
    // Two eighths, then a quarter over the middle (after three eighths), then two eighths
    let part = [
        Event::Note(D3, eighth),
        Event::Note(D3, eighth),
        Event::Note(D3, quarter),
        Event::Note(D3, eighth),
        Event::Note(D3, eighth),
    ];
    assert_eq!(
        split_by_bar(&part, six_eight)[2..4],
        [Event::TiedNote(D3, eighth), Event::Note(D3, eighth)]
    );
}

#[test]
fn bars_with_an_odd_number_of_beats_are_only_cut_at_barlines() {
    let quarter = length(Duration::Quarter, 0);
    let half = length(Duration::Half, 0);
    let three_four = Time {
        beats: 3,
        beat: Duration::Quarter,
    };
    let seven_four = Time {
        beats: 7,
        beat: Duration::Quarter,
    };
    let part = [Event::Note(D3, quarter), Event::Note(D3, half)];
    assert_eq!(split_by_bar(&part, three_four), part);
    let part = [
        Event::Note(D3, quarter),
        Event::Note(D3, quarter),
        Event::Note(D3, length(Duration::Whole, 0)),
        Event::Note(D3, quarter),
    ];
    assert_eq!(split_by_bar(&part, seven_four), part);
}
