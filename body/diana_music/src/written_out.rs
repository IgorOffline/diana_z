use crate::{AgainSign, Event, TremoloPlace};

/// The events as they are played, with the music itself in place of each sign to play it again,
/// and every stroke of a tremolo between two notes
pub(crate) fn written_out(events: &[Event]) -> Vec<Event> {
    let mut played: Vec<Event> = Vec::new();
    let mut position = 0;
    let mut voices_end = 0;
    // The strokes of the first note of a tremolo, until the second one comes
    let mut tremolo_start: Vec<Event> = Vec::new();
    for event in events {
        let start = position;
        position += event.ticks();
        if !event.other_voices().is_empty() {
            voices_end = start + event.other_voices_ticks();
        }
        let Some(again) = event.again_sign() else {
            let mut voices: Vec<Vec<Event>> = Vec::new();
            for voice in event.other_voices() {
                voices.push(written_out(voice));
            }
            let event = event.clone().with_other_voices(voices);
            match event.tremolo_place() {
                Some(TremoloPlace::Start) => tremolo_start = event.strokes(),
                Some(TremoloPlace::End) => {
                    for (one, other) in tremolo_start.iter().zip(event.strokes()) {
                        played.push(one.clone());
                        played.push(other);
                    }
                    tremolo_start.clear();
                }
                None => played.push(event),
            }
            continue;
        };
        // The sign in the bar before has played both bars
        if again.sign == AgainSign::TwoBarsEnd {
            continue;
        }
        for mut event in last_pass(&played, again.pass_ticks) {
            // In one of several voices the sign is only for that one
            if start < voices_end {
                event = event.with_other_voices(Vec::new());
            }
            played.push(event);
        }
    }
    played
}

/// The last of these events, which are this long together
fn last_pass(played: &[Event], pass_ticks: u32) -> Vec<Event> {
    let mut first = played.len();
    let mut ticks = 0;
    while first > 0 && ticks < pass_ticks {
        first -= 1;
        ticks += played[first].ticks();
    }
    played[first..].to_vec()
}
