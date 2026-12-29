//! Words such as pizz. over a note, or dolce under it, and the lines of letters they are made of

use diana_glyph_spi::GlyphSource;
use diana_music::{Side, TextPart};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, SmallSign, highest, lowest};
use super::line::LineGroup;
use super::outer_mark::{Place, free_place};
use crate::{Engraver, smufl};

/// All in staff spaces: the height of a line of words, from one to the next
const LETTER_SIZE: f32 = 2.2;
/// Between two parts of words that have different styles
const WORD_SPACE: f32 = 0.6;
/// How much larger letters are with each step of their size
const SIZE_STEP: f32 = 1.122_462;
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
            for words in words_of(event, Side::Above) {
                let place = self.place(lines, &words, Side::Above)?;
                let edge = highest(events, changes, place.left, place.right);
                let near = edge.max(staff + lines.height()) + CLEARANCE * lines.space;
                self.words(canvas, lines, &words, place.at(near), &mut drawn)?;
            }
            for words in words_of(event, Side::Below) {
                let place = self.place(lines, &words, Side::Below)?;
                let edge = lowest(events, changes, place.left, place.right);
                let near = -edge.min(staff) + CLEARANCE * lines.space;
                self.words(canvas, lines, &words, place.at(near), &mut drawn)?;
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
    fn place(&self, lines: LineGroup, words: &SpotWords, side: Side) -> Option<Place> {
        let space = words.scale * lines.space;
        let size = self.parts(&mut Canvas::new(), words.parts, 0.0, 0.0, space)?;
        let left = match words.spot {
            WordSpot::Start(x) => x,
            WordSpot::Middle(x) => x - size.right / 2.0,
        };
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
        words: &SpotWords,
        wanted: Place,
        drawn: &mut Vec<Place>,
    ) -> Option<()> {
        let space = words.scale * lines.space;
        let place = free_place(drawn, lines, wanted);
        let size = self.parts(&mut Canvas::new(), words.parts, 0.0, 0.0, space)?;
        let base = match place.side {
            Side::Above => place.near + (-size.low).max(DESCENT * space),
            Side::Below => -place.near - size.high.max(ASCENT * space),
        };
        self.parts(canvas, words.parts, place.left + GAP * space, base, space)?;
        drawn.push(place);
        Some(())
    }

    /// Draws parts of words after each other from `x`, on a line at `base`
    fn parts(
        &self,
        canvas: &mut Canvas,
        parts: &[TextPart],
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<TextBox> {
        let mut all = TextBox {
            right: x,
            low: base,
            high: base,
        };
        for (index, part) in parts.iter().enumerate() {
            if index > 0 {
                all.right += WORD_SPACE * space;
            }
            let larger = SIZE_STEP.powi(i32::from(part.size));
            let (font, size) = if part.is_dynamic {
                (self.fonts.music.as_ref(), smufl::EM_SPACES)
            } else {
                (self.text_font(part), LETTER_SIZE)
            };
            let words = if part.is_dynamic {
                smufl::dynamic_letters(&part.words)?
            } else {
                part.words.clone()
            };
            let drawn = sized_text(canvas, font, &words, all.right, base, space, size * larger)?;
            all.right = drawn.right;
            all.low = all.low.min(drawn.low);
            all.high = all.high.max(drawn.high);
        }
        Some(all)
    }

    fn text_font(&self, part: &TextPart) -> &dyn GlyphSource {
        match (part.is_bold, part.is_italic) {
            (false, false) => self.fonts.text.as_ref(),
            (true, false) => self.fonts.bold_text.as_ref(),
            (false, true) => self.fonts.italic_text.as_ref(),
            (true, true) => self.fonts.bold_italic_text.as_ref(),
        }
    }
}

/// Where words are
#[derive(Clone, Copy)]
enum WordSpot {
    Start(f32),
    Middle(f32),
}

/// Words in one place, where a `scale` of 1 is as large as others
struct SpotWords<'a> {
    spot: WordSpot,
    parts: &'a [TextPart],
    scale: f32,
}

/// The words on one side of an event and of the small notes before and after it, from left to
/// right
fn words_of(event: &EventBox, side: Side) -> Vec<SpotWords<'_>> {
    let mut all: Vec<SpotWords> = Vec::new();
    add_small_words(&mut all, &event.signs_before, side);
    // Words start where their note does; at a rest in the middle of its bar their middle is there
    let spot = if event.left > event.start {
        WordSpot::Middle(event.center())
    } else {
        WordSpot::Start(event.left)
    };
    let texts = match side {
        Side::Above => &event.texts_over,
        Side::Below => &event.texts_under,
    };
    for parts in texts {
        all.push(SpotWords {
            spot,
            parts,
            scale: event.scale,
        });
    }
    add_small_words(&mut all, &event.signs_after, side);
    all
}

fn add_small_words<'a>(all: &mut Vec<SpotWords<'a>>, signs: &'a [SmallSign], side: Side) {
    for sign in signs {
        let texts = match side {
            Side::Above => &sign.texts_over,
            Side::Below => &sign.texts_under,
        };
        for parts in texts {
            all.push(SpotWords {
                spot: WordSpot::Start(sign.left),
                parts,
                scale: 1.0,
            });
        }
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
