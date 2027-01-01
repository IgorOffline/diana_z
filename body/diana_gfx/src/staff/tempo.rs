//! Tempo marks, such as Allegro or a quarter note = 90, over the top staff

use std::collections::BTreeMap;

use diana_music::{Tempo, TextPart};

use super::Part;
use super::canvas::Canvas;
use super::event_box::{ChangeBox, highest};
use super::line::LineGroup;
use super::text::{LINE_SKIP, TextBox, TextSpace, text};
use crate::{Engraver, smufl};

/// The note of a mark is this much smaller than the font has it
const NOTE_SCALE: f32 = 0.75;
/// All in staff spaces: between a mark and what is under it
const CLEARANCE: f32 = 0.8;
/// From the middle of the note's head down to the line that the digits stand on
const DIGITS_UNDER_HEAD: f32 = 0.5;
/// Words that go down farther than a letter such as p need more room
const WORDS_UNDER_HEAD: f32 = 1.2;
const GAP: f32 = 0.5;
const DOT_GAP: f32 = 0.25;
const DIGIT_GAP: f32 = 0.08;
const EQUALS_WIDTH: f32 = 1.0;
const EQUALS_OPEN: f32 = 0.45;
const EQUALS_THICKNESS: f32 = 0.13;

/// The line between the two numbers of a range, and what is around it
const DASH_WIDTH: f32 = 0.85;
const DASH_GAP: f32 = 0.35;

const WORD_GAP: f32 = 0.7;

/// What starts at one place of the system that is being drawn: words, a tempo or both
struct Mark {
    x: f32,
    words: Option<Vec<TextPart>>,
    tempo: Option<Tempo>,
}

/// A part of a mark: its words, its note, or its number and what is around it
struct Piece {
    right: f32,
    low: f32,
    high: f32,
}

impl Piece {
    fn new(words: TextBox) -> Piece {
        Piece {
            right: words.right,
            low: words.low,
            high: words.high,
        }
    }
}

impl Engraver {
    /// Draws every tempo mark of this system, whichever staff it is written in, over the
    /// top staff, whose bottom line is at `staff`; `times` is where the time signatures are, as a
    /// tempo that starts together with one is over it; returns how high the marks reach, and None
    /// when a font has no such glyph; adds their room to the changes of the top staff
    pub(super) fn tempos(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        parts: &mut [Part],
        top_staff: usize,
        times: &BTreeMap<u32, f32>,
    ) -> Option<f32> {
        let space = lines.space;
        let mut reach = staff + lines.height();
        let mut drawn: Vec<Piece> = Vec::new();
        let mut boxes: Vec<ChangeBox> = Vec::new();
        for mark in marks(parts, times) {
            let mut right = mark.x;
            let mut low = DIGITS_UNDER_HEAD * space;
            for piece in self.tempo(&mut Canvas::new(), &mark, 0.0, space)? {
                right = right.max(piece.right);
                if piece.low < -WORDS_UNDER_HEAD * space {
                    low = low.max(-piece.low);
                }
            }
            let top = &parts[top_staff];
            let mut under = highest(&top.voices[0].boxes, &top.changes, mark.x, right)
                .max(staff + lines.height());
            for before in &drawn {
                if before.right > mark.x - GAP * space {
                    under = under.max(before.high);
                }
            }
            if let Some(tempo) = mark.tempo {
                let note = self.outline(smufl::tempo_note(tempo.beat.duration))?;
                low = low.max(-NOTE_SCALE * note.bounds.y_min);
            }
            let y = under + CLEARANCE * space + low;
            let mut high = y;
            for piece in self.tempo(canvas, &mark, y, space)? {
                high = high.max(piece.high);
                drawn.push(piece);
            }
            reach = reach.max(high);
            boxes.push(ChangeBox {
                left: mark.x,
                right,
                low: under,
                high,
            });
        }
        parts[top_staff].changes.append(&mut boxes);
        Some(reach)
    }

    /// Draws one mark, with the head of its note at `y`, or where that would be; a tempo after
    /// words is in parentheses
    fn tempo(&self, canvas: &mut Canvas, mark: &Mark, y: f32, space: f32) -> Option<Vec<Piece>> {
        let base = y - DIGITS_UNDER_HEAD * space;
        let mut pieces: Vec<Piece> = Vec::new();
        let plain = self.fonts.text.as_ref();
        let mut x = mark.x;
        if let Some(words) = &mark.words {
            let measure = TextSpace {
                space,
                line_skip: LINE_SKIP,
            };
            let size = self.parts(canvas, words, x, base, measure)?;
            x = size.right;
            pieces.push(Piece::new(size));
        }
        let tempo = match mark.tempo {
            Some(tempo) => tempo,
            None => return Some(pieces),
        };
        if mark.words.is_some() {
            let open = text(canvas, plain, "(", x + WORD_GAP * space, base, space)?;
            x = open.right;
            pieces.push(Piece::new(open));
        }
        pieces.extend(self.speed(canvas, tempo, x, y, space)?);
        if mark.words.is_some() {
            let x = pieces[pieces.len() - 1].right;
            pieces.push(Piece::new(text(canvas, plain, ")", x, base, space)?));
        }
        Some(pieces)
    }

    /// Draws a note, a = and a number or a range of them from `x`, with the head of the note at `y`
    fn speed(
        &self,
        canvas: &mut Canvas,
        tempo: Tempo,
        x: f32,
        y: f32,
        space: f32,
    ) -> Option<[Piece; 2]> {
        let note = smufl::tempo_note(tempo.beat.duration);
        let mut end = x + canvas.scaled_glyph(self, note, x, y, NOTE_SCALE)?;
        let note = Piece {
            right: end,
            low: y,
            high: y + NOTE_SCALE * self.outline(note)?.bounds.y_max,
        };
        for _ in 0..tempo.beat.dots {
            let dot_x = end + DOT_GAP * space;
            end = dot_x + canvas.scaled_glyph(self, smufl::TEMPO_DOT, dot_x, y, NOTE_SCALE)?;
        }

        let base = y - DIGITS_UNDER_HEAD * space;
        let digits = smufl::small_digits(tempo.per_minute);
        let digit_height = self.outline(digits[0])?.bounds.y_max;
        let middle = base + digit_height / 2.0;
        let equals = end + GAP * space;
        end = equals + EQUALS_WIDTH * space;
        for line in [
            middle - EQUALS_OPEN / 2.0 * space,
            middle + EQUALS_OPEN / 2.0 * space,
        ] {
            canvas.line(equals, end, line, EQUALS_THICKNESS * space);
        }

        end += GAP * space;
        end = self.digits(canvas, digits, end, base, space)?;
        if tempo.is_range() {
            let dash = end + DASH_GAP * space;
            end = dash + DASH_WIDTH * space;
            canvas.line(dash, end, middle, EQUALS_THICKNESS * space);
            end += DASH_GAP * space;
            let fastest = smufl::small_digits(tempo.fastest);
            end = self.digits(canvas, fastest, end, base, space)?;
        }
        let number = Piece {
            right: end,
            low: base,
            high: base + digit_height,
        };
        Some([note, number])
    }

    /// Draws a number from `x`, and returns where it ends
    fn digits(
        &self,
        canvas: &mut Canvas,
        digits: Vec<char>,
        x: f32,
        base: f32,
        space: f32,
    ) -> Option<f32> {
        let mut end = x;
        for digit in digits {
            end += canvas.glyph(self, digit, end, base)? + DIGIT_GAP * space;
        }
        Some(end - DIGIT_GAP * space)
    }
}

/// The marks of all parts from left to right, those at the same place only once
fn marks(parts: &[Part], times: &BTreeMap<u32, f32>) -> Vec<Mark> {
    let mut marks: Vec<Mark> = Vec::new();
    for part in parts {
        for voice in &part.voices {
            let mut last_column = f32::NEG_INFINITY;
            for event in &voice.boxes {
                let column = event.column_x();
                if event.tempo.is_some() || event.tempo_words.is_some() {
                    let mut x = column;
                    for &time in times.values() {
                        if last_column < time && time < column {
                            x = time;
                        }
                    }
                    marks.push(Mark {
                        x,
                        words: event.tempo_words.clone(),
                        tempo: event.tempo,
                    });
                }
                last_column = column;
            }
        }
    }
    marks.sort_by(|mark, other| mark.x.total_cmp(&other.x));
    marks.dedup_by(|mark, before| mark.x == before.x);
    marks
}
