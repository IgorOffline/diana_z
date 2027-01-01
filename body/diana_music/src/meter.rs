use crate::{Length, Time};

/// How music is divided into bars: its time signatures, and the pickup it may start with
///
/// Its positions are in ticks from the start of the first bar, even when only the end of that bar
/// is there, as a pickup; one longer than a bar is the end of two or more
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Meter {
    /// Until the first of the changes
    pub time: Time,

    /// How long the music before the first barline lasts, which may be more than a bar;
    /// None when the music starts with a whole bar
    pub pickup: Option<Length>,

    /// In order; each of them starts a bar
    pub changes: Vec<TimeChange>,

    pub partials: Vec<Partial>,

    /// In order, and none of them overlap
    pub cadenzas: Vec<Cadenza>,
}

/// The bar that this position is in ends so many ticks after it, which may be later than it would;
/// so the notes there are on the beats at the end of a bar, as in a pickup
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Partial {
    pub position: u32,
    pub ticks: u32,
}

/// Free music without bars: its time is not counted, so a bar that it interrupts goes on after it
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Cadenza {
    pub start: u32,
    /// `u32::MAX` when it goes on until the music ends
    pub end: u32,
}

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
            Some(pickup) => self.pickup_end(pickup) - pickup.ticks(),
        }
    }

    const fn pickup_end(&self, pickup: Length) -> u32 {
        pickup.ticks().next_multiple_of(self.time.bar_ticks())
    }

    /// The bar that this position is in, with the cadenzas inside it
    pub fn bar_at(&self, position: u32) -> Bar {
        let bar = self.counted_bar_at(self.counted(position));
        Bar {
            start: self.position_of(bar.start),
            end: self.position_of(bar.end),
            ..bar
        }
    }

    /// The same without the time in cadenzas, here and in the position
    fn counted_bar_at(&self, position: u32) -> Bar {
        let mut index = 0;
        let mut start = 0;
        let mut time = self.time;
        let mut changes = self.changes.iter().peekable();
        let mut partials = self.partials.iter().peekable();
        loop {
            while let Some(change) = changes.next_if(|next| self.counted(next.position) <= start) {
                time = change.time;
            }
            let next_change = changes
                .peek()
                .map_or(u32::MAX, |next| self.counted(next.position));
            let next_partial = partials
                .peek()
                .map_or(u32::MAX, |next| self.counted(next.position));
            let ticks = time.bar_ticks().max(1);
            let until = next_change.min(next_partial).min(position);
            let pickup = self.pickup.filter(|_| start == 0);
            let whole_bars = match pickup {
                Some(_) => 0,
                None => until.saturating_sub(start) / ticks,
            };
            index += whole_bars;
            start += whole_bars * ticks;
            if start == next_change {
                continue;
            }
            let mut end = match pickup {
                Some(pickup) => self.pickup_end(pickup),
                None => start.saturating_add(ticks),
            };
            while let Some(partial) =
                partials.next_if(|next| self.counted(next.position) < end.min(next_change))
            {
                end = self.counted(partial.position) + partial.ticks;
            }
            end = end.min(next_change);
            if position < end {
                return Bar {
                    index,
                    start,
                    end,
                    time,
                };
            }
            index += 1;
            start = end;
        }
    }

    /// Whether this position is in a cadenza, or where one starts
    pub fn is_free(&self, position: u32) -> bool {
        for cadenza in &self.cadenzas {
            if position >= cadenza.start && position < cadenza.end {
                return true;
            }
        }
        false
    }

    /// How far this position is into its bar, without the time in cadenzas; in a cadenza it is how
    /// far it is into that
    pub fn place_in_bar(&self, position: u32) -> u32 {
        self.place(position, true)
    }

    fn place(&self, position: u32, is_partial_here: bool) -> u32 {
        for cadenza in &self.cadenzas {
            if position >= cadenza.start && position < cadenza.end {
                return position - cadenza.start;
            }
        }
        let counted = self.counted(position);
        let bar = self.counted_bar_at(counted);
        let whole = bar.time.bar_ticks();
        let mut place = counted - bar.start;
        if bar.index == 0 && self.pickup.is_some() {
            place %= whole;
        }
        for partial in &self.partials {
            let start = self.counted(partial.position);
            let is_reached = start < counted || start == counted && is_partial_here;
            if start >= bar.start && is_reached {
                let before = partial.ticks.next_multiple_of(whole) - partial.ticks;
                place = (before + counted - start) % whole;
            }
        }
        place
    }

    /// The same, but right where a partial bar is asked for it goes on from the notes before that,
    /// which decides where a beam ends
    pub(crate) fn place_as_before(&self, position: u32) -> u32 {
        self.place(position, false)
    }

    /// Whether a bar starts at this position, or the music does; so does a cadenza at the start of
    /// a bar, and what follows it
    pub(crate) fn starts_bar(&self, position: u32) -> bool {
        let counted = self.counted(position);
        position == self.start() || counted == self.counted_bar_at(counted).start
    }

    /// Whether this bar has a number: the pickup that the music starts with has none, and neither
    /// has a bar that the next ending of a repeat cuts off
    pub fn is_numbered(&self, bar: &Bar) -> bool {
        if self.pickup.is_some() && bar.index == 0 {
            return false;
        }
        let start = self.counted(bar.start);
        let end = self.counted(bar.end);
        for partial in &self.partials {
            let position = self.counted(partial.position);
            if position >= start && position < end {
                return true;
            }
        }
        end - start == bar.time.bar_ticks()
    }

    pub fn counted_ticks(&self, bar: &Bar) -> u32 {
        self.counted(bar.end) - self.counted(bar.start)
    }

    fn counted(&self, position: u32) -> u32 {
        let mut counted = position;
        for cadenza in &self.cadenzas {
            if cadenza.start < position {
                counted -= cadenza.end.min(position) - cadenza.start;
            }
        }
        counted
    }

    /// The other way around: the first position that is counted as this one, so in front of a
    /// cadenza that starts there
    fn position_of(&self, counted: u32) -> u32 {
        let mut position = counted;
        for cadenza in &self.cadenzas {
            if cadenza.start < position {
                position = position.saturating_add(cadenza.end - cadenza.start);
            }
        }
        position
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
