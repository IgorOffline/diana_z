//! Words such as pizz. over a note, or dolce under it, and the lines of letters they are made of

use diana_glyph_spi::GlyphSource;
use diana_music::{Accidental, Duration, Fermata, Side, Technique, TextKind, TextPart, TextSign};

use super::canvas::Canvas;
use super::chord_name::accidental_glyph;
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

/// Between words and what is under or over them; on a row of signs nothing is there when they are
/// `at_middle`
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

/// The staff space that words are measured in, and how many of those are between the lines of a
/// column
#[derive(Clone, Copy)]
pub(super) struct TextSpace {
    pub(super) space: f32,
    pub(super) line_skip: f32,
}

impl TextSpace {
    pub(super) fn new(space: f32) -> TextSpace {
        TextSpace {
            space,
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
                let near = edge.max(staff + lines.height()) + clearance(lines, edge == staff);
                self.words(canvas, lines, &words, place.at(near), &mut drawn)?;
            }
            for words in words_of(event, Side::Below) {
                let place = self.place(lines, &words, Side::Below)?;
                let edge = lowest(events, changes, place.left, place.right);
                let near = -edge.min(staff) + clearance(lines, edge == staff);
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

    /// The room that words need, with a gap at both ends, as if the staff were at height 0
    fn place(&self, lines: LineGroup, words: &SpotWords, side: Side) -> Option<Place> {
        let space = words.scale * lines.space;
        let measure = TextSpace::new(space);
        let size = self.parts_from(&mut Canvas::new(), words.parts, 0.0, 0.0, measure)?;
        let left = match words.spot {
            WordSpot::Start(x) => x + size.left,
            WordSpot::Middle(x) => x - (size.right - size.left) / 2.0,
        };
        let ascent = size.high.max(ASCENT * space);
        let descent = (-size.low).max(DESCENT * space);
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
        let measure = TextSpace::new(space);
        let size = self.parts_from(&mut Canvas::new(), words.parts, 0.0, 0.0, measure)?;
        let base = match place.side {
            Side::Above => place.near + (-size.low).max(DESCENT * space),
            Side::Below => -place.near - size.high.max(ASCENT * space),
        };
        canvas.hide(words.is_hidden);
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
                start = all.right + gap - self.left_edge(part, measure)?;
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

    /// How far a part reaches to the left of where it starts, below 0; that is 0 for most
    fn left_edge(&self, part: &TextPart, measure: TextSpace) -> Option<f32> {
        if !can_reach_left(part) {
            return Some(0.0);
        }
        let size = self.part(&mut Canvas::new(), part, 0.0, 0.0, measure)?;
        Some(size.left)
    }

    fn part(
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
            TextKind::Circle => self.circled(canvas, part, x, base, measure, FRAME_GAP * larger),
            TextKind::Centered => {
                let size = self.parts_from(&mut Canvas::new(), parts, 0.0, 0.0, measure)?;
                let start = x - (size.left + size.right) / 2.0;
                self.parts_from(canvas, parts, start, base, measure)
            }
            TextKind::Parentheses => {
                let size = self.parts_from(canvas, parts, x, base, measure)?;
                Some(parenthesized(canvas, size, space * larger))
            }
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
        text(canvas, self.text_font(part), &part.words, x, base, space)
    }

    /// The first line is at `base`, and the others are under it: farther down when they are high
    fn column(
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
    fn framed(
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
    fn circled(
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
    fn sign(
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
    fn sized_glyph(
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
    fn note_in_words(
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

    fn text_font(&self, part: &TextPart) -> &dyn GlyphSource {
        match (part.is_bold, part.is_italic) {
            (false, false) => self.fonts.text.as_ref(),
            (true, false) => self.fonts.bold_text.as_ref(),
            (false, true) => self.fonts.italic_text.as_ref(),
            (true, true) => self.fonts.bold_italic_text.as_ref(),
        }
    }
}

const fn sign_glyph(sign: TextSign) -> Option<char> {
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
const fn is_centered(sign: TextSign) -> bool {
    matches!(sign, TextSign::Technique(_) | TextSign::Fermata)
}

/// Whether half of this sign is under the line that words stand on
const fn is_on_middle(sign: TextSign) -> bool {
    match sign {
        TextSign::Technique(technique) => !matches!(technique, Technique::Trill),
        _ => false,
    }
}

/// Whether this part, or one inside of it, can reach to the left of where it starts
fn can_reach_left(part: &TextPart) -> bool {
    match part.kind {
        TextKind::Centered | TextKind::Parentheses => return true,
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

/// Draws parentheses around words of this size, and returns the size with them
fn parenthesized(canvas: &mut Canvas, words: TextBox, space: f32) -> TextBox {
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
    is_hidden: bool,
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
            is_hidden: event.hides_texts,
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
                is_hidden: false,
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
