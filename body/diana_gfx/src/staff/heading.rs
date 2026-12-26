//! What is written around the music: the title and the composer over it, and in front of its lines
//! the names of the instruments and the numbers of the bars

use diana_glyph_spi::GlyphSource;
use diana_music::{Bar, InstrumentName, Meter, Score};

use super::System;
use super::canvas::Canvas;
use super::text::{TextBox, text};
use crate::Engraver;

/// How much larger than other words the title is, and how much smaller the number of a bar
const TITLE_SCALE: f32 = 1.59;
const NUMBER_SCALE: f32 = 0.8;
/// All in staff spaces: between the music and the lowest of the words over it
const OVER_MUSIC: f32 = 0.5;
/// Between the title and the composer
const TITLE_GAP: f32 = 0.8;
/// How far letters reach under the line they stand on
const DESCENT: f32 = 0.5;
/// Between names and the staves, or the brace in front of them
const NAME_GAP: f32 = 0.35;
/// Between the name of a piano and the one of the staff in its middle
const BETWEEN_NAMES: f32 = 0.8;
/// Between the top line and the number of a bar
const OVER_TOP_LINE: f32 = 1.0;

/// The names in front of the staves
pub(super) struct NameColumn {
    /// By the place of their staff
    staves: Vec<InstrumentName>,
    pianos: Vec<PianoName>,
}

/// The name for all staves of a piano
struct PianoName {
    first: usize,
    last: usize,
    name: InstrumentName,
}

/// A name of this system
struct Name<'a> {
    words: &'a str,
    /// Its middle
    height: f32,
    is_beside_another: bool,
    size: TextBox,
}

impl NameColumn {
    pub(super) fn of(score: &Score) -> NameColumn {
        let mut names = NameColumn {
            staves: Vec::new(),
            pianos: Vec::new(),
        };
        for staff in &score.staves {
            names.staves.push(staff.name.clone());
        }
        for piano in &score.pianos {
            names.pianos.push(PianoName {
                first: piano.first,
                last: piano.last,
                name: piano.name.clone(),
            });
        }
        names
    }
}

/// The full name in the first system, and the short one in all others
fn words_in(name: &InstrumentName, system: usize) -> Option<&str> {
    if system == 0 {
        name.full.as_deref()
    } else {
        name.short.as_deref()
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
    /// Draws the title over the middle of the music and the composer at its right end, over all
    /// that is drawn already; None when a font does not have one of their letters
    ///
    /// `music_right` is where the music ends, or the page does
    pub(super) fn heading(
        &self,
        canvas: &mut Canvas,
        score: &Score,
        space: f32,
        music_right: f32,
    ) -> Option<()> {
        if let Some(composer) = &score.composer {
            let font = self.fonts.text.as_ref();
            let size = size_of(font, composer, space)?;
            // It may be wider than the music
            let left = (music_right - size.right).max(0.0);
            let descent = (-size.low).max(DESCENT * space);
            let base = canvas.top() + OVER_MUSIC * space + descent;
            text(canvas, font, composer, left, base, space)?;
        }
        if let Some(title) = &score.title {
            let font = self.fonts.bold_text.as_ref();
            let letters = TITLE_SCALE * space;
            let size = size_of(font, title, letters)?;
            let gap = if score.composer.is_some() {
                TITLE_GAP
            } else {
                OVER_MUSIC
            };
            let base = canvas.top() + gap * space - size.low;
            let left = (music_right - size.right) / 2.0;
            text(canvas, font, title, left, base, letters)?;
        }
        Some(())
    }

    /// Draws the number of a page over all that is drawn already, on the outer side when the pages
    /// are bound as a book: at the left of even pages, and at the right of odd ones
    pub(super) fn page_number(
        &self,
        canvas: &mut Canvas,
        number: usize,
        space: f32,
        page_right: f32,
    ) -> Option<()> {
        let font = self.fonts.text.as_ref();
        let digits = number.to_string();
        let size = size_of(font, &digits, space)?;
        let left = if number.is_multiple_of(2) {
            0.0
        } else {
            page_right - size.right
        };
        let base = canvas.top() + TITLE_GAP * space - size.low;
        text(canvas, font, &digits, left, base, space)?;
        Some(())
    }

    /// Draws the number of the first bar of this system over the start of its top staff; the 1 is
    /// left out, and so is one that started in the system before
    pub(super) fn bar_number(&self, canvas: &mut Canvas, system: &System) -> Option<()> {
        if system.bar_number <= 1 || system.bars_go_on.contains(&system.start) {
            return Some(());
        }
        let font = self.fonts.text.as_ref();
        let digits = system.bar_number.to_string();
        let letters = NUMBER_SCALE * system.lines.space;
        let size = size_of(font, &digits, letters)?;
        let top_line = system.staves[0] + system.lines.height();
        let base = top_line + OVER_TOP_LINE * system.lines.space - size.low;
        text(canvas, font, &digits, -size.right, base, letters)?;
        Some(())
    }

    /// Draws the names of this system, which end in front of `right`: each is as high as the
    /// middle of its staff or of all staves of its piano; the full names are centered under each
    /// other
    pub(super) fn names(
        &self,
        canvas: &mut Canvas,
        system: &System,
        names: &NameColumn,
        right: f32,
    ) -> Option<()> {
        let lines = system.lines;
        let space = lines.space;
        let font = self.fonts.text.as_ref();
        let mut found: Vec<Name> = Vec::new();
        for (staff, name) in names.staves.iter().enumerate() {
            if let Some(words) = words_in(name, system.index) {
                found.push(Name {
                    words,
                    height: system.staves[staff] + lines.height() / 2.0,
                    is_beside_another: false,
                    size: size_of(font, words, space)?,
                });
            }
        }
        let mut width = 0.0_f32;
        for name in &found {
            width = width.max(name.size.right);
        }
        for piano in &names.pianos {
            if let Some(words) = words_in(&piano.name, system.index) {
                let ends = system.staves[piano.first] + lines.height() + system.staves[piano.last];
                let height = ends / 2.0;
                let is_near = |name: &Name| (name.height - height).abs() < lines.height() / 2.0;
                let is_beside_another = found.iter().any(is_near);
                let size = size_of(font, words, space)?;
                if !is_beside_another {
                    width = width.max(size.right);
                }
                found.push(Name {
                    words,
                    height,
                    is_beside_another,
                    size,
                });
            }
        }
        for name in &found {
            let mut left = right - NAME_GAP * space - name.size.right;
            if name.is_beside_another {
                left -= width + BETWEEN_NAMES * space;
            } else if system.index == 0 {
                left -= (width - name.size.right) / 2.0;
            }
            let base = name.height - (name.size.low + name.size.high) / 2.0;
            text(canvas, font, name.words, left, base, space)?;
        }
        Some(())
    }
}

/// The room of these words when they start at 0
fn size_of(font: &dyn GlyphSource, words: &str, space: f32) -> Option<TextBox> {
    text(&mut Canvas::new(), font, words, 0.0, 0.0, space)
}
