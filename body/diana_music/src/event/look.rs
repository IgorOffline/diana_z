//! Where the signs of an event are drawn and how its lines look, when that is not as usual

use super::Event;
use crate::{
    CurveShape, LineLook, LineStyle, MarkLine, MarkLook, MarkSide, Omission, Pedal, PedalStyle,
    Sign, SignOffset, TimeMark,
};

const USUAL_STEM: u32 = 100;

#[derive(Clone, PartialEq, Eq, Debug, Default)]
pub(super) struct Look {
    offsets: Vec<(Omission, SignOffset)>,
    curve_shapes: Vec<(Omission, CurveShape)>,
    mark: MarkLook,
    words_line: LineStyle,
    words_line_look: LineLook,
    hairpin_line: LineStyle,
    has_hairpin_over_barline: bool,
    joins_arpeggio: bool,
    has_double_slurs: bool,
    has_free_stem: bool,
    has_free_ties: bool,
    has_accidentals_outside: bool,
    words_padding: u32,
    dynamic_padding: Option<u32>,
    dynamic_start: Option<i32>,
    dynamic_alignment: i32,
    script_padding: Option<u32>,
    pub(super) pedal_style: PedalStyle,
    pub(super) pedal_alignments: Vec<(Pedal, i32)>,
    ottava_padding: Option<u32>,
    hairpin_length: u32,
    stem_length: Option<u32>,
    beam_stems: Vec<u32>,
    forced_shift: Option<i32>,
    curve_limits: Vec<(Omission, u32)>,
    /// The left and the right end of each
    curve_ends: Vec<(Omission, i32, i32)>,
    beam_ends: Option<(i32, i32)>,
    beam_gap: Option<u32>,
    beam_gap_count: u32,
    tuplet_number_place: Option<i32>,
    trill_padding: i32,
    rest_place: Option<i32>,
    finger_padding: Option<u32>,
    finger_size: Option<i32>,
    has_scripts_first: bool,
    has_scripts_outside_slurs: bool,
}

impl Look {
    /// Takes over all that is about the dynamic and hairpin of the other one
    pub(super) fn take_dynamics(&mut self, other: &Look) {
        let signs = [Omission::DynamicText, Omission::Hairpin];
        self.offsets.retain(|(sign, _)| !signs.contains(sign));
        for &(sign, offset) in &other.offsets {
            if signs.contains(&sign) {
                self.offsets.push((sign, offset));
            }
        }
        self.hairpin_line = other.hairpin_line;
        self.has_hairpin_over_barline = other.has_hairpin_over_barline;
        self.dynamic_padding = other.dynamic_padding;
        self.dynamic_start = other.dynamic_start;
        self.dynamic_alignment = other.dynamic_alignment;
        self.hairpin_length = other.hairpin_length;
    }
}

impl Event {
    /// The same, with this sign drawn at another place; it may be given for several signs
    pub fn with_offset(mut self, sign: Omission, offset: SignOffset) -> Event {
        self.look.offsets.push((sign, offset));
        self
    }

    /// How far this sign is from where it would be otherwise
    pub fn offset(&self, sign: Omission) -> SignOffset {
        for &(each, offset) in &self.look.offsets {
            if each == sign {
                return offset;
            }
        }
        SignOffset::default()
    }

    /// The same, where the slur, phrasing slur or tie that starts here has another shape; it may
    /// be given for each of them
    pub fn with_curve_shape(mut self, sign: Omission, shape: CurveShape) -> Event {
        self.look.curve_shapes.push((sign, shape));
        self
    }

    /// None when it is as usual
    pub fn curve_shape(&self, sign: Omission) -> Option<CurveShape> {
        for &(each, shape) in &self.look.curve_shapes {
            if each == sign {
                return Some(shape);
            }
        }
        None
    }

    /// The same, where the slur or phrasing slur that starts here gets at most so high, in
    /// hundredths of the space between two staff lines; it may be given for each of them
    pub fn with_curve_limit(mut self, sign: Omission, limit: u32) -> Event {
        self.look.curve_limits.push((sign, limit));
        self
    }

    /// None when it is as usual
    pub fn curve_limit(&self, sign: Omission) -> Option<u32> {
        for &(each, limit) in &self.look.curve_limits {
            if each == sign {
                return Some(limit);
            }
        }
        None
    }

    /// The same, where the slur or phrasing slur that starts here has its left and its right end
    /// about so far over the middle line of the staff, in hundredths of the space between two staff
    /// lines; it may be given for each of them
    pub fn with_curve_ends(mut self, sign: Omission, left: i32, right: i32) -> Event {
        self.look.curve_ends.push((sign, left, right));
        self
    }

    /// None when its notes say where it is, as usual
    pub fn curve_ends(&self, sign: Omission) -> Option<(i32, i32)> {
        for &(each, left, right) in &self.look.curve_ends {
            if each == sign {
                return Some((left, right));
            }
        }
        None
    }

    /// The same, where a beam that starts here has its left and its right end so far over the
    /// middle line of the staff, in hundredths of the space between two staff lines
    pub fn with_beam_ends(mut self, left: i32, right: i32) -> Event {
        self.look.beam_ends = Some((left, right));
        self
    }

    /// None when its notes say where it is, as usual
    pub fn beam_ends(&self) -> Option<(i32, i32)> {
        self.look.beam_ends
    }

    /// The same, where the beams of a tremolo from here that do not touch the stems are so far from
    /// them, in hundredths of the space between two staff lines
    pub fn with_beam_gap(mut self, gap: u32) -> Event {
        self.look.beam_gap = Some(gap);
        self
    }

    /// None when it is as usual
    pub fn beam_gap(&self) -> Option<u32> {
        self.look.beam_gap
    }

    /// The same, where so many beams of a tremolo from here do not touch the stems though they
    /// would, as those between two half notes do
    pub fn with_beam_gap_count(mut self, count: u32) -> Event {
        self.look.beam_gap_count = count;
        self
    }

    pub fn beam_gap_count(&self) -> u32 {
        self.look.beam_gap_count
    }

    /// The same, where the middle of the number of a tuplet that starts here is so far over the
    /// middle line of the staff, in hundredths of the space between two staff lines
    pub fn with_tuplet_number_place(mut self, place: i32) -> Event {
        self.look.tuplet_number_place = Some(place);
        self
    }

    /// None when its notes say where it is, as usual
    pub fn tuplet_number_place(&self) -> Option<i32> {
        self.look.tuplet_number_place
    }

    /// The same, where the line of the trill that starts here ends so much earlier, or later below
    /// 0, in hundredths of the space between two staff lines
    pub fn with_trill_padding(mut self, padding: i32) -> Event {
        self.look.trill_padding = padding;
        self
    }

    pub fn trill_padding(&self) -> i32 {
        self.look.trill_padding
    }

    /// The same, with its words at least this far from the staff, in hundredths of the space
    /// between two staff lines; as usual where they are farther away already
    pub fn with_words_padding(mut self, padding: u32) -> Event {
        self.look.words_padding = padding;
        self
    }

    pub fn words_padding(&self) -> u32 {
        self.look.words_padding
    }

    /// The same, where the row of dynamics and hairpins that starts here is this far from the staff
    /// and its notes, in hundredths of the space between two staff lines
    pub fn with_dynamic_padding(mut self, padding: u32) -> Event {
        self.look.dynamic_padding = Some(padding);
        self
    }

    /// None when it is as far away as usual
    pub fn dynamic_padding(&self) -> Option<u32> {
        self.look.dynamic_padding
    }

    /// The same, where the bracket of the octaves that starts here is this far from the staff and
    /// its notes, in hundredths of the space between two staff lines
    pub fn with_ottava_padding(mut self, padding: u32) -> Event {
        self.look.ottava_padding = Some(padding);
        self
    }

    /// None when it is as far away as usual
    pub fn ottava_padding(&self) -> Option<u32> {
        self.look.ottava_padding
    }

    /// The same, where the hairpin that starts here goes on for at least so long, in hundredths of
    /// the space between two staff lines: its notes move apart for it
    pub fn with_hairpin_length(mut self, length: u32) -> Event {
        self.look.hairpin_length = length;
        self
    }

    /// 0 when it is as long as its notes need
    pub fn hairpin_length(&self) -> u32 {
        self.look.hairpin_length
    }

    /// The same rest at this line or space, counted from the middle of the staff up; a whole one,
    /// or one for a whole bar, hangs from the line over that
    pub fn with_rest_place(mut self, place: i32) -> Event {
        self.look.rest_place = Some(place);
        self
    }

    pub fn rest_place(&self) -> Option<i32> {
        self.look.rest_place
    }

    /// The same with a longer or shorter stem, in hundredths of the usual length
    pub fn with_stem_length(mut self, length: u32) -> Event {
        self.look.stem_length = Some(length);
        self
    }

    pub fn stem_length(&self) -> u32 {
        self.look.stem_length.unwrap_or(USUAL_STEM)
    }

    /// The same, where its stem is so long when it is under one beam, under two beams and so on, in
    /// hundredths of the space between two staff lines, or a bit longer where the beams need that;
    /// the last one also counts for more beams
    pub fn with_beam_stems(mut self, lengths: &[u32]) -> Event {
        self.look.beam_stems = lengths.to_vec();
        self
    }

    /// From the head nearest to them up to the end of its stem under so many beams; None when it is
    /// as long as usual
    pub fn beam_stem(&self, beams: u32) -> Option<u32> {
        let last = self.look.beam_stems.len().checked_sub(1)?;
        let index = beams.saturating_sub(1) as usize;
        Some(self.look.beam_stems[index.min(last)])
    }

    /// The same, standing this far to the right of where the voices of its staff meet, or to the
    /// left below 0, in hundredths of the width of a head; alone it is where it always is
    pub fn with_forced_shift(mut self, shift: i32) -> Event {
        self.look.forced_shift = Some(shift);
        self
    }

    /// None when its voice and the notes of the others say where it stands
    pub fn forced_shift(&self) -> Option<i32> {
        self.look.forced_shift
    }

    /// The same, where its articulations, fermata and the like are this far from the note and from
    /// each other, in hundredths of the space between two staff lines
    pub fn with_script_padding(mut self, padding: u32) -> Event {
        self.look.script_padding = Some(padding);
        self
    }

    /// None when they are as far away as usual
    pub fn script_padding(&self) -> Option<u32> {
        self.look.script_padding
    }

    /// The same, where the letters of its dynamic start this far to the right of its heads' left
    /// end, in hundredths of the space between two staff lines
    pub fn with_dynamic_start(mut self, start: i32) -> Event {
        self.look.dynamic_start = Some(start);
        self
    }

    /// None when their middle is at that of the heads, as usual
    pub fn dynamic_start(&self) -> Option<i32> {
        self.look.dynamic_start
    }

    /// The same, where this point of the letters of its dynamic is at the middle of its heads: from
    /// -100, where they start, to 100, where they end, and also beyond them
    pub fn with_dynamic_alignment(mut self, alignment: i32) -> Event {
        self.look.dynamic_alignment = alignment;
        self
    }

    /// 0 when their middle is there, as usual
    pub fn dynamic_alignment(&self) -> i32 {
        self.look.dynamic_alignment
    }

    /// The same, where what the right pedal does here is written in this way
    pub fn with_pedal_style(mut self, style: PedalStyle) -> Event {
        self.look.pedal_style = style;
        self
    }

    pub fn pedal_style(&self) -> PedalStyle {
        self.look.pedal_style
    }

    /// The same, where this point of the sign of this pedal is where the event starts: from -100,
    /// its start, to 100, its end, and also beyond them; it may be given for several pedals
    pub fn with_pedal_alignment(mut self, pedal: Pedal, alignment: i32) -> Event {
        self.look.pedal_alignments.push((pedal, alignment));
        self
    }

    /// None when its middle is at that of the heads, as usual
    pub fn pedal_alignment(&self, pedal: Pedal) -> Option<i32> {
        let mut all = self.look.pedal_alignments.iter();
        all.find(|(each, _)| *each == pedal)
            .map(|&(_, alignment)| alignment)
    }

    /// The same, where its fingers have this size, in hundredths of a step: -500 is the usual one,
    /// and six steps make them twice as large
    pub fn with_finger_size(mut self, size: i32) -> Event {
        self.look.finger_size = Some(size);
        self
    }

    /// None when they are as large as usual
    pub fn finger_size(&self) -> Option<i32> {
        self.look.finger_size
    }

    /// The same, where the fingers over and under it are this far from the staff and its notes, in
    /// hundredths of the space between two staff lines
    pub fn with_finger_padding(mut self, padding: u32) -> Event {
        self.look.finger_padding = Some(padding);
        self
    }

    /// None when they are as far away as usual
    pub fn finger_padding(&self) -> Option<u32> {
        self.look.finger_padding
    }

    /// The same, where its trill, fermata and bow stroke are nearer to it than its other signs
    pub fn with_scripts_first(mut self) -> Event {
        self.look.has_scripts_first = true;
        self
    }

    pub fn has_scripts_first(&self) -> bool {
        self.look.has_scripts_first
    }

    /// The same, with its articulations outside the slurs on their side, not inside them
    pub fn with_scripts_outside_slurs(mut self) -> Event {
        self.look.has_scripts_outside_slurs = true;
        self
    }

    pub fn has_scripts_outside_slurs(&self) -> bool {
        self.look.has_scripts_outside_slurs
    }

    /// The same as [`Event::with_offset`] for its rehearsal mark
    pub fn with_mark_offset(mut self, offset: SignOffset) -> Event {
        self.look.mark.offset = offset;
        self
    }

    /// The same, with this part of its rehearsal mark at the barline
    pub fn with_mark_side(mut self, side: MarkSide) -> Event {
        self.look.mark.side = Some(side);
        self
    }

    /// The same, with its rehearsal mark at the time signature in front of it, if there is one;
    /// otherwise it is at its barline
    pub fn with_mark_at_time_signature(mut self, place: TimeMark) -> Event {
        self.look.mark.at_time = Some(place);
        self
    }

    /// The same, with its rehearsal mark here when a new line starts at it; one at the very start
    /// of the music is always there
    pub fn with_mark_line(mut self, line: MarkLine) -> Event {
        self.look.mark.line = line;
        self
    }

    /// The same, with its rehearsal mark under all staves
    pub fn with_mark_under(mut self) -> Event {
        self.look.mark.is_under = true;
        self
    }

    pub fn mark_look(&self) -> MarkLook {
        self.look.mark
    }

    /// The same, with this line after the words of [`Event::words_line_start`]
    pub fn with_words_line_style(mut self, style: LineStyle) -> Event {
        self.look.words_line = style;
        self
    }

    pub fn words_line_style(&self) -> LineStyle {
        self.look.words_line
    }

    /// The same, with the words and the line of [`Event::words_line_start`] drawn this way
    pub fn with_words_line_look(mut self, look: LineLook) -> Event {
        self.look.words_line_look = look;
        self
    }

    pub fn words_line_look(&self) -> LineLook {
        self.look.words_line_look
    }

    /// The same, with this line after the word of [`Event::hairpin_word_start`]
    pub fn with_hairpin_line_style(mut self, style: LineStyle) -> Event {
        self.look.hairpin_line = style;
        self
    }

    pub fn hairpin_line_style(&self) -> LineStyle {
        self.look.hairpin_line
    }

    /// The same, where the hairpin that starts here goes on to the note that ends it, also when a
    /// barline is right before that note
    pub fn with_hairpin_over_barline(mut self) -> Event {
        self.look.has_hairpin_over_barline = true;
        self
    }

    pub fn has_hairpin_over_barline(&self) -> bool {
        self.look.has_hairpin_over_barline
    }

    /// The same, where its arpeggio is one long wavy line with those of the other voices that start
    /// at the same time on its staff and say so too; without any it looks as usual
    pub fn with_joined_arpeggio(mut self) -> Event {
        self.look.joins_arpeggio = true;
        self
    }

    pub fn joins_arpeggio(&self) -> bool {
        self.look.joins_arpeggio
    }

    /// The same, where each slur that starts here is drawn twice, over and under the notes, except
    /// for phrasing slurs and those that start at one note of a chord
    pub fn with_double_slurs(mut self) -> Event {
        self.look.has_double_slurs = true;
        self
    }

    /// Whether this slur, which starts here, is drawn over and under the notes
    pub fn has_double_slur(&self, sign: Sign) -> bool {
        let is_at_chord = self.slur_start_pitch(sign).is_none();
        self.look.has_double_slurs && !sign.is_phrase() && is_at_chord
    }

    /// The same, where its stem goes by its notes, also in one of several voices, whose other signs
    /// stay on the side of that voice
    pub fn with_free_stem(mut self) -> Event {
        self.look.has_free_stem = true;
        self
    }

    /// The same for its ties, which then go by its stem
    pub fn with_free_ties(mut self) -> Event {
        self.look.has_free_ties = true;
        self
    }

    pub fn has_free_ties(&self) -> bool {
        self.look.has_free_ties
    }

    pub fn has_free_stem(&self) -> bool {
        self.look.has_free_stem
    }

    /// The same, with its accidentals small and over the staff, or under it in a lower voice, in
    /// place of in front of the notes, as those that an editor adds to old music
    pub fn with_accidentals_outside(mut self) -> Event {
        self.look.has_accidentals_outside = true;
        self
    }

    pub fn has_accidentals_outside(&self) -> bool {
        self.look.has_accidentals_outside
    }
}
