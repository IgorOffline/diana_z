//! The lyrics under a staff: a line of syllables for each verse, with a hyphen between two of one
//! word, and a line under the notes that a syllable is held for

use diana_music::{Event, SyllableEnd};

use super::canvas::Canvas;
use super::event_box::{ChangeBox, EventBox, lowest};
use super::line::LineGroup;
use super::part::Part;
use super::text::text;
use crate::Engraver;

/// All in staff spaces: between the lyrics and what is over them, and from one verse to the next
const CLEARANCE: f32 = 0.8;
const VERSE_HEIGHT: f32 = 2.6;
/// How far a tall letter reaches over the line it stands on, and a p under it
const ASCENT: f32 = 1.6;
const DESCENT: f32 = 0.5;
/// The room that a hyphen needs after a syllable, or a word, its length and how high it is
pub(super) const HYPHEN_ROOM: f32 = 1.4;
pub(super) const WORD_GAP: f32 = 0.4;
const HYPHEN_LENGTH: f32 = 0.6;
const HYPHEN_HEIGHT: f32 = 0.5;
/// Between a syllable and a hyphen or a line after it
const GAP: f32 = 0.25;
/// Between the number of a verse and its syllable
const NUMBER_GAP: f32 = 1.0;
const HYPHEN_THICKNESS: f32 = 0.12;
const LINE_THICKNESS: f32 = 0.08;

/// A syllable where it is drawn, from the number in front of it if it has one
struct Drawn {
    left: f32,
    right: f32,
    end: SyllableEnd,
    /// Where the line under the notes it is held for ends; None without one
    held_to: Option<f32>,
}

impl Engraver {
    /// How wide a syllable is
    pub(super) fn syllable_width(&self, lines: LineGroup, words: &str) -> Option<f32> {
        let font = self.fonts.text.as_ref();
        Some(text(&mut Canvas::new(), font, words, 0.0, 0.0, lines.space)?.right)
    }

    /// How far the numbers of verses reach to the left of this event, whose head or rest is as wide
    /// as `head`; None without any
    pub(super) fn verse_numbers_reach(
        &self,
        lines: LineGroup,
        event: &Event,
        head: f32,
    ) -> Option<Option<f32>> {
        let mut reach: Option<f32> = None;
        for number in event.verse_numbers() {
            let mut own = self.verse_number_width(lines, &number.text)?;
            for syllable in event.syllables() {
                if syllable.verse == number.verse {
                    own += (self.syllable_width(lines, &syllable.text)? - head) / 2.0;
                }
            }
            reach = Some(reach.map_or(own, |other| other.max(own)));
        }
        Some(reach)
    }

    /// With the gap after it
    fn verse_number_width(&self, lines: LineGroup, number: &str) -> Option<f32> {
        let font = self.fonts.bold_text.as_ref();
        let size = text(&mut Canvas::new(), font, number, 0.0, 0.0, lines.space)?;
        Some(size.right + NUMBER_GAP * lines.space)
    }

    /// Draws the lyrics of the staff whose bottom line is at `staff`, under all that is there in
    /// this system up to `end`, and adds their room to `room`
    pub(super) fn lyrics(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        staff: f32,
        part: &Part,
        room: &mut Vec<ChangeBox>,
        end: f32,
    ) -> Option<()> {
        let space = lines.space;
        let mut verses = 0;
        for voice in &part.voices {
            verses = verses.max(verse_count(&voice.boxes));
        }
        if verses == 0 {
            return Some(());
        }
        let mut over = staff.min(lowest(&[], room, 0.0, end));
        for voice in &part.voices {
            over = over.min(lowest(&voice.boxes, &[], 0.0, end));
        }
        let top = over - CLEARANCE * space;
        let font = self.fonts.text.as_ref();
        for verse in 0..verses {
            let base = top - (ASCENT + verse as f32 * VERSE_HEIGHT) * space;
            // Each verse is sung by one voice
            let Some(voice) = part.voices.iter().find(|each| sings(&each.boxes, verse)) else {
                continue;
            };
            let events = &voice.boxes;
            let mut drawn: Vec<Drawn> = Vec::new();
            for (index, event) in events.iter().enumerate() {
                let syllable = event.syllables.iter().find(|each| each.verse == verse);
                let mut left = event.head_left;
                if let Some(syllable) = syllable {
                    let width = self.syllable_width(lines, &syllable.text)?;
                    left = (event.head_left + event.head_right - width) / 2.0;
                }
                let mut front = left;
                if let Some(number) = event.verse_numbers.iter().find(|each| each.verse == verse) {
                    front -= self.verse_number_width(lines, &number.text)?;
                    let bold = self.fonts.bold_text.as_ref();
                    text(canvas, bold, &number.text, front, base, space)?;
                }
                let Some(syllable) = syllable else {
                    continue;
                };
                let size = text(canvas, font, &syllable.text, left, base, space)?;
                drawn.push(Drawn {
                    left: front,
                    right: size.right,
                    end: syllable.end,
                    held_to: held_to(event, &events[index + 1..], verse, end),
                });
            }
            self.hyphens_and_lines(canvas, lines, &drawn, base, end);
            // A syllable from the system before may be held over its first notes
            let first_left = drawn.first().map_or(end, |each| each.left);
            if let Some(first) = events.first()
                && first.held_verses.contains(&verse)
            {
                let to = held_to(first, &events[1..], verse, end).unwrap_or(first.head_right);
                let from = first.head_left - GAP * space;
                if to < first_left {
                    canvas.line(from, to, base, LINE_THICKNESS * space);
                }
            }
        }
        let bottom = top - (ASCENT + (verses - 1) as f32 * VERSE_HEIGHT + DESCENT) * space;
        room.push(ChangeBox {
            left: 0.0,
            right: end,
            low: bottom,
            high: top,
        });
        Some(())
    }

    /// Draws the hyphens between these syllables of one verse, and the lines after them; a hyphen
    /// after the last one, whose word goes on in the next system, is drawn before `end`
    fn hyphens_and_lines(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        drawn: &[Drawn],
        base: f32,
        end: f32,
    ) {
        let space = lines.space;
        let thickness = LINE_THICKNESS * space;
        for (index, syllable) in drawn.iter().enumerate() {
            let from = syllable.right + GAP * space;
            match syllable.end {
                SyllableEnd::Hyphen => {
                    let to = match drawn.get(index + 1) {
                        Some(next) => next.left - GAP * space,
                        None => end,
                    };
                    let length = (HYPHEN_LENGTH * space).min(to - from);
                    if length > 0.0 {
                        let middle = match drawn.get(index + 1) {
                            Some(_) => (from + to) / 2.0,
                            None => from + length / 2.0,
                        };
                        let y = base + HYPHEN_HEIGHT * space;
                        let thickness = HYPHEN_THICKNESS * space;
                        canvas.line(middle - length / 2.0, middle + length / 2.0, y, thickness);
                    }
                }
                SyllableEnd::Extender => {
                    if let Some(to) = syllable.held_to
                        && to > from
                    {
                        canvas.line(from, to, base, thickness);
                    }
                }
                SyllableEnd::Plain => {}
            }
        }
    }
}

/// Whether these events have a syllable or the number of this verse, or hold a syllable on
fn sings(events: &[EventBox], verse: usize) -> bool {
    for event in events {
        let has_syllable = event.syllables.iter().any(|each| each.verse == verse);
        let has_number = event.verse_numbers.iter().any(|each| each.verse == verse);
        if has_syllable || has_number || event.held_verses.contains(&verse) {
            return true;
        }
    }
    false
}

/// How many verses these events have syllables or numbers of
fn verse_count(events: &[EventBox]) -> usize {
    let mut count = 0;
    for event in events {
        for syllable in &event.syllables {
            count = count.max(syllable.verse + 1);
        }
        for number in &event.verse_numbers {
            count = count.max(number.verse + 1);
        }
        for &verse in &event.held_verses {
            count = count.max(verse + 1);
        }
    }
    count
}

/// Where the heads of the events after `from` that a syllable of `verse` is held over end, the
/// last of those right after each other, or `end` when they go on in the next system; None when
/// the one after it is not held
fn held_to(from: &EventBox, after: &[EventBox], verse: usize, end: f32) -> Option<f32> {
    let mut to: Option<f32> = None;
    let mut last = from;
    for event in after {
        if !event.held_verses.contains(&verse) {
            return to;
        }
        to = Some(event.head_right);
        last = event;
    }
    if last.held_after.contains(&verse) {
        return Some(end);
    }
    to
}
