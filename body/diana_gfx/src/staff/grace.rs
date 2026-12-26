//! Grace notes: small notes in front of the note they belong to, or at its end, with their stems
//! up, or in one of several voices on its side

use diana_music::{BeamGroup, Event, Length, Pitch, Side};

use super::accidental::AccidentalMemory;
use super::beam::{
    BeamedNote, STEM_FROM_HEAD, STEM_THICKNESS, beam_group, extra_stem, own_stem_length,
};
use super::canvas::{Canvas, Curve};
use super::event_box::{ChangeBox, SmallNote};
use super::layout::{Head, Layout, Sign};
use super::line::{LineGroup, Reading};
use super::note::{DOT_ADVANCE, DOT_GAP, Spot, dot_positions, ledger_lines};
use super::placed::PlacedEvent;
use crate::smufl::{AUGMENTATION_DOT, grace_slash};
use crate::{Engraver, smufl};

/// How large they are next to other notes
const SCALE: f32 = 0.7;

/// All in staff spaces: after the head of each, and after its flag or dots, which reach farther
const AFTER_HEAD: f32 = 0.6;
const AFTER_FLAG: f32 = 0.2;
/// From the end of a stem down to the middle of the line through its flag
const SLASH_FROM_END: f32 = 0.9;
/// Between a head and the slur under it
const SLUR_CLEARANCE: f32 = 0.2;
const SLUR_HEIGHT: f32 = 0.5;
const SLUR_HEIGHT_PER_SPACE: f32 = 0.06;
/// How far the slur of one grace note at the ends of the stems goes up or down on its way
const MAX_SLUR_SLANT: f32 = 0.5;
/// From the middle of a head to its edge
const HALF_HEAD: f32 = 0.5;

/// The grace notes of one note or chord, ready to be drawn
pub(super) struct GraceLayout {
    notes: Vec<GraceNote>,
    beams: Vec<BeamGroup>,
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
    /// From left to right
    columns: Vec<GraceColumn>,
}

/// Which grace note of each voice is in a column; None when it has none there
struct GraceColumn {
    notes: Vec<Option<usize>>,
}

struct GraceNote {
    length: Length,
    /// As large as those of other notes, and so are the places of the heads and signs
    heads: Vec<Head>,
    signs: Vec<Sign>,
    /// How far the heads and signs reach to the left of its column
    room: f32,
    /// From the note they belong to, so below 0
    x: f32,
    starts_slur: bool,
    ends_slur: bool,
}

/// The room that grace notes take once they are drawn
pub(super) struct GraceRoom {
    /// Of all of them together
    pub(super) around: ChangeBox,
    /// Of each one, without its accidentals
    pub(super) notes: Vec<SmallNote>,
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
        for placed in placed {
            readings.push(placed.map(|placed| placed.reading));
            let mut own: &[Event] = &[];
            let mut layout: Option<GraceLayout> = None;
            let grace = placed.and_then(|placed| match place {
                GracePlace::InFront => placed.event.grace(),
                GracePlace::AtEnd => placed.event.after_grace(),
            });
            if let (Some(placed), Some(grace)) = (placed, grace) {
                own = &grace.notes;
                layout = Some(GraceLayout {
                    notes: Vec::new(),
                    beams: grace.beams(),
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
        for column in &columns {
            // All go by the same accidentals: those from before this column
            let before = written.clone();
            let mut pitches: Vec<Pitch> = Vec::new();
            for (index, note) in column.notes.iter().enumerate() {
                let (Some(note), Some(reading), Some(grace)) =
                    (*note, readings[index], &mut voices[index])
                else {
                    continue;
                };
                let event = &events[index][note];
                let mut own = before.clone();
                let (heads, signs, room) =
                    self.heads_and_signs(lines, event, reading, grace.stem_up, &[], &mut own)?;
                written.add_voice(&own, event.pitches(), &pitches);
                pitches.extend(event.pitches());
                grace.notes.push(GraceNote {
                    length: event.length(),
                    heads,
                    signs,
                    room,
                    x: 0.0,
                    starts_slur: event.starts_slur(),
                    ends_slur: event.ends_slur(),
                });
            }
            self.share_grace_signs(lines, &mut voices, column)?;
        }
        Some(GraceGroup { voices, columns })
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
            note.room = room;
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
                    // The note may stand beside its own column
                    grace.notes[note].x = -(reach + width) - place;
                    // The last one that comes here is the first one from the left
                    grace.room = reach + width + room + place;
                }
            }
            reach += width + room;
        }
        Some(())
    }

    /// From the left of the head of a grace note to where the next one may start
    fn grace_width(&self, lines: LineGroup, grace: &GraceLayout, index: usize) -> Option<f32> {
        let note = &grace.notes[index];
        let right = SCALE * self.heads_right(note)?;
        let mut width = right + AFTER_HEAD * lines.space;
        if let Some(flag) = smufl::flag(note.length.duration, grace.stem_up)
            && !grace.is_beamed(index)
        {
            let head = self.width(smufl::notehead(note.length.duration))?;
            let stem = if grace.stem_up { head } else { 0.0 };
            let end = SCALE * (stem + self.width(flag)?);
            width = width.max(end + AFTER_FLAG * lines.space);
        }
        if note.length.dots > 0 {
            let dots = DOT_GAP + DOT_ADVANCE * f32::from(note.length.dots);
            width = width.max(right + (SCALE * dots + AFTER_FLAG) * lines.space);
        }
        Some(width)
    }

    /// Draws the grace notes of the event at `at`, if it has any; returns the room they take
    pub(super) fn grace(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
    ) -> Option<Option<ChangeBox>> {
        let grace = match &layout.grace {
            Some(grace) => grace,
            None => return Some(None),
        };
        let mut around = self.grace_notes(canvas, lines, grace, at)?.around;
        if grace.is_slurred {
            let reach = match layout.placed.side {
                Some(side) => self.grace_slur_at_stems(canvas, lines, layout, at, side, around)?,
                None => self.grace_slur(canvas, lines, layout, grace, at)?,
            };
            around.include(reach);
        }
        Some(Some(around))
    }

    /// Draws these grace notes in front of `at`, without a slur; returns the room they take, for
    /// the slurs too
    pub(super) fn grace_notes(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        grace: &GraceLayout,
        at: Spot,
    ) -> Option<GraceRoom> {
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
            self.grace_heads(canvas, lines, note, Spot { x, staff: at.staff })?;
            let stem = self.grace_stem(lines, grace, index, at)?;
            let (start, end) = if grace.stem_up {
                (stem.from_y - small, stem.stem_y + small)
            } else {
                (stem.from_y + small, stem.stem_y - small)
            };
            around.include(start);
            around.include(end);
            let highest = note.heads[note.heads.len() - 1].position;
            let mut room = ChangeBox {
                left: x,
                right: x + SCALE * self.heads_right(note)?,
                low: lines.y(at.staff, note.heads[0].position) - HALF_HEAD * small,
                high: lines.y(at.staff, highest) + HALF_HEAD * small,
            };
            if note.length.duration.has_stem() && !grace.is_beamed(index) {
                let end = self.grace_flag(canvas, lines, grace, index, stem)?;
                around.include(end);
                room.include(end);
            }
            stems.push(stem);
            notes.push(SmallNote {
                room,
                starts_slur: note.starts_slur,
                ends_slur: note.ends_slur,
            });
        }
        for beam in &grace.beams {
            // Their stems need not reach the middle line, as others do
            let beamed = &stems[beam.start..beam.end];
            let middle = if grace.stem_up {
                f32::NEG_INFINITY
            } else {
                f32::INFINITY
            };
            let ends = beam_group(canvas, small, middle, beamed);
            for (note, end) in notes[beam.start..beam.end].iter_mut().zip(ends) {
                around.include(end);
                note.room.include(end);
            }
        }
        Some(GraceRoom { around, notes })
    }

    /// Its heads with their ledger lines, dots and accidentals
    fn grace_heads(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        note: &GraceNote,
        at: Spot,
    ) -> Option<()> {
        let glyph = smufl::notehead(note.length.duration);
        let head = SCALE * self.width(glyph)?;
        for sign in &note.signs {
            self.draw_sign(canvas, lines, sign, at, SCALE)?;
        }
        for each in &note.heads {
            let x = at.x + SCALE * each.x;
            ledger_lines(canvas, lines, x, at.staff, each.position, head, SCALE);
            let y = lines.y(at.staff, each.position);
            canvas.scaled_glyph(self, glyph, x, y, SCALE)?;
        }
        if note.length.dots > 0 {
            let from = at.x + SCALE * (self.heads_right(note)? + DOT_GAP * lines.space);
            for position in dot_positions(&note.heads) {
                let y = lines.y(at.staff, position);
                for dot in 0..note.length.dots {
                    let x = from + SCALE * f32::from(dot) * DOT_ADVANCE * lines.space;
                    canvas.scaled_glyph(self, AUGMENTATION_DOT, x, y, SCALE)?;
                }
            }
        }
        Some(())
    }

    /// Where the stem of the grace note at `index` starts
    fn grace_stem(
        &self,
        lines: LineGroup,
        grace: &GraceLayout,
        index: usize,
        at: Spot,
    ) -> Option<BeamedNote> {
        let note = &grace.notes[index];
        let head = self.width(smufl::notehead(note.length.duration))?;
        let mut from = note.heads[0].position;
        let mut to = note.heads[note.heads.len() - 1].position;
        let mut from_head = SCALE * STEM_FROM_HEAD * lines.space;
        let mut stem_x = at.x + note.x;
        if grace.stem_up {
            stem_x += SCALE * (head - STEM_THICKNESS * lines.space);
        } else {
            (from, to) = (to, from);
            from_head = -from_head;
        }
        Some(BeamedNote {
            stem_x,
            stem_up: grace.stem_up,
            is_rest: false,
            from_y: lines.y(at.staff, from) + from_head,
            stem_y: lines.y(at.staff, to) + from_head,
            beams: note.length.duration.beams(),
            tremolo_lines: 0,
            points_back: grace.points_back(index),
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
        let end = stem.stem_y + toward * own_stem_length(stem.beams, 0) * small;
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
        Some(end)
    }

    /// The slur under the grace notes to the note they belong to; returns how low it reaches
    fn grace_slur(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        grace: &GraceLayout,
        at: Spot,
    ) -> Option<f32> {
        let space = lines.space;
        let under = |heads: &[Head], scale: f32| {
            lines.y(at.staff, heads[0].position) - (scale * HALF_HEAD + SLUR_CLEARANCE) * space
        };
        let first = &grace.notes[0];
        let half_head = SCALE * self.width(smufl::notehead(first.length.duration))? / 2.0;
        let from_x = at.x + first.x + half_head;
        let from_y = under(&first.heads, SCALE);
        // A stem that goes down starts at the left edge of its head
        let to_x = if layout.stem_up {
            at.x + half_head
        } else {
            at.x - SLUR_CLEARANCE * space
        };
        let to_y = under(&layout.heads, 1.0);
        let run = to_x - from_x;
        let mut height = SLUR_HEIGHT * space + SLUR_HEIGHT_PER_SPACE * run;
        for note in &grace.notes[1..] {
            let t = (at.x + note.x + half_head - from_x) / run;
            let line = from_y + t * (to_y - from_y);
            height = height.max((line - under(&note.heads, SCALE)) / (4.0 * t * (1.0 - t)));
        }
        let curve = Curve {
            from_x,
            from_y,
            to_x,
            to_y,
            height: -height,
        };
        canvas.slur(&curve, space);
        Some(from_y.min(to_y) - height)
    }

    /// The slur of grace notes in one of several voices, on the side of its stems: from the ends of
    /// theirs, which are at the edge of `around`, to the head of the note they belong to, but not
    /// much steeper than others; returns how far it reaches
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
        let head = self.width(smufl::notehead(layout.placed.event.length().duration))?;
        let small_head = SCALE * self.width(smufl::notehead(grace.notes[0].length.duration))?;
        let from_x = at.x + grace.notes[0].x + small_head / 2.0;
        // A stem that goes down starts at the left edge of its head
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
        // Counted away from the heads, so that it is the same above and below
        let mut from_y = toward * stems + SLUR_CLEARANCE * space;
        let mut to_y = toward * lines.y(at.staff, nearest) + (HALF_HEAD + SLUR_CLEARANCE) * space;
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
        canvas.slur(&curve, space);
        Some(toward * (from_y.max(to_y) + height))
    }

    /// How far the heads reach to the right, before they are made smaller
    fn heads_right(&self, note: &GraceNote) -> Option<f32> {
        let head = self.width(smufl::notehead(note.length.duration))?;
        let mut right = 0.0_f32;
        for each in &note.heads {
            right = right.max(each.x + head);
        }
        Some(right)
    }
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

    /// Whether the short beams of a note are before its stem: they point to the neighbor that has
    /// more beams
    fn points_back(&self, index: usize) -> bool {
        for beam in &self.beams {
            if index > beam.start && index < beam.end {
                let before = self.notes[index - 1].length.duration.beams();
                return index + 1 == beam.end
                    || before >= self.notes[index + 1].length.duration.beams();
            }
        }
        false
    }
}

/// Puts the grace notes of all voices in columns: those that are as long before the note they
/// belong to share one, unless their heads would touch
fn grace_columns(voices: &[&[Event]]) -> Vec<GraceColumn> {
    let mut columns: Vec<GraceColumn> = Vec::new();
    // The grace note that is next in each voice
    let mut next = vec![0; voices.len()];
    loop {
        let mut most = 0;
        for (voice, &next) in voices.iter().zip(&next) {
            most = most.max(ticks(&voice[next..]));
        }
        if most == 0 {
            return columns;
        }
        // Those that start here, from left to right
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
        && smufl::notehead(first.length().duration) == smufl::notehead(second.length().duration)
        && first.length().dots == second.length().dots;
    for pitch in first.pitches().iter().chain(second.pitches()) {
        let distance = (pitch.diatonic_index() - shared).abs();
        shares_head &= distance != 1;
    }
    shared <= highest(second) + 1 && !shares_head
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
