use std::collections::{BTreeMap, BTreeSet};

use crate::instrument_change::instrument_changes;
use crate::key_change::key_changes;
use crate::transposition::transposition_changes;
use crate::{
    Cadenza, Clef, Event, Instrument, InstrumentChange, InstrumentName, Key, KeyChange, Length,
    Meter, Partial, StaffKind, Time, TimeChange, TranspositionChange, WhenEmpty,
};

/// One musician's part, as written on one staff
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Staff {
    pub name: InstrumentName,
    pub kind: StaffKind,
    /// A row of dynamics may also be left out with its piano, but is not otherwise
    pub when_empty: WhenEmpty,
    /// What it sounds like, until an event of any of its voices changes it; not for drums
    pub instrument: Instrument,
    pub clef: Clef,
    pub key: Key,
    /// Until an event of any staff of the score starts another one
    pub time: Time,
    /// See [`Meter::pickup`]
    pub pickup: Option<Length>,
    /// How many verses of its lyrics are over it, from the first one on; the others are under it
    pub verses_over: usize,
    /// For a staff that is only there for a part of the music: how many ticks after the start of
    /// the music it comes, with skips up to there; it goes again after its last event
    pub starts_at: Option<u32>,
    /// How much smaller than others it is, in the steps of [`Event::size`]: -4 for about five
    /// eighths as large; its events have that size too, unless they have another one
    pub size: i8,
    pub events: Vec<Event>,
}

impl Staff {
    /// Every key of the staff, in order, from the one it starts with: whichever voice it is
    /// written in, it is for all of them
    pub fn key_changes(&self) -> Vec<KeyChange> {
        let mut changes = vec![KeyChange {
            at: 0,
            key: self.key,
        }];
        changes.extend(key_changes(&self.events, 0));
        changes.sort_by_key(|change| change.at);
        changes
    }

    /// Every instrument of the staff, in order, from the one it starts with: whichever voice it is
    /// written in, it is for all of them
    pub fn instrument_changes(&self) -> Vec<InstrumentChange> {
        let mut changes = vec![InstrumentChange {
            at: 0,
            instrument: self.instrument,
        }];
        changes.extend(instrument_changes(&self.events, 0));
        changes.sort_by_key(|change| change.at);
        changes
    }

    /// Every change between how notes are written and how they sound, in order, whichever voice it
    /// is written in; they sound as written before the first one
    pub fn transposition_changes(&self) -> Vec<TranspositionChange> {
        let mut changes = transposition_changes(&self.events, 0);
        changes.sort_by_key(|change| change.at);
        changes
    }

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
            if let Some(ending) = event.ending()
                && !ending.is_first()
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
            partials: Vec::new(),
            cadenzas: Vec::new(),
        };
        let music_start = meter.start();
        meter.partials = self.partials(music_start);
        meter.cadenzas = self.cadenzas(music_start);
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

    /// The partial bars in the events, the first of which starts at `position`
    fn partials(&self, mut position: u32) -> Vec<Partial> {
        let mut partials: Vec<Partial> = Vec::new();
        for event in &self.events {
            if let Some(length) = event.partial() {
                partials.push(Partial {
                    position,
                    ticks: length.ticks(),
                });
            }
            position += event.ticks();
        }
        partials
    }

    /// The cadenzas in the events, the first of which starts at `position`
    fn cadenzas(&self, mut position: u32) -> Vec<Cadenza> {
        let mut cadenzas: Vec<Cadenza> = Vec::new();
        let mut open: Option<u32> = None;
        for event in &self.events {
            if event.starts_cadenza() && open.is_none() {
                open = Some(position);
            }
            position += event.ticks();
            if event.ends_cadenza()
                && let Some(start) = open.take()
            {
                cadenzas.push(Cadenza {
                    start,
                    end: position,
                });
            }
        }
        if let Some(start) = open {
            cadenzas.push(Cadenza {
                start,
                end: u32::MAX,
            });
        }
        cadenzas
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
