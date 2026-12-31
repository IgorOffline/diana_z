//! Which different notes of two voices share one place

use diana_music::{MergeChange, MergeKind};

use super::Part;

/// What may be different about two notes at the same height that share one place
#[derive(Clone, Copy, Default)]
pub(super) struct Merging {
    pub(super) heads: bool,
    pub(super) dots: bool,
}

impl Merging {
    fn change(&mut self, change: MergeChange) {
        match change.kind {
            MergeKind::DifferentHeads => self.heads = change.is_on,
            MergeKind::DifferentDots => self.dots = change.is_on,
        }
    }
}

/// What holds for each staff from which tick on, in order
#[derive(Clone)]
pub(super) struct MergeMap {
    staves: Vec<Vec<(u32, Merging)>>,
}

impl MergeMap {
    pub(super) fn of(parts: &[Part]) -> MergeMap {
        let mut staves: Vec<Vec<(u32, Merging)>> = Vec::new();
        for part in parts {
            staves.push(merges_of(&changes(part)));
        }
        MergeMap { staves }
    }

    /// What holds on this staff at this tick
    pub(super) fn at(&self, staff: usize, tick: u32) -> Merging {
        let mut now = Merging::default();
        for &(start, merging) in &self.staves[staff] {
            if start <= tick {
                now = merging;
            }
        }
        now
    }
}

/// Every change that the music of this staff asks for, in any voice, in order
fn changes(part: &Part) -> Vec<(u32, MergeChange)> {
    let mut changes: Vec<(u32, MergeChange)> = Vec::new();
    for voice in &part.voices {
        for (&start, placed) in &voice.placed.events {
            for &change in placed.event.merges() {
                changes.push((start, change));
            }
        }
    }
    changes.sort_by_key(|&(tick, _)| tick);
    changes
}

fn merges_of(changes: &[(u32, MergeChange)]) -> Vec<(u32, Merging)> {
    let mut merges: Vec<(u32, Merging)> = Vec::new();
    let mut from_here = Merging::default();
    for together in changes.chunk_by(|one, other| one.0 == other.0) {
        let tick = together[0].0;
        for &(_, change) in together {
            if !change.is_once {
                from_here.change(change);
            }
        }
        let mut here = from_here;
        for &(_, change) in together {
            if change.is_once {
                here.change(change);
            }
        }
        merges.push((tick, here));
        merges.push((tick + 1, from_here));
    }
    merges
}
