//! What can be added to an event, or taken away from it: what is around it in the music, such
//! as a tempo, a key, a repeat or a tie; sign_addition.rs has the signs at its notes

use super::Event;
use crate::{
    AccidentalStyle, Barline, BreathMark, Clef, EndMark, Ending, Grace, Instrument, JumpSign, Key,
    Length, LookSpan, Mark, MarkFormat, MergeChange, MergeKind, Pitch, SignLook, StaffSign,
    StaffSignChange, Tempo, TextPart, Time, TimeStyle,
};

impl Event {
    pub fn with_tempo(mut self, tempo: Tempo) -> Event {
        self.tempo = Some(tempo);
        self
    }

    /// The same, with words such as Allegro over it, in front of its new tempo if it has one; alone
    /// they are only drawn: the music stays as fast as it was
    pub fn with_tempo_words(self, words: &str) -> Event {
        self.with_styled_tempo_words(vec![TextPart::new(words).bold()])
    }

    /// The same with words in styles of their own, which are not bold without [`TextPart::bold`]
    pub fn with_styled_tempo_words(mut self, parts: Vec<TextPart>) -> Event {
        self.tempo_words = Some(parts);
        self
    }

    /// The same, with words over the staff that start where it does, or at the barline in front of
    /// it, such as Trio
    pub fn with_words_before(mut self, words: &str) -> Event {
        self.words_before = Some(vec![TextPart::new(words)]);
        self
    }

    /// The same with words in styles of their own
    pub fn with_styled_words_before(mut self, parts: Vec<TextPart>) -> Event {
        self.words_before = Some(parts);
        self
    }

    /// The same, with the rehearsal mark of this number at its start: 1 is A
    pub fn with_mark(mut self, number: u32) -> Event {
        self.mark = Some(Mark::Number(number));
        self
    }

    /// The same, with a rehearsal mark that is written in this way
    pub fn with_formatted_mark(mut self, format: MarkFormat, number: u32) -> Event {
        self.mark = Some(Mark::Formatted(format, number));
        self
    }

    /// The same, with a rehearsal mark that has words of its own, such as Solo
    pub fn with_mark_words(self, words: &str) -> Event {
        self.with_styled_mark_words(vec![TextPart::new(words)])
    }

    pub fn with_styled_mark_words(mut self, parts: Vec<TextPart>) -> Event {
        self.mark = Some(Mark::Words(parts));
        self
    }

    /// The same, with this mark at the end of the music, right after it
    pub fn with_end_mark(mut self, mark: EndMark) -> Event {
        self.end_mark = Some(mark);
        self
    }

    pub fn with_key(mut self, key: Key) -> Event {
        self.key = Some(key);
        self
    }

    /// The same, on another staff of its score from here on, where 0 is the highest one: that is
    /// where the notes are written, but they still belong to the music of their own staff
    pub fn with_staff(mut self, staff: usize) -> Event {
        self.staff = Some(staff);
        self
    }

    pub fn with_clef(mut self, clef: Clef) -> Event {
        self.clef = Some(clef);
        self
    }

    /// The same, with a new time signature from here on, in all staves of its score; it is at the
    /// start of a bar
    pub fn with_time(mut self, time: Time) -> Event {
        self.time = Some(time);
        self
    }

    pub fn with_instrument(mut self, instrument: Instrument) -> Event {
        self.instrument = Some(instrument);
        self
    }

    /// The same, where the notes of its staff start to sound higher or lower than they are written:
    /// a middle C sounds like this note
    pub fn with_transposition(mut self, middle_c: Pitch) -> Event {
        self.transposition = Some(middle_c);
        self
    }

    /// The same, where the notes of its staff start to have their accidentals in this way
    pub fn with_accidental_style(mut self, style: AccidentalStyle) -> Event {
        self.accidental_style = Some(style);
        self
    }

    /// The same, where this sign of its staff looks another way from there on or only there; it may
    /// be given for several signs
    pub fn with_staff_sign(mut self, sign: StaffSign, look: SignLook, span: LookSpan) -> Event {
        self.staff_signs.push(StaffSignChange { sign, look, span });
        self
    }

    /// The same, where different notes of the voices of its staff start to share one place, or,
    /// with false, stop doing so
    pub fn with_merge(mut self, kind: MergeKind, is_on: bool) -> Event {
        self.merges.push(MergeChange {
            kind,
            is_on,
            is_once: false,
        });
        self
    }

    /// The same as `with_merge`, but only for the notes that start together with it
    pub fn with_merge_once(mut self, kind: MergeKind, is_on: bool) -> Event {
        self.merges.push(MergeChange {
            kind,
            is_on,
            is_once: true,
        });
        self
    }

    /// The same, where time signatures start to be written as numbers, also 4/4 and 2/2, or with
    /// false as a C again; it is for all staves of its score, and changes none that is before it
    pub fn with_numeric_times(mut self, is_numeric: bool) -> Event {
        self.numeric_times = Some(is_numeric);
        self
    }

    /// The same, where the time signatures of its own staff start to be written in this style, or
    /// with None as those of all staves again
    pub fn with_staff_time_style(mut self, style: Option<TimeStyle>) -> Event {
        self.staff_time_style = Some(style);
        self
    }

    /// The same, with these small notes just before it; it is a note or chord
    pub fn with_grace(mut self, grace: Grace) -> Event {
        self.grace = Some(grace);
        self
    }

    /// The same, where another voice starts on the same staff: these events are played one after
    /// another while the event itself, and those after it, go on as the first voice
    ///
    /// Used once it adds the second voice, and used again the third and the fourth; each ends
    /// together with one of the events of the first, and starts no other voices
    pub fn with_voice(mut self, events: Vec<Event>) -> Event {
        self.other_voices.push(events);
        self
    }

    /// The same with only these voices next to the first one
    pub(crate) fn with_other_voices(mut self, voices: Vec<Vec<Event>>) -> Event {
        self.other_voices = voices;
        self
    }

    /// The same, where the bar that it is in ends so long after its start, in all staves; at the
    /// start of the music this is the pickup of its staff instead
    pub fn with_partial(mut self, length: Length) -> Event {
        self.partial = Some(length);
        self
    }

    /// The same, as the first event of a cadenza: free music without bars, in all staves
    pub fn cadenza_start(mut self) -> Event {
        self.starts_cadenza = true;
        self
    }

    pub fn cadenza_end(mut self) -> Event {
        self.ends_cadenza = true;
        self
    }

    /// The same, with a repeat sign before it: the next repeat sign that ends a repeat goes back
    /// to here
    pub fn repeat_start(mut self) -> Event {
        self.repeat_starts += 1;
        self
    }

    /// The same, with a repeat sign after it: what is between the two signs is played this many
    /// times in all
    pub fn repeat_end(mut self, passes: u32) -> Event {
        self.repeat_passes.push(passes);
        self
    }

    /// The same, as the first event of an ending: the repeat it belongs to started before it, and
    /// the endings of one repeat follow each other
    pub fn ending_start(mut self, ending: Ending) -> Event {
        self.ending = Some(ending);
        self
    }

    /// The same, as the last event of an ending; used once more for each one around it that ends
    /// here too
    pub fn ending_end(mut self) -> Event {
        self.ending_ends += 1;
        self
    }

    /// The same, with its repeat starts, ends and endings written with a segno: see
    /// [`Event::is_by_segno`]
    pub fn by_segno(mut self) -> Event {
        self.by_segno = true;
        self
    }

    /// The same, as the last event of the music, the last time it is played: see
    /// [`Event::is_fine`]
    pub fn fine(mut self) -> Event {
        self.is_fine = true;
        self
    }

    /// The same rest for a whole bar, as a later bar of the rest before it; `is_compressed` asks
    /// for all of them in one bar, with their number over it
    pub fn going_on(mut self, is_compressed: bool) -> Event {
        self.rest_goes_on = Some(is_compressed);
        self
    }

    /// The same, without repeat signs around it and in no ending
    pub(crate) fn without_repeat(&self) -> Event {
        let mut plain = self.clone();
        plain.repeat_starts = 0;
        plain.repeat_passes = Vec::new();
        plain.ending = None;
        plain.ending_ends = 0;
        plain.by_segno = false;
        plain
    }

    /// A rest as long as this event, with the dynamic and hairpins that it has, as these are for
    /// all voices of a staff, and the end of a trill, which may have started on this staff
    pub(crate) fn silent(&self) -> Event {
        let mut silent = Event::rest(self.length);
        silent.bar_rest = self.bar_rest;
        silent.again = self.again;
        silent.dynamic = self.dynamic;
        silent.hairpin = self.hairpin;
        silent.hairpin_word = self.hairpin_word;
        silent.has_hairpin_end = self.has_hairpin_end;
        silent.laters = self.laters.clone();
        silent.is_in_voices = self.is_in_voices;
        silent.ends_trill_line = self.ends_trill_line;
        silent
    }

    /// The same, where the notes start to be written this many octaves lower than they sound, under
    /// a bracket with an 8, 15 or 22; below 0 they are written higher, over one, and with 0 as they
    /// sound; at most three octaves can be drawn
    pub fn with_ottava(mut self, octaves: i32) -> Event {
        self.ottava = Some(octaves);
        self
    }

    /// The same, with these small notes at its end, such as after a trill; it is a note or chord
    pub fn with_after_grace(mut self, after_grace: Grace) -> Event {
        self.after_grace = Some(after_grace);
        self
    }

    pub fn with_breath_after(mut self, breath: BreathMark) -> Event {
        self.breath = Some(breath);
        self
    }

    /// The same, as the last event of its line of music, in all staves of a score; it must be the
    /// last one of its bar, or one with its own barline after it
    pub fn with_line_break_after(mut self) -> Event {
        self.has_line_break = true;
        self
    }

    /// The same, but the next line is on a new page too, where there are pages
    pub fn with_page_break_after(mut self) -> Event {
        self.has_page_break = true;
        self.with_line_break_after()
    }

    /// The line goes on after it, also where it would end otherwise
    pub fn with_no_break_after(mut self) -> Event {
        self.has_no_break = true;
        self
    }

    /// The page goes on after it, where there are pages
    pub fn with_no_page_break_after(mut self) -> Event {
        self.has_no_page_break = true;
        self
    }

    pub fn with_sign_after(mut self, sign: JumpSign) -> Event {
        self.sign_after = Some(sign);
        self
    }

    /// The same, with words over the staff that end where it does, such as D.S. al Coda
    pub fn with_words_after(mut self, words: &str) -> Event {
        self.words_after = Some(vec![TextPart::new(words)]);
        self
    }

    /// The same with words in styles of their own
    pub fn with_styled_words_after(mut self, parts: Vec<TextPart>) -> Event {
        self.words_after = Some(parts);
        self
    }

    /// The same, with a D.S. or D.C. under the staff that ends where it does
    pub fn with_jump_after(mut self, words: &str) -> Event {
        self.jump_after = Some(words.to_string());
        self
    }

    /// The same, with this barline right after it, in place of the usual one if there is one; it is
    /// for all staves of a score
    pub fn with_barline_after(mut self, barline: Barline) -> Event {
        self.barline = Some(barline);
        self
    }

    /// The same, held on into the next note or chord: each pitch that the next one has too
    pub fn tied(mut self) -> Event {
        self.is_tied = true;
        self
    }

    /// The same, with only `pitches()[note]` held on into the next note or chord, which must have
    /// that pitch too; it may be given for several notes
    pub fn with_tied_note(mut self, note: usize) -> Event {
        self.tied_notes.push(note);
        self
    }

    /// The same, with a curve after each of its notes: see [`Event::bend_after`]
    pub fn with_bend_after(mut self, steps: i8) -> Event {
        self.bend_after = Some(steps);
        self
    }

    /// The same, with a short tie to nothing after each of its notes, which asks to let them ring
    /// on; it is only drawn: when played they are as long as they were
    pub fn with_open_tie_after(mut self) -> Event {
        self.has_open_tie_after = true;
        self
    }

    /// The same, with a short tie from nothing before each of its notes, such as at the start of a
    /// second ending, where the note that they go on from is not the one before them; it is only
    /// drawn: when played they start again
    pub fn with_open_tie_before(mut self) -> Event {
        self.has_open_tie_before = true;
        self
    }

    /// The same, with a short tie to nothing after only `pitches()[note]`; it may be given for
    /// several notes
    pub fn with_open_tie_after_note(mut self, note: usize) -> Event {
        self.open_notes_after.push(note);
        self
    }

    /// The same, with a short tie from nothing before only `pitches()[note]`; it may be given for
    /// several notes
    pub fn with_open_tie_before_note(mut self, note: usize) -> Event {
        self.open_notes_before.push(note);
        self
    }
}
