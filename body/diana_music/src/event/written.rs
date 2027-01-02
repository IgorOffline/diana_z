//! What is written at an event besides its notes and its length: the signs, words, ties, beams,
//! slurs, dynamics and the like that come with it

use super::{Event, find};
use crate::{
    Again, Arpeggio, Articulation, Barline, BeamRule, Bow, ChordLabel, Color, CurveStyle, Duration,
    Dynamic, Fermata, Hairpin, HairpinWord, HeadShape, HeadSide, JumpSign, Later, NoteArticulation,
    NoteFinger, NotePluck, NoteString, Omission, Pedal, Pitch, ShownAccidental, Side, Sign,
    Syllable, Technique, TextPart, Time, TremoloPlace, TrillNote, TupletBracket, VerseNumber,
};

impl Event {
    pub fn sign_after(&self) -> Option<JumpSign> {
        self.sign_after
    }

    pub fn words_after(&self) -> Option<&[TextPart]> {
        self.words_after.as_deref()
    }

    /// The D.S. or D.C. under the staff that ends where it does, which a \repeat segno writes
    pub fn jump_after(&self) -> Option<&str> {
        self.jump_after.as_deref()
    }

    /// The barline that the music asks for right after it; None where the time signature decides
    pub fn barline(&self) -> Option<Barline> {
        self.barline
    }

    /// The time signature whose bar this rest fills; None for anything else
    pub fn fills_bar_of(&self) -> Option<Time> {
        self.bar_rest
    }

    /// For how many bars it rests, in one bar with their number over it; 1 for anything else
    pub fn bar_count(&self) -> u32 {
        self.bar_count
    }

    /// For a rest that is a later bar of the same rest as the one before, whether that asks for one
    /// bar with a number in place of all of them; None for anything else
    pub fn rest_goes_on(&self) -> Option<bool> {
        self.rest_goes_on
    }

    /// The note that this rest is as high as; None when it has its usual place
    pub fn rest_pitch(&self) -> Option<Pitch> {
        self.rest_pitch
    }

    /// Whether it is a rest or a sign for a whole bar, which is in the middle of it
    pub fn fills_bar(&self) -> bool {
        self.bar_rest.is_some() || self.again.is_some_and(|again| again.sign.fills_bar())
    }

    /// The sign that it is; None for a note, chord or rest
    pub fn again_sign(&self) -> Option<Again> {
        self.again
    }

    /// Whether it is not drawn itself, but takes the same room and sounds the same, and the ties,
    /// slurs and marks at it are still drawn
    pub fn is_hidden(&self) -> bool {
        self.is_hidden
    }

    /// Whether the head of its note of this pitch is not drawn; it takes the same room, and its
    /// stem, dots, accidental and ledger lines are still drawn
    pub fn hides_head(&self, pitch: Pitch) -> bool {
        self.hides(Omission::NoteHead) || self.is_among(&self.hidden_heads, pitch)
    }

    /// The same for a rest: only its dots are drawn
    pub fn hides_rest(&self) -> bool {
        self.hides_rest || self.omits(Omission::Rest) || self.hides(Omission::Rest)
    }

    /// How much larger or smaller than others its heads or rest and its signs are, in steps of
    /// which six are twice as large: -2 for a tiny one; stems, beams, slurs and ties stay the same
    pub fn size(&self) -> i8 {
        self.size
    }

    pub fn omits(&self, omission: Omission) -> bool {
        self.omissions.contains(&omission)
    }

    /// Whether this sign is not drawn, but has as much room as if it were
    pub fn hides(&self, sign: Omission) -> bool {
        self.hidden_signs.contains(&sign)
    }

    /// The color of this sign; None for the usual one. A flag has its stem's, unless it has its own
    pub fn color(&self, sign: Omission) -> Option<Color> {
        for &(each, color) in &self.colors {
            if each == sign {
                return Some(color);
            }
        }
        if sign == Omission::Flag {
            return self.color(Omission::Stem);
        }
        None
    }

    /// The same for the head of its note of this pitch
    pub fn head_color(&self, pitch: Pitch) -> Option<Color> {
        for &(note, color) in &self.head_colors {
            if self.pitches.get(note) == Some(&pitch) {
                return Some(color);
            }
        }
        self.color(Omission::NoteHead)
    }

    /// Whether it looks like an event of the first of several voices, with its stem and signs
    /// above, or of the second one, whichever voice it is in; None when it goes by its own voice
    pub fn voice_side(&self) -> Option<Side> {
        self.voice_side
    }

    /// How long the longest of its other voices is
    pub fn other_voices_ticks(&self) -> u32 {
        let mut longest = 0;
        for voice in &self.other_voices {
            let mut ticks = 0;
            for event in voice {
                ticks += event.ticks();
            }
            longest = longest.max(ticks);
        }
        longest
    }

    /// Whether another voice than the one before it starts here, although the music goes on in one
    /// row: no beam goes over this place
    pub fn starts_voice(&self) -> bool {
        self.starts_voice
    }

    /// Whether it is still in the voice of the event before it, although others start beside it: a
    /// beam goes on to it then
    pub fn goes_on_in_voices(&self) -> bool {
        self.goes_on_in_voices
    }

    /// Whether its voice ends with it, whatever comes after it in the same row: a beam that would
    /// still go on is not drawn then
    pub fn ends_voice(&self) -> bool {
        self.ends_voice
    }

    /// Whether it looks like the only voice of its staff, although it is in one of several
    pub fn is_alone(&self) -> bool {
        self.is_alone
    }

    /// How far aside it stands when other voices have their stems on the same side: 0 for the
    /// nearest to where all notes are; None for the usual place of its voice
    pub fn shift(&self) -> Option<u8> {
        self.shift
    }

    /// Whether what comes after it waits for the end of the words over and under it
    pub fn has_room_for_words(&self) -> bool {
        self.has_room_for_words
    }

    /// How many dots are drawn after it: those of its length, unless they are left out
    pub fn shown_dots(&self) -> u8 {
        if self.omits(Omission::Dots) {
            return 0;
        }
        self.length.dots
    }

    /// Whether it leaves this sign out, or only does not draw it
    pub fn has_no(&self, sign: Omission) -> bool {
        self.omits(sign) || self.hides(sign)
    }

    pub fn is_skip(&self) -> bool {
        self.is_skip
    }

    /// Whether it is a rest, also one that is not drawn
    pub fn is_rest(&self) -> bool {
        self.pitches.is_empty()
    }

    /// Whether all of its notes are tied, as in `<c e>~`; see also [`Event::ties`]
    pub fn is_tied(&self) -> bool {
        self.is_tied
    }

    /// Whether a tie starts at it: at all of its notes, or only at some of a chord
    pub fn has_tie(&self) -> bool {
        self.is_tied || !self.tied_notes.is_empty()
    }

    /// Whether a tie starts at its note of this pitch
    pub fn ties(&self, pitch: Pitch) -> bool {
        self.is_tied || self.is_among(&self.tied_notes, pitch)
    }

    /// How many steps of the staff a curve after it rises, or falls when below 0, as in jazz; it is
    /// only drawn: when played the note stays as it is
    pub fn bend_after(&self) -> Option<i8> {
        self.bend_after
    }

    /// Whether an open tie is after it: after all of its notes, or only some of a chord
    pub fn has_open_tie_after(&self) -> bool {
        self.has_open_tie_after || !self.open_notes_after.is_empty()
    }

    pub fn has_open_tie_before(&self) -> bool {
        self.has_open_tie_before || !self.open_notes_before.is_empty()
    }

    /// Whether an open tie is after its note of this pitch
    pub fn rings_on(&self, pitch: Pitch) -> bool {
        self.has_open_tie_after || self.is_among(&self.open_notes_after, pitch)
    }

    /// Whether an open tie is before its note of this pitch
    pub fn comes_from_nothing(&self, pitch: Pitch) -> bool {
        self.has_open_tie_before || self.is_among(&self.open_notes_before, pitch)
    }

    fn is_among(&self, notes: &[usize], pitch: Pitch) -> bool {
        for &note in notes {
            if self.pitches.get(note) == Some(&pitch) {
                return true;
            }
        }
        false
    }

    /// The head of this one of its pitches; a drum has its own, unless the music asks for another
    pub fn head_shape(&self, pitch: Pitch) -> HeadShape {
        for (note, &head) in self.fret_heads.iter().enumerate() {
            if self.pitches().get(note) == Some(&pitch) {
                return head;
            }
        }
        for &note in &self.harmonics {
            if self.pitches().get(note) == Some(&pitch) {
                return HeadShape::Diamond;
            }
        }
        if self.is_among(&self.crosses, pitch) {
            return HeadShape::Cross;
        }
        if self.heads == HeadShape::Normal
            && let Some(drum) = self.drum_at(pitch)
        {
            return drum.head(self.drum_style);
        }
        match self.shape_notes {
            Some(shapes) => shapes.head(pitch.letter, self.tonic),
            None => self.heads,
        }
    }

    pub fn arpeggio(&self) -> Option<Arpeggio> {
        self.arpeggio
    }

    /// Whether it slides on to the next note or chord: its first pitch to the first one there, and
    /// so on, as long as both have one
    pub fn slides(&self) -> bool {
        self.slides
    }

    /// Whether a beam starts here and goes on to the next event that ends one, however the time
    /// signature would group them
    pub fn starts_beam(&self) -> bool {
        self.starts_beam
    }

    pub fn ends_beam(&self) -> bool {
        self.ends_beam
    }

    /// Whether it keeps its flag even where the time signature would beam it
    pub fn has_no_beam(&self) -> bool {
        self.has_no_beam
    }

    /// How its beam goes when the time signature makes it; whether it is divided also counts at the
    /// first note of any other one
    pub fn beam_rule(&self) -> BeamRule {
        self.beam_rule
    }

    /// Which slurs start here: Slur, Phrase, or those with labels
    pub fn slur_starts(&self) -> Vec<Sign> {
        let mut signs: Vec<Sign> = Vec::new();
        for point in &self.slur_starts {
            signs.push(point.sign);
        }
        signs
    }

    pub fn slur_ends(&self) -> Vec<Sign> {
        let mut signs: Vec<Sign> = Vec::new();
        for point in &self.slur_ends {
            signs.push(point.sign);
        }
        signs
    }

    /// The note of the chord that this slur starts at; None when that is at the whole chord
    pub fn slur_start_pitch(&self, sign: Sign) -> Option<Pitch> {
        self.pitch_at(find(&self.slur_starts, sign)?.note)
    }

    pub fn slur_end_pitch(&self, sign: Sign) -> Option<Pitch> {
        self.pitch_at(find(&self.slur_ends, sign)?.note)
    }

    fn pitch_at(&self, note: Option<usize>) -> Option<Pitch> {
        self.pitches.get(note?).copied()
    }

    pub fn starts_trill_line(&self) -> bool {
        self.starts_trill_line
    }

    /// The second note of the trill that starts here; None when it is the next one of the scale
    pub fn trill_note(&self) -> Option<TrillNote> {
        self.trill_note
    }

    pub fn ends_trill_line(&self) -> bool {
        self.ends_trill_line
    }

    /// The words that start here with a dashed line, which are empty for only a line; None where no
    /// line starts
    pub fn words_with_line(&self) -> Option<&str> {
        self.words_with_line.as_deref()
    }

    /// What is written in place of the letters of [`Event::words_with_line`]; empty when those are
    /// used
    pub fn words_line_text(&self) -> &[TextPart] {
        &self.words_line_text
    }

    pub fn ends_words_line(&self) -> bool {
        self.ends_words_line
    }

    /// None when it is as loud as what comes before it
    pub fn dynamic(&self) -> Option<Dynamic> {
        self.dynamic
    }

    /// What is written in place of the letters of its dynamic; empty when those are used
    pub fn dynamic_text(&self) -> &[TextPart] {
        &self.dynamic_text
    }

    /// Whether a dynamic or words in place of one are written here
    pub fn has_dynamic(&self) -> bool {
        self.dynamic.is_some() || !self.dynamic_text.is_empty()
    }

    pub fn hairpin(&self) -> Option<Hairpin> {
        self.hairpin
    }

    /// What is written in place of that hairpin; None when it is drawn as a wedge
    pub fn hairpin_word(&self) -> Option<HairpinWord> {
        self.hairpin_word
    }

    /// What is written in place of the letters of that word; empty when those are used
    pub fn hairpin_text(&self) -> &[TextPart] {
        &self.hairpin_text
    }

    /// Whether a hairpin that is still open ends here: a dynamic and the next hairpin end it too
    pub fn ends_hairpin(&self) -> bool {
        self.has_hairpin_end || self.has_dynamic() || self.hairpin.is_some()
    }

    /// The dynamics and hairpins that come while it goes on, in order
    pub fn laters(&self) -> &[Later] {
        &self.laters
    }

    pub fn presses_pedal(&self, pedal: Pedal) -> bool {
        self.pressed_pedals.contains(&pedal)
    }

    pub fn lifts_pedal(&self, pedal: Pedal) -> bool {
        self.lifted_pedals.contains(&pedal)
    }

    pub fn fermata(&self) -> Option<Fermata> {
        self.fermata
    }

    /// None when nothing is said about it
    pub fn bow(&self) -> Option<Bow> {
        self.bow
    }

    /// Those that no note of a chord has for itself, in the order they are written
    pub fn fingers(&self) -> &[u8] {
        &self.fingers
    }

    pub fn note_fingers(&self) -> &[NoteFinger] {
        &self.note_fingers
    }

    pub fn note_strings(&self) -> &[NoteString] {
        &self.note_strings
    }

    pub fn note_plucks(&self) -> &[NotePluck] {
        &self.note_plucks
    }

    /// Whether one pair of parentheses is around all of it, as it may be left out or hardly be
    /// heard; it is only drawn: when played it sounds the same
    pub fn is_in_parentheses(&self) -> bool {
        self.is_in_parentheses
    }

    /// The places in [`Event::pitches`] of the notes with a pair of parentheses of their own
    pub fn notes_in_parentheses(&self) -> &[usize] {
        &self.notes_in_parentheses
    }

    pub fn shown_accidentals(&self) -> &[ShownAccidental] {
        &self.shown_accidentals
    }

    /// The words over it, from the nearest to the farthest, each with its parts of different styles
    pub fn texts_over(&self) -> &[Vec<TextPart>] {
        &self.texts_over
    }

    pub fn texts_under(&self) -> &[Vec<TextPart>] {
        &self.texts_under
    }

    /// The syllables of lyrics that are sung to it, one for each verse that has one here
    pub fn syllables(&self) -> &[Syllable] {
        &self.syllables
    }

    pub fn verse_numbers(&self) -> &[VerseNumber] {
        &self.verse_numbers
    }

    /// The verses whose syllable from a note before is held over this one, under a line
    pub fn held_verses(&self) -> &[usize] {
        &self.held_verses
    }

    /// The name of its chord, or N.C., or where its fingers go, in a [`crate::ChordLine`]
    pub fn chord_label(&self) -> Option<&ChordLabel> {
        self.chord_labels.first().map(|(_, label)| label)
    }

    /// Those of all the lines that are drawn at its staff, each with the place of its line
    pub fn chord_labels(&self) -> &[(usize, ChordLabel)] {
        &self.chord_labels
    }

    pub fn techniques(&self) -> &[Technique] {
        &self.techniques
    }

    /// The note of a chord that has this sign, as in `<c\trill e>`; None when it is for all of them
    pub fn technique_pitch(&self, technique: Technique) -> Option<Pitch> {
        for each in &self.note_techniques {
            if each.technique == technique {
                return self.pitches.get(each.note).copied();
            }
        }
        None
    }

    /// The side that this sign has to be on; None when it is where such signs always are
    pub fn side(&self, sign: Sign) -> Option<Side> {
        for &(each, side) in &self.sides {
            if each == sign {
                return Some(side);
            }
        }
        None
    }

    /// The side of its head that this sign is on; None when it is over or under the chord, or where
    /// such signs always are
    pub fn head_side(&self, sign: Sign) -> Option<HeadSide> {
        for &(each, side) in &self.head_sides {
            if each == sign {
                return Some(side);
            }
        }
        None
    }

    pub fn tuplet_bracket(&self) -> TupletBracket {
        self.tuplet_bracket
    }

    /// How the slur or phrasing slur that starts here is drawn, or its ties to the next event; for
    /// grace notes with a slur to their main note, the first one has the style of that slur
    pub fn curve_style(&self, sign: Sign) -> CurveStyle {
        for &(each, style) in &self.curve_styles {
            if each == sign {
                return style;
            }
        }
        CurveStyle::Solid
    }

    /// The same as an event of one of several voices, so that a dynamic of it is only for that one
    pub(crate) fn in_voices(mut self) -> Event {
        self.is_in_voices = true;
        self
    }

    /// Whether [`crate::voices`] found it where the staff has several voices
    pub fn is_in_voices(&self) -> bool {
        self.is_in_voices
    }

    /// How long each stroke of its tremolo is; None when it is struck once
    pub fn tremolo(&self) -> Option<Duration> {
        self.tremolo
    }

    /// None when it has no tremolo, or one that only strikes it again and again
    pub fn tremolo_place(&self) -> Option<TremoloPlace> {
        self.tremolo_place
    }

    /// How many lines through its stem show the tremolo, besides the flags or beams that it has: a
    /// quarter with a tremolo of sixteenths has 2, and an eighth 1; 0 without a
    /// tremolo, or with one between two notes, which has beams
    pub fn tremolo_lines(&self) -> u32 {
        match self.tremolo {
            Some(_) if self.tremolo_place.is_some() => 0,
            Some(each) => each.beams().saturating_sub(self.length.duration.beams()),
            None => 0,
        }
    }

    /// The articulations of all its notes together
    pub fn articulations(&self) -> &[Articulation] {
        &self.articulations
    }

    /// Those that only one note of a chord has, as in `<c-. e>`
    pub fn note_articulations(&self) -> &[NoteArticulation] {
        &self.note_articulations
    }
}
