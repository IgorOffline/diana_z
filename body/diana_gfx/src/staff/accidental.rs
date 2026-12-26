//! Which notes need an accidental, against the key and the bar so far

use std::collections::{HashMap, HashSet};

use diana_music::{Accidental, Key, Pitch};

use crate::smufl::{DOUBLE_FLAT, DOUBLE_SHARP, FLAT, NATURAL, NATURAL_FLAT, NATURAL_SHARP, SHARP};

/// The accidentals written so far in one bar of one staff: a barline cancels them
#[derive(Clone)]
pub(super) struct AccidentalMemory {
    key: Key,
    /// The last note that has one, by its line or space as a diatonic index
    written: HashMap<i32, Pitch>,
    /// The diatonic indices where a reader can no longer be sure what holds, as a tie brought in a
    /// note without writing its accidental, or the clef moved the one that is written:
    /// the next note there has one written, whichever it is
    unsure: HashSet<i32>,
    /// Whether the next note is the first one of a line
    starts_line: bool,
}

impl AccidentalMemory {
    pub(super) fn new(key: Key) -> AccidentalMemory {
        AccidentalMemory {
            key,
            written: HashMap::new(),
            unsure: HashSet::new(),
            starts_line: false,
        }
    }

    /// Whether the notes that come now are the first ones of a line
    pub(super) fn set_line_start(&mut self, starts_line: bool) {
        self.starts_line = starts_line;
    }

    pub(super) fn starts_line(&self) -> bool {
        self.starts_line
    }

    /// From here on the key is this one, which cancels what is written so far, as a barline does;
    /// only from C major to A minor, say, where no signature is seen, all of it still holds
    pub(super) fn change_key(&mut self, key: Key) {
        if key.fifths() != 0 || self.key.fifths() != 0 {
            *self = AccidentalMemory::new(key);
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
    /// A note tied from the one before it keeps its pitch without one, unless a new line starts
    /// between the two, where a reader would have to look back; `is_shown` is for a note
    /// that has one in any case
    pub(super) fn next(&mut self, pitch: Pitch, is_tied_in: bool, is_shown: bool) -> Option<char> {
        let line = pitch.diatonic_index();
        let wanted = pitch.accidental.semitones();
        let current = self.current(pitch);
        if is_tied_in && !is_shown {
            if wanted == current {
                return None;
            }
            self.unsure.insert(line);
            if self.starts_line {
                return Some(sign(pitch.accidental, current));
            }
            return None;
        }
        let is_unsure = self.unsure.remove(&line);
        if wanted == current && !is_unsure && !is_shown {
            return None;
        }
        self.written.insert(line, pitch);
        // Where it is not sure what holds, there is nothing for a natural in front to cancel
        let before = if is_unsure { 0 } else { current };
        Some(sign(pitch.accidental, before))
    }

    /// Adds what these notes of one voice leave behind, in `voice`, where the voices before it have
    /// the notes `others` at the same time; where they have one on the same line or space, they
    /// decide what holds from here on
    pub(super) fn add_voice(
        &mut self,
        voice: &AccidentalMemory,
        notes: &[Pitch],
        others: &[Pitch],
    ) {
        for pitch in notes {
            let line = pitch.diatonic_index();
            if others.iter().any(|other| other.diatonic_index() == line) {
                continue;
            }
            match voice.written.get(&line) {
                Some(&written) => self.written.insert(line, written),
                None => self.written.remove(&line),
            };
            if voice.unsure.contains(&line) {
                self.unsure.insert(line);
            } else {
                self.unsure.remove(&line);
            }
        }
    }

    /// What the line or space gives a note already, in semitones
    fn current(&self, pitch: Pitch) -> i32 {
        match self.written.get(&pitch.diatonic_index()) {
            Some(written) => written.accidental.semitones(),
            None => self.key.alteration(pitch.letter),
        }
    }
}

/// The glyph for an accidental where `before`, in semitones, is what held until then
fn sign(accidental: Accidental, before: i32) -> char {
    match accidental {
        Accidental::DoubleFlat => DOUBLE_FLAT,
        Accidental::Flat if before == Accidental::DoubleFlat.semitones() => NATURAL_FLAT,
        Accidental::Flat => FLAT,
        Accidental::Natural => NATURAL,
        Accidental::Sharp if before == Accidental::DoubleSharp.semitones() => NATURAL_SHARP,
        Accidental::Sharp => SHARP,
        Accidental::DoubleSharp => DOUBLE_SHARP,
    }
}
