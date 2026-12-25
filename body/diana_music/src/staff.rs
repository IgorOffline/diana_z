use std::collections::{BTreeMap, BTreeSet};

use crate::{Clef, Event, InstrumentName, Key, Length, Meter, Time, TimeChange};

/// One musician's part, as written on one staff
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Staff {
    pub name: InstrumentName,
    /// Until an event starts another one
    pub clef: Clef,
    /// Until an event starts another one
    pub key: Key,
    /// Until an event of any staff of the score starts another one
    pub time: Time,
    /// See [`Meter::pickup`]
    pub pickup: Option<Length>,
    pub events: Vec<Event>,
}

impl Staff {
    /// The meter as far as this staff says it: see [`Score::meter`] for one with several staves
    ///
    /// [`Score::meter`]: crate::Score::meter
    pub fn meter(&self) -> Meter {
        let mut times = self.times();
        // One at the start is not a change, but what the music starts with
        let mut time = times.remove(&0).unwrap_or(self.time);
        let mut starts: BTreeSet<u32> = BTreeSet::new();
        starts.extend(times.keys());
        let mut ticks = 0;
        for event in &self.events {
            // The first ending goes on from what is before it
            if let Some(ending) = event.ending()
                && ending.first > 1
                && ticks > 0
            {
                starts.insert(ticks);
            }
            ticks += event.ticks();
        }
        let mut meter = Meter {
            time,
            pickup: self.pickup,
            changes: Vec::new(),
        };
        let music_start = meter.start();
        for start in starts {
            let written = times.get(&start).copied();
            time = written.unwrap_or(time);
            meter.changes.push(TimeChange {
                position: music_start + start,
                time,
                is_written: written.is_some(),
            });
        }
        meter
    }

    /// The time signatures in the events, by the ticks after the start of the music; one in
    /// any of its voices is for the whole staff
    fn times(&self) -> BTreeMap<u32, Time> {
        let mut times: BTreeMap<u32, Time> = BTreeMap::new();
        let mut ticks = 0;
        for event in &self.events {
            if let Some(time) = event.time() {
                times.insert(ticks, time);
            }
            for voice in event.other_voices() {
                let mut voice_ticks = ticks;
                for each in voice {
                    if let Some(time) = each.time() {
                        times.insert(voice_ticks, time);
                    }
                    voice_ticks += each.ticks();
                }
            }
            ticks += event.ticks();
        }
        times
    }
}
