//! The fingers that pluck the notes of a guitar, as letters: after the heads, or over and under
//! them

use diana_music::{Event, Sign};

use super::canvas::Canvas;
use super::layout::{Head, Layout};
use super::line::LineGroup;
use super::note::Spot;
use super::size::scale_of;
use super::text::sized_text;
use crate::Engraver;

/// All in staff spaces
const LETTER_SIZE: f32 = 1.5;
/// Between a note and its letter, and the letter and what is after it
const GAP: f32 = 0.35;
const LETTER_GAP: f32 = 0.1;
/// How far the line that a letter stands on is under the middle of its head
const DROP: f32 = 0.35;
/// The letters of heads that are not this many staff positions apart are side by side
const LETTER_HEIGHT: i32 = 2;

/// A letter after a head
pub(super) struct PluckLetter {
    finger: u8,
    position: i32,
    /// From its column
    x: f32,
    width: f32,
}

/// The letters of one note or chord, all from its column
pub(super) struct PluckGroup {
    letters: Vec<PluckLetter>,
    /// Smaller than 1 at small notes
    scale: f32,
    /// Where the first of them may start
    start: f32,
    /// How far they and the gap after them reach: 0 without any
    pub(super) end: f32,
}

impl PluckGroup {
    /// Puts each letter as far to the left as it can be, but after `start` and beside those that
    /// are `placed`, which are from the column `x` to the left of this one, and adds it to them
    fn place(&mut self, space: f32, x: f32, start: f32, placed: &mut Vec<PluckLetter>) {
        for letter in &mut self.letters {
            letter.x = start;
            while let Some(other) = placed.iter().find(|other| {
                (other.position - letter.position).abs() < LETTER_HEIGHT
                    && other.x < x + letter.x + letter.width
                    && other.x + other.width > x + letter.x
            }) {
                letter.x = other.x + other.width + LETTER_GAP * space - x;
            }
            self.end = self.end.max(letter.x + letter.width + GAP * space);
            placed.push(PluckLetter {
                x: x + letter.x,
                ..*letter
            });
        }
    }
}

/// 1 is the thumb: pulgar, indice, medio, anular, and x for the little finger
fn letter(finger: u8) -> &'static str {
    match finger {
        1 => "p",
        2 => "i",
        3 => "m",
        4 => "a",
        _ => "x",
    }
}

impl Engraver {
    /// The letters after these heads, which end at `heads_end` with all that belongs to them;
    /// None when the font has no such letter
    pub(super) fn plucks(
        &self,
        lines: LineGroup,
        event: &Event,
        heads: &[Head],
        heads_end: f32,
    ) -> Option<PluckGroup> {
        let scale = scale_of(event);
        let mut letters: Vec<PluckLetter> = Vec::new();
        for head in heads {
            for each in event.note_plucks() {
                if event.pitches()[each.note] == head.pitch
                    && event.side(Sign::NotePluck(each.note)).is_none()
                {
                    letters.push(PluckLetter {
                        finger: each.finger,
                        position: head.position,
                        x: 0.0,
                        width: self.pluck_size(scale * lines.space, each.finger)?.0,
                    });
                }
            }
        }
        let start = heads_end + GAP * lines.space;
        let mut group = PluckGroup {
            letters,
            scale,
            start,
            end: 0.0,
        };
        group.place(lines.space, 0.0, start, &mut Vec::new());
        Some(group)
    }

    /// Puts the letters of all voices after the heads and dots of all of them
    pub(super) fn place_shared_plucks(
        &self,
        lines: LineGroup,
        notes: &mut [&mut Layout],
    ) -> Option<()> {
        let mut heads_end = 0.0_f32;
        for note in notes.iter() {
            let dots_end = self.dots_end(lines, &note.placed.event, note.dots_left);
            heads_end = heads_end.max(note.x + dots_end.unwrap_or(note.dots_left));
        }
        let mut placed: Vec<PluckLetter> = Vec::new();
        for note in notes {
            let start = note
                .plucks
                .start
                .max(heads_end + GAP * lines.space - note.x);
            let end = note.plucks.end;
            note.plucks.place(lines.space, note.x, start, &mut placed);
            // What is after the letters moves with them
            note.marks_end += note.plucks.end - end;
        }
        Some(())
    }

    /// Those after the heads of a note at `at`, `scale` times as large for a grace note
    pub(super) fn draw_plucks(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        plucks: &PluckGroup,
        at: Spot,
        scale: f32,
    ) -> Option<()> {
        let space = scale * plucks.scale * lines.space;
        for each in &plucks.letters {
            let base = lines.y(at.staff, each.position) - DROP * space;
            let x = at.x + scale * each.x;
            self.pluck_letter(canvas, space, each.finger, (x, base))?;
        }
        Some(())
    }

    /// How wide and high its letter is
    pub(super) fn pluck_size(&self, space: f32, finger: u8) -> Option<(f32, f32)> {
        let size = self.pluck_letter(&mut Canvas::new(), space, finger, (0.0, 0.0))?;
        Some((size.0, size.1 - size.2))
    }

    /// Draws one whose lower left corner is there
    pub(super) fn pluck_over_or_under(
        &self,
        canvas: &mut Canvas,
        space: f32,
        finger: u8,
        (left, bottom): (f32, f32),
    ) -> Option<()> {
        let (_, _, low) = self.pluck_letter(&mut Canvas::new(), space, finger, (0.0, 0.0))?;
        self.pluck_letter(canvas, space, finger, (left, bottom - low))?;
        Some(())
    }

    /// Draws one from `x`, on a line at `base`; returns where it ends, and how high and how low
    /// it reaches
    fn pluck_letter(
        &self,
        canvas: &mut Canvas,
        space: f32,
        finger: u8,
        (x, base): (f32, f32),
    ) -> Option<(f32, f32, f32)> {
        let font = self.fonts.italic_text.as_ref();
        let words = letter(finger);
        let drawn = sized_text(canvas, font, words, x, base, space, LETTER_SIZE)?;
        Some((drawn.right, drawn.high, drawn.low))
    }
}
