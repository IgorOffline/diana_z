//! Grace notes: small notes in front of the note they belong to, or at its end, with their stems
//! up, or in one of several voices on its side

use diana_music::{BeamGroup, BeamPlace, Event, HeadShape, Length, Pitch, Side, Technique};

use super::System;
use super::accidental::AccidentalMemory;
use super::arpeggio::{arpeggio, arpeggio_room, front_gaps, schleifer_heads, schleifer_room};
use super::articulation::{ArticulationRow, HEAD_EDGE, articulations_on, is_small};
use super::beam::{BeamedNote, STEM_THICKNESS, beam_group, extra_stem, own_stem_length};
use super::canvas::{Canvas, Curve};
use super::dynamic::HairpinStyle;
use super::event_box::{ChangeBox, SlurHeads, SmallNote, SmallSign};
use super::head::{HeadColumn, half_head, stem_from_head, stem_length_from_head};
use super::layout::{Head, Layout, Sign};
use super::line::{LineGroup, Reading};
use super::note::{
    DOT_ADVANCE, DOT_GAP, SmallTieNote, Spot, TieStart, dot_positions, has_stem_on, heights,
    ledger_lines, small_ties,
};
use super::parentheses::Parentheses;
use super::placed::{PlacedEvent, with_signs_on};
use super::pluck::PluckGroup;
use super::slide::{SLIDE_ROOM, SlideEnd, slides};
use crate::smufl::{AUGMENTATION_DOT, grace_slash};
use crate::{Engraver, smufl};

const SCALE: f32 = 0.7;

/// All in staff spaces: after the head of each, and after its flag or dots, which reach farther
const AFTER_HEAD: f32 = 0.6;
const AFTER_FLAG: f32 = 0.2;
/// From the end of a stem down to the middle of the line through its flag
const SLASH_FROM_END: f32 = 0.9;
/// For the ties after a small chord
const TIE_ROOM: f32 = 1.2;
const SLUR_CLEARANCE: f32 = 0.2;
const SLUR_HEIGHT: f32 = 0.5;
const SLUR_HEIGHT_PER_SPACE: f32 = 0.06;
/// How far the slur of one grace note at the ends of the stems goes up or down on its way
const MAX_SLUR_SLANT: f32 = 0.5;

pub(super) struct GraceLayout {
    notes: Vec<GraceNote>,
    beams: Vec<BeamGroup>,
    /// Those of the notes under each of the beams
    places: Vec<Vec<BeamPlace>>,
    is_slashed: bool,
    is_slurred: bool,
    stem_up: bool,
    /// How far they reach to the left of the note they belong to, or of what is after that note
    /// when they are at its end
    pub(super) room: f32,
}

/// Which grace notes of an event are meant
#[derive(Clone, Copy)]
pub(super) enum GracePlace {
    InFront,
    AtEnd,
}

/// The grace notes at one tick in each voice of a staff
pub(super) struct GraceGroup {
    pub(super) voices: Vec<Option<GraceLayout>>,
    columns: Vec<GraceColumn>,
}

/// Which grace note of each voice is in a column; None when it has none there
struct GraceColumn {
    notes: Vec<Option<usize>>,
}

struct GraceNote {
    event: Event,
    length: Length,
    /// As large as those of other notes, and so are the places of the heads and signs
    heads: Vec<Head>,
    signs: Vec<Sign>,
    plucks: PluckGroup,
    head_width: f32,
    /// How far its widest mark reaches beyond a head on each side; 0 without one
    marks_reach: f32,
    /// How far the shortest hairpin or the ties after it reach to the right; 0 without any
    line_end: f32,
    /// How far the heads and signs reach to the left of its column, with those of the other voices
    reach: f32,
    /// How much farther to the left its arpeggio is than right in front of these
    front_gap: f32,
    /// How far all of it reaches to the left of its column
    room: f32,
    /// From the note they belong to, so below 0
    x: f32,
}

/// Makes room for what is in front of the grace notes in this column, where that of one voice does
/// not touch that of another one
fn make_front_room(lines: LineGroup, voices: &mut [Option<GraceLayout>], column: &GraceColumn) {
    let mut notes: Vec<&mut GraceNote> = Vec::new();
    for (voice, note) in voices.iter_mut().zip(&column.notes) {
        if let (Some(voice), Some(note)) = (voice, note) {
            notes.push(&mut voice.notes[*note]);
        }
    }
    let mut fronts: Vec<(&[Head], &Event)> = Vec::new();
    for note in &notes {
        fronts.push((&note.heads, &note.event));
    }
    let gaps = front_gaps(&fronts);
    for (note, gap) in notes.into_iter().zip(gaps) {
        note.front_gap = gap * lines.space;
        let mut front = schleifer_room(&note.event);
        if let Some(shape) = note.event.arpeggio() {
            front += arpeggio_room(shape);
        }
        note.room = note.reach.max(note.marks_reach);
        if front > 0.0 {
            let end = note.reach + note.front_gap + front * lines.space;
            note.room = note.room.max(end);
        }
    }
}

impl GraceLayout {
    /// The dynamics and words of these notes, which belong to an event at `x`
    pub(super) fn small_signs(&self, x: f32) -> Vec<SmallSign> {
        let mut signs: Vec<SmallSign> = Vec::new();
        for note in &self.notes {
            let left = x + note.x;
            signs.push(SmallSign {
                scale: 1.0,
                left,
                center: left + SCALE * note.head_width / 2.0,
                right: left + SCALE * note.head_width,
                dynamic: note.event.dynamic(),
                dynamic_side: note.event.side(diana_music::Sign::Dynamic),
                hides_dynamic: false,
                hairpin: HairpinStyle::of(&note.event),
                hides_hairpin: false,
                hairpin_side: note.event.side(diana_music::Sign::Hairpin),
                ends_hairpin: note.event.ends_hairpin(),
                texts_over: note.event.texts_over().to_vec(),
                texts_under: note.event.texts_under().to_vec(),
            });
        }
        signs
    }
}

/// The room that grace notes take once they are drawn
pub(super) struct GraceRoom {
    pub(super) around: ChangeBox,
    pub(super) notes: Vec<SmallNote>,
    /// Those that start at the last of them
    pub(super) ties: Vec<TieStart>,
    pub(super) slide: Option<SlideEnd>,
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// The heads and accidentals of these grace notes, which are all at one tick; those of voices
    /// that are as long before it share a column; [`Engraver::place_graces`] says where they go
    pub(super) fn graces(
        &self,
        lines: LineGroup,
        placed: &[Option<&PlacedEvent>],
        place: GracePlace,
        written: &mut AccidentalMemory,
    ) -> Option<GraceGroup> {
        let mut events: Vec<&[Event]> = Vec::new();
        let mut voices: Vec<Option<GraceLayout>> = Vec::new();
        let mut readings: Vec<Option<Reading>> = Vec::new();
        let mut sides: Vec<Option<Side>> = Vec::new();
        for placed in placed {
            sides.push(placed.and_then(|placed| placed.side));
            readings.push(placed.map(|placed| placed.reading));
            let mut own: &[Event] = &[];
            let mut layout: Option<GraceLayout> = None;
            let grace = placed.and_then(|placed| match place {
                GracePlace::InFront => placed.event.grace(),
                GracePlace::AtEnd => placed.event.after_grace(),
            });
            if let (Some(placed), Some(grace)) = (placed, grace) {
                own = &grace.notes;
                let beams = grace.beams();
                let mut places: Vec<Vec<BeamPlace>> = Vec::new();
                for beam in &beams {
                    places.push(grace.beam_places(beam));
                }
                layout = Some(GraceLayout {
                    notes: Vec::new(),
                    beams,
                    places,
                    is_slashed: grace.is_slashed,
                    is_slurred: grace.is_slurred,
                    stem_up: placed.side != Some(Side::Below),
                    room: 0.0,
                });
            }
            events.push(own);
            voices.push(layout);
        }
        let columns = grace_columns(&events);
        written.set_small(true);
        for column in &columns {
            let before = written.clone();
            let mut pitches: Vec<Pitch> = Vec::new();
            for (index, note) in column.notes.iter().enumerate() {
                let (Some(note), Some(reading), Some(grace)) =
                    (*note, readings[index], &mut voices[index])
                else {
                    continue;
                };
                let event = &events[index][note];
                let tied_in = if note == 0 {
                    Vec::new()
                } else {
                    events[index][note - 1].held_into(event)
                };
                let mut own = before.clone();
                let stem_up = grace.stem_up;
                let (heads, signs, room) =
                    self.heads_and_signs(lines, event, reading, stem_up, &tied_in, &mut own)?;
                written.add_voice(&own, event.pitches(), &pitches);
                pitches.extend(event.pitches());
                let event = match sides[index] {
                    Some(side) => &with_signs_on(event, side),
                    None => event,
                };
                let plucks = self.grace_plucks(lines, grace, note, (event, &heads, &signs))?;
                let head_width = self.head_width(event)?;
                let marks_width = self.small_marks_width(lines, event, grace.stem_up)?;
                let marks_reach = ((marks_width - head_width) / 2.0).max(0.0);
                let main = match place {
                    GracePlace::InFront => placed[index].map(|placed| &placed.event),
                    GracePlace::AtEnd => None,
                };
                let next = events[index].get(note + 1).or(main);
                let small_head = SCALE * head_width;
                let mut line_end = self.small_hairpin_end(lines, event, small_head, next)?;
                if event.has_room_for_words() {
                    for words in [event.texts_over(), event.texts_under()] {
                        for parts in words {
                            line_end = line_end.max(self.words_width(lines, parts, 1.0)?);
                        }
                    }
                }
                // Ties between chords are beside the heads
                let is_chord = |event: &Event| event.pitches().len() > 1;
                if event.has_tie() && (is_chord(event) || next.is_some_and(is_chord)) {
                    let mut right = 0.0_f32;
                    for head in &heads {
                        right = right.max(SCALE * (head.x + head_width));
                    }
                    line_end = line_end.max(right + TIE_ROOM * lines.space);
                }
                grace.notes.push(GraceNote {
                    event: event.clone(),
                    plucks,
                    length: event.length(),
                    heads,
                    signs,
                    head_width,
                    marks_reach,
                    line_end,
                    reach: room,
                    front_gap: 0.0,
                    room: 0.0,
                    x: 0.0,
                });
            }
            self.share_grace_signs(lines, &mut voices, column)?;
            make_front_room(lines, &mut voices, column);
        }
        written.set_small(false);
        Some(GraceGroup { voices, columns })
    }

    /// Draws what is in front of the accidentals of a grace note; returns how low and how high it
    /// reaches, None without anything there
    fn grace_front(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        note: &GraceNote,
        at: Spot,
    ) -> Option<Option<(f32, f32)>> {
        let mut front = Spot {
            x: at.x - SCALE * (note.reach + note.front_gap),
            staff: at.staff,
        };
        let low = lines.y(at.staff, note.heads[0].position);
        let mut reach: Option<(f32, f32)> = None;
        if note.event.techniques().contains(&Technique::Schleifer) {
            let heads = schleifer_heads(&note.event, &note.heads);
            let (left, top) = self.schleifer(canvas, lines, heads, front, SCALE)?;
            front.x = left;
            reach = Some((low - SCALE * lines.space, top));
        }
        if let Some(shape) = note.event.arpeggio() {
            let (_, top) = arpeggio(canvas, lines, &note.heads, front, shape, SCALE);
            let high = lines.y(at.staff, note.heads[note.heads.len() - 1].position);
            // It goes as far past the lowest head as past the highest one
            reach = Some((low - (top - high), top));
        }
        Some(reach)
    }

    /// Places the accidentals of the grace notes in this column, which are the last ones so far
    fn share_grace_signs(
        &self,
        lines: LineGroup,
        voices: &mut [Option<GraceLayout>],
        column: &GraceColumn,
    ) -> Option<()> {
        let mut notes: Vec<&mut GraceNote> = Vec::new();
        for (voice, note) in voices.iter_mut().zip(&column.notes) {
            if let (Some(voice), Some(note)) = (voice, note) {
                notes.push(&mut voice.notes[*note]);
            }
        }
        if notes.len() < 2 {
            return Some(());
        }
        let mut left = 0.0_f32;
        let mut signs: Vec<Vec<Sign>> = Vec::new();
        for note in &mut notes {
            for head in &note.heads {
                left = left.max(-head.x);
            }
            signs.push(std::mem::take(&mut note.signs));
        }
        let room = self.share_signs(lines, &mut signs, left)?;
        for (note, signs) in notes.into_iter().zip(signs) {
            note.signs = signs;
            let around = self.parentheses_reach(lines, &note.event, &note.heads, &note.signs)?;
            note.reach = room.max(around);
        }
        Some(())
    }

    /// Puts the columns side by side, `reach` in front of the column that they are before; `places`
    /// says how far from it the note of each voice stands
    pub(super) fn place_graces(
        &self,
        lines: LineGroup,
        graces: &mut GraceGroup,
        mut reach: f32,
        places: &[f32],
    ) -> Option<()> {
        for column in graces.columns.iter().rev() {
            let mut width = 0.0_f32;
            let mut room = 0.0_f32;
            for (grace, note) in graces.voices.iter().zip(&column.notes) {
                if let (Some(grace), Some(note)) = (grace, *note) {
                    width = width.max(self.grace_width(lines, grace, note)?);
                    room = room.max(SCALE * grace.notes[note].room);
                }
            }
            for (index, &place) in places.iter().enumerate() {
                if let (Some(grace), Some(note)) = (&mut graces.voices[index], column.notes[index])
                {
                    grace.notes[note].x = -(reach + width) - place;
                    grace.room = reach + width + room + place;
                }
            }
            reach += width + room;
        }
        Some(())
    }

    /// The letters after the heads of the grace note at `index`, which start after its dots,
    /// parentheses and flag
    fn grace_plucks(
        &self,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        (event, heads, signs): (&Event, &[Head], &[Sign]),
    ) -> Option<PluckGroup> {
        let head_width = self.head_width(event)?;
        let mut end = 0.0_f32;
        for head in heads {
            end = end.max(head.x + head_width);
        }
        let dots_end = self.dots_end(lines, event, end);
        for pair in self.parentheses(lines, event, (heads, signs), head_width, dots_end)? {
            end = end.max(pair.end);
        }
        end = end.max(dots_end.unwrap_or(0.0));
        if grace.stem_up
            && !grace.is_beamed(index)
            && let Some(flag) = smufl::flag(event.length().duration, grace.stem_up)
        {
            end = end.max(head_width + self.width(flag)?);
        }
        self.plucks(lines, event, heads, end)
    }

    fn grace_parentheses(&self, lines: LineGroup, note: &GraceNote) -> Option<Vec<Parentheses>> {
        let inside = (note.heads.as_slice(), note.signs.as_slice());
        let dots_end = self.dots_end(lines, &note.event, heads_right(note));
        self.parentheses(lines, &note.event, inside, note.head_width, dots_end)
    }

    /// From the left of the head of a grace note to where the next one may start
    fn grace_width(&self, lines: LineGroup, grace: &GraceLayout, index: usize) -> Option<f32> {
        let note = &grace.notes[index];
        let right = SCALE * heads_right(note);
        let mut width = right + AFTER_HEAD * lines.space;
        if let Some(flag) = smufl::flag(note.length.duration, grace.stem_up)
            && !grace.is_beamed(index)
        {
            let head = note.head_width;
            let stem = if grace.stem_up { head } else { 0.0 };
            let end = SCALE * (stem + self.width(flag)?);
            width = width.max(end + AFTER_FLAG * lines.space);
        }
        if note.length.dots > 0 {
            let dots = DOT_GAP + DOT_ADVANCE * f32::from(note.length.dots);
            width = width.max(right + (SCALE * dots + AFTER_FLAG) * lines.space);
        }
        if let Some(glyph) = smufl::tremolo(note.event.tremolo_lines()) {
            let stem = if grace.stem_up { note.head_width } else { 0.0 };
            let end = SCALE * (stem + self.width(glyph)? / 2.0);
            width = width.max(end + AFTER_FLAG * lines.space);
        }
        for pair in self.grace_parentheses(lines, note)? {
            width = width.max(SCALE * pair.end + AFTER_HEAD * lines.space);
        }
        width = width.max(right + SCALE * note.marks_reach + AFTER_FLAG * lines.space);
        if note.event.slides() {
            width = width.max(self.slide_start(lines, grace, index)? + SLIDE_ROOM * lines.space);
        }
        Some(width.max(SCALE * note.plucks.end).max(note.line_end))
    }

    /// How far after the left of its head a slide of the grace note at `index` may start: after its
    /// dots, its letters and a flag that hangs down
    fn slide_start(&self, lines: LineGroup, grace: &GraceLayout, index: usize) -> Option<f32> {
        let note = &grace.notes[index];
        let mut end = dots_right(lines, note).max(note.plucks.end);
        if grace.stem_up
            && !grace.is_beamed(index)
            && let Some(flag) = smufl::flag(note.length.duration, true)
        {
            end = end.max(note.head_width + self.width(flag)?);
        }
        Some(SCALE * end)
    }

    /// Draws the grace notes of the event at `at`, if it has any, with the slide that comes to
    /// them; returns the room they take
    pub(super) fn grace(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        at: Spot,
        slide: Option<SlideEnd>,
    ) -> Option<Option<GraceRoom>> {
        let staff = layout.placed.staff;
        let lines = system.lines_of(staff);
        let grace = match &layout.grace {
            Some(grace) => grace,
            None => return Some(None),
        };
        let mut room = self.grace_notes(canvas, system, staff, grace, at, slide)?;
        if !grace.is_slurred {
            self.grace_marks(canvas, lines, grace, at, &mut room)?;
            return Some(Some(room));
        }
        let stems = if grace.stem_up {
            Side::Above
        } else {
            Side::Below
        };
        // Below in the only voice, and otherwise on the side of the stems
        let usual = layout.placed.side.unwrap_or(Side::Below);
        let side = grace.notes[0]
            .event
            .side(diana_music::Sign::Slur)
            .unwrap_or(usual);
        let reach = if side == stems {
            self.grace_marks(canvas, lines, grace, at, &mut room)?;
            self.grace_slur_at_stems(canvas, lines, layout, at, side, room.around)?
        } else {
            // The slur is right at the heads, and the marks on its side are past both
            let reach = self.grace_slur(canvas, lines, layout, &room.notes, at, side)?;
            for note in &mut room.notes {
                note.room.include(reach);
            }
            self.grace_marks(canvas, lines, grace, at, &mut room)?;
            reach
        };
        for note in &mut room.notes {
            // A phrasing slur goes around it
            note.room.include(reach);
        }
        room.around.include(reach);
        Some(Some(room))
    }

    /// Draws the fingers and strings of these grace notes, whose heads and stems are in `room`,
    /// and adds them to it
    pub(super) fn grace_marks(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        grace: &GraceLayout,
        at: Spot,
        room: &mut GraceRoom,
    ) -> Option<()> {
        for (note, small_note) in grace.notes.iter().zip(&mut room.notes) {
            let own = &mut small_note.room;
            let marks = (&note.event, grace.stem_up);
            self.small_marks(canvas, lines, at.staff, own, marks, SCALE)?;
            room.around.include(own.low);
            room.around.include(own.high);
        }
        Some(())
    }

    /// Draws these grace notes of this staff in front of `at`, without a slur, and the slide that
    /// comes to them; returns the room they take, for the slurs too
    pub(super) fn grace_notes(
        &self,
        canvas: &mut Canvas,
        system: &System,
        staff: usize,
        grace: &GraceLayout,
        at: Spot,
        mut slide: Option<SlideEnd>,
    ) -> Option<GraceRoom> {
        let lines = system.lines_of(staff);
        let mut ties: Vec<TieStart> = Vec::new();
        let small = SCALE * lines.space;
        let mut around = ChangeBox {
            left: at.x - grace.room,
            right: at.x + grace.notes[grace.notes.len() - 1].x + small,
            low: f32::INFINITY,
            high: f32::NEG_INFINITY,
        };
        let mut notes: Vec<SmallNote> = Vec::new();
        let mut stems: Vec<BeamedNote> = Vec::new();
        for (index, note) in grace.notes.iter().enumerate() {
            let x = at.x + note.x;
            let spot = Spot { x, staff: at.staff };
            let is_hidden = note.event.is_hidden();
            self.grace_heads(canvas, lines, note, grace.stem_up, spot)?;
            self.draw_plucks(canvas, lines, &note.plucks, spot, SCALE)?;
            if let Some((low, high)) = self.grace_front(canvas, lines, note, spot)? {
                around.include(low);
                around.include(high);
            }
            around.right = around.right.max(x + SCALE * note.plucks.end);
            let marks_right = SCALE * (heads_right(note) + note.marks_reach);
            around.right = around.right.max(x + marks_right);
            let tied = SmallTieNote {
                event: &note.event,
                heads: &note.heads,
                stem_up: grace.stem_up,
                x,
                lines,
                staff: at.staff,
                head: SCALE * note.head_width,
                right: SCALE * dots_right(lines, note),
            };
            small_ties(canvas, system, &tied, &mut ties);
            let has_front = note.event.arpeggio().is_some() || schleifer_room(&note.event) > 0.0;
            let front = if has_front { note.room } else { note.reach };
            let slide_end = SlideEnd {
                x: x - SCALE * front,
                heads: heights(lines, &note.event, &note.heads),
                staff: at.staff,
                system: system.index,
            };
            if let Some(start) = slide.take() {
                slides(canvas, system, &start, &slide_end);
            }
            if note.event.slides() {
                slide = Some(SlideEnd {
                    x: x + self.slide_start(lines, grace, index)?,
                    ..slide_end
                });
            }
            let stem = self.grace_stem(lines, grace, index, at)?;
            let (start, end) = if grace.stem_up {
                (stem.from_y - small, stem.stem_y + small)
            } else {
                (stem.from_y + small, stem.stem_y - small)
            };
            around.include(start);
            around.include(end);
            let highest = note.heads[note.heads.len() - 1].position;
            let half = half_head(note.heads[0].shape) * small;
            let mut room = ChangeBox {
                left: x,
                right: x + SCALE * heads_right(note),
                low: lines.y(at.staff, note.heads[0].position) - half,
                high: lines.y(at.staff, highest) + half,
            };
            for side in [Side::Above, Side::Below] {
                if has_stem_on(&note.event, grace.stem_up, side) {
                    continue;
                }
                let mut signs = articulations_on(&note.event, grace.stem_up, side);
                signs.retain(|&sign| is_small(sign));
                let row = ArticulationRow {
                    signs: &signs,
                    heads: &note.heads,
                    head_edge: HEAD_EDGE,
                    x: x + SCALE * note.head_width / 2.0,
                    scale: SCALE,
                };
                if let Some(reach) = self.articulation_row(canvas, lines, at.staff, &row, side)? {
                    around.include(reach);
                    room.include(reach);
                }
            }
            if note.length.duration.has_stem() && !grace.is_beamed(index) {
                canvas.hide(is_hidden);
                let end = self.grace_flag(canvas, lines, grace, index, stem)?;
                canvas.hide(false);
                around.include(end);
                room.include(end);
            }
            stems.push(stem);
            notes.push(SmallNote {
                room,
                event: note.event.clone(),
                slur_heads: SlurHeads::of(
                    lines,
                    &note.event,
                    &note.heads,
                    Spot { x, staff: at.staff },
                    note.head_width,
                    SCALE,
                ),
            });
        }
        for beam in &grace.beams {
            let beamed = &stems[beam.start..beam.end];
            let middle = if grace.stem_up {
                f32::NEG_INFINITY
            } else {
                f32::INFINITY
            };
            let ends = beam_group(canvas, small, middle, beamed);
            for (stem, &end) in beamed.iter().zip(&ends) {
                self.tremolo_on_stem(canvas, lines, stem, (end, true), SCALE)?;
            }
            for (note, end) in notes[beam.start..beam.end].iter_mut().zip(ends) {
                around.include(end);
                note.room.include(end);
            }
        }
        Some(GraceRoom {
            around,
            notes,
            ties,
            slide,
        })
    }

    fn grace_heads(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        note: &GraceNote,
        stem_up: bool,
        at: Spot,
    ) -> Option<()> {
        let head = SCALE * note.head_width;
        for pair in self.grace_parentheses(lines, note)? {
            self.draw_parentheses(canvas, lines, &pair, at, SCALE)?;
        }
        canvas.hide(note.event.is_hidden());
        for sign in &note.signs {
            self.draw_sign(canvas, lines, sign, at, SCALE)?;
        }
        let column = HeadColumn {
            duration: note.length.duration,
            stem_up,
            widest: note.head_width,
            scale: SCALE,
        };
        for each in &note.heads {
            let x = at.x + SCALE * each.x;
            ledger_lines(canvas, lines, x, at.staff, each.position, head, SCALE);
            let y = lines.y(at.staff, each.position);
            canvas.hide(note.event.is_hidden() || each.is_hidden);
            self.head(canvas, &column, each, (x, y))?;
            canvas.hide(note.event.is_hidden());
        }
        if note.length.dots > 0 {
            let from = at.x + SCALE * (heads_right(note) + DOT_GAP * lines.space);
            for position in dot_positions(&note.heads) {
                let y = lines.y(at.staff, position);
                for dot in 0..note.length.dots {
                    let x = from + SCALE * f32::from(dot) * DOT_ADVANCE * lines.space;
                    canvas.scaled_glyph(self, AUGMENTATION_DOT, x, y, SCALE)?;
                }
            }
        }
        canvas.hide(false);
        Some(())
    }

    fn grace_stem(
        &self,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        at: Spot,
    ) -> Option<BeamedNote> {
        let note = &grace.notes[index];
        let head = note.head_width;
        let mut from = note.heads[0].position;
        let mut to = note.heads[note.heads.len() - 1].position;
        let first = if grace.stem_up {
            &note.heads[0]
        } else {
            &note.heads[note.heads.len() - 1]
        };
        let mut from_head =
            SCALE * stem_from_head(note.length.duration, first.shape, grace.stem_up) * lines.space;
        let mut to_head = SCALE
            * stem_length_from_head(note.length.duration, first.shape, grace.stem_up)
            * lines.space;
        let mut stem_x = at.x + note.x;
        if grace.stem_up {
            stem_x += SCALE * (head - STEM_THICKNESS * lines.space);
        } else {
            (from, to) = (to, from);
            from_head = -from_head;
            to_head = -to_head;
        }
        Some(BeamedNote {
            stem_x,
            stem_up: grace.stem_up,
            is_rest: false,
            is_hidden: note.event.is_hidden(),
            has_beam: true,
            is_placed: false,
            from_y: lines.y(at.staff, from) + from_head,
            stem_y: lines.y(at.staff, to) + to_head,
            beams: note.length.duration.beams(),
            joined_beams: note.length.duration.beams(),
            has_stem: true,
            omits_stem: false,
            hides_stem: false,
            tremolo_lines: note.event.tremolo_lines(),
            place: grace.beam_place(index),
            event_box: 0,
        })
    }

    /// The stem of a grace note without a beam, and its flag; returns where the stem ends
    fn grace_flag(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        stem: BeamedNote,
    ) -> Option<f32> {
        let small = SCALE * lines.space;
        let toward = if grace.stem_up { 1.0 } else { -1.0 };
        let end = stem.stem_y + toward * own_stem_length(stem.beams, stem.tremolo_lines) * small;
        let thickness = STEM_THICKNESS * small;
        let low = end.min(stem.from_y);
        canvas.rect(stem.stem_x, low, thickness, (end - stem.from_y).abs());
        if let Some(flag) = smufl::flag(grace.notes[index].length.duration, grace.stem_up) {
            let flag_y = end - toward * extra_stem(stem.beams) * small;
            canvas.scaled_glyph(self, flag, stem.stem_x, flag_y, SCALE)?;
            if grace.is_slashed {
                let glyph = grace_slash(grace.stem_up);
                let slash = self.outline(glyph)?.bounds;
                let x = stem.stem_x + thickness - SCALE * (slash.x_min + slash.x_max) / 2.0;
                let middle = SCALE * (slash.y_min + slash.y_max) / 2.0;
                let y = end - toward * SLASH_FROM_END * small - middle;
                canvas.scaled_glyph(self, glyph, x, y, SCALE)?;
            }
        }
        self.tremolo_on_stem(canvas, lines, &stem, (end, false), SCALE)?;
        Some(end)
    }

    /// The slur at the heads of the grace notes, on this side of them, to the note they belong to;
    /// returns how far it reaches
    fn grace_slur(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        notes: &[SmallNote],
        at: Spot,
        side: Side,
    ) -> Option<f32> {
        let space = lines.space;
        let grace = layout.grace.as_ref()?;
        let (toward, nearest) = match side {
            Side::Above => (1.0, layout.heads.len() - 1),
            Side::Below => (-1.0, 0),
        };
        // All heights are measured toward its side, past the heads and the dots or lines at them
        let edge = |note: &SmallNote| match side {
            Side::Above => note.room.high + SLUR_CLEARANCE * space,
            Side::Below => SLUR_CLEARANCE * space - note.room.low,
        };
        let head_middle = SCALE * grace.notes[0].head_width / 2.0;
        let from_x = at.x + grace.notes[0].x + head_middle;
        let from_y = edge(&notes[0]);
        let half = half_head(layout.heads[0].shape);
        let head_y = lines.y(at.staff, layout.heads[nearest].position);
        let to_y = toward * head_y + (half + SLUR_CLEARANCE) * space;
        // A stem on its side is in its way, unless the slur comes too steeply from the other side
        let has_stem_there = layout.stem_up == (side == Side::Above);
        let beside_stem = at.x - SLUR_CLEARANCE * space;
        let is_steep = from_y - to_y > beside_stem - from_x;
        let to_x = if side == Side::Below && has_stem_there && !is_steep {
            beside_stem
        } else {
            at.x + head_middle
        };
        let run = to_x - from_x;
        let mut height = SLUR_HEIGHT * space + SLUR_HEIGHT_PER_SPACE * run;
        let mut go_past = |x: f32, y: f32| {
            let t = (x - from_x) / run;
            if t > 0.0 && t < 1.0 {
                let line = from_y + t * (to_y - from_y);
                height = height.max((y - line) / (4.0 * t * (1.0 - t)));
            }
        };
        // Around the first and the last head too, when it goes far up or down between them
        go_past(from_x + head_middle, from_y);
        go_past(at.x, to_y);
        for (note, small_note) in grace.notes.iter().zip(notes).skip(1) {
            go_past(at.x + note.x + head_middle, edge(small_note));
        }
        let curve = Curve {
            from_x,
            from_y: toward * from_y,
            to_x,
            to_y: toward * to_y,
            height: toward * height,
        };
        canvas.slur(
            &curve,
            space,
            grace.notes[0].event.curve_style(diana_music::Sign::Slur),
        );
        Some(toward * (from_y.max(to_y) + height))
    }

    /// The slur of grace notes on the side of their stems, as in one of several voices: from the
    /// ends of these, which are at the edge of `around`, to the head of the note they belong to,
    /// but not much steeper than others; returns how far it reaches
    fn grace_slur_at_stems(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        side: Side,
        around: ChangeBox,
    ) -> Option<f32> {
        let space = lines.space;
        let grace = layout.grace.as_ref()?;
        let head = self.head_width(&layout.placed.event)?;
        let small_head = SCALE * grace.notes[0].head_width;
        let from_x = at.x + grace.notes[0].x + small_head / 2.0;
        let (toward, nearest, stems, to_x) = match side {
            Side::Above => {
                let nearest = layout.heads[layout.heads.len() - 1].position;
                (1.0, nearest, around.high, at.x + head / 2.0)
            }
            Side::Below => {
                let to_x = at.x - SLUR_CLEARANCE * space;
                (-1.0, layout.heads[0].position, around.low, to_x)
            }
        };
        let mut from_y = toward * stems + SLUR_CLEARANCE * space;
        let half = half_head(layout.heads[0].shape);
        let mut to_y = toward * lines.y(at.staff, nearest) + (half + SLUR_CLEARANCE) * space;
        let run = to_x - from_x;
        let steepest = if grace.notes.len() > 1 {
            0.0
        } else {
            MAX_SLUR_SLANT * run
        };
        to_y = to_y.max(from_y - steepest);
        from_y = from_y.max(to_y - steepest);
        let height = SLUR_HEIGHT * space + SLUR_HEIGHT_PER_SPACE * run;
        let curve = Curve {
            from_x,
            from_y: toward * from_y,
            to_x,
            to_y: toward * to_y,
            height: toward * height,
        };
        canvas.slur(
            &curve,
            space,
            grace.notes[0].event.curve_style(diana_music::Sign::Slur),
        );
        Some(toward * (from_y.max(to_y) + height))
    }
}

/// How far the heads and dots reach to the right, before they are made smaller
fn dots_right(lines: LineGroup, note: &GraceNote) -> f32 {
    let mut right = heads_right(note);
    if note.length.dots > 0 {
        right += (DOT_GAP + DOT_ADVANCE * f32::from(note.length.dots)) * lines.space;
    }
    right
}

/// How far the heads reach to the right, before they are made smaller
fn heads_right(note: &GraceNote) -> f32 {
    let mut right = 0.0_f32;
    for each in &note.heads {
        right = right.max(each.x + note.head_width);
    }
    right
}

impl GraceLayout {
    fn is_beamed(&self, index: usize) -> bool {
        for beam in &self.beams {
            if index >= beam.start && index < beam.end {
                return true;
            }
        }
        false
    }

    /// How the beams at this note go on; those of a note without any have no meaning
    fn beam_place(&self, index: usize) -> BeamPlace {
        for (beam, places) in self.beams.iter().zip(&self.places) {
            if index >= beam.start && index < beam.end {
                return places[index - beam.start];
            }
        }
        BeamPlace::ALONE
    }
}

/// Puts the grace notes of all voices in columns: those that are as long before the note they
/// belong to share one, unless their heads would touch
fn grace_columns(voices: &[&[Event]]) -> Vec<GraceColumn> {
    let mut columns: Vec<GraceColumn> = Vec::new();
    let mut next = vec![0; voices.len()];
    loop {
        let mut most = 0;
        for (voice, &next) in voices.iter().zip(&next) {
            most = most.max(ticks(&voice[next..]));
        }
        if most == 0 {
            return columns;
        }
        let mut here: Vec<GraceColumn> = Vec::new();
        for (index, voice) in voices.iter().enumerate() {
            if ticks(&voice[next[index]..]) < most {
                continue;
            }
            let note = &voice[next[index]];
            let mut place: Option<usize> = None;
            let mut before = here.len();
            for (column, others) in here.iter().enumerate() {
                let mut fits = true;
                for (other, &other_note) in others.notes.iter().enumerate() {
                    let Some(other_note) = other_note else {
                        continue;
                    };
                    let other_note = &voices[other][other_note];
                    if touch(other_note, other, note, index) {
                        fits = false;
                        if goes_before(note, index, other_note, other) {
                            before = before.min(column);
                        }
                    }
                }
                if fits && place.is_none() {
                    place = Some(column);
                }
            }
            let column = match place {
                Some(column) => column,
                None => {
                    here.insert(
                        before,
                        GraceColumn {
                            notes: vec![None; voices.len()],
                        },
                    );
                    before
                }
            };
            here[column].notes[index] = Some(next[index]);
            next[index] += 1;
        }
        columns.append(&mut here);
    }
}

fn ticks(events: &[Event]) -> u32 {
    let mut total = 0;
    for event in events {
        total += event.ticks();
    }
    total
}

/// Whether a note or chord stands to the left of another one that it would touch: the fourth voice
/// does so to the second, but the third one is to the right of the first; where their stems go both
/// ways, the lower heads are on the side that the stem of the other is not on
fn goes_before(event: &Event, voice: usize, other: &Event, other_voice: usize) -> bool {
    match (voice % 2 == 0, other_voice % 2 == 0) {
        (true, true) => false,
        (false, false) => true,
        (true, false) => lowest(event) >= highest(other),
        (false, true) => lowest(other) < highest(event),
    }
}

/// Whether two notes or chords in one column would touch, by their voices; where their stems go
/// both ways, the lowest head of the upper one and the highest of the lower one can be the same,
/// unless another head is only a step from it
fn touch(first: &Event, first_voice: usize, second: &Event, second_voice: usize) -> bool {
    if first_voice % 2 == second_voice % 2 {
        return lowest(first) <= highest(second) + 1 && lowest(second) <= highest(first) + 1;
    }
    let (first, second) = if first_voice % 2 == 0 {
        (first, second)
    } else {
        (second, first)
    };
    let shared = lowest(first);
    let mut shares_head = shared == highest(second)
        && shape_at(first, shared) == shape_at(second, shared)
        && smufl::notehead(first.length().duration) == smufl::notehead(second.length().duration)
        && first.length().dots == second.length().dots;
    for pitch in first.pitches().iter().chain(second.pitches()) {
        let distance = (pitch.diatonic_index() - shared).abs();
        shares_head &= distance != 1;
    }
    shared <= highest(second) + 1 && !shares_head
}

/// The head of its note on this line or space, a diatonic index
fn shape_at(event: &Event, diatonic: i32) -> Option<HeadShape> {
    for &pitch in event.pitches() {
        if pitch.diatonic_index() == diatonic {
            return Some(event.head_shape(pitch));
        }
    }
    None
}

/// The line or space of its lowest note, as a diatonic index
fn lowest(event: &Event) -> i32 {
    let mut lowest = i32::MAX;
    for pitch in event.pitches() {
        lowest = lowest.min(pitch.diatonic_index());
    }
    lowest
}

fn highest(event: &Event) -> i32 {
    let mut highest = i32::MIN;
    for pitch in event.pitches() {
        highest = highest.max(pitch.diatonic_index());
    }
    highest
}
