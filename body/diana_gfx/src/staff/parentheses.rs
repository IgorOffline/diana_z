//! The small parentheses around a note, chord or rest, with its accidentals and dots

use diana_music::Event;

use super::canvas::Canvas;
use super::layout::{Head, Sign};
use super::line::LineGroup;
use super::note::{DOT_ADVANCE, DOT_GAP, Spot};
use super::size::scale_of;
use crate::{Engraver, smufl};

/// How large they are next to those around an accidental
const SIZE: f32 = 0.5;
/// Between one and what is inside, in staff spaces
const GAP: f32 = 0.2;

/// One pair, whose places are from the column of its note
pub(super) struct Parentheses {
    pub(super) left: f32,
    right: f32,
    /// Where the right one ends
    pub(super) end: f32,
    /// The staff positions of the lowest and highest note inside, whose middle is theirs too; both
    /// are 0 for a rest
    low: i32,
    high: i32,
    /// Smaller than 1 around small notes
    scale: f32,
}

/// Each of these gives None when the font has no such glyph
impl Engraver {
    /// The parentheses of a note, chord or rest; `head` is how wide its heads or its rest are, and
    /// `dots_end` where its dots end
    pub(super) fn parentheses(
        &self,
        lines: LineGroup,
        event: &Event,
        (heads, signs): (&[Head], &[Sign]),
        head: f32,
        dots_end: Option<f32>,
    ) -> Option<Vec<Parentheses>> {
        let mut pairs: Vec<Parentheses> = Vec::new();
        // They shrink with their note, and once more as its sign
        let scale = scale_of(event) * scale_of(event);
        if event.is_in_parentheses() {
            let all: Vec<&Head> = heads.iter().collect();
            pairs.push(self.pair(lines, (&all, signs), head, dots_end, scale)?);
            return Some(pairs);
        }
        for &note in event.notes_in_parentheses() {
            let pitch = event.pitches()[note];
            let one: Vec<&Head> = heads.iter().filter(|each| each.pitch == pitch).collect();
            pairs.push(self.pair(lines, (&one, signs), head, dots_end, scale)?);
        }
        Some(pairs)
    }

    fn pair(
        &self,
        lines: LineGroup,
        (heads, signs): (&[&Head], &[Sign]),
        head: f32,
        dots_end: Option<f32>,
        scale: f32,
    ) -> Option<Parentheses> {
        let mut left = 0.0_f32;
        let mut right = head;
        if let (Some(first), Some(last)) = (heads.first(), heads.last()) {
            left = first.x.min(last.x);
            right = first.x.max(last.x) + head;
        }
        for each in heads {
            left = left.min(each.x);
            right = right.max(each.x + head);
            for sign in signs {
                if sign.position == each.position {
                    left = left.min(sign.x);
                }
            }
        }
        let mut pair = self.pair_around(lines, (left, dots_end.unwrap_or(right)), 0, scale)?;
        pair.low = heads.first().map_or(0, |each| each.position);
        pair.high = heads.last().map_or(0, |each| each.position);
        Some(pair)
    }

    /// One pair around what goes from `left` to `right` at this staff position, `scale` times as
    /// large as others
    pub(super) fn pair_around(
        &self,
        lines: LineGroup,
        (left, right): (f32, f32),
        position: i32,
        scale: f32,
    ) -> Option<Parentheses> {
        let gap = GAP * lines.space;
        let size = scale * SIZE;
        Some(Parentheses {
            left: left - gap - size * self.width(smufl::LEFT_PARENTHESIS)?,
            right: right + gap,
            end: right + gap + size * self.width(smufl::RIGHT_PARENTHESIS)?,
            low: position,
            high: position,
            scale,
        })
    }

    /// How far the parentheses of a note, chord or rest reach to the left; 0 without any
    pub(super) fn parentheses_reach(
        &self,
        lines: LineGroup,
        event: &Event,
        heads: &[Head],
        signs: &[Sign],
    ) -> Option<f32> {
        let mut reach = 0.0_f32;
        for pair in self.parentheses(lines, event, (heads, signs), 0.0, None)? {
            reach = reach.max(-pair.left);
        }
        Some(reach)
    }

    /// Where the dots after heads or a rest that end at `from` end themselves; None without any
    pub(super) fn dots_end(&self, lines: LineGroup, event: &Event, from: f32) -> Option<f32> {
        let dots = event.shown_dots();
        if dots == 0 {
            return None;
        }
        let advance = DOT_GAP + f32::from(dots - 1) * DOT_ADVANCE;
        let width = advance * lines.space + self.width(smufl::AUGMENTATION_DOT)?;
        Some(from + scale_of(event) * width)
    }

    /// Draws one pair for a note whose column is at `at`
    pub(super) fn draw_parentheses(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        pair: &Parentheses,
        at: Spot,
        scale: f32,
    ) -> Option<()> {
        let y = (lines.y(at.staff, pair.low) + lines.y(at.staff, pair.high)) / 2.0;
        self.pair_at(canvas, pair, at.x, y, scale)
    }

    /// The same at the height `y`, as for a rest
    pub(super) fn pair_at(
        &self,
        canvas: &mut Canvas,
        pair: &Parentheses,
        x: f32,
        y: f32,
        scale: f32,
    ) -> Option<()> {
        let size = scale * pair.scale * SIZE;
        let left = x + scale * pair.left;
        canvas.scaled_glyph(self, smufl::LEFT_PARENTHESIS, left, y, size)?;
        let right = x + scale * pair.right;
        canvas.scaled_glyph(self, smufl::RIGHT_PARENTHESIS, right, y, size)?;
        Some(())
    }
}
