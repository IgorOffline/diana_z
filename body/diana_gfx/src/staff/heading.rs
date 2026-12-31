//! What is written around the music: the title, the composer and so on over it, a copyright under
//! it, and in front of its lines the names of the instruments and the numbers of the bars

use diana_glyph_spi::GlyphSource;
use diana_music::{Bar, Heading, InstrumentName, Meter, Score, TextPart};

use super::System;
use super::canvas::Canvas;
use super::group::StaffRange;
use super::line::LineGroup;
use super::sign_look::Look;
use super::text::{TextBox, TextSpace, text};
use crate::Engraver;

/// How much larger than other words the title is, the subtitle and the instrument, and how much
/// smaller the line under them and the number of a bar
const TITLE_SCALE: f32 = 1.59;
const LARGE_SCALE: f32 = 1.12;
const SMALL_SCALE: f32 = 0.89;
const NUMBER_SCALE: f32 = 0.8;
/// All in staff spaces: between the music and the lowest of the words over it
const OVER_MUSIC: f32 = 0.5;
const ROW_GAP: f32 = 0.8;
/// Between words next to each other
const WORDS_GAP: f32 = 2.0;
/// How far letters reach over the line they stand on, and under it; so lines are as far apart
/// whatever their letters are
const ASCENT: f32 = 1.6;
const DESCENT: f32 = 0.5;
const NAME_GAP: f32 = 0.35;
const BETWEEN_NAMES: f32 = 0.8;
const OVER_TOP_LINE: f32 = 1.0;
/// The same with the end of a bracket there
const OVER_BRACKET: f32 = 1.6;

/// Words on a line of their own, or on one with others
struct Line<'a> {
    words: &'a str,
    font: &'a dyn GlyphSource,
    /// How much larger than other words they are
    scale: f32,
}

impl<'a> Line<'a> {
    fn of(words: &'a Option<String>, font: &'a dyn GlyphSource, scale: f32) -> Option<Line<'a>> {
        let words = words.as_deref()?;
        Some(Line { words, font, scale })
    }

    /// With at least as much room over and under it as most letters need
    fn size(&self, space: f32) -> Option<TextBox> {
        let size = size_of(self.font, self.words, self.scale * space)?;
        Some(TextBox {
            left: size.left,
            right: size.right,
            low: size.low.min(-DESCENT * self.scale * space),
            high: size.high.max(ASCENT * self.scale * space),
        })
    }

    fn draw(&self, canvas: &mut Canvas, x: f32, base: f32, space: f32) -> Option<()> {
        text(canvas, self.font, self.words, x, base, self.scale * space)?;
        Some(())
    }
}

/// Up to three words that stand on the same line: at the left end, in the middle and up to the
/// right end
struct Row<'a> {
    left: Option<Line<'a>>,
    middle: Option<Line<'a>>,
    right: Option<Line<'a>>,
}

impl<'a> Row<'a> {
    fn of_middle(middle: Option<Line<'a>>) -> Row<'a> {
        Row {
            left: None,
            middle,
            right: None,
        }
    }

    fn is_empty(&self) -> bool {
        self.left.is_none() && self.middle.is_none() && self.right.is_none()
    }

    /// How much room the words need next to each other, with those in the middle still there
    fn width(&self, space: f32) -> Option<f32> {
        let gap = WORDS_GAP * space;
        let left = width_of(&self.left, space)?;
        let right = width_of(&self.right, space)?;
        if self.middle.is_some() {
            let middle = width_of(&self.middle, space)?;
            let side = left.max(right);
            return Some(if side > 0.0 {
                middle + 2.0 * (side + gap)
            } else {
                middle
            });
        }
        Some(if left > 0.0 && right > 0.0 {
            left + gap + right
        } else {
            left + right
        })
    }

    /// Draws the words over `bottom`
    fn draw(&self, canvas: &mut Canvas, bottom: f32, space: f32, width: f32) -> Option<()> {
        let mut low = 0.0_f32;
        for line in [&self.left, &self.middle, &self.right]
            .into_iter()
            .flatten()
        {
            low = low.min(line.size(space)?.low);
        }
        let base = bottom - low;
        if let Some(line) = &self.left {
            line.draw(canvas, 0.0, base, space)?;
        }
        if let Some(line) = &self.middle {
            let left = (width - line.size(space)?.right) / 2.0;
            line.draw(canvas, left, base, space)?;
        }
        if let Some(line) = &self.right {
            let left = (width - line.size(space)?.right).max(0.0);
            line.draw(canvas, left, base, space)?;
        }
        Some(())
    }
}

/// 0 without a line
fn width_of(line: &Option<Line>, space: f32) -> Option<f32> {
    match line {
        Some(line) => Some(line.size(space)?.right),
        None => Some(0.0),
    }
}

/// The words at the foot of a page, from the top down
pub(super) fn foot_words(heading: &Heading, is_first: bool, is_last: bool) -> Vec<&str> {
    let mut words = Vec::new();
    if is_first && let Some(copyright) = &heading.copyright {
        words.push(copyright.as_str());
    }
    if is_last && let Some(tagline) = &heading.tagline {
        words.push(tagline.as_str());
    }
    words
}

pub(super) struct NameColumn {
    staves: Vec<InstrumentName>,
    /// Those of the pianos, and then those of the groups
    joined: Vec<JoinedName>,
    /// The tick that the music starts at, which is later than the first bar when that is a pickup
    music_start: u32,
}

struct JoinedName {
    first: usize,
    last: usize,
    name: InstrumentName,
}

struct Name<'a> {
    words: &'a [TextPart],
    /// Where the middle of its words is
    height: f32,
    /// How many columns of names are between it and the staves
    column: usize,
    size: TextBox,
}

impl Name<'_> {
    /// Whether the words of both would be over each other in the same column
    fn is_as_high_as(&self, height: f32, size: &TextBox, lines: LineGroup) -> bool {
        let apart = (self.height - height).abs();
        let half = (self.size.high - self.size.low + size.high - size.low) / 2.0;
        apart < half.max(lines.height() / 2.0)
    }
}

impl NameColumn {
    pub(super) fn of(score: &Score, music_start: u32) -> NameColumn {
        let mut names = NameColumn {
            staves: Vec::new(),
            joined: Vec::new(),
            music_start,
        };
        for staff in &score.staves {
            names.staves.push(staff.name.clone());
        }
        for piano in &score.pianos {
            names.joined.push(JoinedName {
                first: piano.first,
                last: piano.last,
                name: piano.name.clone(),
            });
        }
        for group in &score.groups {
            names.joined.push(JoinedName {
                first: group.first,
                last: group.last,
                name: group.name.clone(),
            });
        }
        names
    }

    /// The full name in the first system, and the short one of its place in the music in all
    /// others; None without any words
    fn words_in<'a>(&self, name: &'a InstrumentName, system: &System) -> Option<&'a [TextPart]> {
        let words = if system.index == 0 {
            &name.full
        } else {
            name.short_at(system.start - self.music_start)
        };
        if words.is_empty() { None } else { Some(words) }
    }
}

/// How many of these bars of this meter have a number
pub(super) fn count_bars(bars: &[Bar], meter: &Meter) -> usize {
    let mut count = 0;
    for bar in bars {
        if meter.is_numbered(bar) {
            count += 1;
        }
    }
    count
}

impl Engraver {
    /// Draws the title and all other words over the music, over all that is drawn already; None
    /// when a font does not have one of their letters
    ///
    /// `music_right` is where the music ends, or the page does; words next to each other that need
    /// more room than that go on to the right
    pub(super) fn heading(
        &self,
        canvas: &mut Canvas,
        heading: &Heading,
        space: f32,
        music_right: f32,
    ) -> Option<()> {
        let plain = self.fonts.text.as_ref();
        let bold = self.fonts.bold_text.as_ref();
        // From the bottom up
        let rows = [
            Row {
                left: Line::of(&heading.piece, plain, 1.0),
                middle: None,
                right: Line::of(&heading.opus, plain, 1.0),
            },
            Row {
                left: Line::of(&heading.meter, plain, 1.0),
                middle: None,
                right: Line::of(&heading.arranger, plain, 1.0),
            },
            Row {
                left: Line::of(&heading.poet, plain, 1.0),
                middle: Line::of(&heading.instrument, bold, LARGE_SCALE),
                right: Line::of(&heading.composer, plain, 1.0),
            },
            Row::of_middle(Line::of(&heading.subsubtitle, bold, SMALL_SCALE)),
            Row::of_middle(Line::of(&heading.subtitle, bold, LARGE_SCALE)),
            Row::of_middle(Line::of(&heading.title, bold, TITLE_SCALE)),
            Row::of_middle(Line::of(&heading.dedication, plain, 1.0)),
        ];
        let mut width = music_right;
        for row in &rows {
            width = width.max(row.width(space)?);
        }
        let mut gap = OVER_MUSIC;
        for row in &rows {
            if !row.is_empty() {
                row.draw(canvas, canvas.top() + gap * space, space, width)?;
                gap = ROW_GAP;
            }
        }
        Some(())
    }

    /// Draws the number of a page over all that is drawn already, on the outer side when the pages
    /// are bound as a book: at the left of even pages, and at the right of odd ones; the instrument
    /// is in the middle
    pub(super) fn page_number(
        &self,
        canvas: &mut Canvas,
        number: usize,
        heading: &Heading,
        space: f32,
        page_right: f32,
    ) -> Option<()> {
        let font = self.fonts.text.as_ref();
        let digits = Some(number.to_string());
        let mut row = Row::of_middle(Line::of(&heading.instrument, font, 1.0));
        if number.is_multiple_of(2) {
            row.left = Line::of(&digits, font, 1.0);
        } else {
            row.right = Line::of(&digits, font, 1.0);
        }
        row.draw(canvas, canvas.top() + ROW_GAP * space, space, page_right)
    }

    /// How much room these words at the foot of a page need, with the gap over them
    pub(super) fn foot_height(&self, words: &[&str], space: f32) -> Option<f32> {
        let mut height = 0.0;
        for words in words {
            let line = Line {
                words,
                font: self.fonts.text.as_ref(),
                scale: 1.0,
            };
            let size = line.size(space)?;
            height += ROW_GAP * space + size.high - size.low;
        }
        Some(height)
    }

    /// Draws these words under each other, from `top` down, in the middle of the page
    pub(super) fn foot(
        &self,
        canvas: &mut Canvas,
        words: &[&str],
        top: f32,
        space: f32,
        page_right: f32,
    ) -> Option<()> {
        let mut top = top;
        for words in words {
            let line = Line {
                words,
                font: self.fonts.text.as_ref(),
                scale: 1.0,
            };
            let size = line.size(space)?;
            let base = top - ROW_GAP * space - size.high;
            line.draw(canvas, (page_right - size.right) / 2.0, base, space)?;
            top = base + size.low;
        }
        Some(())
    }

    /// Draws the number of the first bar of this system over the start of its top staff; the 1 is
    /// left out, and so is one that started in the system before
    pub(super) fn bar_number(&self, canvas: &mut Canvas, system: &System) -> Option<()> {
        let is_shown = system.looks.of_number_at(system.start) == Look::Shown;
        let is_first = system.bar_number <= 1;
        if is_first || !is_shown || system.bars_go_on.contains(&system.start) {
            return Some(());
        }
        let font = self.fonts.text.as_ref();
        let digits = system.bar_number.to_string();
        let letters = NUMBER_SCALE * system.lines.space;
        let size = size_of(font, &digits, letters)?;
        let top_line = system.top_line(system.top());
        let over = if system
            .groups
            .at_start(system)
            .starts_with_bracket(system.top())
        {
            OVER_BRACKET
        } else {
            OVER_TOP_LINE
        };
        let base = top_line + over * system.lines.space - size.low;
        text(canvas, font, &digits, -size.right, base, letters)?;
        Some(())
    }

    /// Draws the names of this system, which end in front of `right`: each is as high as the
    /// middle of its staff, or of all staves of its piano or group; the full names are centered
    /// under each other, and one as high as another is in front of that one
    pub(super) fn names(
        &self,
        canvas: &mut Canvas,
        system: &System,
        names: &NameColumn,
        right: f32,
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let mut found: Vec<Name> = Vec::new();
        for (staff, name) in names.staves.iter().enumerate() {
            if system.lines_of(staff).is_row() {
                continue;
            }
            if let Some(words) = names.words_in(name, system) {
                found.push(Name {
                    words,
                    height: system.staves[staff] + system.lines_of(staff).height() / 2.0,
                    column: 0,
                    size: self.name_size(words, space)?,
                });
            }
        }
        for joined in &names.joined {
            let range = StaffRange {
                first: joined.first,
                last: joined.last,
            };
            let Some(range) = system.without_rows(range) else {
                continue;
            };
            if let Some(words) = names.words_in(&joined.name, system) {
                let top = system.top_line(range.first);
                let height = (top + system.staves[range.last]) / 2.0;
                let size = self.name_size(words, space)?;
                let mut column = 0;
                for name in &found {
                    if name.is_as_high_as(height, &size, lines) {
                        column = column.max(name.column + 1);
                    }
                }
                found.push(Name {
                    words,
                    height,
                    column,
                    size,
                });
            }
        }
        let mut widths = vec![0.0_f32; names.joined.len() + 1];
        for name in &found {
            widths[name.column] = widths[name.column].max(name.size.right);
        }
        for name in &found {
            let mut left = right - NAME_GAP * space - name.size.right;
            for width in &widths[..name.column] {
                left -= width + BETWEEN_NAMES * space;
            }
            if system.index == 0 {
                left -= (widths[name.column] - name.size.right) / 2.0;
            }
            let base = name.height - (name.size.low + name.size.high) / 2.0;
            self.parts(canvas, name.words, left, base, TextSpace::new(space))?;
        }
        Some(())
    }

    fn name_size(&self, words: &[TextPart], space: f32) -> Option<TextBox> {
        self.parts(&mut Canvas::new(), words, 0.0, 0.0, TextSpace::new(space))
    }
}

fn size_of(font: &dyn GlyphSource, words: &str, space: f32) -> Option<TextBox> {
    text(&mut Canvas::new(), font, words, 0.0, 0.0, space)
}
