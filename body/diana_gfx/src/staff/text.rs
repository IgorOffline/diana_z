//! Words such as pizz. over a note, or dolce under it, and the lines of letters they are made of

use diana_glyph_spi::GlyphSource;
use diana_music::Side;

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, highest, lowest};
use super::line::LineGroup;
use super::outer_mark::{Place, free_place};
use crate::Engraver;

/// All in staff spaces: the height of a line of words, from one to the next
const LETTER_SIZE: f32 = 2.2;
const CLEARANCE: f32 = 0.4;
const GAP: f32 = 0.15;
/// How far a tall letter reaches over the line it stands on, and a p under it; so words next to
/// each other are on one line, whatever their letters are
const ASCENT: f32 = 1.6;
const DESCENT: f32 = 0.5;

/// Where words end, and how far they reach over and under the line they stand on
pub(super) struct TextBox {
    pub(super) right: f32,
    pub(super) low: f32,
    pub(super) high: f32,
}

impl Engraver {
    /// Draws the words of these events, which are those of one system on the staff whose bottom
    /// line is at `staff`, over and under everything that is there, and adds the room they take to
    /// `changes`; None when the font does not have one of their letters
    pub(super) fn texts(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        events: &[EventBox],
        changes: &mut Vec<ChangeBox>,
    ) -> Option<()> {
        let mut drawn: Vec<Place> = Vec::new();
        for event in events {
            for words in &event.texts_over {
                let place = self.place(lines, event, words, Side::Above)?;
                let edge = highest(events, changes, place.left, place.right);
                let near = edge.max(staff + lines.height()) + CLEARANCE * lines.space;
                self.words(canvas, lines, words, place.at(near), &mut drawn)?;
            }
            for words in &event.texts_under {
                let place = self.place(lines, event, words, Side::Below)?;
                let edge = lowest(events, changes, place.left, place.right);
                let near = -edge.min(staff) + CLEARANCE * lines.space;
                self.words(canvas, lines, words, place.at(near), &mut drawn)?;
            }
        }
        for place in drawn {
            let (low, high) = match place.side {
                Side::Above => (place.near, place.far),
                Side::Below => (-place.far, -place.near),
            };
            changes.push(ChangeBox {
                left: place.left,
                right: place.right,
                low,
                high,
            });
        }
        Some(())
    }

    /// The room that words need, with a gap at both ends, as if the staff were at height 0
    fn place(&self, lines: LineGroup, event: &EventBox, words: &str, side: Side) -> Option<Place> {
        let space = lines.space;
        let font = self.fonts.text.as_ref();
        let size = text(&mut Canvas::new(), font, words, 0.0, 0.0, space)?;
        let left = text_left(event, size.right);
        let ascent = size.high.max(ASCENT * space);
        let descent = (-size.low).max(DESCENT * space);
        Some(Place {
            side,
            left: left - GAP * space,
            right: left + size.right + GAP * space,
            near: 0.0,
            far: ascent + descent,
        })
    }

    /// Draws words in the free place that is nearest to `wanted`
    fn words(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        words: &str,
        wanted: Place,
        drawn: &mut Vec<Place>,
    ) -> Option<()> {
        let space = lines.space;
        let font = self.fonts.text.as_ref();
        let place = free_place(drawn, lines, wanted);
        let size = text(&mut Canvas::new(), font, words, 0.0, 0.0, space)?;
        let base = match place.side {
            Side::Above => place.near + (-size.low).max(DESCENT * space),
            Side::Below => -place.near - size.high.max(ASCENT * space),
        };
        text(canvas, font, words, place.left + GAP * space, base, space)?;
        drawn.push(place);
        Some(())
    }
}

/// Words start where their note does; at a rest in the middle of its bar their middle is there too
fn text_left(event: &EventBox, width: f32) -> f32 {
    if event.left > event.start {
        event.center() - width / 2.0
    } else {
        event.left
    }
}

/// Draws words from `x`, on a line at `base`; None when the font does not have one of the letters
pub(super) fn text(
    canvas: &mut Canvas,
    font: &dyn GlyphSource,
    words: &str,
    x: f32,
    base: f32,
    space: f32,
) -> Option<TextBox> {
    sized_text(canvas, font, words, x, base, space, LETTER_SIZE)
}

/// The same with letters of this size, in staff spaces
pub(super) fn sized_text(
    canvas: &mut Canvas,
    font: &dyn GlyphSource,
    words: &str,
    x: f32,
    base: f32,
    space: f32,
    letter_size: f32,
) -> Option<TextBox> {
    let scale = letter_size * space / font.units_per_em();
    let mut size = TextBox {
        right: x,
        low: base,
        high: base,
    };
    for letter in words.chars() {
        if letter != ' ' {
            let outline = font.outline(letter)?;
            canvas.outline(&outline, size.right, base, scale);
            size.low = size.low.min(base + scale * outline.bounds.y_min);
            size.high = size.high.max(base + scale * outline.bounds.y_max);
        }
        size.right += scale * font.advance(letter)?;
    }
    Some(size)
}
