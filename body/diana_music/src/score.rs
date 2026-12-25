use crate::tempo_change::tempo_changes;
use crate::unfolded::unfolded;
use crate::{InstrumentName, Meter, Staff, TempoChange};

/// The staves for the two hands of one pianist, or for more than two: a brace joins them, and so do
/// their barlines
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct PianoStaff {
    /// The place of its top staff among those of the score: 0 for the highest one
    pub first: usize,
    /// The place of its bottom staff
    pub last: usize,
    /// For all of its staves, which may have names of their own
    pub name: InstrumentName,
}

/// Staves played at the same time
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Score {
    pub title: Option<String>,
    pub composer: Option<String>,
    pub staves: Vec<Staff>,
    /// From the top down; a staff is in one of them at most
    pub pianos: Vec<PianoStaff>,
}

impl Score {
    /// The meter of all staves: whichever staff a time signature is written in, it is for all of
    /// them; None when there are no staves or when they do not agree
    pub fn meter(&self) -> Option<Meter> {
        let mut shared = self.staves.first()?.meter();
        for staff in &self.staves[1..] {
            let meter = staff.meter();
            if meter.time != shared.time || meter.pickup != shared.pickup {
                return None;
            }
            shared.changes.extend(meter.changes);
        }
        // At the same position those with a time signature come first
        let mut all = shared.changes;
        all.sort_by_key(|change| (change.position, !change.is_written));
        shared.changes = Vec::new();
        let mut time = shared.time;
        for mut change in all {
            if let Some(last) = shared.changes.last()
                && last.position == change.position
            {
                if change.is_written && change.time != last.time {
                    return None;
                }
                continue;
            }
            if !change.is_written {
                // Another staff may have changed it
                change.time = time;
            }
            time = change.time;
            shared.changes.push(change);
        }
        Some(shared)
    }

    /// The score as it is played, which is what musicians need: what is between repeat signs is
    /// written out as often as it is played, in every staff
    ///
    /// The staves stay together only when all of them have the same repeats, as Luna makes sure
    pub fn unfolded(&self) -> Score {
        let mut staves: Vec<Staff> = Vec::new();
        for staff in &self.staves {
            staves.push(Staff {
                events: unfolded(&staff.events),
                ..staff.clone()
            });
        }
        Score {
            staves,
            ..self.clone()
        }
    }

    /// Every tempo of the score, in order: whichever staff it is written in, it is for all of them
    pub fn tempo_changes(&self) -> Vec<TempoChange> {
        let mut changes: Vec<TempoChange> = Vec::new();
        for staff in &self.staves {
            changes.extend(tempo_changes(&staff.events));
        }
        changes.sort_by_key(|change| change.at);
        changes
    }
}
