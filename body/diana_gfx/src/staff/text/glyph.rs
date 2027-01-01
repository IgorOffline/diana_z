//! Signs, notes and parentheses inside words, and words in a column, a frame or a circle

use diana_music::{Accidental, Duration, Fermata, Technique, TextKind, TextPart, TextSign};

use crate::staff::canvas::Canvas;
use crate::staff::chord_name::accidental_glyph;
use crate::{Engraver, smufl};

use super::{
    AFTER_FLAG, CORNER, DOT_GAP, FRAME_THICKNESS, LOOPED_SCALE, PARENTHESIS_OVER, PARENTHESIS_ROOM,
    PARENTHESIS_THICKNESS, PARENTHESIS_WIDTH, SIZE_STEP, TextBox, TextSpace,
};

impl Engraver {
    /// The first line is at `base`, and the others are under it: farther down when they are high
    pub(super) fn column(
        &self,
        canvas: &mut Canvas,
        column: &TextPart,
        x: f32,
        base: f32,
        measure: TextSpace,
    ) -> Option<TextBox> {
        let mut sizes: Vec<TextBox> = Vec::new();
        let mut width = 0.0_f32;
        let mut left = 0.0_f32;
        for line in &column.parts {
            let size = self.part(&mut Canvas::new(), line, 0.0, 0.0, measure)?;
            if column.kind == TextKind::Column {
                left = left.min(size.left);
                width = width.max(size.right);
            } else {
                width = width.max(size.right - size.left);
            }
            sizes.push(size);
        }
        let skip = measure.line_skip * measure.space * SIZE_STEP.powi(i32::from(column.size));
        let mut y = base;
        let mut low = f32::INFINITY;
        let mut high = f32::NEG_INFINITY;
        for (index, line) in column.parts.iter().enumerate() {
            let size = &sizes[index];
            if index > 0 {
                y -= skip.max(size.high - sizes[index - 1].low);
            }
            let line_width = size.right - size.left;
            let start = match column.kind {
                TextKind::LeftColumn => x - size.left,
                TextKind::CenterColumn => x + (width - line_width) / 2.0 - size.left,
                TextKind::RightColumn => x + width - line_width - size.left,
                _ => x,
            };
            self.part(canvas, line, start, y, measure)?;
            low = low.min(y + size.low);
            high = high.max(y + size.high);
        }
        Some(TextBox {
            left: x + left,
            right: x + width,
            low,
            high,
        })
    }

    /// Words in a box, `gap` staff spaces away from them
    pub(super) fn framed(
        &self,
        canvas: &mut Canvas,
        part: &TextPart,
        x: f32,
        base: f32,
        measure: TextSpace,
        gap: f32,
    ) -> Option<TextBox> {
        let space = measure.space;
        let thickness = FRAME_THICKNESS * space;
        let edge = gap * space + thickness;
        let size = self.parts_from(canvas, &part.parts, x + edge, base, measure)?;
        if !size.has_ink() {
            return Some(size);
        }
        let outer = TextBox {
            left: size.left - edge,
            right: size.right + edge,
            low: size.low - edge,
            high: size.high + edge,
        };
        let radius = match part.kind {
            TextKind::RoundedBox => CORNER * space,
            _ => 0.0,
        };
        let half = thickness / 2.0;
        canvas.frame(
            (outer.left + half, outer.low + half),
            (outer.right - half, outer.high - half),
            radius,
            thickness,
        );
        Some(outer)
    }

    /// Words in a circle, which is as large as they are wide or high
    pub(super) fn circled(
        &self,
        canvas: &mut Canvas,
        part: &TextPart,
        x: f32,
        base: f32,
        measure: TextSpace,
        gap: f32,
    ) -> Option<TextBox> {
        let space = measure.space;
        let thickness = FRAME_THICKNESS * space;
        let size = self.parts_from(&mut Canvas::new(), &part.parts, 0.0, 0.0, measure)?;
        if !size.has_ink() {
            return Some(size);
        }
        let width = size.right - size.left;
        let radius = width.max(size.high - size.low) / 2.0 + gap * space + thickness;
        let middle = (x + size.left + radius, base + (size.low + size.high) / 2.0);
        self.parts_from(
            canvas,
            &part.parts,
            middle.0 - width / 2.0 - size.left,
            base,
            measure,
        )?;
        canvas.circle(middle, radius - thickness / 2.0, thickness);
        Some(TextBox {
            left: x + size.left,
            right: x + size.left + 2.0 * radius,
            low: middle.1 - radius,
            high: middle.1 + radius,
        })
    }

    /// A sign of the music font; those that are over or under a note otherwise are centered at `x`
    pub(super) fn sign(
        &self,
        canvas: &mut Canvas,
        sign: TextSign,
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<TextBox> {
        let glyph = sign_glyph(sign)?;
        let bounds = self.outline(glyph)?.bounds;
        let size = match sign {
            TextSign::Technique(Technique::Segno | Technique::Coda) => LOOPED_SCALE * space,
            _ => space,
        };
        let scale = size / self.staff_space();
        let (mut left, mut y) = (x, base);
        if is_centered(sign) {
            left -= scale * bounds.x_max / 2.0;
        }
        if is_on_middle(sign) {
            y -= scale * (bounds.y_min + bounds.y_max) / 2.0;
        }
        self.sized_glyph(canvas, glyph, left, y, size)
    }

    /// Of the music font, for a staff with this much space between its lines
    pub(super) fn sized_glyph(
        &self,
        canvas: &mut Canvas,
        glyph: char,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<TextBox> {
        let bounds = self.outline(glyph)?.bounds;
        let scale = space / self.staff_space();
        let right = x + canvas.scaled_glyph(self, glyph, x, y, scale)?;
        Some(TextBox {
            left: x,
            right,
            low: y + scale * bounds.y_min,
            high: y + scale * bounds.y_max,
        })
    }

    /// A note among words, such as the dotted quarter of a \\note
    pub(super) fn note_in_words(
        &self,
        canvas: &mut Canvas,
        (duration, dots, is_stem_up): (Duration, u8, bool),
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<TextBox> {
        let glyph = smufl::staff_note(duration, is_stem_up);
        let mut size = self.sized_glyph(canvas, glyph, x, base, space)?;
        let mut dot_x = x + self
            .sized_glyph(
                &mut Canvas::new(),
                smufl::notehead(duration),
                0.0,
                0.0,
                space,
            )?
            .right;
        dot_x += DOT_GAP * space;
        if is_stem_up && smufl::flag(duration, true).is_some() {
            dot_x += AFTER_FLAG * space;
        }
        for _ in 0..dots {
            let dot = self.sized_glyph(canvas, smufl::AUGMENTATION_DOT, dot_x, base, space)?;
            size.right = size.right.max(dot.right);
            dot_x += 2.0 * DOT_GAP * space;
        }
        Some(size)
    }
}

pub(super) const fn sign_glyph(sign: TextSign) -> Option<char> {
    match sign {
        TextSign::Accidental(Accidental::Natural) => Some(smufl::NATURAL),
        TextSign::Accidental(accidental) => accidental_glyph(accidental),
        TextSign::Technique(technique) => smufl::technique(technique),
        TextSign::Fermata => smufl::fermata(Fermata::Normal, true),
        TextSign::TrebleClef => Some(smufl::G_CLEF),
        TextSign::AltoClef => Some(smufl::C_CLEF),
        TextSign::BassClef => Some(smufl::F_CLEF),
        TextSign::CommonTime => Some(smufl::COMMON_TIME),
        TextSign::CutTime => Some(smufl::CUT_TIME),
        TextSign::PedalDown => Some(smufl::PEDAL_DOWN),
        TextSign::PedalUp => Some(smufl::PEDAL_UP),
    }
}

/// Whether the middle of this sign is where words would start, as it is over or under a note
pub(super) const fn is_centered(sign: TextSign) -> bool {
    matches!(sign, TextSign::Technique(_) | TextSign::Fermata)
}

/// Whether half of this sign is under the line that words stand on
pub(super) const fn is_on_middle(sign: TextSign) -> bool {
    match sign {
        TextSign::Technique(technique) => !matches!(technique, Technique::Trill),
        _ => false,
    }
}

/// Draws parentheses around words of this size, and returns the size with them
pub(super) fn parenthesized(canvas: &mut Canvas, words: TextBox, space: f32) -> TextBox {
    if !words.has_ink() {
        return words;
    }
    let low = words.low - PARENTHESIS_OVER * space;
    let high = words.high + PARENTHESIS_OVER * space;
    let room = PARENTHESIS_ROOM * space;
    let outer = TextBox {
        left: words.left - PARENTHESIS_WIDTH * space,
        right: words.right + PARENTHESIS_WIDTH * space,
        low,
        high,
    };
    let thickness = PARENTHESIS_THICKNESS * space;
    // The ends of a curve pull it three quarters of the way
    for (tip, side) in [
        (words.left - room, outer.left),
        (words.right + room, outer.right),
    ] {
        let bend = (side - tip) * 4.0 / 3.0;
        let pull = tip + bend;
        let inner = pull - bend.signum() * thickness * 4.0 / 3.0;
        let (from, to) = (low + (high - low) / 4.0, high - (high - low) / 4.0);
        canvas.shape(
            &format!(
                "M {tip} {low} C {pull} {from} {pull} {to} {tip} {high} C {inner} {to} {inner} {from} {tip} {low} Z"
            ),
            [(tip.min(side), low), (tip.max(side), high)],
        );
    }
    outer
}
