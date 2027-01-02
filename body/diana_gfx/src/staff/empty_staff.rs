//! Which staves are left out of a system, as they have nothing but rests there

use diana_music::{Event, Score, StaffKind, StaffSign, WhenEmpty};

use super::group::StaffRange;
use super::part::{Part, Voice};
use super::sign_look::Look;
use super::system::System;

/// What a staff of the score is in one system
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub(super) enum StaffRole {
    /// It has lines, a clef and all else
    Staff,
    /// It has no lines, but its dynamics and words are drawn in a row
    Signs,
    /// It is left out, with all but its lyrics and chord names
    LeftOut,
}

/// What the score says about its empty staves
#[derive(Clone)]
pub(super) struct EmptyStaffMap {
    kinds: Vec<StaffKind>,
    when_empty: Vec<WhenEmpty>,
    /// The pianos whose staves are only left out together
    pianos: Vec<StaffRange>,
}

impl EmptyStaffMap {
    pub(super) fn of(score: &Score) -> EmptyStaffMap {
        let mut map = EmptyStaffMap {
            kinds: Vec::new(),
            when_empty: Vec::new(),
            pianos: Vec::new(),
        };
        for staff in &score.staves {
            map.kinds.push(staff.kind);
            map.when_empty.push(staff.when_empty);
        }
        for piano in &score.pianos {
            if piano.stays_together {
                map.pianos.push(StaffRange {
                    first: piano.first,
                    last: piano.last,
                });
            }
        }
        map
    }

    /// The role of each staff when none is left out
    pub(super) fn all_roles(&self) -> Vec<StaffRole> {
        let mut roles: Vec<StaffRole> = Vec::new();
        for kind in &self.kinds {
            roles.push(match kind {
                StaffKind::Dynamics => StaffRole::Signs,
                _ => StaffRole::Staff,
            });
        }
        roles
    }

    /// The role of each staff in this system, whose music and that of the system before are in
    /// `parts`; where all staves are empty none is left out
    pub(super) fn roles(&self, system: &System, parts: &[Part]) -> Vec<StaffRole> {
        let mut can_go: Vec<bool> = Vec::new();
        for (staff, when_empty) in self.when_empty.iter().enumerate() {
            let may_go = match when_empty {
                WhenEmpty::Kept => false,
                WhenEmpty::LeftOut => system.index > 0,
                WhenEmpty::LeftOutAtStartToo => true,
            };
            let is_there = system
                .looks
                .is_there_between(staff, system.start, system.end);
            can_go.push(!is_there || may_go && !has_music(system, parts, staff));
        }
        for piano in &self.pianos {
            let staves = piano.first..=piano.last;
            let mut goes = true;
            for staff in staves.clone() {
                goes &= can_go[staff] && !has_words(system, &parts[staff]);
            }
            can_go[staves].fill(goes);
        }
        let mut all = self.all_roles();
        for (staff, role) in all.iter_mut().enumerate() {
            if !system
                .looks
                .is_there_between(staff, system.start, system.end)
            {
                *role = StaffRole::LeftOut;
            }
        }
        let mut roles = all.clone();
        for (role, can_go) in roles.iter_mut().zip(can_go) {
            if can_go && *role == StaffRole::Staff {
                *role = StaffRole::LeftOut;
            }
        }
        if roles.contains(&StaffRole::Staff) {
            roles
        } else {
            all
        }
    }
}

/// Whether anything in this system keeps the staff there: notes, also those of a voice that visits
/// it, percent signs and dynamics, but not a fermata or words over a rest, nor usually the rest
fn has_music(system: &System, parts: &[Part], staff: usize) -> bool {
    let from = system.bars[0].start;
    for (index, part) in parts.iter().enumerate() {
        for voice in &part.voices {
            let mut events = voice.placed.events.range(from..system.end);
            for (&tick, placed) in events.clone() {
                let event = &placed.event;
                let counts = is_music(event) || keeps_staff(system, staff, tick, event);
                if placed.staff == staff && counts {
                    return true;
                }
            }
            let first = events.next().map(|(_, placed)| placed);
            let on = first.map_or(index, |placed| placed.staff);
            let ends_at_once = first.is_some_and(|placed| placed.event.ends_hairpin());
            if on == staff && voice.hairpin.is_some() && !ends_at_once {
                return true;
            }
        }
    }
    false
}

/// Whether it is a rest where the music asks that such rests keep the staff there
fn keeps_staff(system: &System, staff: usize, tick: u32, event: &Event) -> bool {
    if !event.is_rest() || event.is_skip() {
        return false;
    }
    let sign = if event.fills_bar() {
        StaffSign::EmptyBarRest
    } else {
        StaffSign::EmptyRest
    };
    system.looks.at(staff, sign, tick) == Look::Omitted
}

fn is_music(event: &Event) -> bool {
    let is_played = !event.is_rest() || event.again_sign().is_some();
    if is_played || has_dynamic(event) {
        return true;
    }
    if event.grace().is_some() || event.after_grace().is_some() {
        return true;
    }
    event.laters().iter().any(|later| has_dynamic(&later.marks))
}

fn has_dynamic(event: &Event) -> bool {
    event.has_dynamic() || event.hairpin().is_some() || event.hairpin_word().is_some()
}

/// Whether the lyrics, chord names or figured bass of this staff have something in this system
fn has_words(system: &System, part: &Part) -> bool {
    !part.figure_ticks(system.start, system.end).is_empty()
        || part
            .voices
            .iter()
            .any(|voice| voice_has_words(system, voice))
}

fn voice_has_words(system: &System, voice: &Voice) -> bool {
    let from = system.bars[0].start;
    for (_, placed) in voice.placed.events.range(from..system.end) {
        let event = &placed.event;
        let has_later = event
            .laters()
            .iter()
            .any(|later| !later.marks.syllables().is_empty());
        if event.chord_label().is_some() || !event.syllables().is_empty() || has_later {
            return true;
        }
    }
    false
}
