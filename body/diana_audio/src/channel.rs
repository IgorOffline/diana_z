//! Which MIDI channels each staff has to itself, so that each can have an instrument of its own

use diana_music::{Event, Score, StaffKind, voices};

/// Those that have pitches: all 16 but channel 10, where General MIDI has a drum or cymbal for
/// each number
const PITCHED: [u8; 15] = [0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13, 14, 15];
const DRUM: u8 = 9;

/// The MIDI channels of one staff, or of one line of chord names
///
/// A bend changes all notes on its channel, so a staff with quarter tones has a second channel,
/// which is bent up by a quarter tone, for its raised notes
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Channels {
    pub(crate) usual: u8,
    pub(crate) raised: Option<u8>,
}

impl Channels {
    pub(crate) const DRUMS: Channels = Channels {
        usual: DRUM,
        raised: None,
    };

    pub fn has_raised(self) -> bool {
        self.raised.is_some()
    }
}

/// What is played on one staff, by the voices of any staff
#[derive(Clone, Copy, Default)]
struct Part {
    has_drums: bool,
    has_quarter_tones: bool,
    is_silent: bool,
}

impl Part {
    fn has_pitches(self) -> bool {
        !self.has_drums && !self.is_silent
    }
}

/// The channels of each staff of the score from the top down, and then those of each line of chord
/// names; a row of dynamics plays nothing, and so takes none from the others
///
/// Where there are not enough for all of them, some share theirs and sound like the one whose
/// instrument starts last; a bent channel is never shared with one that is not
pub fn channels(score: &Score) -> Vec<Channels> {
    let mut parts = vec![Part::default(); score.staves.len()];
    for (index, staff) in score.staves.iter().enumerate() {
        parts[index].is_silent = staff.kind == StaffKind::Dynamics;
        for change in staff.transposition_changes() {
            parts[index].has_quarter_tones |= change.middle_c.accidental.is_between_keys();
        }
        for voice in voices(&staff.events, index) {
            add(&mut parts[voice.staff], &voice.events);
        }
    }
    for line in &score.chord_lines {
        let mut part = Part::default();
        add(&mut part, &line.events);
        parts.push(part);
    }

    let mut usual_count = 0;
    let mut raised_count = 0;
    for part in &parts {
        usual_count += usize::from(part.has_pitches());
        raised_count += usize::from(part.has_pitches() && part.has_quarter_tones);
    }
    let (usual, raised) = shared(usual_count, raised_count);
    let mut next_usual = usual.iter().cycle();
    let mut next_raised = raised.iter().cycle();
    let mut channels: Vec<Channels> = Vec::new();
    for part in parts {
        let next = if part.has_pitches() {
            next_usual.next()
        } else {
            None
        };
        let Some(&usual) = next else {
            channels.push(Channels::DRUMS);
            continue;
        };
        let raised = if part.has_quarter_tones {
            next_raised.next().copied()
        } else {
            None
        };
        channels.push(Channels { usual, raised });
    }
    channels
}

fn add(part: &mut Part, events: &[Event]) {
    for event in events {
        part.has_drums |= !event.struck_drums().is_empty();
        part.has_quarter_tones |= event.has_quarter_tones();
    }
}

/// The usual channels, and after them the bent ones, when so many of each are wanted: each kind has
/// its part of them when there are not enough
fn shared(usual_count: usize, raised_count: usize) -> (&'static [u8], &'static [u8]) {
    let wanted = usual_count + raised_count;
    let bent = if wanted <= PITCHED.len() {
        raised_count
    } else if raised_count == 0 {
        0
    } else {
        (PITCHED.len() * raised_count / wanted).max(1)
    };
    PITCHED.split_at(PITCHED.len() - bent)
}
