//! Events as a staff that shows the frets of their notes has them

use super::Event;
use crate::{Accidental, Duration, Grace, HeadShape, Length, Letter, Omission, Pitch};

/// What stands for the lowest string
const LOWEST_LINE: Pitch = Pitch::new(Letter::C, Accidental::Natural, 0);
/// On the middle line of a staff with a treble clef
const TREBLE_MIDDLE: Pitch = Pitch::new(Letter::B, Accidental::Natural, 4);

impl Event {
    /// The same music for a staff with so many strings: every note is at the place of its string,
    /// with its fret as its head, and all that such a staff does not show is left out
    ///
    /// Slurs, slides, breath marks, lines of trills, pedals, lyrics and what is around the notes in
    /// the music stay. Unless `is_full`, how long the notes are is left out too, though each still
    /// takes as many ticks, and so are most signs at them
    pub fn for_tab(events: &[Event], strings: u8, is_full: bool) -> Vec<Event> {
        let mut shown: Vec<Event> = Vec::new();
        for (index, event) in events.iter().enumerate() {
            let mut held = match index.checked_sub(1) {
                Some(before) => events[before].held_into(event),
                None => Vec::new(),
            };
            if let Some(small) = event.grace.as_ref().and_then(|grace| grace.notes.last()) {
                held = small.held_into(event);
            }
            let mut tab = event.in_tab(strings, is_full, &held);
            if let Some(next) = events.get(index + 1) {
                tab.keep_ties(event, next.first_note());
                tab.rising_slides = event.slides_up_to(next.first_note());
            }
            if let Some(grace) = &mut tab.grace
                && let Some(small) = grace.notes.last_mut()
                && let Some(written) = event.grace.as_ref().and_then(|grace| grace.notes.last())
            {
                small.rising_slides = written.slides_up_to(event);
                small.keep_ties(written, event);
            }
            shown.push(tab);
        }
        shown
    }

    /// The notes that only go on from the one before, whose frets are not written again, unless a
    /// new line starts with them, or a slur or slide does; none without [`Event::for_tab`]
    pub fn held_frets(&self) -> &[usize] {
        &self.held_frets
    }

    /// The same with the frets of its held notes left out, or in parentheses
    pub fn with_held_frets(mut self, is_shown: bool) -> Event {
        if is_shown {
            self.notes_in_parentheses.extend(&self.held_frets);
        } else {
            self.hidden_heads.extend(&self.held_frets);
        }
        self
    }

    /// Whether the slide that starts at each of its fretted notes goes up, on a staff for strings;
    /// empty without [`Event::for_tab`]
    pub fn rising_slides(&self) -> &[bool] {
        &self.rising_slides
    }

    /// The first of its grace notes, or the event itself without any
    fn first_note(&self) -> &Event {
        self.grace
            .as_ref()
            .and_then(|grace| grace.notes.first())
            .unwrap_or(self)
    }

    fn slides_up_to(&self, next: &Event) -> Vec<bool> {
        let mut rising: Vec<bool> = Vec::new();
        if self.slides {
            for (from, to) in self.pitches.iter().zip(&next.pitches) {
                let (from, to) = (from.midi_note(), to.midi_note());
                rising.push(to.quarter_tones() >= from.quarter_tones());
            }
        }
        rising
    }

    /// Two notes in a row on one string may differ: only those held in `written` are tied
    fn keep_ties(&mut self, written: &Event, next: &Event) {
        if !self.has_tie() {
            return;
        }
        let held = written.held_into(next);
        let mut tied: Vec<usize> = Vec::new();
        for each in &written.note_frets {
            if written
                .pitches
                .get(each.note)
                .is_some_and(|pitch| held.contains(pitch))
            {
                tied.push(each.note);
            }
        }
        self.is_tied = false;
        self.tied_notes = tied;
    }

    fn in_tab(&self, strings: u8, is_full: bool, held: &[Pitch]) -> Event {
        let mut tab = self.clone();
        let mut others: Vec<Vec<Event>> = Vec::new();
        for voice in &self.other_voices {
            others.push(Event::for_tab(voice, strings, is_full));
        }
        tab.other_voices = others;
        tab.grace = self
            .grace
            .as_ref()
            .map(|grace| grace.in_tab(strings, is_full));
        tab.after_grace = self
            .after_grace
            .as_ref()
            .map(|grace| grace.in_tab(strings, is_full));
        self.add_frets(&mut tab, strings);

        // These are signs of usual heads
        tab.omissions.retain(|&sign| sign != Omission::NoteHead);
        tab.hidden_signs.retain(|&sign| sign != Omission::NoteHead);
        tab.colors.retain(|&(sign, _)| sign != Omission::NoteHead);
        tab.key = None;
        tab.clef = None;
        tab.accidental_style = None;
        tab.shown_accidentals.clear();
        tab.ottava = None;
        tab.merges.clear();
        tab.trill_note = None;
        tab.fingers.clear();
        tab.note_fingers.clear();
        tab.note_strings.clear();
        tab.note_plucks.clear();
        // One as high as a note is there as if the staff had a treble clef
        tab.rest_pitch = self.rest_pitch.map(|pitch| {
            let middle = i32::from(strings) - 1;
            LOWEST_LINE
                .natural_step(middle + pitch.diatonic_index() - TREBLE_MIDDLE.diatonic_index())
        });
        if !is_full {
            tab.leave_lengths_out(self, held);
        }
        tab
    }

    /// Hides how long the notes of `written` are and what is around them, and does not write `held`
    /// again
    fn leave_lengths_out(&mut self, written: &Event, held: &[Pitch]) {
        self.length = Length::new(Duration::Whole, 0).lasting(written.ticks());
        self.tremolo_place = None;
        // Rests cannot be seen, but the signs of repeated beats and bars can
        self.is_skip = self.is_skip || self.pitches.is_empty() && self.again.is_none();
        self.rest_pitch = None;
        self.bar_rest = None;
        for (index, pitch) in written.pitches.iter().enumerate() {
            if held.contains(pitch) {
                self.held_frets.push(index);
            }
        }
        // A tie from nowhere, as at the start of a second ending
        if self.has_open_tie_before {
            self.notes_in_parentheses = Vec::from_iter(0..self.pitches.len());
        }
        self.notes_in_parentheses.extend(&self.open_notes_before);
        self.notes_in_parentheses.sort();
        self.notes_in_parentheses.dedup();
        self.has_open_tie_before = false;
        self.open_notes_before.clear();

        self.is_tied = false;
        self.tied_notes.clear();
        self.has_open_tie_after = false;
        self.open_notes_after.clear();
        self.arpeggio = None;
        self.starts_beam = false;
        self.ends_beam = false;
        self.slur_starts.retain(|point| !point.sign.is_phrase());
        self.slur_ends.retain(|point| !point.sign.is_phrase());
        self.words_with_line = None;
        self.words_line_text.clear();
        self.ends_words_line = false;
        self.dynamic = None;
        self.dynamic_text.clear();
        self.hairpin = None;
        self.hairpin_word = None;
        self.hairpin_text.clear();
        self.has_hairpin_end = false;
        self.laters.clear();
        self.fermata = None;
        self.bow = None;
        self.texts_over.clear();
        self.texts_under.clear();
        self.techniques.clear();
        self.note_techniques.clear();
        self.tremolo = None;
        self.articulations.clear();
        self.note_articulations.clear();
    }

    /// Gives `tab` the frets of this event in place of its notes
    fn add_frets(&self, tab: &mut Event, strings: u8) {
        let mut frets = self.note_frets.clone();
        frets.sort_by_key(|each| each.note);
        tab.pitches.clear();
        tab.fret_heads.clear();
        tab.harmonics.clear();
        for each in frets {
            let Some(&pitch) = self.pitches.get(each.note) else {
                continue;
            };
            tab.pitches.push(string_place(each.string, strings));
            tab.fret_heads.push(match self.head_shape(pitch) {
                HeadShape::Cross => HeadShape::MutedString,
                HeadShape::Diamond => HeadShape::HarmonicFret(each.fret),
                _ => HeadShape::Fret(each.fret),
            });
        }
        // Each number has a pair of its own
        if self.is_in_parentheses && !tab.pitches.is_empty() {
            tab.is_in_parentheses = false;
            tab.notes_in_parentheses = Vec::from_iter(0..tab.pitches.len());
        }
    }
}

impl Grace {
    fn in_tab(&self, strings: u8, is_full: bool) -> Grace {
        Grace {
            notes: Event::for_tab(&self.notes, strings, is_full),
            is_slashed: self.is_slashed && is_full,
            is_slurred: self.is_slurred,
        }
    }
}

/// A stand-in for the pitch of a note on this string: as many steps over C0 as its line is over
/// the lowest one, where every line is two steps over the one before
fn string_place(string: u8, strings: u8) -> Pitch {
    LOWEST_LINE.natural_step(2 * i32::from(strings.saturating_sub(string)))
}
