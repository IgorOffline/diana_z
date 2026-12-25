//! Which notes need an accidental, against the key and the bar so far

use std::collections::{HashMap, HashSet};

use diana_music::{Accidental, Key, Pitch};

use crate::smufl::{DOUBLE_FLAT, DOUBLE_SHARP, FLAT, NATURAL, NATURAL_FLAT, NATURAL_SHARP, SHARP};

/// The accidentals written so far in one bar of one staff: a barline cancels them
pub(super) struct BarAccidentals {
    key: Key,
    /// The last note that has one, by its line or space as a diatonic index
    written: HashMap<i32, Pitch>,
    /// The diatonic indices where a reader can no longer be sure what holds, as a tie brought in a
    /// note without writing its accidental, or the clef moved the one that is written:
    /// the next note there has one written, whichever it is, as LilyPond does it
    unsure: HashSet<i32>,
}

impl BarAccidentals {
    pub(super) fn new(key: Key) -> BarAccidentals {
        BarAccidentals {
            key,
            written: HashMap::new(),
            unsure: HashSet::new(),
        }
    }

    /// From here on the key is this one, which cancels what is written so far, as a barline does;
    /// only from C major to A minor, say, where no signature is seen, all of it still holds, as in
    /// LilyPond
    pub(super) fn change_key(&mut self, key: Key) {
        if key.fifths() != 0 || self.key.fifths() != 0 {
            *self = BarAccidentals::new(key);
        }
    }

    /// From here on the notes are on other lines, so what is written so far is repeated or canceled
    /// at the next note, unless it is what the key says anyway
    pub(super) fn change_clef(&mut self) {
        for (line, pitch) in std::mem::take(&mut self.written) {
            if pitch.accidental.semitones() != self.key.alteration(pitch.letter) {
                self.unsure.insert(line);
            }
        }
    }

    /// The accidental a note needs, if any: one is written when the note differs from what the
    /// key, or an earlier accidental on the same line or space in this bar, already gives it
    ///
    /// A note tied from the one before it keeps its pitch without one
    pub(super) fn next(&mut self, pitch: Pitch, is_tied_in: bool) -> Option<char> {
        let line = pitch.diatonic_index();
        let wanted = pitch.accidental.semitones();
        let current = self.current(pitch);
        if is_tied_in {
            if wanted != current {
                self.unsure.insert(line);
            }
            return None;
        }
        let is_unsure = self.unsure.remove(&line);
        if wanted == current && !is_unsure {
            return None;
        }
        self.written.insert(line, pitch);
        Some(sign(pitch.accidental, current))
    }

    /// What the line or space gives a note already, in semitones
    fn current(&self, pitch: Pitch) -> i32 {
        match self.written.get(&pitch.diatonic_index()) {
            Some(written) => written.accidental.semitones(),
            None => self.key.alteration(pitch.letter),
        }
    }
}

/// The glyph for an accidental where `current`, in semitones, is what held before it
fn sign(accidental: Accidental, current: i32) -> char {
    match accidental {
        Accidental::DoubleFlat => DOUBLE_FLAT,
        Accidental::Flat if current == Accidental::DoubleFlat.semitones() => NATURAL_FLAT,
        Accidental::Flat => FLAT,
        Accidental::Natural => NATURAL,
        Accidental::Sharp if current == Accidental::DoubleSharp.semitones() => NATURAL_SHARP,
        Accidental::Sharp => SHARP,
        Accidental::DoubleSharp => DOUBLE_SHARP,
    }
}
