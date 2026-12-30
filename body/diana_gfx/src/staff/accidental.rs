//! Which notes need an accidental, against the key and the bar so far

use std::collections::{HashMap, HashSet};

use diana_music::{Accidental, AccidentalStyle, Key, Letter, Pitch};

use crate::smufl::{
    DOUBLE_FLAT, DOUBLE_SHARP, FLAT, FLAT_AND_HALF, HALF_FLAT, HALF_SHARP, NATURAL, NATURAL_FLAT,
    NATURAL_SHARP, SHARP, SHARP_AND_HALF,
};

/// The accidental that a note has
#[derive(Clone, Copy)]
pub(super) struct WrittenSign {
    pub(super) glyph: char,
    /// There is a natural in front of it, which its glyph does not have
    pub(super) has_natural: bool,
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
    /// The tick where it ends; for a small note this is where the note after it starts
    end: u32,
    is_small: bool,
    /// Whether it only goes on from the note before it
    is_held: bool,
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
    /// The same for the notes of all staves of a piano, with an order of their own
    around: HashMap<i32, HeardNote>,
    order_around: u32,
    /// The order of the last note that the other staves know
    shared: u32,
    /// The tick of the next notes, and whether these are small
    now: u32,
    is_small: bool,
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
            around: HashMap::new(),
            order_around: 0,
            shared: 0,
            now: 0,
            is_small: false,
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
        self.around.retain(|_, note| note.bar >= last);
    }

    /// After several bars of rest nothing needs a reminder
    pub(super) fn forget_notes(&mut self) {
        self.heard.clear();
        self.around.clear();
    }

    pub(super) fn set_now(&mut self, tick: u32) {
        self.now = tick;
    }

    pub(super) fn set_small(&mut self, is_small: bool) {
        self.is_small = is_small;
    }

    /// Notes at one time that last this many ticks, once all of them have their accidentals from
    /// `next`; `tied_in` are those that a tie holds on
    pub(super) fn hear(&mut self, pitches: &[Pitch], tied_in: &[Pitch], ticks: u32) {
        self.order += 1;
        for &pitch in pitches {
            let note = HeardNote {
                pitch,
                bar: self.bar,
                order: self.order,
                end: self.now + if self.is_small { 0 } else { ticks },
                is_small: self.is_small,
                is_held: tied_in.contains(&pitch),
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
            let now = self.now;
            *self = AccidentalMemory::new(key);
            self.style = style;
            self.now = now;
        }
    }

    /// From here on the notes are on other lines, so what is written so far is repeated or canceled
    /// at the next note, unless it is what the key says anyway
    pub(super) fn change_clef(&mut self) {
        for (line, pitch) in std::mem::take(&mut self.written) {
            if pitch.accidental.quarter_tones() != self.in_key(pitch.letter) {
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
        let wanted = pitch.accidental.quarter_tones();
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
                    has_natural: has_natural(pitch.accidental, current),
                    has_parentheses: false,
                });
            }
            return None;
        }
        let is_unsure = self.unsure.remove(&line);
        let is_needed = match self.style {
            AccidentalStyle::Forget => wanted != self.in_key(pitch.letter),
            AccidentalStyle::Dodecaphonic => true,
            _ => wanted != current || is_unsure,
        };
        if !is_needed && !is_shown && !self.has_reminder(pitch) {
            return None;
        }
        self.written.insert(line, pitch);
        // Only these styles have a natural in front of the sharp after a double sharp, say; one of
        // them forgets all but the key
        let before = match self.style {
            AccidentalStyle::Default if !is_unsure => current,
            AccidentalStyle::Forget => self.in_key(pitch.letter),
            _ => 0,
        };
        Some(WrittenSign {
            glyph: sign(pitch.accidental, before),
            has_natural: has_natural(pitch.accidental, before),
            has_parentheses: self.has_reminders_in_parentheses() && !is_needed && !is_shown,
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
    pub(super) fn add_trill_note(&mut self, pitch: Pitch, ticks: u32) {
        let line = pitch.diatonic_index();
        self.started.insert(line, pitch);
        self.written.insert(line, pitch);
        self.unsure.remove(&line);
        self.hear(&[pitch], &[], ticks);
    }

    fn has_reminders_in_parentheses(&self) -> bool {
        matches!(
            self.style,
            AccidentalStyle::ModernCautionary
                | AccidentalStyle::NeoModernCautionary
                | AccidentalStyle::Teaching
                | AccidentalStyle::PianoCautionary
        )
    }

    /// Whether its style has an accidental at this note that is not needed
    fn has_reminder(&self, pitch: Pitch) -> bool {
        let wanted = pitch.accidental.quarter_tones();
        let in_key = self.in_key(pitch.letter);
        let differs = self.differs_from(&self.heard, pitch);
        match self.style {
            AccidentalStyle::Modern | AccidentalStyle::ModernCautionary => differs,
            AccidentalStyle::NeoModern | AccidentalStyle::NeoModernCautionary => {
                let is_again = wanted != in_key && self.was_in_bar(pitch);
                differs || is_again && !self.is_right_after(pitch)
            }
            AccidentalStyle::Teaching => {
                let is_again = wanted != 0 && (in_key != 0 || self.was_in_bar(pitch));
                differs_at_height(&self.heard, pitch) || is_again && !self.is_right_after(pitch)
            }
            AccidentalStyle::Piano | AccidentalStyle::PianoCautionary => {
                differs || self.differs_from(&self.around, pitch)
            }
            AccidentalStyle::Default | AccidentalStyle::Forget | AccidentalStyle::Dodecaphonic => {
                false
            }
        }
    }

    /// Whether this bar has a note at this height already
    fn was_in_bar(&self, pitch: Pitch) -> bool {
        match self.heard.get(&pitch.diatonic_index()) {
            Some(note) => note.bar == self.bar,
            None => false,
        }
    }

    /// Whether the last note at this height in the bar ends where this one starts
    fn is_right_after(&self, pitch: Pitch) -> bool {
        let Some(last) = self.heard.get(&pitch.diatonic_index()) else {
            return false;
        };
        if last.bar != self.bar {
            return false;
        }
        if last.is_small {
            return last.order == self.order;
        }
        !self.is_small && last.end == self.now
    }

    /// Whether the reader may still have another accidental in mind from these notes: from another
    /// octave in this bar, or from the same height in the bar before
    fn differs_from(&self, heard: &HashMap<i32, HeardNote>, pitch: Pitch) -> bool {
        if differs_at_height(heard, pitch) {
            return true;
        }
        let mut last: Option<HeardNote> = None;
        for &note in heard.values() {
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

    /// What the key signature does to this letter, in quarter tones
    fn in_key(&self, letter: Letter) -> i32 {
        2 * self.key.alteration(letter)
    }

    /// What the line or space gives a note already, in quarter tones
    fn current(&self, pitch: Pitch) -> i32 {
        match self.written.get(&pitch.diatonic_index()) {
            Some(written) => written.accidental.quarter_tones(),
            None => self.in_key(pitch.letter),
        }
    }
}

fn differs_at_height(heard: &HashMap<i32, HeardNote>, pitch: Pitch) -> bool {
    match heard.get(&pitch.diatonic_index()) {
        Some(note) => note.pitch.accidental != pitch.accidental,
        None => false,
    }
}

/// Tells each of these staves of a piano about the notes that the others have since the last time
pub(super) fn share_notes(staves: &mut [AccidentalMemory]) {
    for from in 0..staves.len() {
        let mut new_notes: Vec<(i32, HeardNote)> = Vec::new();
        for (&line, &note) in &staves[from].heard {
            if note.order > staves[from].shared && !note.is_held {
                new_notes.push((line, note));
            }
        }
        staves[from].shared = staves[from].order;
        if new_notes.is_empty() {
            continue;
        }
        for memory in staves.iter_mut() {
            memory.order_around += 1;
            for &(line, note) in &new_notes {
                let note = HeardNote {
                    bar: memory.bar,
                    order: memory.order_around,
                    ..note
                };
                memory.around.insert(line, note);
            }
        }
    }
}

/// Whether less of the same is left of `before`, in quarter tones, which is what held until then:
/// a sharp after a double sharp, or a half flat after a flat
fn is_rest_of(accidental: Accidental, before: i32) -> bool {
    let wanted = accidental.quarter_tones();
    wanted * before > 0 && wanted.abs() < before.abs()
}

/// Whether the accidental needs a natural in front of it that is not in its glyph
fn has_natural(accidental: Accidental, before: i32) -> bool {
    accidental.is_between_keys() && is_rest_of(accidental, before)
}

/// The glyph for an accidental where `before`, in quarter tones, is what held until then
fn sign(accidental: Accidental, before: i32) -> char {
    let is_rest = is_rest_of(accidental, before);
    match accidental {
        Accidental::DoubleFlat => DOUBLE_FLAT,
        Accidental::FlatAndHalf => FLAT_AND_HALF,
        Accidental::Flat if is_rest => NATURAL_FLAT,
        Accidental::Flat => FLAT,
        Accidental::HalfFlat => HALF_FLAT,
        Accidental::Natural => NATURAL,
        Accidental::HalfSharp => HALF_SHARP,
        Accidental::Sharp if is_rest => NATURAL_SHARP,
        Accidental::Sharp => SHARP,
        Accidental::SharpAndHalf => SHARP_AND_HALF,
        Accidental::DoubleSharp => DOUBLE_SHARP,
    }
}
