//! The names of chords over a staff, such as Dm⁷ or C/E, on one line over all else that is there

use diana_music::{Accidental, ChordName, ChordRaised, ChordSign, Event, Letter};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, highest};
use super::line::LineGroup;
use super::part::Part;
use super::text::{TextBox, sized_text};
use crate::{Engraver, smufl};

/// All in staff spaces: between the names and what is under them, and the size of their letters
const CLEARANCE: f32 = 1.0;
const LETTER_SIZE: f32 = 2.6;
/// How far a tall letter reaches over the line it stands on, and a p under it
const ASCENT: f32 = 1.9;
const DESCENT: f32 = 0.6;
/// What is after the root is smaller, and higher
const RAISED_SIZE: f32 = 1.8;
const RAISED_BY: f32 = 1.0;
/// Of the music font: an accidental, and a sign such as the triangle of a major seventh
const ACCIDENTAL_SCALE: f32 = 0.8;
const SIGN_SCALE: f32 = 0.5;
const ACCIDENTAL_RAISED_BY: f32 = 0.7;
const GAP: f32 = 0.15;
/// Between a name and the next one
pub(super) const NAME_GAP: f32 = 0.8;

impl Engraver {
    /// How wide a chord name is
    pub(super) fn chord_name_width(&self, lines: LineGroup, name: &ChordName) -> Option<f32> {
        Some(
            self.chord_name(&mut Canvas::new(), lines, name, 0.0, 0.0)?
                .right,
        )
    }

    /// Draws the chord names of the staff whose bottom line is at `staff`, over all that is
    /// there in this system up to `end`, and adds their room to `room`
    pub(super) fn chord_names(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        part: &Part,
        room: &mut Vec<ChangeBox>,
        end: f32,
    ) -> Option<()> {
        let space = lines.space;
        let Some(main) = part.voices.first() else {
            return Some(());
        };
        if main.boxes.iter().all(|each| each.chord_name.is_none()) {
            return Some(());
        }
        let mut under = (staff + lines.height()).max(highest(&[], room, 0.0, end));
        for voice in &part.voices {
            under = under.max(highest(&voice.boxes, &[], 0.0, end));
        }
        let bottom = under + CLEARANCE * space;
        let base = bottom + DESCENT * space;
        for event in &main.boxes {
            if let Some(name) = &event.chord_name {
                self.chord_name(canvas, lines, name, event.head_left, base)?;
            }
        }
        room.push(ChangeBox {
            left: 0.0,
            right: end,
            low: bottom,
            high: base + ASCENT * space,
        });
        Some(())
    }

    /// Draws a chord name from `x`, on a line at `base`
    fn chord_name(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        name: &ChordName,
        x: f32,
        base: f32,
    ) -> Option<TextBox> {
        let space = lines.space;
        let font = self.fonts.text.as_ref();
        let Some((letter, accidental)) = name.root else {
            return sized_text(canvas, font, "N.C.", x, base, space, LETTER_SIZE);
        };
        let mut right = self.note_name(canvas, lines, letter, accidental, x, base)?;
        if !name.quality.is_empty() {
            right = sized_text(canvas, font, &name.quality, right, base, space, LETTER_SIZE)?.right;
        }
        let raised = base + RAISED_BY * space;
        for (index, each) in name.raised.iter().enumerate() {
            if index > 0 {
                right += 2.0 * GAP * space;
            }
            right = match each {
                ChordRaised::Words(words) => {
                    sized_text(canvas, font, words, right, raised, space, RAISED_SIZE)?.right
                }
                ChordRaised::Sign(sign) => {
                    let glyph = sign_glyph(*sign);
                    let left = right + GAP * space;
                    left + canvas.scaled_glyph(self, glyph, left, raised, SIGN_SCALE)?
                }
            };
        }
        if let Some((letter, accidental)) = name.bass {
            right = sized_text(canvas, font, "/", right, base, space, LETTER_SIZE)?.right;
            right = self.note_name(canvas, lines, letter, accidental, right, base)?;
        }
        Some(TextBox {
            right,
            low: base - DESCENT * space,
            high: base + ASCENT * space,
        })
    }

    /// A letter such as F, with its accidental after it; returns where it ends
    fn note_name(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        letter: Letter,
        accidental: Accidental,
        x: f32,
        base: f32,
    ) -> Option<f32> {
        let space = lines.space;
        let font = self.fonts.text.as_ref();
        let letter = format!("{letter:?}");
        let right = sized_text(canvas, font, &letter, x, base, space, LETTER_SIZE)?.right;
        let Some(glyph) = accidental_glyph(accidental) else {
            return Some(right);
        };
        let left = right + GAP * space;
        let y = base + ACCIDENTAL_RAISED_BY * space;
        Some(left + canvas.scaled_glyph(self, glyph, left, y, ACCIDENTAL_SCALE)? + GAP * space)
    }
}

const fn accidental_glyph(accidental: Accidental) -> Option<char> {
    match accidental {
        Accidental::Natural => None,
        Accidental::Flat => Some(smufl::FLAT),
        Accidental::Sharp => Some(smufl::SHARP),
        Accidental::DoubleFlat => Some(smufl::DOUBLE_FLAT),
        Accidental::DoubleSharp => Some(smufl::DOUBLE_SHARP),
    }
}

const fn sign_glyph(sign: ChordSign) -> char {
    match sign {
        ChordSign::Diminished => smufl::CHORD_DIMINISHED,
        ChordSign::HalfDiminished => smufl::CHORD_HALF_DIMINISHED,
        ChordSign::MajorSeventh => smufl::CHORD_MAJOR_SEVENTH,
    }
}

/// The events of a staff with the names of the chords over it, each on the event that starts
/// where its chord does; one that starts where no event does is left out
pub(super) fn with_chord_names(events: &[Event], chords: &[Event]) -> Vec<Event> {
    let mut named: Vec<Event> = Vec::new();
    let mut at = 0;
    let mut chord_at = 0;
    let mut next = 0;
    for event in events {
        while next < chords.len() && chord_at < at {
            chord_at += chords[next].ticks();
            next += 1;
        }
        let mut event = event.clone();
        if next < chords.len()
            && chord_at == at
            && let Some(name) = chords[next].chord_name()
        {
            event = event.with_chord_name(name.clone());
        }
        at += event.ticks();
        named.push(event);
    }
    named
}
