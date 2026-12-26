//! What a musician does with the pedals of the piano, also in the middle of a note

use diana_clock_spi::Waiter;
use diana_music::{Pedal, PedalChange};

use crate::MidiPlayer;
use crate::timeline::Timeline;

/// The pedals of a staff, which each of its musicians presses for the notes of their own voice
pub(crate) struct PedalState {
    /// In order
    changes: Vec<PedalChange>,
    /// The index of the next change
    next: usize,
    down: Vec<Pedal>,
}

impl PedalState {
    pub(crate) fn new(changes: Vec<PedalChange>) -> PedalState {
        PedalState {
            changes,
            next: 0,
            down: Vec::new(),
        }
    }

    /// What they do at this tick, where notes start: this comes before them, but for those of the
    /// returned change, which hold them too; None when nothing changes there
    pub(crate) fn before_notes(
        &mut self,
        player: &mut MidiPlayer,
        tick: u32,
    ) -> Option<PedalChange> {
        let change = self.changes.get(self.next)?.clone();
        if change.at != tick {
            return None;
        }
        self.next += 1;
        for pedal in Pedal::ALL {
            if change.lifted.contains(&pedal) && self.down.contains(&pedal) {
                player.pedal(pedal, false);
                self.down.retain(|&down| down != pedal);
            }
        }
        self.press(player, &change, Pedal::Sustain);
        self.press(player, &change, Pedal::Soft);
        Some(change)
    }

    /// The middle pedal holds the notes that sound already, so those that start with it come first
    pub(crate) fn after_notes(&mut self, player: &mut MidiPlayer, change: &PedalChange) {
        self.press(player, change, Pedal::Sostenuto);
    }

    /// Presses this pedal if it goes down in this change and is not down already
    fn press(&mut self, player: &mut MidiPlayer, change: &PedalChange, pedal: Pedal) {
        if change.pressed.contains(&pedal) && !self.down.contains(&pedal) {
            player.pedal(pedal, true);
            self.down.push(pedal);
        }
    }

    /// Waits until `ticks` after the start of the music, and moves the pedals on the way there,
    /// as another voice may ask for it while a note of this one sounds; false when it was stopped
    pub(crate) fn wait_until(
        &mut self,
        ticks: f64,
        player: &mut MidiPlayer,
        waiter: &mut dyn Waiter,
        timeline: &Timeline,
    ) -> bool {
        while let Some(change) = self.changes.get(self.next) {
            let at = change.at;
            if f64::from(at) >= ticks {
                break;
            }
            if !waiter.wait_until(timeline.at(f64::from(at))) {
                return false;
            }
            if let Some(change) = self.before_notes(player, at) {
                self.after_notes(player, &change);
            }
        }
        waiter.wait_until(timeline.at(ticks))
    }

    pub(crate) fn lift_all(&mut self, player: &mut MidiPlayer) {
        for pedal in self.down.drain(..) {
            player.pedal(pedal, false);
        }
    }
}
