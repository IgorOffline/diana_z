//! Which notes a slide plays: half steps from the notes of one event to those of the next
//!
//! They are at the end of the event's time, so that its own notes are heard first and the next ones
//! still start on time

use diana_music::{Event, MidiNote};

/// How long each of these notes is, in seconds, when there is time enough
const HALF_STEP: f64 = 0.05;
/// In a shorter time some of them are left out, so that none is shorter than this
const SHORTEST_STEP: f64 = 0.02;
/// How much of the event's time they take at most
const MOST_TAKEN: f64 = 0.5;

/// From this tick on these notes sound
pub(crate) struct SlideStep {
    pub(crate) at: f64,
    pub(crate) notes: Vec<MidiNote>,
}

/// The steps from `event`, which sounds from one tick to another, to `next`, where a second has so
/// many ticks; none when it does not slide
///
/// The first note goes to the first one there, and so on, as the lines are drawn; those that a tie
/// holds on, `held`, stay
pub(crate) fn slide_steps(
    event: &Event,
    next: Option<&Event>,
    held: &[MidiNote],
    (from, to): (f64, f64),
    ticks_per_second: f64,
) -> Vec<SlideStep> {
    let mut steps: Vec<SlideStep> = Vec::new();
    let Some(next) = next else {
        return steps;
    };
    if !event.slides() {
        return steps;
    }
    // In quarter tones
    let mut starts: Vec<i32> = Vec::new();
    let mut ways: Vec<i32> = Vec::new();
    let mut longest = 0;
    for (index, pitch) in event.pitches().iter().enumerate() {
        let start = pitch.midi_note();
        let mut way = 0;
        if let Some(end) = next.pitches().get(index)
            && !held.contains(&start)
        {
            way = end.midi_note().quarter_tones() - start.quarter_tones();
        }
        starts.push(start.quarter_tones());
        ways.push(way);
        longest = longest.max(way.abs());
    }

    // The last half step, or what is left of one, is the next note itself
    let most_time = MOST_TAKEN * (to - from);
    let most_steps = (most_time / (SHORTEST_STEP * ticks_per_second)) as i32;
    let count = ((longest + 1) / 2 - 1).min(most_steps);
    if count < 1 {
        return steps;
    }
    let length = (HALF_STEP * ticks_per_second).min(most_time / f64::from(count));
    for step in 1..=count {
        let part = f64::from(step) / f64::from(count + 1);
        let mut notes: Vec<MidiNote> = Vec::new();
        for (index, start) in starts.iter().enumerate() {
            let half_steps = (part * f64::from(ways[index]) / 2.0).round() as i32;
            let note = MidiNote::from_quarter_tones(start + 2 * half_steps);
            if !notes.contains(&note) {
                notes.push(note);
            }
        }
        steps.push(SlideStep {
            at: to - length * f64::from(count + 1 - step),
            notes,
        });
    }
    steps
}
