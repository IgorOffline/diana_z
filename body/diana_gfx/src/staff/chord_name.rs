//! The names of chords, such as Dm⁷ or C/E, or grids that show where their fingers go, in lines
//! over all else that is at a staff, or under it

use diana_music::{Accidental, ChordLabel, ChordName, ChordRaised, ChordSign, Event};

use super::canvas::Canvas;
use super::event_box::ChangeBox;
use super::line::LineGroup;
use super::part::Part;
use super::size::hundredth_scale;
use super::text::{TextBox, sized_text};
use crate::{Engraver, smufl};

/// All in staff spaces: between the names and the staff with all that is there, and the size of
/// their letters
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
/// Around the accidental of a root such as Do, which is this much higher too, and between such a
/// root and what is after it
const SYLLABLE_GAP: f32 = 0.35;
const SYLLABLE_RAISED_BY: f32 = 0.4;
const AFTER_SYLLABLE: f32 = 0.4;
const NAME_GAP: f32 = 0.8;

/// Over and under a grid
const DIAGRAM_GAP: f32 = 0.4;

/// A line of names or grids at a staff, by its place among all of the score
#[derive(Clone, Copy)]
pub(super) struct ChordRow {
    pub(super) place: usize,
    pub(super) is_under: bool,
}

/// How far a name or grid reaches to both sides of where its chord starts, with the room after it
#[derive(Clone, Copy)]
pub(super) struct LabelReach {
    /// The place of its line among all of the score
    pub(super) line: usize,
    pub(super) left: f32,
    pub(super) right: f32,
}

impl Engraver {
    /// The room that each name or grid at an event needs next to the others in its line
    pub(super) fn label_reaches(&self, lines: LineGroup, event: &Event) -> Option<Vec<LabelReach>> {
        let mut reaches: Vec<LabelReach> = Vec::new();
        for (line, label) in event.chord_labels() {
            let size = self.chord_label(&mut Canvas::new(), lines, label, 0.0, 0.0)?;
            reaches.push(LabelReach {
                line: *line,
                left: -size.left,
                right: size.right + NAME_GAP * lines.space,
            });
        }
        Some(reaches)
    }

    fn chord_label(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        label: &ChordLabel,
        x: f32,
        base: f32,
    ) -> Option<TextBox> {
        match label {
            ChordLabel::Name(name) => self.chord_name(canvas, lines, name, x, base),
            ChordLabel::Diagram(diagram) => {
                let size = self.fret_diagram(canvas, diagram, x, base, lines.space)?;
                let gap = DIAGRAM_GAP * lines.space;
                Some(TextBox {
                    low: size.low - gap,
                    high: size.high + gap,
                    ..size
                })
            }
        }
    }

    /// How far the names or grids of the line at this place reach under and over the line that they
    /// stand on; None where it has none
    fn reach_of_line(
        &self,
        lines: LineGroup,
        part: &Part,
        place: usize,
    ) -> Option<Option<(f32, f32)>> {
        let mut reach: Option<(f32, f32)> = None;
        for event in &part.voices.first()?.boxes {
            for (line, label) in &event.chord_labels {
                if *line == place {
                    let size = self.chord_label(&mut Canvas::new(), lines, label, 0.0, 0.0)?;
                    let (down, up) = reach.unwrap_or((0.0, 0.0));
                    reach = Some((down.max(-size.low), up.max(size.high)));
                }
            }
        }
        Some(reach)
    }

    /// Draws the chord names of the staff whose bottom line is at `staff`, over all that is there
    /// in this system up to `end`, or under it, and adds their room to `room`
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
        let (mut low, mut high) = part.reach(lines, staff, room, end);
        high += CLEARANCE * space;
        low -= CLEARANCE * space;
        // The last of those over the staff is nearest to it, and so is the first under it
        for line in part.chord_lines.iter().rev() {
            if line.is_under {
                continue;
            }
            if let Some((down, up)) = self.reach_of_line(lines, part, line.place)? {
                self.chord_line(canvas, lines, part, line.place, high + down)?;
                room.push(room_of_line(high, high + down + up, end));
                high += down + up;
            }
        }
        for line in &part.chord_lines {
            if !line.is_under {
                continue;
            }
            if let Some((down, up)) = self.reach_of_line(lines, part, line.place)? {
                self.chord_line(canvas, lines, part, line.place, low - up)?;
                room.push(room_of_line(low - up - down, low, end));
                low -= down + up;
            }
        }
        Some(())
    }

    /// Draws the names of the line at this place, all on a line at `base`
    fn chord_line(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        part: &Part,
        place: usize,
        base: f32,
    ) -> Option<()> {
        let main = part.voices.first()?;
        for event in &main.boxes {
            for (line, label) in &event.chord_labels {
                if *line == place {
                    self.chord_label(canvas, lines, label, event.head_left, base)?;
                }
            }
        }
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
        let space = lines.space * hundredth_scale(name.size);
        let font = self.fonts.text.as_ref();
        let Some((root, accidental)) = &name.root else {
            return sized_text(canvas, font, "N.C.", x, base, space, LETTER_SIZE);
        };
        let mut right = self.note_name(canvas, space, root, *accidental, x, base)?;
        if !name.quality.is_empty() {
            if is_syllable(root) && *accidental == Accidental::Natural {
                right += AFTER_SYLLABLE * space;
            }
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
                ChordRaised::Step {
                    words,
                    accidental,
                    number,
                } => {
                    let size = RAISED_SIZE;
                    let mut end = right;
                    if !words.is_empty() {
                        end = sized_text(canvas, font, words, end, raised, space, size)?.right;
                    }
                    end = self.accidental_after(canvas, *accidental, end, raised, space, size)?;
                    sized_text(canvas, font, number, end, raised, space, size)?.right
                }
            };
        }
        if let Some((bass, accidental)) = &name.bass {
            right = sized_text(canvas, font, "/", right, base, space, LETTER_SIZE)?.right;
            right = self.note_name(canvas, space, bass, *accidental, right, base)?;
        }
        Some(TextBox {
            left: x,
            right,
            low: base - DESCENT * space,
            high: base + ASCENT * space,
        })
    }

    /// A name such as F or Fa, with its accidental after it; returns where it ends
    fn note_name(
        &self,
        canvas: &mut Canvas,
        space: f32,
        name: &str,
        accidental: Accidental,
        x: f32,
        base: f32,
    ) -> Option<f32> {
        let font = self.fonts.text.as_ref();
        let right = sized_text(canvas, font, name, x, base, space, LETTER_SIZE)?.right;
        if !is_syllable(name) || accidental == Accidental::Natural {
            return self.accidental_after(canvas, accidental, right, base, space, LETTER_SIZE);
        }
        let left = right + SYLLABLE_GAP * space;
        let raised = base + SYLLABLE_RAISED_BY * space;
        self.accidental_after(canvas, accidental, left, raised, space, LETTER_SIZE)
    }

    /// An accidental that starts at `x`, for text of this size; returns where it ends
    fn accidental_after(
        &self,
        canvas: &mut Canvas,
        accidental: Accidental,
        x: f32,
        base: f32,
        space: f32,
        size: f32,
    ) -> Option<f32> {
        let Some(glyph) = accidental_glyph(accidental) else {
            return Some(x);
        };
        let ratio = size / LETTER_SIZE;
        let gap = ratio * GAP * space;
        let y = base + ratio * ACCIDENTAL_RAISED_BY * space;
        let width = canvas.scaled_glyph(self, glyph, x + gap, y, ratio * ACCIDENTAL_SCALE)?;
        Some(x + gap + width + gap)
    }
}

/// Do or Re, for example, whose accidental needs more room than that of a single letter
fn is_syllable(name: &str) -> bool {
    name.chars().count() > 1
}

/// That of a whole line of names between these heights
const fn room_of_line(low: f32, high: f32, end: f32) -> ChangeBox {
    ChangeBox {
        left: 0.0,
        right: end,
        low,
        high,
    }
}

pub(super) const fn accidental_glyph(accidental: Accidental) -> Option<char> {
    match accidental {
        Accidental::Natural => None,
        Accidental::HalfFlat => Some(smufl::HALF_FLAT),
        Accidental::FlatAndHalf => Some(smufl::FLAT_AND_HALF),
        Accidental::HalfSharp => Some(smufl::HALF_SHARP),
        Accidental::SharpAndHalf => Some(smufl::SHARP_AND_HALF),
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

/// The events of a staff with the names or grids of the chords in the line at this place, each on
/// the event that starts where its chord does; one that starts where no event does is left out, and
/// those after the last event are for [`Placed::add_late_labels`](super::Placed::add_late_labels)
pub(super) fn with_chord_labels(events: &[Event], chords: &[Event], line: usize) -> Vec<Event> {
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
            && let Some(label) = chords[next].chord_label()
        {
            event = event.with_chord_label_in(line, label.clone());
        }
        at += event.ticks();
        named.push(event);
    }
    named
}
