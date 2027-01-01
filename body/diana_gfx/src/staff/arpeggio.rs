//! What is in front of chords: wavy lines when their notes are played one after another, and
//! brackets or parentheses when they are not

use diana_music::{Arpeggio, Event, Technique};

use super::canvas::Canvas;
use super::layout::Head;
use super::line::LineGroup;
use super::note::Spot;
use super::tie::OPEN_TIE_ROOM;
use crate::{Engraver, smufl};

/// All in staff spaces: from the line to what is to the right of it
const GAP: f32 = 0.4;
const WIDTH: f32 = 0.55;
const THICKNESS: f32 = 0.25;
/// How far it goes on past the middle of the highest and the lowest head
const PAST_HEAD: f32 = 0.5;
/// It is at least this long, also in front of a single note
const LEAST_HEIGHT: f32 = 2.0;

const ARROW_WIDTH: f32 = 1.2;
/// From its tip to the ends of its two sides, and to where the wavy line comes into it
const ARROW_HEIGHT: f32 = 1.0;
const ARROW_NOTCH: f32 = 0.75;

/// The edge of an arrow, a bracket or a parenthesis
const EDGE: f32 = 0.1;
const BRACKET_WIDTH: f32 = 0.45;
const BRACKET_PAST_HEAD: f32 = 0.7;
const PARENTHESIS_WIDTH: f32 = 0.67;
/// A short one is narrower than that: this much of its height
const PARENTHESIS_SLOPE: f32 = 0.3;
const LEAST_PARENTHESIS: f32 = 1.2;
/// How much thicker a parenthesis is in its middle
const PARENTHESIS_THICKNESS: f32 = 0.1;

/// How wide the glyph of a slide is
const SCHLEIFER_WIDTH: f32 = 3.0;
const SCHLEIFER_GAP: f32 = 0.0;
/// How far its end is over the middle of the head that it leads to
const SCHLEIFER_TOP: f32 = 0.25;

/// The arpeggio of a chord: how it looks, and from which staff position up to which one it goes
#[derive(Clone, Copy)]
pub(super) struct ArpeggioPlace {
    shape: Arpeggio,
    pub(super) low: i32,
    pub(super) high: i32,
    scale: f32,
    /// Whether it is one line with those of other voices, and whether this voice draws it
    pub(super) is_joined: bool,
    pub(super) is_drawn: bool,
}

impl ArpeggioPlace {
    pub(super) fn of(event: &Event, heads: &[Head], scale: f32) -> Option<ArpeggioPlace> {
        let shape = event.arpeggio()?;
        let (low, high) = reach_of(heads);
        Some(ArpeggioPlace {
            shape,
            low,
            high,
            scale,
            is_joined: false,
            is_drawn: true,
        })
    }

    /// How much room it needs in front of the heads and accidentals, in staff spaces
    pub(super) fn room(&self) -> f32 {
        self.scale * arpeggio_room(self.shape)
    }
}

/// What is in front of a note or chord of one voice
pub(super) struct Front<'a> {
    pub(super) heads: &'a [Head],
    pub(super) event: &'a Event,
    pub(super) arpeggio: Option<ArpeggioPlace>,
}

impl Front<'_> {
    /// The staff positions of the lowest and the highest note that it is in front of
    fn reach(&self) -> (i32, i32) {
        match self.arpeggio {
            Some(place) if place.is_joined => (place.low, place.high),
            _ => reach_of(self.heads),
        }
    }

    fn is_joined(&self) -> bool {
        self.arpeggio.is_some_and(|place| place.is_joined)
    }
}

/// Makes one plain wavy line of the arpeggios of these notes that say so, which start at the same
/// time; it is as large for small notes as for others. One alone stays as it is
pub(super) fn join_arpeggios(notes: &mut [Front]) {
    let mut joined: Vec<usize> = Vec::new();
    let mut low = i32::MAX;
    let mut high = i32::MIN;
    let mut highest = 0;
    for (index, note) in notes.iter().enumerate() {
        if let Some(place) = note.arpeggio
            && note.event.joins_arpeggio()
        {
            joined.push(index);
            low = low.min(place.low);
            if place.high > high {
                high = place.high;
                highest = index;
            }
        }
    }
    if joined.len() < 2 {
        return;
    }
    for index in joined {
        notes[index].arpeggio = Some(ArpeggioPlace {
            shape: Arpeggio::Wave,
            low,
            high,
            scale: 1.0,
            is_joined: true,
            is_drawn: index == highest,
        });
    }
}

fn arpeggio_room(shape: Arpeggio) -> f32 {
    GAP + match shape {
        Arpeggio::Wave => WIDTH,
        Arpeggio::ArrowUp | Arpeggio::ArrowDown => (WIDTH + ARROW_WIDTH) / 2.0,
        Arpeggio::Bracket => BRACKET_WIDTH,
        Arpeggio::Parenthesis => PARENTHESIS_WIDTH,
    }
}

/// Draws the arpeggio of a chord to the left of `right`, where the heads and accidentals start;
/// returns its left end and its top, which is as low as can be where another voice draws it
pub(super) fn arpeggio(
    canvas: &mut Canvas,
    lines: LineGroup,
    place: ArpeggioPlace,
    Spot { x: right, staff }: Spot,
) -> (f32, f32) {
    let shape = place.shape;
    let space = place.scale * lines.space;
    let lowest = lines.y(staff, place.low);
    let highest = lines.y(staff, place.high);
    let left = right - arpeggio_room(shape) * space;
    if !place.is_drawn {
        return (left, f32::NEG_INFINITY);
    }
    let (past_head, least) = match shape {
        Arpeggio::Bracket => (BRACKET_PAST_HEAD, 0.0),
        Arpeggio::Parenthesis => (0.0, LEAST_PARENTHESIS),
        _ => (PAST_HEAD, LEAST_HEIGHT),
    };
    let height = (highest - lowest + 2.0 * past_head * space).max(least * space);
    let bottom = (lowest + highest - height) / 2.0;
    let top = bottom + height;
    let end = right - GAP * space;
    match shape {
        Arpeggio::Bracket => canvas.bracket((left, end), (bottom, top), EDGE * space),
        Arpeggio::Parenthesis => parenthesis(canvas, (left, end), (bottom, top), space),
        _ => wavy_line(
            canvas,
            end - WIDTH * space / 2.0,
            (bottom, top),
            shape,
            space,
        ),
    }
    (left, top)
}

/// How much room a slide needs there
pub(super) fn schleifer_room(event: &Event) -> f32 {
    if event.techniques().contains(&Technique::Schleifer) {
        SCHLEIFER_WIDTH + SCHLEIFER_GAP
    } else {
        0.0
    }
}

/// The heads from the one that a slide goes up to: that of its own note, or the lowest one
pub(super) fn schleifer_heads<'a>(event: &Event, heads: &'a [Head]) -> &'a [Head] {
    if let Some(pitch) = event.technique_pitch(Technique::Schleifer) {
        for (index, head) in heads.iter().enumerate() {
            if head.pitch == pitch {
                return &heads[index..];
            }
        }
    }
    heads
}

/// How much farther to the left the arpeggio or the open ties in front of each of these notes and
/// chords are, which stand together, so that they do not touch those of the ones before it; in
/// staff spaces
pub(super) fn front_gaps(notes: &[Front]) -> Vec<f32> {
    let mut gaps: Vec<f32> = Vec::new();
    for (index, note) in notes.iter().enumerate() {
        let mut gap = 0.0_f32;
        for (other, other_gap) in notes[..index].iter().zip(&gaps) {
            let own_gap = front_gap(other, note);
            if own_gap > 0.0 {
                gap = gap.max(other_gap + own_gap);
            }
        }
        gaps.push(gap);
    }
    gaps
}

/// 0 unless they would touch if one were right under the other
fn front_gap(first: &Front, second: &Front) -> f32 {
    let (first_low, first_high) = first.reach();
    let (second_low, second_high) = second.reach();
    let are_apart = first_low >= second_high + 2 || second_low >= first_high + 2;
    if are_apart || first.is_joined() && second.is_joined() {
        return 0.0;
    }
    let has_second = second.arpeggio.is_some()
        || second.event.has_open_tie_before()
        || schleifer_room(second.event) > 0.0;
    if !has_second {
        return 0.0;
    }
    let mut gap = schleifer_room(first.event);
    if let Some(place) = first.arpeggio {
        gap += arpeggio_room(place.shape);
    }
    if first.event.has_open_tie_before() {
        gap += OPEN_TIE_ROOM;
    }
    gap
}

/// The places of the lowest and the highest one
pub(super) fn reach_of(heads: &[Head]) -> (i32, i32) {
    (heads[0].position, heads[heads.len() - 1].position)
}

impl Engraver {
    /// Draws the sign of a slide up to the lowest one of these heads, to the left of `right` and
    /// `scale` times as large; returns its left end and its top, or None when the font has no such
    /// glyph
    pub(super) fn schleifer(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        heads: &[Head],
        Spot { x: right, staff }: Spot,
        scale: f32,
    ) -> Option<(f32, f32)> {
        let glyph = smufl::technique(Technique::Schleifer)?;
        let bounds = self.outline(glyph)?.bounds;
        let space = scale * lines.space;
        let x = right - SCHLEIFER_GAP * space - scale * bounds.x_max;
        let top = lines.y(staff, heads[0].position) + SCHLEIFER_TOP * space;
        canvas.scaled_glyph(self, glyph, x, top - scale * bounds.y_max, scale)?;
        Some((right - (SCHLEIFER_WIDTH + SCHLEIFER_GAP) * space, top))
    }
}

/// One around `x`, with its arrow if it has one
fn wavy_line(canvas: &mut Canvas, x: f32, (bottom, top): (f32, f32), shape: Arpeggio, space: f32) {
    let mut from = bottom;
    let mut to = top;
    if shape == Arpeggio::ArrowUp {
        arrow(canvas, x, top, -space);
        to -= ARROW_NOTCH * space;
    } else if shape == Arpeggio::ArrowDown {
        arrow(canvas, x, bottom, space);
        from += ARROW_NOTCH * space;
    }
    // One wave is about as high as a staff space
    let waves = ((to - from) / space).round() as usize;
    canvas.wave(x, (from, to), waves, WIDTH * space, THICKNESS * space);
}

/// Its tip is at `tip`; `back` is a staff space from there into the wavy line, below 0 when that is
/// under it
fn arrow(canvas: &mut Canvas, x: f32, tip: f32, back: f32) {
    let half = ARROW_WIDTH * back.abs() / 2.0;
    let (left, right) = (x - half, x + half);
    let ends = tip + ARROW_HEIGHT * back;
    let notch = tip + ARROW_NOTCH * back;
    // Its sides are bent toward its middle
    let (bend_left, bend_right) = (x - half / 3.0, x + half / 3.0);
    let path = format!(
        "M {x} {tip} Q {bend_right} {notch} {right} {ends} L {x} {notch} L {left} {ends} \
         Q {bend_left} {notch} {x} {tip} Z"
    );
    canvas.round_shape(&[(left, tip), (right, ends)], &path, EDGE * back.abs());
}

fn parenthesis(
    canvas: &mut Canvas,
    (left, right): (f32, f32),
    (bottom, top): (f32, f32),
    space: f32,
) {
    let middle = (bottom + top) / 2.0;
    let width = (right - left).min(PARENTHESIS_SLOPE * (top - bottom));
    // Such a curve gets half of the way to the point that it is bent by
    let outer = right - 2.0 * width;
    let inner = outer + 2.0 * PARENTHESIS_THICKNESS * space;
    let path = format!(
        "M {right} {bottom} Q {outer} {middle} {right} {top} Q {inner} {middle} {right} {bottom} Z"
    );
    canvas.round_shape(
        &[(right - width, bottom), (right, top)],
        &path,
        EDGE * space,
    );
}
