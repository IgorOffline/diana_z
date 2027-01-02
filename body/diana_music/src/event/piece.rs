//! An event as several: its parts one after another, and the strokes of its tremolo

use super::{Event, SlurPoint, find};
use crate::{Later, Length, Omission, Pitch, Sign, SyllableEnd};

impl Event {
    /// Every stroke of its tremolo as an event of its own; only the event itself when it has none,
    /// or one that does not fill it exactly
    ///
    /// Each stroke is as short as the event's articulations say, but only the first one is harder
    pub fn strokes(&self) -> Vec<Event> {
        let Some(each) = self.tremolo else {
            return vec![self.clone()];
        };
        let stroke = self.length.before_end(each);
        let last = Length {
            duration: each,
            dots: 0,
            exact_ticks: 0,
            ..self.length
        };
        let count = self.ticks() / stroke.ticks();
        if count == 0 || count * stroke.ticks() != self.ticks() {
            return vec![self.clone()];
        }
        let mut lengths = vec![stroke; count as usize - 1];
        lengths.push(last);

        let mut strokes = self.pieces(&lengths);
        let last_index = strokes.len() - 1;
        for (index, stroke) in strokes.iter_mut().enumerate() {
            stroke.tremolo = None;
            stroke.tremolo_place = None;
            if index < last_index {
                stroke.is_tied = false;
                stroke.tied_notes.clear();
            }
            if index > 0 {
                for &articulation in &self.articulations {
                    if !articulation.is_harder() {
                        stroke.articulations.push(articulation);
                    }
                }
                for &each in &self.note_articulations {
                    if !each.articulation.is_harder() {
                        stroke.note_articulations.push(each);
                    }
                }
            }
        }
        strokes
    }

    /// The pitches that are held on into `next`: those of its tied notes that `next` has too
    pub fn held_into(&self, next: &Event) -> Vec<Pitch> {
        let mut held: Vec<Pitch> = Vec::new();
        for &pitch in &self.pitches {
            // Two drums may share a place, but a tie is between two notes of the same one
            let is_same =
                next.pitches.contains(&pitch) && self.drum_at(pitch) == next.drum_at(pitch);
            if self.ties(pitch) && is_same {
                held.push(pitch);
            }
        }
        held
    }

    /// The same event as several, one after another, with these lengths: a note or chord is tied
    /// from each to the next, and the last one is tied on as the event itself was; the first one
    /// has its other voices, grace notes, tempo, mark, key, clef, staff, octave sign, time
    /// signature, dynamic, hairpins, pedals, bow stroke, fingers, shown accidentals, techniques,
    /// arpeggio, open tie before it and articulations, and the last one its fermata, slide, open
    /// tie after it, small notes at its end, breath mark, line break and barline;
    /// repeat signs and endings stay around all of them, and each has its tremolo
    ///
    /// A slur goes over all of them, but where one slur ends and another starts they do not
    /// overlap: the first one ends at the first piece, and the second one starts at the last;
    /// other lines start at the first piece, and those before them end there; what comes while the
    /// event goes on is at the piece that has its time
    pub(crate) fn pieces(&self, lengths: &[Length]) -> Vec<Event> {
        let mut pieces: Vec<Event> = Vec::new();
        for (index, &length) in lengths.iter().enumerate() {
            let is_first = index == 0;
            let is_last = index == lengths.len() - 1;
            let mut slur_starts: Vec<SlurPoint> = Vec::new();
            for &point in &self.slur_starts {
                let is_after_another = find(&self.slur_ends, point.sign).is_some();
                let starts_here = if is_after_another { is_last } else { is_first };
                if starts_here {
                    slur_starts.push(point);
                }
            }
            let mut slur_ends: Vec<SlurPoint> = Vec::new();
            for &point in &self.slur_ends {
                let is_before_another = find(&self.slur_starts, point.sign).is_some();
                let ends_here = if is_before_another { is_first } else { is_last };
                if ends_here {
                    slur_ends.push(point);
                }
            }
            pieces.push(Event {
                pitches: self.pitches.clone(),
                drums: self.drums.clone(),
                drum_style: self.drum_style,
                length,
                bar_rest: None,
                bar_count: 1,
                rest_goes_on: None,
                rest_pitch: self.rest_pitch,
                again: None,
                is_skip: self.is_skip,
                tempo: if is_first { self.tempo } else { None },
                mark: if is_first { self.mark.clone() } else { None },
                end_mark: if is_last { self.end_mark.clone() } else { None },
                words_before: if is_first {
                    self.words_before.clone()
                } else {
                    None
                },
                tempo_words: if is_first {
                    self.tempo_words.clone()
                } else {
                    None
                },
                key: if is_first { self.key } else { None },
                clef: if is_first { self.clef } else { None },
                staff: if is_first { self.staff } else { None },
                time: if is_first { self.time } else { None },
                numeric_times: if is_first { self.numeric_times } else { None },
                staff_time_style: if is_first {
                    self.staff_time_style
                } else {
                    None
                },
                instrument: if is_first { self.instrument } else { None },
                transposition: if is_first { self.transposition } else { None },
                accidental_style: if is_first {
                    self.accidental_style
                } else {
                    None
                },
                staff_signs: if is_first {
                    self.staff_signs.clone()
                } else {
                    Vec::new()
                },
                merges: if is_first {
                    self.merges.clone()
                } else {
                    Vec::new()
                },
                ottava: if is_first { self.ottava } else { None },
                grace: if is_first { self.grace.clone() } else { None },
                other_voices: if is_first {
                    self.other_voices.clone()
                } else {
                    Vec::new()
                },
                is_in_voices: self.is_in_voices,
                partial: if is_first { self.partial } else { None },
                starts_cadenza: self.starts_cadenza && is_first,
                ends_cadenza: self.ends_cadenza && is_last,
                repeat_starts: if is_first { self.repeat_starts } else { 0 },
                repeat_passes: if is_last {
                    self.repeat_passes.clone()
                } else {
                    Vec::new()
                },
                ending: if is_first { self.ending.clone() } else { None },
                ending_ends: if is_last { self.ending_ends } else { 0 },
                by_segno: self.by_segno,
                is_fine: self.is_fine && is_last,
                after_grace: if is_last {
                    self.after_grace.clone()
                } else {
                    None
                },
                breath: if is_last { self.breath } else { None },
                has_line_break: self.has_line_break && is_last,
                has_page_break: self.has_page_break && is_last,
                has_no_break: self.has_no_break && is_last,
                has_no_page_break: self.has_no_page_break && is_last,
                sign_after: if is_last { self.sign_after } else { None },
                words_after: if is_last {
                    self.words_after.clone()
                } else {
                    None
                },
                jump_after: if is_last {
                    self.jump_after.clone()
                } else {
                    None
                },
                barline: if is_last { self.barline } else { None },
                is_tied: self.is_tied || !is_last && !self.is_rest(),
                tied_notes: self.tied_notes.clone(),
                slides: self.slides && is_last,
                heads: self.heads,
                shape_notes: self.shape_notes,
                tonic: self.tonic,
                is_hidden: self.is_hidden,
                hidden_heads: self.hidden_heads.clone(),
                hides_rest: self.hides_rest,
                size: self.size,
                omissions: self.omissions.clone(),
                hidden_signs: self.hidden_signs.clone(),
                colors: self.colors.clone(),
                look: self.look.clone(),
                head_colors: self.head_colors.clone(),
                voice_side: self.voice_side,
                starts_voice: self.starts_voice && is_first,
                goes_on_in_voices: self.goes_on_in_voices && is_first,
                ends_voice: self.ends_voice && is_last,
                is_alone: self.is_alone,
                shift: self.shift,
                has_room_for_words: self.has_room_for_words,
                harmonics: self.harmonics.clone(),
                crosses: self.crosses.clone(),
                arpeggio: if is_first { self.arpeggio } else { None },
                bend_after: if is_last { self.bend_after } else { None },
                has_open_tie_after: self.has_open_tie_after && is_last,
                has_open_tie_before: self.has_open_tie_before && is_first,
                open_notes_after: if is_last {
                    self.open_notes_after.clone()
                } else {
                    Vec::new()
                },
                open_notes_before: if is_first {
                    self.open_notes_before.clone()
                } else {
                    Vec::new()
                },
                starts_beam: self.starts_beam && is_first,
                ends_beam: self.ends_beam && is_last,
                has_no_beam: self.has_no_beam,
                beam_rule: self.beam_rule,
                slur_starts,
                slur_ends,
                starts_trill_line: self.starts_trill_line && is_first,
                trill_note: if is_first { self.trill_note } else { None },
                ends_trill_line: self.ends_trill_line && is_first,
                words_with_line: if is_first {
                    self.words_with_line.clone()
                } else {
                    None
                },
                words_line_text: if is_first {
                    self.words_line_text.clone()
                } else {
                    Vec::new()
                },
                ends_words_line: self.ends_words_line && is_first,
                dynamic: if is_first { self.dynamic } else { None },
                dynamic_text: if is_first {
                    self.dynamic_text.clone()
                } else {
                    Vec::new()
                },
                hairpin: if is_first { self.hairpin } else { None },
                hairpin_word: if is_first { self.hairpin_word } else { None },
                hairpin_text: if is_first {
                    self.hairpin_text.clone()
                } else {
                    Vec::new()
                },
                has_hairpin_end: self.has_hairpin_end && is_first,
                laters: Vec::new(),
                lifted_pedals: if is_first {
                    self.lifted_pedals.clone()
                } else {
                    Vec::new()
                },
                pressed_pedals: if is_first {
                    self.pressed_pedals.clone()
                } else {
                    Vec::new()
                },
                fermata: if is_last { self.fermata } else { None },
                bow: if is_first { self.bow } else { None },
                fingers: if is_first {
                    self.fingers.clone()
                } else {
                    Vec::new()
                },
                note_fingers: if is_first {
                    self.note_fingers.clone()
                } else {
                    Vec::new()
                },
                note_strings: if is_first {
                    self.note_strings.clone()
                } else {
                    Vec::new()
                },
                note_frets: self.note_frets.clone(),
                fret_heads: self.fret_heads.clone(),
                held_frets: self.held_frets.clone(),
                rising_slides: self.rising_slides.clone(),
                note_plucks: if is_first {
                    self.note_plucks.clone()
                } else {
                    Vec::new()
                },
                is_in_parentheses: self.is_in_parentheses,
                notes_in_parentheses: self.notes_in_parentheses.clone(),
                shown_accidentals: if is_first {
                    self.shown_accidentals.clone()
                } else {
                    Vec::new()
                },
                texts_over: if is_first {
                    self.texts_over.clone()
                } else {
                    Vec::new()
                },
                texts_under: if is_first {
                    self.texts_under.clone()
                } else {
                    Vec::new()
                },
                syllables: if is_first {
                    self.syllables.clone()
                } else {
                    Vec::new()
                },
                verse_numbers: if is_first {
                    self.verse_numbers.clone()
                } else {
                    Vec::new()
                },
                chord_labels: if is_first {
                    self.chord_labels.clone()
                } else {
                    Vec::new()
                },
                held_verses: if is_first {
                    self.held_verses.clone()
                } else {
                    self.verses_held_on()
                },
                techniques: if is_first {
                    self.techniques.clone()
                } else {
                    Vec::new()
                },
                note_techniques: if is_first {
                    self.note_techniques.clone()
                } else {
                    Vec::new()
                },
                tremolo: self.tremolo,
                tremolo_place: self.tremolo_place,
                sides: self.sides.clone(),
                curve_styles: self.curve_styles.clone(),
                head_sides: self.head_sides.clone(),
                tuplet_bracket: self.tuplet_bracket,
                articulations: if is_first {
                    self.articulations.clone()
                } else {
                    Vec::new()
                },
                note_articulations: if is_first {
                    self.note_articulations.clone()
                } else {
                    Vec::new()
                },
            });
        }
        let mut start = 0;
        for piece in &mut pieces {
            let end = start + piece.ticks();
            for later in &self.laters {
                if later.ticks >= start && later.ticks < end {
                    piece.add_later(later, later.ticks - start);
                }
            }
            start = end;
        }
        pieces
    }

    /// Gives a piece what comes so many ticks after its start; what comes right at its start
    /// becomes its own dynamic, hairpin or syllable
    fn add_later(&mut self, later: &Later, ticks: u32) {
        let marks = &later.marks;
        if ticks > 0 {
            self.laters.push(Later {
                ticks,
                marks: marks.clone(),
            });
            return;
        }
        self.add_syllables(marks);
        self.dynamic = marks.dynamic;
        self.dynamic_text = marks.dynamic_text.clone();
        self.hairpin = marks.hairpin;
        self.hairpin_word = marks.hairpin_word;
        self.hairpin_text = marks.hairpin_text.clone();
        self.has_hairpin_end = marks.has_hairpin_end;
        self.look.take_dynamics(&marks.look);
        for sign in [Omission::DynamicText, Omission::Hairpin] {
            self.omissions.retain(|&each| each != sign);
            self.hidden_signs.retain(|&each| each != sign);
            self.colors.retain(|&(each, _)| each != sign);
            if let Some(color) = marks.color(sign) {
                self.colors.push((sign, color));
            }
            if marks.omits(sign) {
                self.omissions.push(sign);
            }
            if marks.hides(sign) {
                self.hidden_signs.push(sign);
            }
        }
        let mut sides = marks.sides.clone();
        for &(sign, side) in &self.sides {
            if sign != Sign::Dynamic && sign != Sign::Hairpin {
                sides.push((sign, side));
            }
        }
        self.sides = sides;
    }

    /// The other way around: this rest for a whole bar and others after it as one for so many bars,
    /// with what is at the end of the last one
    pub fn over_bars(&self, count: u32, last: &Event) -> Event {
        Event {
            bar_count: count,
            ends_cadenza: last.ends_cadenza,
            repeat_passes: last.repeat_passes.clone(),
            ending_ends: last.ending_ends,
            is_fine: last.is_fine,
            breath: last.breath,
            has_line_break: last.has_line_break,
            has_page_break: last.has_page_break,
            has_no_break: last.has_no_break,
            has_no_page_break: last.has_no_page_break,
            sign_after: last.sign_after,
            words_after: last.words_after.clone(),
            end_mark: last.end_mark.clone(),
            jump_after: last.jump_after.clone(),
            barline: last.barline,
            ..self.clone()
        }
    }

    /// What a later piece of it holds on: the verses that it holds, and those whose syllable it has
    /// with a line after it
    fn verses_held_on(&self) -> Vec<usize> {
        let mut verses = self.held_verses.clone();
        for syllable in &self.syllables {
            if syllable.end == SyllableEnd::Extender {
                verses.push(syllable.verse);
            }
        }
        verses
    }
}
