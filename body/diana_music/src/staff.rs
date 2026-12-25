use crate::{Clef, Event, Key, Length, Meter, Time, TimeChange};

/// One musician's part, as written on one staff
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Staff {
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
        let mut meter = Meter {
            time: self.time,
            pickup: self.pickup,
            changes: Vec::new(),
        };
        // One at the first event is not a change, but what the music starts with
        if let Some(first) = self.events.first() {
            meter.time = first.time().unwrap_or(self.time);
        }
        let mut time = meter.time;
        let mut position = meter.start();
        for (index, event) in self.events.iter().enumerate() {
            let starts_bar = match event.ending() {
                // The first ending goes on from what is before it
                Some(ending) => ending.first > 1,
                None => false,
            };
            time = event.time().unwrap_or(time);
            if index > 0 && (starts_bar || event.time().is_some()) {
                meter.changes.push(TimeChange {
                    position,
                    time,
                    is_written: event.time().is_some(),
                });
            }
            position += event.length().ticks();
        }
        meter
    }
}
