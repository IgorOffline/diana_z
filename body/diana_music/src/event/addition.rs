//! What can be added to an event, or taken away from it

use super::{Event, SlurPoint};
use crate::{
    AccidentalStyle, Arpeggio, Articulation, Barline, Bow, BreathMark, ChordName, Clef, CurveStyle,
    Duration, Dynamic, Ending, Fermata, Grace, Hairpin, HairpinWord, HeadShape, Instrument,
    JumpSign, Key, Later, Length, LookSpan, Mark, NoteArticulation, NoteFinger, NotePluck,
    NoteString, NoteTechnique, Omission, Pedal, Pitch, ShownAccidental, Side, Sign, SignLook,
    StaffSign, StaffSignChange, Syllable, SyllableEnd, Technique, Tempo, TextPart, Time,
    TremoloPlace, TrillNote, VerseNumber,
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

    /// The same, with a rehearsal mark that has words of its own, such as Solo
    pub fn with_mark_words(self, words: &str) -> Event {
        self.with_styled_mark_words(vec![TextPart::new(words)])
    }

    pub fn with_styled_mark_words(mut self, parts: Vec<TextPart>) -> Event {
        self.mark = Some(Mark::Words(parts));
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

    /// The same, where time signatures start to be written as numbers, also 4/4 and 2/2, or with
    /// false as a C again; it is for all staves of its score, and changes none that is before it
    pub fn with_numeric_times(mut self, is_numeric: bool) -> Event {
        self.numeric_times = Some(is_numeric);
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

    /// The same rest where a note of this pitch would be, also next to other voices
    pub fn at_pitch(mut self, pitch: Pitch) -> Event {
        self.rest_pitch = Some(pitch);
        self
    }

    pub fn with_heads(mut self, heads: HeadShape) -> Event {
        self.heads = heads;
        self
    }

    /// The same, but not drawn: see [`Event::is_hidden`]
    pub fn hidden(mut self) -> Event {
        self.is_hidden = true;
        self
    }

    /// The same, without the head of `pitches()[note]`: see [`Event::hides_head`]; it may be given
    /// for several notes
    pub fn with_hidden_head(mut self, note: usize) -> Event {
        self.hidden_heads.push(note);
        self
    }

    /// The same rest, but only its dots are drawn
    pub fn with_hidden_rest(mut self) -> Event {
        self.hides_rest = true;
        self
    }

    /// The same, but larger or smaller: see [`Event::size`]
    pub fn with_size(mut self, size: i8) -> Event {
        self.size = size;
        self
    }

    /// The same without this sign; it may be given for several signs
    pub fn without(mut self, omission: Omission) -> Event {
        self.omissions.push(omission);
        self
    }

    /// The same, where this sign is not drawn but keeps its room; it may be given for several signs
    pub fn with_hidden_sign(mut self, sign: Omission) -> Event {
        self.hidden_signs.push(sign);
        self
    }

    /// The same, with its stem and signs on this side: see [`Event::voice_side`]
    pub fn with_voice_side(mut self, side: Side) -> Event {
        self.voice_side = Some(side);
        self
    }

    /// The same, so far aside from other voices: see [`Event::shift`]
    pub fn with_shift(mut self, shift: u8) -> Event {
        self.shift = Some(shift);
        self
    }

    /// The same, where what comes after it waits for the end of its words
    pub fn with_room_for_words(mut self) -> Event {
        self.has_room_for_words = true;
        self
    }

    /// The same, with a diamond as the head of `pitches()[note]`
    pub fn with_harmonic(mut self, note: usize) -> Event {
        self.harmonics.push(note);
        self
    }

    /// The same, with an x as the head of `pitches()[note]`
    pub fn with_cross(mut self, note: usize) -> Event {
        self.crosses.push(note);
        self
    }

    /// The same, with its notes played one after another, or not; it is only drawn: when played
    /// they still start together
    pub fn with_arpeggio(mut self, arpeggio: Arpeggio) -> Event {
        self.arpeggio = Some(arpeggio);
        self
    }

    /// The same, sliding on to the next note or chord; it is only drawn: when played it sounds
    /// the same
    pub fn with_slide(mut self) -> Event {
        self.slides = true;
        self
    }

    /// The same, as the first one under a beam: see [`Event::starts_beam`]
    pub fn beam_start(mut self) -> Event {
        self.starts_beam = true;
        self
    }

    pub fn beam_end(mut self) -> Event {
        self.ends_beam = true;
        self
    }

    pub fn without_beam(mut self) -> Event {
        self.has_no_beam = true;
        self
    }

    /// The same, where beams go over so many beats each: see [`crate::BeamRule::beats`]
    pub fn beamed_by(mut self, beats: &'static [u32]) -> Event {
        self.beam_rule.beats = beats;
        self
    }

    /// The same, where no beam goes over several beats: see [`crate::BeamRule::is_only_by_beat`]
    pub fn beamed_by_beat(mut self) -> Event {
        self.beam_rule.is_only_by_beat = true;
        self
    }

    /// The same, where the beam that starts at it is divided: see [`crate::BeamRule::is_divided`]
    pub fn with_divided_beam(mut self) -> Event {
        self.beam_rule.is_divided = true;
        self
    }

    /// The same, with a slur from it to the next event that ends one
    pub fn slur_start(self) -> Event {
        self.with_slur_start(Sign::Slur, None)
    }

    /// The same, with the slur before it ending here; it may start the next one too
    pub fn slur_end(self) -> Event {
        self.with_slur_end(Sign::Slur, None)
    }

    /// The same, with a longer slur, around others, from it to the next event that ends one
    pub fn phrase_start(self) -> Event {
        self.with_slur_start(Sign::Phrase, None)
    }

    pub fn phrase_end(self) -> Event {
        self.with_slur_end(Sign::Phrase, None)
    }

    /// The same, with a slur that starts at `pitches()[note]` instead of around the whole chord
    pub fn slur_start_at(self, note: usize) -> Event {
        self.with_slur_start(Sign::Slur, Some(note))
    }

    pub fn slur_end_at(self, note: usize) -> Event {
        self.with_slur_end(Sign::Slur, Some(note))
    }

    pub fn phrase_start_at(self, note: usize) -> Event {
        self.with_slur_start(Sign::Phrase, Some(note))
    }

    pub fn phrase_end_at(self, note: usize) -> Event {
        self.with_slur_end(Sign::Phrase, Some(note))
    }

    /// The same, with this slur from it to the next event that ends the same one, whatever others
    /// start or end between them: Slur, Phrase, or one with a label; it starts at
    /// `pitches()[note]`, or at the whole chord
    pub fn with_slur_start(mut self, sign: Sign, note: Option<usize>) -> Event {
        self.slur_starts.push(SlurPoint { sign, note });
        self
    }

    pub fn with_slur_end(mut self, sign: Sign, note: Option<usize>) -> Event {
        self.slur_ends.push(SlurPoint { sign, note });
        self
    }

    /// The same, with a trill from it up to the next event that ends one, which is not in it
    pub fn trill_line_start(mut self) -> Event {
        self.starts_trill_line = true;
        self
    }

    /// The same, where its trill plays its note and this one in turns, which is drawn after it as a
    /// small head in parentheses; its accidental may be drawn even where it would not be needed
    pub fn with_trill_note(mut self, pitch: Pitch, shows_accidental: bool) -> Event {
        self.trill_note = Some(TrillNote {
            pitch,
            shows_accidental,
        });
        self
    }

    pub fn trill_line_end(mut self) -> Event {
        self.ends_trill_line = true;
        self
    }

    /// The same, with these words, such as rit., and a dashed line from it to the next event that
    /// ends one; they do not change the tempo
    pub fn words_line_start(mut self, words: &str) -> Event {
        self.words_with_line = Some(words.to_string());
        self
    }

    pub fn words_line_end(mut self) -> Event {
        self.ends_words_line = true;
        self
    }

    /// The same, this loud, and so is what follows until the next dynamic, unless it is a sudden
    /// one: see [`Dynamic::is_sudden`]
    pub fn with_dynamic(mut self, dynamic: Dynamic) -> Event {
        self.dynamic = Some(dynamic);
        self
    }

    /// The same, getting louder or softer until the next event that ends a hairpin
    pub fn hairpin_start(mut self, hairpin: Hairpin) -> Event {
        self.hairpin = Some(hairpin);
        self
    }

    /// The same as [`Event::hairpin_start`], but drawn as this word and a dashed line
    pub fn hairpin_word_start(mut self, word: HairpinWord) -> Event {
        self.hairpin = Some(word.hairpin());
        self.hairpin_word = Some(word);
        self
    }

    pub fn hairpin_end(mut self) -> Event {
        self.has_hairpin_end = true;
        self
    }

    /// The same with a dynamic or hairpin that comes while it goes on: `marks` is a silence with
    /// these marks, which come when that silence is over, counted from the start of this event and
    /// in the same tuplets; those that come first are added first
    pub fn with_later(mut self, marks: Event) -> Event {
        let wait = Length {
            tuplet: self.length.tuplet,
            inner_tuplet: self.length.inner_tuplet,
            ..marks.length
        };
        self.laters.push(Later {
            ticks: wait.ticks(),
            marks,
        });
        self
    }

    /// The same with the syllables and numbers of verses of `sung`, a silence, that come so many
    /// ticks after its start, while it goes on
    pub fn with_syllables_later(mut self, ticks: u32, sung: Event) -> Event {
        let index = self.laters.partition_point(|later| later.ticks < ticks);
        if let Some(later) = self.laters.get_mut(index)
            && later.ticks == ticks
        {
            later.marks.add_syllables(&sung);
        } else {
            self.laters.insert(index, Later { ticks, marks: sung });
        }
        self
    }

    /// Adds the syllables and numbers of verses of another event to its own
    pub(crate) fn add_syllables(&mut self, other: &Event) {
        self.syllables.extend(other.syllables.iter().cloned());
        self.verse_numbers
            .extend(other.verse_numbers.iter().cloned());
    }

    /// The same, with this pedal of the piano going down here until it goes up again; an event
    /// with both has it go up first
    pub fn pedal_down(mut self, pedal: Pedal) -> Event {
        self.pressed_pedals.push(pedal);
        self
    }

    /// The same, with this pedal going up here, which ends the notes that only it held
    pub fn pedal_up(mut self, pedal: Pedal) -> Event {
        self.lifted_pedals.push(pedal);
        self
    }

    /// Moves what the pedals do at the other event, which starts at the same time, to this one
    pub fn take_pedals(&mut self, other: &mut Event) {
        for pedal in other.lifted_pedals.drain(..) {
            if !self.lifted_pedals.contains(&pedal) {
                self.lifted_pedals.push(pedal);
            }
        }
        for pedal in other.pressed_pedals.drain(..) {
            if !self.pressed_pedals.contains(&pedal) {
                self.pressed_pedals.push(pedal);
            }
        }
    }

    /// The same, held for as long as the musicians like; it is only drawn: when played it is not
    /// longer
    pub fn with_fermata(mut self, fermata: Fermata) -> Event {
        self.fermata = Some(fermata);
        self
    }

    /// The same, played with this stroke of the bow; it is only drawn: when played it sounds
    /// the same
    pub fn bowed(mut self, bow: Bow) -> Event {
        self.bow = Some(bow);
        self
    }

    /// The same, played with this finger, or with one more for a chord: 1 to 5, or 0 for none, as
    /// on an open string, or [`crate::THUMB`]; it is only drawn
    pub fn with_finger(mut self, finger: u8) -> Event {
        self.fingers.push(finger);
        self
    }

    /// The same, with a finger for one note of the chord: that of `pitches()[note]`
    pub fn with_note_finger(mut self, note: usize, finger: u8) -> Event {
        self.note_fingers.push(NoteFinger { note, finger });
        self
    }

    /// The same, with `pitches()[note]` played on this string
    pub fn with_note_string(mut self, note: usize, string: u8) -> Event {
        self.note_strings.push(NoteString { note, string });
        self
    }

    /// The same, with `pitches()[note]` plucked by this finger of the right hand, 1 to 5
    pub fn with_note_pluck(mut self, note: usize, finger: u8) -> Event {
        self.note_plucks.push(NotePluck { note, finger });
        self
    }

    /// The same, in parentheses: see [`Event::is_in_parentheses`]
    pub fn in_parentheses(mut self) -> Event {
        self.is_in_parentheses = true;
        self
    }

    /// The same, with parentheses around `pitches()[note]` alone
    pub fn with_note_in_parentheses(mut self, note: usize) -> Event {
        self.notes_in_parentheses.push(note);
        self
    }

    /// The same, with the accidental of `pitches()[note]` drawn in any case, maybe in parentheses
    pub fn with_shown_accidental(mut self, note: usize, has_parentheses: bool) -> Event {
        self.shown_accidentals.push(ShownAccidental {
            note,
            has_parentheses,
        });
        self
    }

    /// The same, with words such as pizz. over it, or over those it has there already;
    /// they are only drawn
    pub fn with_text_over(self, words: &str) -> Event {
        self.with_styled_text_over(vec![TextPart::new(words)])
    }

    pub fn with_styled_text_over(mut self, parts: Vec<TextPart>) -> Event {
        self.texts_over.push(parts);
        self
    }

    /// The same, with words under it, or under those it has there already
    pub fn with_text_under(self, words: &str) -> Event {
        self.with_styled_text_under(vec![TextPart::new(words)])
    }

    pub fn with_styled_text_under(mut self, parts: Vec<TextPart>) -> Event {
        self.texts_under.push(parts);
        self
    }

    /// The same, with a syllable of this verse that is sung to it: see [`Event::syllables`]
    pub fn with_syllable(self, verse: usize, text: &str, end: SyllableEnd) -> Event {
        self.with_styled_syllable(verse, vec![TextPart::new(text)], end)
    }

    /// The same with a syllable in styles of its own
    pub fn with_styled_syllable(
        mut self,
        verse: usize,
        parts: Vec<TextPart>,
        end: SyllableEnd,
    ) -> Event {
        self.syllables.push(Syllable { verse, parts, end });
        self
    }

    /// The same, with this number of the verse in front of its syllable
    pub fn with_verse_number(mut self, verse: usize, text: &str) -> Event {
        self.verse_numbers.push(VerseNumber {
            verse,
            text: text.to_string(),
        });
        self
    }

    /// The same, with the name of its chord: see [`Event::chord_name`]
    pub fn with_chord_name(self, name: ChordName) -> Event {
        self.with_chord_name_in(0, name)
    }

    /// The same for one that is drawn in the line of chord names at this place
    pub fn with_chord_name_in(mut self, line: usize, name: ChordName) -> Event {
        self.chord_names.push((line, name));
        self
    }

    /// The same, with the syllable of this verse from a note before held over it
    pub fn held_in_verse(mut self, verse: usize) -> Event {
        self.held_verses.push(verse);
        self
    }

    /// The same, with this sign over it too; only the ornaments among them are heard as well
    pub fn with_technique(mut self, technique: Technique) -> Event {
        self.techniques.push(technique);
        self
    }

    /// The same, but the sign is for `pitches()[note]`: an ornament is played on that note, and a
    /// slide is drawn in front of it; the others are where they always are
    pub fn with_note_technique(mut self, note: usize, technique: Technique) -> Event {
        self.note_techniques.push(NoteTechnique { note, technique });
        self.with_technique(technique)
    }

    /// The same, but struck again and again for as long as it lasts: a quarter with a tremolo of
    /// sixteenths sounds like four of them; `each` is shorter than the note
    pub fn with_tremolo(mut self, each: Duration) -> Event {
        self.tremolo = Some(each);
        self
    }

    /// The same as the first of two that are struck in turn, each with strokes as short as `each`;
    /// the second one is right after it, and both are written as long as they last together
    pub fn tremolo_start(mut self, each: Duration) -> Event {
        self.tremolo = Some(each);
        self.tremolo_place = Some(TremoloPlace::Start);
        self
    }

    /// The second one, see [`Event::tremolo_start`]
    pub fn tremolo_end(mut self, each: Duration) -> Event {
        self.tremolo = Some(each);
        self.tremolo_place = Some(TremoloPlace::End);
        self
    }

    pub fn articulated(mut self, articulation: Articulation) -> Event {
        self.articulations.push(articulation);
        self
    }

    /// The same, with this articulation for only `pitches()[note]`; it is drawn like the others,
    /// but only that note is played so
    pub fn with_note_articulation(mut self, note: usize, articulation: Articulation) -> Event {
        self.note_articulations
            .push(NoteArticulation { note, articulation });
        self
    }

    /// The same, with this sign of it on this side, wherever it would be otherwise
    pub fn on_side(mut self, sign: Sign, side: Side) -> Event {
        self.sides.push((sign, side));
        self
    }

    /// The same, with this Slur, Phrase or Tie of it drawn in this style
    pub fn with_curve_style(mut self, sign: Sign, style: CurveStyle) -> Event {
        self.curve_styles.push((sign, style));
        self
    }
}
