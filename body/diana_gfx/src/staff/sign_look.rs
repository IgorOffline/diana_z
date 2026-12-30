//! Which clefs, signatures, barlines and bar numbers are left out, or only not drawn

use diana_music::{LookSpan, SignLook, StaffSign, StaffSignChange};

use super::Part;

/// How a sign of a staff is drawn
#[derive(Clone, Copy, PartialEq)]
pub(super) enum Look {
    Shown,
    /// It cannot be seen, but has its room
    Hidden,
    /// It has no room either
    Omitted,
}

/// From this tick on a sign is drawn this way
#[derive(Clone, Copy)]
struct LookFrom {
    tick: u32,
    sign: StaffSign,
    look: Look,
}

/// The looks of all signs of a score
#[derive(Clone)]
pub(super) struct LookMap {
    /// Those of each staff, from its first tick to its last
    staves: Vec<Vec<LookFrom>>,
    /// Those of the bar numbers, which are for all staves
    numbers: Vec<LookFrom>,
}

/// What holds for one sign at some place in the music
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

impl LookMap {
    pub(super) fn of(parts: &[Part]) -> LookMap {
        let mut staves: Vec<Vec<LookFrom>> = Vec::new();
        let mut all: Vec<(u32, StaffSignChange)> = Vec::new();
        for part in parts {
            let changes = changes(part);
            let mut looks: Vec<LookFrom> = Vec::new();
            for sign in [
                StaffSign::Clef,
                StaffSign::KeySignature,
                StaffSign::KeyCancellation,
                StaffSign::TimeSignature,
                StaffSign::BarLine,
            ] {
                looks.extend(looks_of(sign, &changes));
            }
            staves.push(looks);
            all.extend(changes);
        }
        all.sort_by_key(|&(tick, _)| tick);
        LookMap {
            staves,
            numbers: looks_of(StaffSign::BarNumber, &all),
        }
    }

    /// How this sign is drawn on this staff at this tick
    pub(super) fn at(&self, staff: usize, sign: StaffSign, tick: u32) -> Look {
        look_at(&self.staves[staff], sign, tick)
    }

    pub(super) fn of_number_at(&self, tick: u32) -> Look {
        look_at(&self.numbers, StaffSign::BarNumber, tick)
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
