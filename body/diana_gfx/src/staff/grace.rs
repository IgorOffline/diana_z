//! Grace notes: small notes in front of the note they belong to, or at its end, with their stems
//! up, or in one of several voices on its side

mod column;
mod note;

use super::ink::Ink;
use super::loudness_sign::LoudnessSign;
use diana_music::{BeamGroup, BeamPlace, Event, HeadSide, Length, Pitch, Side, Technique};

use super::System;
use super::accidental::AccidentalMemory;
use super::arpeggio::{
    ArpeggioPlace, Front, arpeggio, front_gaps, join_arpeggios, schleifer_heads, schleifer_room,
};
use super::beside::{BesideGroup, place_shared_before};
use super::canvas::Canvas;
use super::event_box::{ChangeBox, SmallNote, SmallSign};
use super::hairpin_style::HairpinStyle;
use super::layout::{Head, HeadGroup, Layout, Sign};
use super::line::{LineGroup, Reading};
use super::note::{DOT_ADVANCE, DOT_GAP, Spot};
use super::outer_mark::OuterMark;
use super::parentheses::Parentheses;
use super::placed::{PlacedEvent, with_signs_on};
use super::slide::{SLIDE_ROOM, SlideEnd};
use super::tie::TieStart;
use crate::{Engraver, smufl};
use column::grace_columns;
use note::{dots_right, heads_right};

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
    outside: Vec<OuterMark>,
    /// The fingers, strings and letters in front of its accidentals, and those after its dots
    before: BesideGroup,
    after: BesideGroup,
    head_width: f32,
    /// How far its widest mark reaches beyond a head on each side; 0 without one
    marks_reach: f32,
    /// How far the shortest hairpin or the ties after it reach to the right; 0 without any
    line_end: f32,
    /// How far the heads and signs reach to the left of its column, with those of the other voices
    reach: f32,
    arpeggio: Option<ArpeggioPlace>,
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
    let mut fronts: Vec<Front> = Vec::new();
    for note in &notes {
        fronts.push(Front {
            heads: &note.heads,
            event: &note.event,
            arpeggio: ArpeggioPlace::of(&note.event, &note.heads, lines.small_scale()),
        });
    }
    join_arpeggios(&mut fronts);
    let gaps = front_gaps(&fronts);
    let mut arpeggios: Vec<Option<ArpeggioPlace>> = Vec::new();
    for front in fronts {
        arpeggios.push(front.arpeggio);
    }
    for ((note, gap), arpeggio) in notes.into_iter().zip(gaps).zip(arpeggios) {
        note.arpeggio = arpeggio;
        note.front_gap = gap * lines.space;
        let mut front = schleifer_room(&note.event);
        if let Some(place) = arpeggio {
            // In spaces as small as these notes
            front += place.room() / lines.small_scale();
        }
        note.room = note.reach.max(note.marks_reach);
        if front > 0.0 {
            let end = note.reach + note.front_gap + front * lines.space;
            note.room = note.room.max(end);
        }
    }
}

impl LineGroup {
    /// How large grace notes are on this staff
    fn small_scale(&self) -> f32 {
        SCALE * self.scale
    }
}

impl GraceLayout {
    /// The dynamics and words of these notes, which belong to an event at `x`
    pub(super) fn small_signs(&self, lines: LineGroup, x: f32) -> Vec<SmallSign> {
        let mut signs: Vec<SmallSign> = Vec::new();
        for note in &self.notes {
            let left = x + note.x;
            signs.push(SmallSign {
                scale: lines.scale,
                left,
                center: left + lines.small_scale() * note.head_width / 2.0,
                right: left + lines.small_scale() * note.head_width,
                dynamic: LoudnessSign::of(&note.event),
                dynamic_side: note.event.side(diana_music::Sign::Dynamic),
                dynamic_start: note.event.dynamic_start(),
                dynamic_alignment: 0,
                dynamic_padding: None,
                dynamic_ink: Ink::PLAIN,
                hairpin: HairpinStyle::of(&note.event),
                hairpin_ink: Ink::PLAIN,
                hairpin_side: note.event.side(diana_music::Sign::Hairpin),
                ends_hairpin: note.event.ends_hairpin(),
                texts_over: note.event.texts_over().to_vec(),
                texts_under: note.event.texts_under().to_vec(),
            });
        }
        signs
    }
}

pub(super) struct GraceRoom {
    pub(super) around: ChangeBox,
    pub(super) notes: Vec<SmallNote>,
    /// Those that start at the last of them
    pub(super) ties: Vec<TieStart>,
    pub(super) slide: Option<SlideEnd>,
}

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
                    // As in the voice, unless the first of them has a side for all
                    stem_up: grace.notes[0].side(diana_music::Sign::Stem).or(placed.side)
                        != Some(Side::Below),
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
                let HeadGroup {
                    heads,
                    signs,
                    outside,
                    room,
                } = self.heads_and_signs(lines, event, reading, stem_up, &tied_in, &mut own)?;
                written.add_voice(&own, event.pitches(), &pitches);
                pitches.extend(event.pitches());
                let event = match sides[index] {
                    Some(side) => &with_signs_on(event, side),
                    None => event,
                };
                let after = self.grace_after(lines, grace, note, (event, &heads, &signs))?;
                let before = self.beside(lines, event, &heads, HeadSide::Left, room)?;
                let room = room.max(before.end);
                let head_width = self.head_width(event)?;
                let marks_width = self.small_marks_width(lines, event, grace.stem_up, &outside)?;
                let marks_reach = ((marks_width - head_width) / 2.0).max(0.0);
                let main = match place {
                    GracePlace::InFront => placed[index].map(|placed| &placed.event),
                    GracePlace::AtEnd => None,
                };
                let next = events[index].get(note + 1).or(main);
                let small_head = lines.small_scale() * head_width;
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
                        right = right.max(lines.small_scale() * (head.x + head_width));
                    }
                    line_end = line_end.max(right + TIE_ROOM * lines.space);
                }
                grace.notes.push(GraceNote {
                    event: event.clone(),
                    before,
                    after,
                    length: event.length(),
                    heads,
                    signs,
                    outside,
                    head_width,
                    marks_reach,
                    line_end,
                    reach: room,
                    arpeggio: None,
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
            x: at.x - lines.small_scale() * (note.reach + note.front_gap),
            staff: at.staff,
        };
        let low = lines.y(at.staff, note.heads[0].position);
        let mut reach: Option<(f32, f32)> = None;
        if note.event.techniques().contains(&Technique::Schleifer) {
            let heads = schleifer_heads(&note.event, &note.heads);
            let (left, top) = self.schleifer(canvas, lines, heads, front, lines.small_scale())?;
            front.x = left;
            reach = Some((low - lines.small_scale() * lines.space, top));
        }
        if let Some(place) = note.arpeggio
            && place.is_drawn
        {
            let (_, top) = arpeggio(canvas, lines, place, front);
            let high = lines.y(at.staff, place.high);
            // It goes as far past the lowest head as past the highest one
            reach = Some((lines.y(at.staff, place.low) - (top - high), top));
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
        let mut groups: Vec<(&mut BesideGroup, &mut f32)> = Vec::new();
        for (note, signs) in notes.into_iter().zip(signs) {
            note.signs = signs;
            let around = self.parentheses_reach(lines, &note.event, &note.heads, &note.signs)?;
            note.reach = room.max(around);
            groups.push((&mut note.before, &mut note.reach));
        }
        place_shared_before(lines, groups);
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
                    room = room.max(lines.small_scale() * grace.notes[note].room);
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

    /// The fingers, strings and letters after the heads of the grace note at `index`, which
    /// start after its dots, parentheses and flag
    fn grace_after(
        &self,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        (event, heads, signs): (&Event, &[Head], &[Sign]),
    ) -> Option<BesideGroup> {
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
        self.beside(lines, event, heads, HeadSide::Right, end)
    }

    fn grace_parentheses(&self, lines: LineGroup, note: &GraceNote) -> Option<Vec<Parentheses>> {
        let inside = (note.heads.as_slice(), note.signs.as_slice());
        let dots_end = self.dots_end(lines, &note.event, heads_right(note));
        self.parentheses(lines, &note.event, inside, note.head_width, dots_end)
    }

    /// From the left of the head of a grace note to where the next one may start
    fn grace_width(&self, lines: LineGroup, grace: &GraceLayout, index: usize) -> Option<f32> {
        let note = &grace.notes[index];
        let right = lines.small_scale() * heads_right(note);
        let mut width = right + AFTER_HEAD * lines.space;
        if let Some(flag) = smufl::flag(note.length.duration, grace.stem_up)
            && !grace.is_beamed(index)
        {
            let head = note.head_width;
            let stem = if grace.stem_up { head } else { 0.0 };
            let end = lines.small_scale() * (stem + self.width(flag)?);
            width = width.max(end + AFTER_FLAG * lines.space);
        }
        if note.length.dots > 0 {
            let dots = DOT_GAP + DOT_ADVANCE * f32::from(note.length.dots);
            width = width.max(right + (lines.small_scale() * dots + AFTER_FLAG) * lines.space);
        }
        if let Some(glyph) = smufl::tremolo(note.event.tremolo_lines()) {
            let stem = if grace.stem_up { note.head_width } else { 0.0 };
            let end = lines.small_scale() * (stem + self.width(glyph)? / 2.0);
            width = width.max(end + AFTER_FLAG * lines.space);
        }
        for pair in self.grace_parentheses(lines, note)? {
            width = width.max(lines.small_scale() * pair.end + AFTER_HEAD * lines.space);
        }
        width =
            width.max(right + lines.small_scale() * note.marks_reach + AFTER_FLAG * lines.space);
        if note.event.slides() {
            width = width.max(self.slide_start(lines, grace, index)? + SLIDE_ROOM * lines.space);
        }
        Some(
            width
                .max(lines.small_scale() * note.after.end)
                .max(note.line_end),
        )
    }

    /// How far after the left of its head a slide of the grace note at `index` may start: after its
    /// dots, its letters and a flag that hangs down
    fn slide_start(&self, lines: LineGroup, grace: &GraceLayout, index: usize) -> Option<f32> {
        let note = &grace.notes[index];
        let mut end = dots_right(lines, note).max(note.after.end);
        if grace.stem_up
            && !grace.is_beamed(index)
            && let Some(flag) = smufl::flag(note.length.duration, true)
        {
            end = end.max(note.head_width + self.width(flag)?);
        }
        Some(lines.small_scale() * end)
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
        let is_double = grace.notes[0]
            .event
            .has_double_slur(diana_music::Sign::Slur);
        let reach = if is_double {
            let heads = match stems {
                Side::Above => Side::Below,
                Side::Below => Side::Above,
            };
            let near = self.grace_slur(canvas, lines, layout, &room.notes, at, heads)?;
            room.around.include(near);
            for note in &mut room.notes {
                note.room.include(near);
            }
            self.grace_marks(canvas, lines, grace, at, &mut room)?;
            self.grace_slur_at_stems(canvas, lines, layout, at, stems, room.around)?
        } else if side == stems {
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

    /// Draws the fingers and strings of these grace notes, whose heads and stems are in `room`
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
            let marks = (&note.event, grace.stem_up, &note.outside[..]);
            self.small_marks(canvas, lines, at.staff, own, marks, lines.small_scale())?;
            room.around.include(own.low);
            room.around.include(own.high);
        }
        Some(())
    }
}
