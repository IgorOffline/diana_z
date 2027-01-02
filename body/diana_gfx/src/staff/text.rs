//! Words such as pizz. over a note, or dolce under it, and the lines of letters they are made of

mod glyph;

use super::fret_diagram::WHITE;
use super::ink::Ink;
use diana_glyph_spi::GlyphSource;
use diana_music::{Side, TextKind, TextPart};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, SmallSign, highest, lowest};
use super::line::LineGroup;
use super::outer_mark::{Place, free_place};
use crate::{Engraver, smufl};
use glyph::{is_centered, parenthesized};

/// All in staff spaces: the height of a line of words, from one to the next
const LETTER_SIZE: f32 = 2.2;
/// Between two parts of words that have different styles
const WORD_SPACE: f32 = 0.6;
/// How much larger letters are with each step of their size
const SIZE_STEP: f32 = 1.122_462;
/// The size of words whose digits are as large as the fingers over a note
const FINGER_SIZE: i32 = -5;
/// From one line of a column to the next
pub(super) const LINE_SKIP: f32 = 3.0;
/// How far words after a \\super are higher, and those after a \\sub lower
const RAISED_BY: f32 = 1.0;
const LOWERED_BY: f32 = 0.75;
/// The line around or under words, and how far it is from them
const FRAME_THICKNESS: f32 = 0.1;
const FRAME_GAP: f32 = 0.2;
const ROUNDED_GAP: f32 = 0.5;
const CORNER: f32 = 0.5;
const UNDERLINE_DOWN: f32 = 0.2;
const CLEARANCE: f32 = 0.4;
const GAP: f32 = 0.15;
/// Between words and what waits for their end
const AFTER_WORDS: f32 = 0.4;
/// How far a tall letter reaches over the line it stands on, and a p under it; so words next to
/// each other are on one line, whatever their letters are
const ASCENT: f32 = 1.6;
const DESCENT: f32 = 0.5;

/// A sign with loops is this much smaller than the font has it
const LOOPED_SCALE: f32 = 0.85;
/// The dots of a note among words: how far they are apart, and more after the flag of a stem
const DOT_GAP: f32 = 0.45;
const AFTER_FLAG: f32 = 0.5;
/// Parentheses around words: how wide each is with the room next to it, how far they reach over
/// and under the words, how far they bend, and how thick they are in their middle
const PARENTHESIS_WIDTH: f32 = 0.75;
const PARENTHESIS_ROOM: f32 = 0.3;
const PARENTHESIS_OVER: f32 = 0.05;
const PARENTHESIS_THICKNESS: f32 = 0.24;

/// Between words and what is under or over them; a row of signs has none when they are `at_middle`
fn clearance(lines: LineGroup, at_middle: bool) -> f32 {
    if lines.is_row() && at_middle {
        return 0.0;
    }
    CLEARANCE * lines.space
}

/// Where words start and end, and how far they reach over and under the line they stand on
pub(super) struct TextBox {
    pub(super) left: f32,
    pub(super) right: f32,
    pub(super) low: f32,
    pub(super) high: f32,
}

impl TextBox {
    /// Whether there is anything to see, and not only some room
    fn has_ink(&self) -> bool {
        self.low <= self.high
    }
}

/// The staff space that words are measured in, and how many are between the lines of a column
#[derive(Clone, Copy)]
pub(super) struct TextSpace {
    pub(super) space: f32,
    /// That of the staff, which is how far words are moved by 1, whatever their size
    pub(super) staff_space: f32,
    pub(super) line_skip: f32,
}

impl TextSpace {
    pub(super) fn new(space: f32) -> TextSpace {
        TextSpace {
            space,
            staff_space: space,
            line_skip: LINE_SKIP,
        }
    }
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
                let top = staff + lines.height();
                let near = edge.max(top) + clearance(lines, edge == staff);
                let near = near.max(top + words.padding);
                self.words(canvas, lines, &words, place.at(near), &mut drawn)?;
            }
            for words in words_of(event, Side::Below) {
                let place = self.place(lines, &words, Side::Below)?;
                let edge = lowest(events, changes, place.left, place.right);
                let near = -edge.min(staff) + clearance(lines, edge == staff);
                let near = near.max(words.padding - staff);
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

    /// How far words that start at a column reach to the right of it, with some room after them
    pub(super) fn words_width(
        &self,
        lines: LineGroup,
        parts: &[TextPart],
        scale: f32,
    ) -> Option<f32> {
        let measure = TextSpace::new(scale * lines.space);
        let size = self.parts_from(&mut Canvas::new(), parts, 0.0, 0.0, measure)?;
        Some(size.right + AFTER_WORDS * lines.space)
    }

    /// Where words that start at 0 can be seen, and how far they are all moved up
    fn room(&self, parts: &[TextPart], measure: TextSpace) -> Option<(TextBox, f32)> {
        let mut canvas = Canvas::new();
        let mut size = self.parts_from(&mut canvas, parts, 0.0, 0.0, measure)?;
        if has_space(parts) && canvas.right() > canvas.left() {
            size.left = canvas.left();
            size.right = canvas.right();
        }
        Some((size, lift(parts) * measure.staff_space))
    }

    /// The room that words need, with a gap at both ends, as if the staff were at height 0
    fn place(&self, lines: LineGroup, words: &SpotWords, side: Side) -> Option<Place> {
        let space = words.scale * lines.space;
        let measure = words.measure(lines);
        let (size, lift) = self.room(words.parts, measure)?;
        let left = match words.spot {
            WordSpot::Start(x) => x + size.left,
            WordSpot::Middle(x) => {
                let all = self.parts_from(&mut Canvas::new(), words.parts, 0.0, 0.0, measure)?;
                x - (all.left + all.right) / 2.0 + size.left
            }
        };
        let ascent = (size.high - lift).max(ASCENT * space);
        let descent = (lift - size.low).max(DESCENT * space);
        Some(Place {
            side,
            left: left - GAP * space,
            right: left + size.right - size.left + GAP * space,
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
        let measure = words.measure(lines);
        let (size, lift) = self.room(words.parts, measure)?;
        // Words that are all moved up are as far from the staff as others
        let base = match place.side {
            Side::Above => place.near + (lift - size.low).max(DESCENT * space) - lift,
            Side::Below => -place.near - (size.high - lift).max(ASCENT * space) - lift,
        };
        canvas.dip(words.ink);
        let x = place.left + GAP * space - size.left;
        self.parts_from(canvas, words.parts, x, base, measure)?;
        canvas.hide(false);
        drawn.push(place);
        Some(())
    }

    /// Draws parts of words after each other on a line at `base`, with their left edge at `x`
    pub(super) fn parts(
        &self,
        canvas: &mut Canvas,
        parts: &[TextPart],
        x: f32,
        base: f32,
        measure: TextSpace,
    ) -> Option<TextBox> {
        let mut left = 0.0;
        if let Some(first) = parts.first() {
            left = self.left_edge(first, measure)?;
        }
        self.parts_from(canvas, parts, x - left, base, measure)
    }

    /// The same, but words that are centered have their middle at `x`
    fn parts_from(
        &self,
        canvas: &mut Canvas,
        parts: &[TextPart],
        x: f32,
        base: f32,
        measure: TextSpace,
    ) -> Option<TextBox> {
        self.parts_apart(canvas, parts, x, base, measure, WORD_SPACE * measure.space)
    }

    fn parts_apart(
        &self,
        canvas: &mut Canvas,
        parts: &[TextPart],
        x: f32,
        base: f32,
        measure: TextSpace,
        gap: f32,
    ) -> Option<TextBox> {
        let mut all = TextBox {
            left: x,
            right: x,
            low: f32::INFINITY,
            high: f32::NEG_INFINITY,
        };
        for (index, part) in parts.iter().enumerate() {
            let mut start = x;
            if index > 0 {
                start = all.right - self.left_edge(part, measure)?;
                // There is no gap next to what is only some room
                if all.has_ink() && self.has_ink(part, measure)? {
                    start += gap;
                }
            }
            let drawn = self.part(canvas, part, start, base, measure)?;
            if index == 0 {
                all.left = drawn.left;
            }
            all.right = drawn.right;
            all.low = all.low.min(drawn.low);
            all.high = all.high.max(drawn.high);
        }
        Some(all)
    }

    fn has_ink(&self, part: &TextPart, measure: TextSpace) -> Option<bool> {
        if !has_space(std::slice::from_ref(part)) {
            return Some(true);
        }
        let size = self.part(&mut Canvas::new(), part, 0.0, 0.0, measure)?;
        Some(size.has_ink())
    }

    /// How far a part reaches to the left of where it starts, below 0; that is 0 for most
    fn left_edge(&self, part: &TextPart, measure: TextSpace) -> Option<f32> {
        if !can_reach_left(part) {
            return Some(0.0);
        }
        let size = self.part(&mut Canvas::new(), part, 0.0, 0.0, measure)?;
        Some(size.left.min(0.0))
    }

    fn part(
        &self,
        canvas: &mut Canvas,
        part: &TextPart,
        x: f32,
        base: f32,
        measure: TextSpace,
    ) -> Option<TextBox> {
        let Some(color) = part.color else {
            return self.part_in_ink(canvas, part, x, base, measure);
        };
        let before = canvas.dip_color(color);
        let size = self.part_in_ink(canvas, part, x, base, measure);
        canvas.dip(before);
        size
    }

    fn part_in_ink(
        &self,
        canvas: &mut Canvas,
        part: &TextPart,
        x: f32,
        base: f32,
        measure: TextSpace,
    ) -> Option<TextBox> {
        let space = measure.space;
        let larger = SIZE_STEP.powi(i32::from(part.size));
        let parts = &part.parts;
        match part.kind {
            TextKind::Words => self.styled_words(canvas, part, x, base, space * larger),
            TextKind::Line => {
                let gap = WORD_SPACE * space * larger;
                self.parts_apart(canvas, parts, x, base, measure, gap)
            }
            TextKind::Joined => self.parts_apart(canvas, parts, x, base, measure, 0.0),
            TextKind::Column
            | TextKind::LeftColumn
            | TextKind::CenterColumn
            | TextKind::RightColumn => self.column(canvas, part, x, base, measure),
            TextKind::Raised => {
                let raised = base + RAISED_BY * space * larger;
                self.parts_from(canvas, parts, x, raised, measure)
            }
            TextKind::Lowered => {
                let lowered = base - LOWERED_BY * space * larger;
                self.parts_from(canvas, parts, x, lowered, measure)
            }
            TextKind::Underline => {
                let mut size = self.parts_from(canvas, parts, x, base, measure)?;
                let y = base - UNDERLINE_DOWN * space;
                let thickness = FRAME_THICKNESS * space;
                canvas.line(size.left, size.right, y, thickness);
                size.low = size.low.min(y - thickness / 2.0);
                Some(size)
            }
            TextKind::Box => self.framed(canvas, part, x, base, measure, FRAME_GAP * larger),
            TextKind::RoundedBox => {
                self.framed(canvas, part, x, base, measure, ROUNDED_GAP * larger)
            }
            TextKind::Whiteout => {
                let size = self.parts_from(&mut Canvas::new(), parts, x, base, measure)?;
                if size.has_ink() {
                    let before = canvas.dip_color(WHITE);
                    let (width, height) = (size.right - size.left, size.high - size.low);
                    canvas.rect(size.left, size.low, width, height);
                    canvas.dip(before);
                }
                self.parts_from(canvas, parts, x, base, measure)
            }
            TextKind::Circle => self.circled(canvas, part, x, base, measure, FRAME_GAP * larger),
            TextKind::Centered => self.aligned(canvas, part, x, base, measure, 0),
            TextKind::Aligned(place) => self.aligned(canvas, part, x, base, measure, place),
            TextKind::Moved { right, up } => {
                let hundredth = measure.staff_space / 100.0;
                let moved = (x + right as f32 * hundredth, base + up as f32 * hundredth);
                self.parts_from(canvas, parts, moved.0, moved.1, measure)
            }
            TextKind::Space(width) => Some(TextBox {
                left: x,
                right: x + width as f32 / 100.0 * measure.staff_space,
                low: f32::INFINITY,
                high: f32::NEG_INFINITY,
            }),
            TextKind::Parentheses => {
                let size = self.parts_from(canvas, parts, x, base, measure)?;
                Some(parenthesized(canvas, size, space * larger))
            }
            TextKind::Diagram => self.fret_diagram(canvas, part.diagram.as_ref()?, x, base, space),
            TextKind::Sign(sign) => self.sign(canvas, sign, x, base, space * larger),
            TextKind::Note {
                duration,
                dots,
                is_stem_up,
            } => {
                let note = (duration, dots, is_stem_up);
                self.note_in_words(canvas, note, x, base, space * larger)
            }
        }
    }

    /// Words with this place in them at `x`: -100 is their start, 0 their middle and 100 their end
    fn aligned(
        &self,
        canvas: &mut Canvas,
        part: &TextPart,
        x: f32,
        base: f32,
        measure: TextSpace,
        place: i32,
    ) -> Option<TextBox> {
        let size = self.parts_from(&mut Canvas::new(), &part.parts, 0.0, 0.0, measure)?;
        let middle = (size.left + size.right) / 2.0;
        let start = x - middle - place as f32 / 100.0 * (size.right - size.left) / 2.0;
        self.parts_from(canvas, &part.parts, start, base, measure)
    }

    /// Words of one style, where `space` is larger for larger letters
    fn styled_words(
        &self,
        canvas: &mut Canvas,
        part: &TextPart,
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<TextBox> {
        if part.is_dynamic {
            let letters = smufl::dynamic_letters(&part.words)?;
            let font = self.fonts.music.as_ref();
            return sized_text(canvas, font, &letters, x, base, space, smufl::EM_SPACES);
        }
        if part.is_finger {
            return self.finger_words(canvas, &part.words, x, base, space);
        }
        text(canvas, self.text_font(part), &part.words, x, base, space)
    }

    /// Numbers of fingers such as 1 - 2, whose other signs are those of bold words
    fn finger_words(
        &self,
        canvas: &mut Canvas,
        words: &str,
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<TextBox> {
        let mut size = TextBox {
            left: x,
            right: x,
            low: base,
            high: base,
        };
        for letter in words.chars() {
            let at = size.right;
            let next = match letter.to_digit(10) {
                Some(digit) => {
                    let digit = smufl::finger(digit as u8).to_string();
                    let space = space / SIZE_STEP.powi(FINGER_SIZE);
                    let font = self.fonts.music.as_ref();
                    sized_text(canvas, font, &digit, at, base, space, smufl::EM_SPACES)?
                }
                None => {
                    let font = self.fonts.bold_text.as_ref();
                    text(canvas, font, &letter.to_string(), at, base, space)?
                }
            };
            size.right = next.right;
            size.low = size.low.min(next.low);
            size.high = size.high.max(next.high);
        }
        Some(size)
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

/// Whether this part, or one inside of it, can reach to the left of where it starts
fn can_reach_left(part: &TextPart) -> bool {
    match part.kind {
        TextKind::Centered
        | TextKind::Aligned(_)
        | TextKind::Moved { .. }
        | TextKind::Parentheses
        | TextKind::Diagram => return true,
        TextKind::Sign(sign) => return is_centered(sign),
        TextKind::LeftColumn => return false,
        _ => {}
    }
    for inside in &part.parts {
        if can_reach_left(inside) {
            return true;
        }
    }
    false
}

/// Whether some of these, or of what is inside of them, is a [`TextKind::Space`]
fn has_space(parts: &[TextPart]) -> bool {
    for part in parts {
        if matches!(part.kind, TextKind::Space(_)) || has_space(&part.parts) {
            return true;
        }
    }
    false
}

/// How far all of these are moved up, in staff spaces: as far as the lowest of them
fn lift(parts: &[TextPart]) -> f32 {
    let mut least = f32::INFINITY;
    for part in parts {
        match part.kind {
            TextKind::Space(_) => {}
            TextKind::Moved { up, .. } => {
                least = least.min(up as f32 / 100.0 + lift(&part.parts));
            }
            _ => least = least.min(0.0),
        }
    }
    if least.is_finite() { least } else { 0.0 }
}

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
    ink: Ink,
    /// The least room between them and the staff
    padding: f32,
}

impl SpotWords<'_> {
    fn measure(&self, lines: LineGroup) -> TextSpace {
        TextSpace {
            staff_space: lines.space,
            ..TextSpace::new(self.scale * lines.space)
        }
    }
}

/// The words on one side of an event and its small notes, from left to right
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
            ink: event.text_ink,
            padding: event.text_padding,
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
                ink: Ink::PLAIN,
                padding: 0.0,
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
        left: x,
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
