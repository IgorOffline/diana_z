//! Which clefs, signatures, barlines and bar numbers are left out, or only not drawn

use diana_music::{Event, LookSpan, Score, SignLook, StaffKind, StaffSign, StaffSignChange};

use super::Part;

/// How a sign of a staff is drawn
#[derive(Clone, Copy, PartialEq)]
pub(super) enum Look {
    Shown,
    /// It cannot be seen, but has its room
    Hidden,
    /// It has no room either
    Omitted,
    /// It is a barline, and its staff has no lines there: it is as if that staff were not there
    WithoutLines,
}

/// From this tick on a sign is drawn this way
#[derive(Clone, Copy)]
struct LookFrom {
    tick: u32,
    sign: StaffSign,
    look: Look,
}

const OMITTED_TIME: StaffSignChange = StaffSignChange {
    sign: StaffSign::TimeSignature,
    look: SignLook::Omitted,
    span: LookSpan::FromHere,
};

/// The numbers that are only there from where the music asks for them
const OMITTED_NUMBERS: [StaffSignChange; 2] = [
    StaffSignChange {
        sign: StaffSign::InnerNumber,
        look: SignLook::Omitted,
        span: LookSpan::FromHere,
    },
    StaffSignChange {
        sign: StaffSign::LineEndNumber,
        look: SignLook::Omitted,
        span: LookSpan::FromHere,
    },
];

#[derive(Clone)]
pub(super) struct LookMap {
    /// Those of each staff, from its first tick to its last
    staves: Vec<Vec<LookFrom>>,
    /// Those of the bar numbers, which are for all staves
    numbers: Vec<LookFrom>,
    /// For each staff that is only there for a part of the music, which part; None for all others
    passing: Vec<Option<Passing>>,
}

#[derive(Clone, Copy)]
struct SignState {
    is_omitted: bool,
    is_hidden: bool,
}

impl SignState {
    fn set(&mut self, look: SignLook, holds: bool) {
        match look {
            SignLook::Omitted => self.is_omitted = holds,
            SignLook::Hidden => self.is_hidden = holds,
        }
    }

    fn look(self) -> Look {
        if self.is_omitted {
            Look::Omitted
        } else if self.is_hidden {
            Look::Hidden
        } else {
            Look::Shown
        }
    }
}

/// The part of the music that a staff is there for
#[derive(Clone, Copy)]
struct Passing {
    /// None when it is there from the start, which may be inside a bar, after a pickup
    from: Option<u32>,
    to: u32,
}

/// Which part of the music each staff is there for: one that comes later, and one whose music ends
/// before that of the others, unless notes of other staves are still on it
fn passing(parts: &[Part], score: &Score, start: u32) -> Vec<Option<Passing>> {
    let mut ends: Vec<u32> = Vec::new();
    for staff in &score.staves {
        let ticks: u32 = staff.events.iter().map(Event::ticks).sum();
        ends.push(start + ticks);
    }
    let music_end = ends.iter().copied().max().unwrap_or(start);
    let mut last_notes = ends.clone();
    for (part, &part_end) in parts.iter().zip(&ends) {
        for voice in &part.voices {
            // After that there are only the names of chords, which need no staff
            for (tick, placed) in voice.placed.events.range(..part_end) {
                let end = tick + placed.event.ticks();
                last_notes[placed.staff] = last_notes[placed.staff].max(end);
            }
        }
    }
    let mut passing: Vec<Option<Passing>> = Vec::new();
    for (index, staff) in score.staves.iter().enumerate() {
        // A row of dynamics has no lines that could end
        let ends_early = staff.kind != StaffKind::Dynamics
            && last_notes[index] > start
            && last_notes[index] < music_end;
        passing.push(match staff.starts_at {
            Some(from) => Some(Passing {
                from: Some(start + from),
                to: ends[index],
            }),
            None if ends_early => Some(Passing {
                from: None,
                to: last_notes[index],
            }),
            None => None,
        });
    }
    passing
}

impl LookMap {
    pub(super) fn of(parts: &[Part], score: &Score, start: u32) -> LookMap {
        let mut staves: Vec<Vec<LookFrom>> = Vec::new();
        let mut all: Vec<(u32, StaffSignChange)> = Vec::new();
        for (part, staff) in parts.iter().zip(&score.staves) {
            let mut changes = changes(part);
            all.extend(&changes);
            if matches!(staff.kind, StaffKind::Tab(_)) {
                // It shows no lengths either
                changes.retain(|(_, change)| change.sign != StaffSign::TimeSignature);
                changes.insert(0, (0, OMITTED_TIME));
            }
            let mut looks: Vec<LookFrom> = Vec::new();
            for sign in [
                StaffSign::Clef,
                StaffSign::FirstClef,
                StaffSign::KeySignature,
                StaffSign::KeyCancellation,
                StaffSign::TimeSignature,
                StaffSign::BarLine,
                StaffSign::EmptyRest,
                StaffSign::EmptyBarRest,
            ] {
                looks.extend(looks_of(sign, &changes));
            }
            // Lines that stop and start at the same place just go on, in whichever order that is
            changes.sort_by_key(|&(tick, change)| (tick, change.span == LookSpan::UntilHere));
            looks.extend(looks_of(StaffSign::Lines, &changes));
            staves.push(looks);
        }
        for change in OMITTED_NUMBERS {
            all.insert(0, (0, change));
        }
        all.sort_by_key(|&(tick, _)| tick);
        let mut numbers: Vec<LookFrom> = Vec::new();
        for sign in [
            StaffSign::BarNumber,
            StaffSign::LineStartNumber,
            StaffSign::InnerNumber,
            StaffSign::LineEndNumber,
        ] {
            numbers.extend(looks_of(sign, &all));
        }
        let passing = passing(parts, score, start);
        LookMap {
            staves,
            passing,
            numbers,
        }
    }

    pub(super) fn at(&self, staff: usize, sign: StaffSign, tick: u32) -> Look {
        look_at(&self.staves[staff], sign, tick)
    }

    /// Whether this staff is there from this tick on, at least for a while
    pub(super) fn is_there(&self, staff: usize, tick: u32) -> bool {
        self.passing[staff].is_none_or(|part| part.from <= Some(tick) && tick < part.to)
    }

    /// The same at any time between these ticks
    pub(super) fn is_there_between(&self, staff: usize, start: u32, end: u32) -> bool {
        self.passing[staff].is_none_or(|part| part.from < Some(end) && start < part.to)
    }

    pub(super) fn comes_at(&self, staff: usize, tick: u32) -> bool {
        self.passing[staff].is_some_and(|part| part.from == Some(tick))
    }

    /// Where such staves come and go, in no order
    pub(super) fn passing_ticks(&self) -> Vec<u32> {
        let mut ticks: Vec<u32> = Vec::new();
        for part in self.passing.iter().flatten() {
            ticks.extend(part.from);
            ticks.push(part.to);
        }
        ticks
    }

    /// That of a bar number at this place in a line
    pub(super) fn of_number_at(&self, place: StaffSign, tick: u32) -> Look {
        match look_at(&self.numbers, StaffSign::BarNumber, tick) {
            Look::Shown => look_at(&self.numbers, place, tick),
            look => look,
        }
    }
}

fn look_at(looks: &[LookFrom], sign: StaffSign, tick: u32) -> Look {
    let mut now = Look::Shown;
    for look in looks {
        if look.sign == sign && look.tick <= tick {
            now = look.look;
        }
    }
    now
}

/// Every change that the music of this staff asks for, in any voice, in order
fn changes(part: &Part) -> Vec<(u32, StaffSignChange)> {
    let mut changes: Vec<(u32, StaffSignChange)> = Vec::new();
    for voice in &part.voices {
        for (&start, placed) in &voice.placed.events {
            for &change in placed.event.staff_signs() {
                changes.push((start, change));
            }
        }
    }
    changes.sort_by_key(|&(tick, _)| tick);
    changes
}

/// How this sign is drawn after each of the changes, which are in order
fn looks_of(sign: StaffSign, changes: &[(u32, StaffSignChange)]) -> Vec<LookFrom> {
    let mut looks: Vec<LookFrom> = Vec::new();
    let mut from_here = SignState {
        is_omitted: false,
        is_hidden: false,
    };
    for together in changes.chunk_by(|one, other| one.0 == other.0) {
        let tick = together[0].0;
        for (_, change) in together {
            if change.sign == sign && change.span != LookSpan::Here {
                from_here.set(change.look, change.span == LookSpan::FromHere);
            }
        }
        let mut here = from_here;
        for (_, change) in together {
            if change.sign == sign && change.span == LookSpan::Here {
                here.set(change.look, true);
            }
        }
        for (tick, state) in [(tick, here), (tick + 1, from_here)] {
            looks.push(LookFrom {
                tick,
                sign,
                look: state.look(),
            });
        }
    }
    looks
}
