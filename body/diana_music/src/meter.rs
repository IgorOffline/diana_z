use crate::{Length, Time};

/// How music is divided into bars: its time signatures, and the pickup it may start with
///
/// Its positions are in ticks from the start of the first bar, even when only the end of that bar
/// is there, as a pickup
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Meter {
    /// Until the first of the changes
    pub time: Time,

    /// How long the music before the first barline lasts, which is less than a bar;
    /// None when the music starts with a whole bar
    pub pickup: Option<Length>,

    /// In order; each of them starts a bar
    pub changes: Vec<TimeChange>,
}

/// The music has this time signature from here on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct TimeChange {
    pub position: u32,
    pub time: Time,
    /// False when there is no new time signature, only an ending of a repeat, which starts a
    /// bar too, even when the ending before it stopped inside one
    pub is_written: bool,
}

/// One bar of the music, from its start up to its end, which is the start of the next one
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Bar {
    /// 0 for the first one, which may be only a pickup
    pub index: u32,
    pub start: u32,
    pub end: u32,
    pub time: Time,
}

impl Meter {
    /// The position that the music starts at: a pickup is the end of a bar whose beginning is
    /// left out, so with a quarter in 4/4 the music starts at the fourth beat
    pub const fn start(&self) -> u32 {
        match self.pickup {
            None => 0,
            Some(pickup) => {
                let bar = self.time.bar_ticks();
                bar.saturating_sub(pickup.ticks())
            }
        }
    }

    /// The bar that this position is in
    pub fn bar_at(&self, position: u32) -> Bar {
        let mut index = 0;
        let mut start = 0;
        let mut time = self.time;
        let mut next_change = u32::MAX;
        for change in &self.changes {
            if change.position > position {
                next_change = change.position;
                break;
            }
            index += (change.position - start).div_ceil(time.bar_ticks().max(1));
            start = change.position;
            time = change.time;
        }
        let ticks = time.bar_ticks().max(1);
        let bars_before = (position - start) / ticks;
        start += bars_before * ticks;
        Bar {
            index: index + bars_before,
            start,
            end: (start + ticks).min(next_change),
            time,
        }
    }

    /// Every bar of music that ends at the position `end`, which may be inside the last one
    pub fn bars(&self, end: u32) -> Vec<Bar> {
        let mut bars: Vec<Bar> = Vec::new();
        let mut position = 0;
        while position < end {
            let bar = self.bar_at(position);
            position = bar.end;
            bars.push(bar);
        }
        bars
    }
}
