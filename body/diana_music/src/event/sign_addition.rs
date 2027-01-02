//! What can be added to the notes of an event, or taken away from them: heads, beams, slurs,
//! dynamics, words and the other signs that are drawn at them

use super::{Event, SlurPoint};
use crate::{
    Arpeggio, Articulation, Bow, ChordLabel, ChordName, Color, CurveStyle, Duration, Dynamic,
    Fermata, FretDiagram, Hairpin, HairpinWord, HeadShape, HeadSide, Later, Length, Letter,
    NoteArticulation, NoteFinger, NoteFret, NotePluck, NoteString, NoteTechnique, Omission, Pedal,
    PedalStyle, Pitch, ShapeNotes, ShownAccidental, Side, Sign, Syllable, SyllableEnd, Technique,
    TextPart, TremoloPlace, TrillNote, TupletBracket, VerseNumber,
};

impl Event {
    /// The same rest where a note of this pitch would be, also next to other voices
    pub fn at_pitch(mut self, pitch: Pitch) -> Event {
        self.rest_pitch = Some(pitch);
        self
    }

    pub fn with_heads(mut self, heads: HeadShape) -> Event {
        self.heads = heads;
        self
    }

    /// The same, with heads that show its notes' places in the scale: see [`Event::set_tonic`]
    pub fn with_shape_notes(mut self, shapes: ShapeNotes) -> Event {
        self.shape_notes = Some(shapes);
        self
    }

    /// Tells it and its small notes the tonic of their key, by which shape notes choose their heads
    pub fn set_tonic(&mut self, tonic: Letter) {
        self.tonic = tonic;
        for grace in [&mut self.grace, &mut self.after_grace]
            .into_iter()
            .flatten()
        {
            for note in &mut grace.notes {
                note.tonic = tonic;
            }
        }
    }

    /// The same, but not drawn: see [`Event::is_hidden`]
    pub fn hidden(mut self) -> Event {
        self.is_hidden = true;
        self
    }

    /// The same, without the head of `pitches()[note]`: see [`Event::hides_head`]; also for several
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

    /// The same, with this sign in a color; it may be given for several signs
    pub fn with_color(mut self, sign: Omission, color: Color) -> Event {
        self.colors.push((sign, color));
        self
    }

    /// The same, with the head of `pitches()[note]` in a color, whatever the others have
    pub fn with_head_color(mut self, note: usize, color: Color) -> Event {
        self.head_colors.push((note, color));
        self
    }

    /// The same, with its stem and signs on this side: see [`Event::voice_side`]
    pub fn with_voice_side(mut self, side: Side) -> Event {
        self.voice_side = Some(side);
        self
    }

    /// The same, as the start of another voice: see [`Event::starts_voice`]
    pub fn with_voice_start(mut self) -> Event {
        self.starts_voice = true;
        self
    }

    /// The same, for one whose voice goes on beside others: see [`Event::goes_on_in_voices`]
    pub fn going_on_in_voices(mut self) -> Event {
        self.goes_on_in_voices = true;
        self
    }

    /// The same, as the end of its voice: see [`Event::ends_voice`]
    pub fn with_voice_end(mut self) -> Event {
        self.ends_voice = true;
        self
    }

    /// The same, with a stem and signs like those of the only voice: see [`Event::is_alone`]
    pub fn alone(mut self) -> Event {
        self.is_alone = true;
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

    /// The same, sliding on to the next note or chord; it is only drawn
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

    /// The same, where those beats are this long: see [`crate::BeamRule::beat`]
    pub fn with_beat(mut self, beat: Duration) -> Event {
        self.beam_rule.beat = Some(beat);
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
    /// ends one; they do not change the tempo, and without any there is only the line
    pub fn words_line_start(mut self, words: &str) -> Event {
        self.words_with_line = Some(words.to_string());
        self
    }

    /// The same, with this in place of the words of [`Event::words_line_start`]
    pub fn with_words_line_text(mut self, text: Vec<TextPart>) -> Event {
        self.words_line_text = text;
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

    /// The same with these words in place of the letters of its dynamic, such as più f; when it has
    /// none, it is as loud as before
    pub fn with_dynamic_text(mut self, text: Vec<TextPart>) -> Event {
        self.dynamic_text = text;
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

    /// The same with these words in place of the letters of that word, such as molto
    pub fn with_hairpin_text(mut self, text: Vec<TextPart>) -> Event {
        self.hairpin_text = text;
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

    /// Adds the syllables and verse numbers of another event, and the verses held over it
    pub(crate) fn add_syllables(&mut self, other: &Event) {
        self.syllables.extend(other.syllables.iter().cloned());
        self.verse_numbers
            .extend(other.verse_numbers.iter().cloned());
        self.held_verses.extend(&other.held_verses);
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
        if other.look.pedal_style != PedalStyle::Text {
            self.look.pedal_style = other.look.pedal_style;
        }
        let alignments = &mut other.look.pedal_alignments;
        self.look.pedal_alignments.append(alignments);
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

    /// The same, held for as long as the musicians like; it is only drawn
    pub fn with_fermata(mut self, fermata: Fermata) -> Event {
        self.fermata = Some(fermata);
        self
    }

    /// The same, played with this stroke of the bow; it is only drawn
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

    /// The same, with `pitches()[note]` at this fret of this string, for a staff that shows it
    pub fn with_note_fret(mut self, note: usize, string: u8, fret: u8) -> Event {
        self.note_frets.push(NoteFret { note, string, fret });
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

    /// The same, with words such as pizz. over it, or over those it has; they are only drawn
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
        self.syllables.push(Syllable {
            verse,
            parts,
            end,
            place: 0,
        });
        self
    }

    /// The same, with this part of its last syllable at the note: see [`Syllable::place`]
    pub fn with_syllable_at(mut self, place: i32) -> Event {
        if let Some(last) = self.syllables.last_mut() {
            last.place = place;
        }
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

    /// The same, with the name of its chord: see [`Event::chord_label`]
    pub fn with_chord_name(self, name: ChordName) -> Event {
        self.with_chord_label_in(0, ChordLabel::Name(name))
    }

    /// The same, with a grid that shows where the fingers go
    pub fn with_fret_diagram(self, diagram: FretDiagram) -> Event {
        self.with_chord_label_in(0, ChordLabel::Diagram(diagram))
    }

    /// The same for a name or grid that is drawn in the line of chords at this place
    pub fn with_chord_label_in(mut self, line: usize, label: ChordLabel) -> Event {
        self.chord_labels.push((line, label));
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

    /// The same as the second of the two notes of [`Event::tremolo_start`]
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

    /// The same, with this NoteFinger, NoteString or NotePluck of it beside its head
    pub fn beside_head(mut self, sign: Sign, side: HeadSide) -> Event {
        self.head_sides.push((sign, side));
        self
    }

    /// The same, where the tuplets that start here have their brackets by this rule
    pub fn with_tuplet_bracket(mut self, rule: TupletBracket) -> Event {
        self.tuplet_bracket = rule;
        self
    }

    /// The same, with this Slur, Phrase or Tie of it drawn in this style
    pub fn with_curve_style(mut self, sign: Sign, style: CurveStyle) -> Event {
        self.curve_styles.push((sign, style));
        self
    }
}
