//! Several voices on one staff: how the notes and rests that start together make room for each
//! other

mod shift;

use diana_music::{Pitch, Side};

use super::accidental::AccidentalMemory;
use super::arpeggio::{ArpeggioPlace, Front, front_gaps, join_arpeggios, reach_of};
use super::beam::{own_stem_length, stem_scale};
use super::beside::{BesideGroup, place_shared_before};
use super::grace::{GraceGroup, GracePlace};
use super::layout::{ACCIDENTAL_HEIGHT, Layout, Sign};
use super::line::LineGroup;
use super::merge::Merging;
use super::placed::PlacedEvent;
use super::rest::rest_glyph;
use super::size::rest_scale;
use super::trill_head::has_same_line;
use super::{Part, System};
use crate::Engraver;
use crate::smufl;
pub(super) use shift::lower_voice_dots;
use shift::{place_dots, shift};

/// From the middle of the nearest head of another voice to a rest, at least, in staff positions
const REST_FROM_HEAD: f32 = 2.6;
const REST_FROM_STEM: f32 = 1.5;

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
            let merging = system.merges.at(staff, tick);
            let on_staff = self.layouts(lines, &on_staff, &sounding, merging, graces, written)?;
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
        merging: Merging,
        mut graces: GraceGroup,
        written: &mut AccidentalMemory,
    ) -> Option<Vec<Option<Layout>>> {
        let mut layouts = self.layouts_without_graces(lines, placed, sounding, merging, written)?;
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
        merging: Merging,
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
        self.make_room(lines, &mut layouts, &going_on, merging)?;
        Some(layouts)
    }

    /// `going_on` are the notes that started before and still sound: only rests make room for them
    fn make_room(
        &self,
        lines: LineGroup,
        layouts: &mut [Option<Layout>],
        going_on: &[Layout],
        merging: Merging,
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
                && layout.placed.event.rest_place().is_none()
            {
                rests.push(layout);
            }
        }
        if notes.is_empty() {
            self.stack_rests(lines, &mut rests)?;
        }
        if !notes.is_empty() || !going_on.is_empty() {
            for rest in rests {
                self.move_rest(lines, rest, &notes, going_on)?;
            }
        }
        if notes.len() < 2 {
            return Some(());
        }
        self.stand_aside(&mut notes, merging)?;
        place_dots(&mut notes);
        self.place_shared_after(lines, &mut notes)?;
        self.place_shared_trill_heads(lines, &mut notes)?;
        self.place_shared_signs(lines, &mut notes)?;
        let mut fronts: Vec<Front> = Vec::new();
        for note in &notes {
            fronts.push(Front {
                heads: &note.heads,
                event: &note.placed.event,
                arpeggio: note.arpeggio,
            });
        }
        join_arpeggios(&mut fronts);
        let gaps = front_gaps(&fronts);
        let mut arpeggios: Vec<Option<ArpeggioPlace>> = Vec::new();
        for front in fronts {
            arpeggios.push(front.arpeggio);
        }
        // One line for several voices is in front of what all of them have
        let mut reach = 0.0_f32;
        for (note, arpeggio) in notes.iter().zip(&arpeggios) {
            if arpeggio.is_some_and(|place| place.is_joined) {
                reach = reach.max(note.reach);
            }
        }
        for ((note, gap), arpeggio) in notes.iter_mut().zip(gaps).zip(arpeggios) {
            let room = arpeggio.map_or(0.0, |place| place.room());
            let mut more = (room - note.arpeggio.map_or(0.0, |place| place.room())) * lines.space;
            if arpeggio.is_some_and(|place| place.is_joined) {
                more += reach - note.reach;
                note.reach = reach;
            }
            note.arpeggio = arpeggio;
            note.front += more;
            note.room += more;
            note.front_gap = gap * lines.space;
            note.front += note.front_gap;
            note.room += note.front_gap;
        }
        Some(())
    }

    /// Moves notes to the right, so that no heads or stems touch: the first and the second voice
    /// make room for each other, and then the third one stands to the right of these two, and the
    /// fourth one to the left; a \\shiftOn or the like changes who is next to whom
    fn stand_aside(&self, notes: &mut [&mut Layout], merging: Merging) -> Option<()> {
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
            let shift = shift(notes[up], notes[down], merging);
            if shift == 0.0 {
                notes[up].x = self.merge(notes, up, down)?;
            } else if shift > 0.0 {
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
                let is_farther = place_aside(notes[index]) > place_aside(notes[before]);
                notes[index].x = if is_farther || has_no_place(notes[index]) {
                    beyond(notes, before, other, index, toward, head)
                } else {
                    notes[before].x
                };
                before = index;
            }
        }
        self.force_aside(notes, up.first().copied(), down.first().copied())?;
        let mut left = f32::INFINITY;
        for note in notes.iter() {
            left = left.min(note.x);
        }
        for note in notes {
            note.x -= left;
        }
        Some(())
    }

    /// Moves the notes that the music places by hand: the place counts from the middle between
    /// the first note with its stem up and the first one with its stem down, in widths of a head of
    /// the lower one
    fn force_aside(
        &self,
        notes: &mut [&mut Layout],
        up: Option<usize>,
        down: Option<usize>,
    ) -> Option<()> {
        let (Some(first), Some(second)) = (up.or(down), down.or(up)) else {
            return Some(());
        };
        let middle = (notes[first].x + notes[second].x) / 2.0;
        let head = self.head_width(&notes[second].placed.event)?;
        for note in notes {
            if let Some(shift) = note.placed.event.forced_shift() {
                note.x = middle + shift as f32 / 100.0 * head;
            }
        }
        Some(())
    }

    /// Leaves the heads out that both of these notes have, for one of the two, and all its dots at
    /// them: those of the shorter one, or else of the one with fewer dots, when they differ.
    /// Returns how far the one with its stem up moves to the right, so that this stem touches a
    /// wider head
    fn merge(&self, notes: &mut [&mut Layout], up: usize, down: usize) -> Option<f32> {
        let up_length = notes[up].placed.event.length();
        let down_length = notes[down].placed.event.length();
        let up_glyph = smufl::notehead(up_length.duration);
        let down_glyph = smufl::notehead(down_length.duration);
        if up_glyph == down_glyph && up_length.dots == down_length.dots {
            return Some(0.0);
        }
        let is_up_left_out = if up_glyph == down_glyph {
            up_length.dots < down_length.dots
        } else {
            up_length.duration.beams() > down_length.duration.beams()
        };
        let (left_out, kept) = if is_up_left_out {
            (up, down)
        } else {
            (down, up)
        };
        let mut shared: Vec<i32> = Vec::new();
        for head in &notes[kept].heads {
            shared.push(head.position);
        }
        let mut has_shared = false;
        for head in &mut notes[left_out].heads {
            if shared.contains(&head.position) {
                head.is_merged = true;
                has_shared = true;
            }
        }
        if !has_shared || !is_up_left_out || up_glyph == down_glyph {
            return Some(0.0);
        }
        let wider = self.head_width(&notes[down].placed.event)?;
        Some((wider - self.head_width(&notes[up].placed.event)?).max(0.0))
    }

    /// Moves a rest away from the notes of the other voices, by whole spaces while it is on the
    /// staff; one without a side of its own goes down
    ///
    /// `going_on` are those that started before it
    fn move_rest(
        &self,
        lines: LineGroup,
        rest: &mut Layout,
        notes: &[&mut Layout],
        going_on: &[Layout],
    ) -> Option<()> {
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
        let mut all: Vec<(&Layout, bool)> = Vec::new();
        for note in notes {
            all.push((note, true));
        }
        for note in going_on {
            // One that looks like the only voice may have its stem on this side, but well before
            // the rest
            all.push((note, !note.placed.event.is_alone()));
        }
        for (note, is_stem_near) in all {
            let event = &note.placed.event;
            let last = note.heads.len() - 1;
            let nearest = note.heads[if is_above { last } else { 0 }].position - middle;
            let mut end = toward * nearest as f32 + REST_FROM_HEAD;
            let has_stem_here = note.stem_up == is_above && is_stem_near;
            if has_stem_here && event.length().duration.has_stem() {
                let flags = event.length().duration.beams();
                let usual = own_stem_length(flags, event.tremolo_lines());
                let stem = 2.0 * stem_scale(event) * usual * lines.scale / lines.spread;
                // That of a note far from the staff goes on to the middle line
                end = (toward * nearest as f32 + stem).max(0.0) + REST_FROM_STEM;
            }
            least = least.max(end);
        }
        least += 2.0 * toward_notes / (lines.spread * lines.space);
        let sign = if is_above { 1 } else { -1 };
        let own = sign * rest.rest_position;
        let mut position = own.max(least.ceil() as i32);
        // On the staff it stays between the same lines
        if position <= middle + 1 && (position - own) % 2 != 0 {
            position += 1;
        }
        rest.rest_position = sign * position;
        Some(())
    }

    /// Where all voices rest, puts the first one over the third, and the second under the fourth
    fn stack_rests(&self, lines: LineGroup, rests: &mut [&mut Layout]) -> Option<()> {
        for index in 0..rests.len() {
            for inner in index + 1..rests.len() {
                let side = rests[index].placed.side;
                if side.is_none() || side != rests[inner].placed.side {
                    continue;
                }
                let own = self.outline(rest_glyph(&rests[index].placed.event))?.bounds;
                let other = self.outline(rest_glyph(&rests[inner].placed.event))?.bounds;
                let own_scale = rest_scale(&rests[index].placed.event);
                let other_scale = rest_scale(&rests[inner].placed.event);
                let height = if side == Some(Side::Above) {
                    other_scale * other.y_max - own_scale * own.y_min
                } else {
                    own_scale * own.y_max - other_scale * other.y_min
                };
                let away = 2 * (height / (lines.spread * lines.space)).ceil() as i32;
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
        let mut groups: Vec<(&mut BesideGroup, &mut f32)> = Vec::new();
        let mut reaches: Vec<f32> = Vec::new();
        for note in notes.iter() {
            reaches.push(note.reach);
        }
        for (note, reach) in notes.iter_mut().zip(&mut reaches) {
            groups.push((&mut note.before, reach));
        }
        place_shared_before(lines, groups);
        for (note, reach) in notes.iter_mut().zip(reaches) {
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
    let event = &layout.placed.event;
    match event.shift() {
        Some(shift) => shift,
        None if layout.placed.voice >= 2 && !event.is_alone() => 1,
        None => 0,
    }
}

/// Whether neither its voice nor the music says how far aside it stands: then it makes room for
/// those before it
fn has_no_place(layout: &Layout) -> bool {
    layout.placed.event.is_alone() && layout.placed.event.shift().is_none()
}

/// Where the note at `index` goes: to the right when `toward` is above 0, as in the third voice,
/// and to the left when it is below 0, as in the fourth; half a head from the `first` one on its
/// side, which is the one before it, or a whole one when they would touch, and no nearer than the
/// first `other` one with its stem on the other side. Without a stem between them, as at whole
/// notes, half a head less is enough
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
    let is_beyond_first = if toward > 0.0 {
        high >= first_low - 1
    } else {
        low <= first_high + 1
    };
    let between = if is_beyond_first { first } else { index };
    let has_stem = notes[between].placed.event.length().duration.has_stem();
    let is_touching = low <= first_high + 1 && first_low <= high + 1;
    let mut aside = if is_beyond_first { head } else { head / 2.0 };
    if !has_stem && !is_touching {
        aside -= head / 2.0;
    }
    let first_x = toward * notes[first].x;
    let mut x = first_x + aside;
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
    visitor.before.move_away(away);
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
