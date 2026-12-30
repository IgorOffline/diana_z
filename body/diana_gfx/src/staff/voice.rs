//! Several voices on one staff: how the notes and rests that start together make room for each
//! other

use diana_music::{Event, Pitch, Side};

use super::accidental::AccidentalMemory;
use super::arpeggio::{front_gaps, reach_of};
use super::beam::own_stem_length;
use super::grace::{GraceGroup, GracePlace};
use super::layout::{ACCIDENTAL_HEIGHT, Head, Layout, Sign, has_line_after};
use super::line::LineGroup;
use super::note::rest_glyph;
use super::placed::PlacedEvent;
use super::size::rest_scale;
use super::trill_head::has_same_line;
use super::{Part, System};
use crate::{Engraver, smufl};

/// From the middle of the nearest head of another voice to a rest, at least, in staff positions
const REST_FROM_HEAD: f32 = 2.6;
const REST_FROM_STEM: f32 = 0.5;

/// How far one voice stands aside, in widths of the head it makes room for: when heads are at the
/// same height, or a step apart so that the stems meet between them
const BESIDE: f32 = 1.0;
/// When the head of the first voice is the lower one of the two
const CROSSED_STEP: f32 = 0.8;
/// When it is the higher one, but other heads are in the way of the stems
const STEP_IN_CHORD: f32 = 1.04;
/// When the dots of the second voice must not be behind a head of the first
const BEYOND_DOTS: f32 = 1.3;
/// When the stems would only run through the other heads, without dots and with them
const CROSSED_STEMS: f32 = 0.34;
const CROSSED_STEMS_WITH_DOTS: f32 = 0.2;

impl Engraver {
    /// The grace notes in front of what starts at this tick in the part, for each staff; `written`
    /// has the accidentals of every staff
    pub(super) fn part_graces(
        &self,
        system: &System,
        part: &Part,
        tick: u32,
        written: &mut [AccidentalMemory],
    ) -> Option<Vec<GraceGroup>> {
        let mut graces: Vec<GraceGroup> = Vec::new();
        for (staff, written) in written.iter_mut().enumerate() {
            let placed = events_on(part, tick, staff);
            graces.push(self.graces(
                system.lines_of(staff),
                &placed,
                GracePlace::InFront,
                written,
            )?);
        }
        Some(graces)
    }

    /// What starts at this tick in each voice of the part, with these grace notes
    pub(super) fn part_layouts(
        &self,
        system: &System,
        part: &Part,
        tick: u32,
        graces: Vec<GraceGroup>,
        written: &mut [AccidentalMemory],
    ) -> Option<Vec<Option<Layout>>> {
        let mut layouts: Vec<Option<Layout>> = Vec::new();
        layouts.resize_with(part.voices.len(), || None);
        for ((staff, written), graces) in written.iter_mut().enumerate().zip(graces) {
            let on_staff = events_on(part, tick, staff);
            if on_staff.iter().all(Option::is_none) {
                continue;
            }
            let sounding = sounding_on(part, tick, staff);
            let lines = system.lines_of(staff);
            let on_staff = self.layouts(lines, &on_staff, &sounding, graces, written)?;
            for (layout, on_staff) in layouts.iter_mut().zip(on_staff) {
                if on_staff.is_some() {
                    *layout = on_staff;
                }
            }
        }
        Some(layouts)
    }

    /// The same for those that are on one staff, where the notes of `sounding` go on
    fn layouts(
        &self,
        lines: LineGroup,
        placed: &[Option<&PlacedEvent>],
        sounding: &[&PlacedEvent],
        mut graces: GraceGroup,
        written: &mut AccidentalMemory,
    ) -> Option<Vec<Option<Layout>>> {
        let mut layouts = self.layouts_without_graces(lines, placed, sounding, written)?;
        let mut reach = 0.0_f32;
        let mut places: Vec<f32> = Vec::new();
        for layout in &layouts {
            reach = reach.max(layout.as_ref().map_or(0.0, |layout| layout.front));
            places.push(layout.as_ref().map_or(0.0, |layout| layout.x));
        }
        self.place_graces(lines, &mut graces, reach, &places)?;
        for (layout, grace) in layouts.iter_mut().zip(graces.voices) {
            if let (Some(layout), Some(grace)) = (layout, grace) {
                layout.room = layout.room.max(grace.room - layout.x);
                layout.grace = Some(grace);
            }
        }
        Some(layouts)
    }

    /// The accidentals of the grace notes are in `written` already
    fn layouts_without_graces(
        &self,
        lines: LineGroup,
        placed: &[Option<&PlacedEvent>],
        sounding: &[&PlacedEvent],
        written: &mut AccidentalMemory,
    ) -> Option<Vec<Option<Layout>>> {
        let before = written.clone();
        let mut all: Vec<Pitch> = Vec::new();
        for placed in placed.iter().flatten() {
            all.extend(placed.event.pitches());
        }
        let mut pitches: Vec<Pitch> = Vec::new();
        let mut layouts: Vec<Option<Layout>> = Vec::new();
        for placed in placed {
            let Some(placed) = placed else {
                layouts.push(None);
                continue;
            };
            let mut own = before.clone();
            layouts.push(Some(self.layout(lines, (*placed).clone(), &mut own)?));
            let mut notes: Vec<Pitch> = placed.event.pitches().to_vec();
            if let Some(trill) = placed.event.trill_note()
                && !has_same_line(&all, trill.pitch)
            {
                notes.push(trill.pitch);
            }
            written.add_voice(&own, &notes, &pitches);
            pitches.extend(notes);
        }
        // Their accidentals are written already, so what these add to the memory does not count
        let mut going_on: Vec<Layout> = Vec::new();
        for &placed in sounding {
            going_on.push(self.layout(lines, placed.clone(), &mut before.clone())?);
        }
        self.make_room(lines, &mut layouts, &going_on)?;
        Some(layouts)
    }

    /// `going_on` are the notes that started before and still sound: only rests make room for them
    fn make_room(
        &self,
        lines: LineGroup,
        layouts: &mut [Option<Layout>],
        going_on: &[Layout],
    ) -> Option<()> {
        let mut notes: Vec<&mut Layout> = Vec::new();
        let mut rests: Vec<&mut Layout> = Vec::new();
        for layout in layouts.iter_mut().flatten() {
            if !layout.heads.is_empty() {
                notes.push(layout);
            } else if !layout.placed.event.is_skip()
                && !layout.placed.event.fills_bar()
                && layout.placed.event.again_sign().is_none()
                && layout.placed.event.rest_pitch().is_none()
            {
                rests.push(layout);
            }
        }
        if notes.is_empty() {
            self.stack_rests(lines, &mut rests)?;
        }
        let mut in_the_way: Vec<&Layout> = Vec::new();
        for note in &notes {
            in_the_way.push(note);
        }
        in_the_way.extend(going_on);
        if !in_the_way.is_empty() {
            for rest in rests {
                self.move_rest(lines, rest, &in_the_way)?;
            }
        }
        if notes.len() < 2 {
            return Some(());
        }
        self.stand_aside(&mut notes)?;
        place_dots(&mut notes);
        self.place_shared_plucks(lines, &mut notes)?;
        self.place_shared_trill_heads(lines, &mut notes)?;
        self.place_shared_signs(lines, &mut notes)?;
        let mut fronts: Vec<(&[Head], &Event)> = Vec::new();
        for note in &notes {
            fronts.push((&note.heads, &note.placed.event));
        }
        let gaps = front_gaps(&fronts);
        for (note, gap) in notes.iter_mut().zip(gaps) {
            note.front_gap = gap * lines.space;
            note.front += note.front_gap;
            note.room += note.front_gap;
        }
        Some(())
    }

    /// Moves notes to the right, so that no heads or stems touch: the first and the second voice
    /// make room for each other, and then the third one stands to the right of these two, and the
    /// fourth one to the left; a \\shiftOn or the like changes who is next to whom
    fn stand_aside(&self, notes: &mut [&mut Layout]) -> Option<()> {
        let mut up: Vec<usize> = Vec::new();
        let mut down: Vec<usize> = Vec::new();
        for (index, note) in notes.iter().enumerate() {
            if note.stem_up {
                up.push(index);
            } else {
                down.push(index);
            }
        }
        // Those that are equally far aside keep the order of their voices
        up.sort_by_key(|&index| place_aside(notes[index]));
        down.sort_by_key(|&index| place_aside(notes[index]));
        if let (Some(&up), Some(&down)) = (up.first(), down.first()) {
            let shift = shift(notes[up], notes[down]);
            if shift > 0.0 {
                notes[up].x = shift * self.head_width(&notes[down].placed.event)?;
            } else {
                notes[down].x = -shift * self.head_width(&notes[up].placed.event)?;
            }
        }
        for (own, others, toward) in [(&up, &down, 1.0), (&down, &up, -1.0)] {
            let Some((&first, rest)) = own.split_first() else {
                continue;
            };
            let other = others.first().copied();
            let head = self.head_width(&notes[other.unwrap_or(first)].placed.event)?;
            let mut before = first;
            for &index in rest {
                notes[index].x = if place_aside(notes[index]) > place_aside(notes[before]) {
                    beyond(notes, before, other, index, toward, head)
                } else {
                    notes[before].x
                };
                before = index;
            }
        }
        let mut left = f32::INFINITY;
        for note in notes.iter() {
            left = left.min(note.x);
        }
        for note in notes {
            note.x -= left;
        }
        Some(())
    }

    /// Moves a rest away from these notes of the other voices, by whole spaces while it is on the
    /// staff
    fn move_rest(&self, lines: LineGroup, rest: &mut Layout, notes: &[&Layout]) -> Option<()> {
        let bounds = self.outline(rest_glyph(&rest.placed.event))?.bounds;
        let middle = lines.middle_position();
        let is_above = rest.placed.side == Some(Side::Above);
        let toward = if is_above { 1.0 } else { -1.0 };
        let toward_notes = if is_above {
            -bounds.y_min
        } else {
            bounds.y_max
        } * rest_scale(&rest.placed.event);
        let mut least = f32::NEG_INFINITY;
        for note in notes {
            let event = &note.placed.event;
            let last = note.heads.len() - 1;
            let nearest = note.heads[if is_above { last } else { 0 }].position - middle;
            let mut end = toward * nearest as f32 + REST_FROM_HEAD;
            if note.stem_up == is_above && event.length().duration.has_stem() {
                let flags = event.length().duration.beams();
                let stem = 2.0 * own_stem_length(flags, event.tremolo_lines());
                end = toward * nearest as f32 + stem + REST_FROM_STEM;
            }
            least = least.max(end);
        }
        least += 2.0 * toward_notes / lines.space;
        let mut position = rest.rest_position.abs().max(least.ceil() as i32);
        // On the staff it stays between the same lines
        if position <= middle + 1 && (position - rest.rest_position.abs()) % 2 != 0 {
            position += 1;
        }
        rest.rest_position = position * rest.rest_position.signum();
        Some(())
    }

    /// Where all voices rest, puts the first one over the third, and the second under the fourth
    fn stack_rests(&self, lines: LineGroup, rests: &mut [&mut Layout]) -> Option<()> {
        for index in 0..rests.len() {
            for inner in index + 1..rests.len() {
                if rests[index].placed.side != rests[inner].placed.side {
                    continue;
                }
                let own = self.outline(rest_glyph(&rests[index].placed.event))?.bounds;
                let other = self.outline(rest_glyph(&rests[inner].placed.event))?.bounds;
                let own_scale = rest_scale(&rests[index].placed.event);
                let other_scale = rest_scale(&rests[inner].placed.event);
                let height = if rests[index].placed.side == Some(Side::Above) {
                    other_scale * other.y_max - own_scale * own.y_min
                } else {
                    own_scale * own.y_max - other_scale * other.y_min
                };
                let away = 2 * (height / lines.space).ceil() as i32;
                let toward = rests[index].rest_position.signum();
                rests[index].rest_position = rests[inner].rest_position + toward * away;
            }
        }
        Some(())
    }

    /// Puts the accidentals of all voices in front of the heads of all of them
    fn place_shared_signs(&self, lines: LineGroup, notes: &mut [&mut Layout]) -> Option<()> {
        let mut left = 0.0_f32;
        let mut signs: Vec<Vec<Sign>> = Vec::new();
        for note in notes.iter_mut() {
            for head in &note.heads {
                left = left.max(-(note.x + head.x));
            }
            signs.push(std::mem::take(&mut note.signs));
        }
        let reach = self.share_signs(lines, &mut signs, left)?;
        for (note, signs) in notes.iter_mut().zip(signs) {
            note.signs = signs;
            for sign in &mut note.signs {
                sign.x -= note.x;
            }
            let own = &note.placed.event;
            let around = self.parentheses_reach(lines, own, &note.heads, &note.signs)?;
            let reach = reach.max(around - note.x);
            note.room += reach - note.reach;
            note.front += reach - note.reach;
            note.reach = reach;
        }
        Some(())
    }

    /// Places the accidentals of the notes or chords in one column, whose heads reach `left` to the
    /// left; one that several have at the same height is written once; returns how far they reach
    pub(super) fn share_signs(
        &self,
        lines: LineGroup,
        voices: &mut [Vec<Sign>],
        left: f32,
    ) -> Option<f32> {
        let mut signs: Vec<(usize, Sign)> = Vec::new();
        for (voice, own) in voices.iter_mut().enumerate() {
            for sign in own.drain(..) {
                if !has_same(&signs, voice, &sign) {
                    signs.push((voice, sign));
                }
            }
        }
        signs.sort_by_key(|(_, sign)| sign.position);
        let (owners, mut signs): (Vec<usize>, Vec<Sign>) = signs.into_iter().unzip();
        let reach = self.place_signs(lines, &mut signs, left)?;
        for (owner, sign) in owners.into_iter().zip(signs) {
            voices[owner].push(sign);
        }
        Some(reach)
    }
}

/// What starts at this tick on this staff in each voice of the part
fn events_on(part: &Part, tick: u32, staff: usize) -> Vec<Option<&PlacedEvent>> {
    let mut placed: Vec<Option<&PlacedEvent>> = Vec::new();
    for voice in &part.voices {
        let event = voice.placed.events.get(&tick);
        placed.push(event.filter(|placed| placed.staff == staff));
    }
    placed
}

/// The notes and chords on this staff that started before this tick and go on after it
fn sounding_on(part: &Part, tick: u32, staff: usize) -> Vec<&PlacedEvent> {
    let mut sounding: Vec<&PlacedEvent> = Vec::new();
    for voice in &part.voices {
        if let Some((&start, placed)) = voice.placed.events.range(..tick).next_back()
            && start + placed.event.ticks() > tick
            && placed.staff == staff
            && !placed.event.pitches().is_empty()
        {
            sounding.push(placed);
        }
    }
    sounding
}

/// How far aside it stands among those with their stems on the same side: 1 for the third and the
/// fourth voice, which stand beside the first two, unless the music says otherwise
fn place_aside(layout: &Layout) -> u8 {
    match layout.placed.event.shift() {
        Some(shift) => shift,
        None if layout.placed.voice >= 2 => 1,
        None => 0,
    }
}

/// Where the note at `index` goes: to the right when `toward` is above 0, as in the third voice,
/// and to the left when it is below 0, as in the fourth; half a head from the `first` one on its
/// side, which is the one before it, or a whole one when they would touch, and no nearer than the
/// first `other` one with its stem on the other side
fn beyond(
    notes: &[&mut Layout],
    first: usize,
    other: Option<usize>,
    index: usize,
    toward: f32,
    head: f32,
) -> f32 {
    let (low, high) = reach_of(&notes[index].heads);
    let (first_low, first_high) = reach_of(&notes[first].heads);
    let is_near = if toward > 0.0 {
        high >= first_low - 1
    } else {
        low <= first_high + 1
    };
    let first_x = toward * notes[first].x;
    let mut x = first_x + if is_near { head } else { head / 2.0 };
    if let Some(other) = other {
        let other_x = toward * notes[other].x;
        x = x.max(other_x);
        let (other_low, other_high) = reach_of(&notes[other].heads);
        if low <= other_high + 1 && other_low <= high + 1 {
            x = x.max(first_x + head).max(other_x + head / 2.0);
        }
    }
    toward * x
}

/// Puts the accidentals of what comes from another staff in front of those of the staff's own
/// notes, when they would touch
pub(super) fn make_room_for_visitors(layouts: &mut [Vec<Option<Layout>>]) {
    for staff in 0..layouts.len() {
        for index in 0..layouts[staff].len() {
            let Some(mut visitor) = layouts[staff][index].take() else {
                continue;
            };
            if visitor.placed.staff != staff {
                for own in layouts[visitor.placed.staff].iter().flatten() {
                    if own.placed.staff == visitor.placed.staff {
                        stand_in_front(&mut visitor, own);
                    }
                }
            }
            layouts[staff][index] = Some(visitor);
        }
    }
}

/// Moves the accidentals of the visitor to the left of those of the staff's own note or chord,
/// unless none of them are near each other
fn stand_in_front(visitor: &mut Layout, own: &Layout) {
    let mut touch = false;
    for sign in &visitor.signs {
        for other in &own.signs {
            touch |= (sign.position - other.position).abs() < ACCIDENTAL_HEIGHT;
        }
    }
    if !touch || visitor.grace.is_some() {
        return;
    }
    let away = own.reach;
    for sign in &mut visitor.signs {
        sign.x -= away;
    }
    visitor.reach += away;
    visitor.front += away;
    visitor.room += away;
}

fn has_same(signs: &[(usize, Sign)], voice: usize, wanted: &Sign) -> bool {
    for (owner, sign) in signs {
        let is_same = sign.glyph == wanted.glyph && sign.has_natural == wanted.has_natural;
        if *owner != voice && sign.position == wanted.position && is_same {
            return true;
        }
    }
    false
}

/// How far the first voice, whose stem goes up while that of the second one goes down, moves to
/// the right, in widths of the second one's heads, or below 0 how far the second one does, in
/// widths of the first one's; 0 when they do not touch, or when both have the same head at the
/// same height, which they share
fn shift(first: &Layout, second: &Layout) -> f32 {
    let up = positions_at_stem(first);
    let down = positions_at_stem(second);
    let (up_low, up_high) = (up[0], up[up.len() - 1]);
    let (down_low, down_high) = (down[0], down[down.len() - 1]);
    if up_low > down_high + 1 {
        return 0.0;
    }
    let first_length = first.placed.event.length();
    let second_length = second.placed.event.length();
    let hides_dot =
        up_low == down_high + 1 && !is_on_line(up_low) && first_length.dots > second_length.dots;
    let touch = up_low >= down_high
        && !hides_dot
        && (second.heads.len() < 2 || up_low >= second.heads[second.heads.len() - 2].position + 2)
        && (first.heads.len() < 2 || first.heads[1].position >= down_high + 2);

    let has_whole = !first_length.duration.has_stem() || !second_length.duration.has_stem();
    let mut can_share = up_low >= down_low
        && up_high >= down_high
        && !has_whole
        && smufl::notehead(first_length.duration) == smufl::notehead(second_length.duration)
        && first_length.dots == second_length.dots;
    let mut has_same = false;
    let mut has_step_over = false;
    let mut has_step_under = false;
    for &above in &up {
        for &below in &down {
            has_same |= above == below;
            has_step_over |= above == below + 1;
            has_step_under |= above == below - 1;
        }
        let is_shared = down.contains(&above);
        can_share &= is_shared || above < down_low || above > down_high;
    }
    for above in &first.heads {
        for below in &second.heads {
            can_share &= above.position != below.position || above.shape == below.shape;
        }
    }
    for &below in &down {
        can_share &= up.contains(&below) || below < up_low || below > up_high;
    }
    can_share &= !has_step_over && !has_step_under;
    let is_full = has_same || has_step_over && has_step_under || has_step_under && has_whole;

    if can_share {
        return 0.0;
    }
    let is_near = is_full || has_step_over || has_step_under;
    if is_near && !touch && first_length.dots < second_length.dots {
        return -BEYOND_DOTS;
    }
    let mut toward = if touch { -1.0 } else { 1.0 };
    if is_full && first_length.dots > second_length.dots {
        toward = 1.0;
    }
    if has_step_over && !touch {
        toward * STEP_IN_CHORD
    } else if has_step_under && !touch && !is_full {
        toward * CROSSED_STEP
    } else if is_near {
        toward * BESIDE
    } else if first_length.dots > 0 || second_length.dots > 0 {
        toward * CROSSED_STEMS_WITH_DOTS
    } else {
        toward * CROSSED_STEMS
    }
}

/// Those of the heads that are on the usual side of their stem, from the lowest to the highest
fn positions_at_stem(layout: &Layout) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    for head in &layout.heads {
        if head.x == 0.0 {
            positions.push(head.position);
        }
    }
    positions
}

/// The dots of all are to the right of all heads, and no two of them are at the same height, but
/// heads that several voices share also share their dots
fn place_dots(notes: &mut [&mut Layout]) {
    let mut right = 0.0_f32;
    for note in notes.iter() {
        right = right.max(note.x + note.dots_left);
    }
    let mut heads: Vec<Vec<i32>> = Vec::new();
    // Next to only one other voice, the lower one may have its dots as if it were alone
    let mut is_over = notes.len() == 2;
    for (index, note) in notes.iter_mut().enumerate() {
        let moved = right - note.x - note.dots_left;
        note.dots_left += moved;
        // What starts after a note starts after the heads of all
        if has_line_after(&note.placed.event) {
            note.marks_end += moved;
        }
        heads.push(dotted_heads(note));
        if is_upper(note) {
            is_over &= heads[index].is_empty() && note.x > 0.0;
        }
    }
    for index in 1..notes.len() {
        for before in 0..index {
            if notes[before].x == notes[index].x {
                let shared = heads[before].clone();
                heads[index].retain(|position| !shared.contains(position));
            }
        }
    }
    let mut taken: Vec<i32> = Vec::new();
    for (note, heads) in notes.iter_mut().zip(&heads) {
        note.dots = dots_in_spaces(heads, &mut taken);
    }
    for (note, heads) in notes.iter_mut().zip(&heads) {
        let is_over = match note.placed.event.side(diana_music::Sign::Dots) {
            Some(side) => side == Side::Above,
            None => is_over || is_upper(note),
        };
        let mut dots = dots_at_lines(heads, is_over, &mut taken);
        note.dots.append(&mut dots);
    }
}

fn is_upper(layout: &Layout) -> bool {
    layout.placed.voice % 2 == 0
}

/// The dots of a note or chord of a lower voice that has no other heads around it
pub(super) fn lower_voice_dots(heads: &[Head]) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    for head in heads {
        positions.push(head.position);
    }
    let mut taken: Vec<i32> = Vec::new();
    let mut dots = dots_in_spaces(&positions, &mut taken);
    dots.append(&mut dots_at_lines(&positions, false, &mut taken));
    dots
}

/// The staff positions of its heads, from the lowest to the highest; none without dots
fn dotted_heads(layout: &Layout) -> Vec<i32> {
    let mut positions: Vec<i32> = Vec::new();
    if layout.placed.event.shown_dots() > 0 {
        for head in &layout.heads {
            positions.push(head.position);
        }
    }
    positions
}

/// Lines are at the even positions, and spaces at the odd ones
fn is_on_line(position: i32) -> bool {
    position % 2 == 0
}

fn dots_in_spaces(heads: &[i32], taken: &mut Vec<i32>) -> Vec<i32> {
    let mut dots: Vec<i32> = Vec::new();
    for &position in heads {
        if !is_on_line(position) {
            dots.push(free_space(position, position + 2, taken));
        }
    }
    dots
}

/// Those of the heads on lines, in the spaces over these when `is_over`, or else under them
fn dots_at_lines(heads: &[i32], is_over: bool, taken: &mut Vec<i32>) -> Vec<i32> {
    let mut dots: Vec<i32> = Vec::new();
    for &position in heads.iter().rev() {
        if !is_on_line(position) {
            continue;
        }
        if is_over {
            dots.push(free_space(position + 1, position - 1, taken));
        } else {
            dots.push(free_space(position - 1, position + 1, taken));
        }
    }
    dots
}

/// The first of these two spaces that has no dot yet, or else the next one under both, which it
/// takes
fn free_space(wanted: i32, other: i32, taken: &mut Vec<i32>) -> i32 {
    let mut position = wanted;
    if taken.contains(&wanted) {
        position = other;
    }
    while taken.contains(&position) {
        position -= 2;
    }
    taken.push(position);
    position
}
