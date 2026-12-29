//! Which notes need an accidental, against the key and the bar so far

use std::collections::{HashMap, HashSet};

use diana_music::{Accidental, AccidentalStyle, Key, Pitch};

use crate::smufl::{DOUBLE_FLAT, DOUBLE_SHARP, FLAT, NATURAL, NATURAL_FLAT, NATURAL_SHARP, SHARP};

/// The accidental that a note has
#[derive(Clone, Copy)]
pub(super) struct WrittenSign {
    pub(super) glyph: char,
    /// It only reminds the reader, and says so with parentheses
    pub(super) has_parentheses: bool,
}

/// The last note at some height
#[derive(Clone, Copy)]
struct HeardNote {
    pitch: Pitch,
    /// Counted from the first bar that the memory is for
    bar: u32,
    /// Notes that start later have a larger one
    order: u32,
}

/// The accidentals written so far in one bar of one staff: a barline cancels them
#[derive(Clone)]
pub(super) struct AccidentalMemory {
    key: Key,
    style: AccidentalStyle,
    bar: u32,
    order: u32,
    /// The last note at each diatonic index in this bar and the one before, with or without a sign
    heard: HashMap<i32, HeardNote>,
    /// The last note that has one, by its line or space as a diatonic index
    written: HashMap<i32, Pitch>,
    /// The last note that starts in this bar at each diatonic index, with or without a sign, but
    /// for those that a tie brought into it
    started: HashMap<i32, Pitch>,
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
            style: AccidentalStyle::Default,
            bar: 0,
            order: 0,
            heard: HashMap::new(),
            written: HashMap::new(),
            started: HashMap::new(),
            unsure: HashSet::new(),
            starts_line: false,
        }
    }

    pub(super) fn set_style(&mut self, style: AccidentalStyle) {
        self.style = style;
    }

    /// After a barline only the notes right before it still count, for a reminder
    pub(super) fn next_bar(&mut self) {
        self.written.clear();
        self.started.clear();
        self.unsure.clear();
        self.bar += 1;
        let last = self.bar - 1;
        self.heard.retain(|_, note| note.bar >= last);
    }

    /// After several bars of rest nothing needs a reminder
    pub(super) fn forget_notes(&mut self) {
        self.heard.clear();
    }

    /// Notes at one time, once all of them have their accidentals from `next`
    pub(super) fn hear(&mut self, pitches: &[Pitch]) {
        self.order += 1;
        for &pitch in pitches {
            let note = HeardNote {
                pitch,
                bar: self.bar,
                order: self.order,
            };
            self.heard.insert(pitch.diatonic_index(), note);
        }
    }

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
            let style = self.style;
            *self = AccidentalMemory::new(key);
            self.style = style;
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
    pub(super) fn next(
        &mut self,
        pitch: Pitch,
        is_tied_in: bool,
        is_shown: bool,
    ) -> Option<WrittenSign> {
        let line = pitch.diatonic_index();
        let wanted = pitch.accidental.semitones();
        let current = self.current(pitch);
        if !is_tied_in {
            self.started.insert(line, pitch);
        }
        if is_tied_in && !is_shown {
            if wanted == current {
                return None;
            }
            self.unsure.insert(line);
            if self.starts_line {
                return Some(WrittenSign {
                    glyph: sign(pitch.accidental, current),
                    has_parentheses: false,
                });
            }
            return None;
        }
        let is_unsure = self.unsure.remove(&line);
        let is_needed = match self.style {
            AccidentalStyle::Forget => wanted != self.key.alteration(pitch.letter),
            AccidentalStyle::Dodecaphonic => true,
            _ => wanted != current || is_unsure,
        };
        if !is_needed && !is_shown && !self.has_reminder(pitch) {
            return None;
        }
        self.written.insert(line, pitch);
        // Only the default style has a natural in front of the sharp after a double sharp
        let before = if is_unsure || self.style != AccidentalStyle::Default {
            0
        } else {
            current
        };
        Some(WrittenSign {
            glyph: sign(pitch.accidental, before),
            has_parentheses: self.style == AccidentalStyle::ModernCautionary
                && !is_needed
                && !is_shown,
        })
    }

    /// The accidental of the second note of a trill: it has one, a natural too, unless a note of
    /// this bar has the same sharp or flat on the same line or space already
    pub(super) fn trill_sign(&self, pitch: Pitch, is_shown: bool) -> Option<char> {
        let line = pitch.diatonic_index();
        let has_same = self.started.get(&line) == Some(&pitch) && !self.unsure.contains(&line);
        if has_same && !is_shown && pitch.accidental != Accidental::Natural {
            return None;
        }
        Some(sign(pitch.accidental, 0))
    }

    /// The second note of a trill holds for the notes after it, as any other note does
    pub(super) fn add_trill_note(&mut self, pitch: Pitch) {
        let line = pitch.diatonic_index();
        self.started.insert(line, pitch);
        self.written.insert(line, pitch);
        self.unsure.remove(&line);
        self.hear(&[pitch]);
    }

    /// Whether the reader may still have another accidental in mind, from another octave in this
    /// bar, or from the same height in the bar before
    fn has_reminder(&self, pitch: Pitch) -> bool {
        if !matches!(
            self.style,
            AccidentalStyle::Modern | AccidentalStyle::ModernCautionary
        ) {
            return false;
        }
        let same_height = self.heard.get(&pitch.diatonic_index());
        if same_height.is_some_and(|note| note.pitch.accidental != pitch.accidental) {
            return true;
        }
        let mut last: Option<HeardNote> = None;
        for &note in self.heard.values() {
            if note.bar != self.bar || note.pitch.letter != pitch.letter {
                continue;
            }
            // Of notes at the same time it is the one at this height, or else the highest one
            let place = |note: HeardNote| {
                let line = note.pitch.diatonic_index();
                (note.order, line == pitch.diatonic_index(), line)
            };
            if last.is_none_or(|last| place(note) > place(last)) {
                last = Some(note);
            }
        }
        last.is_some_and(|last| last.pitch.accidental != pitch.accidental)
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
        self.order = self.order.max(voice.order);
        for pitch in notes {
            let line = pitch.diatonic_index();
            if others.iter().any(|other| other.diatonic_index() == line) {
                continue;
            }
            if let Some(&note) = voice.heard.get(&line) {
                self.heard.insert(line, note);
            }
            match voice.written.get(&line) {
                Some(&written) => self.written.insert(line, written),
                None => self.written.remove(&line),
            };
            if let Some(&started) = voice.started.get(&line) {
                self.started.insert(line, started);
            }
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
