//! Rests for whole bars, and those for many bars in one, with their number over it

use std::collections::BTreeMap;

use diana_music::{Bar, Duration, Event};

use super::canvas::Canvas;
use super::event_box::EventBox;
use super::layout::Layout;
use super::line::LineGroup;
use super::note::Spot;
use super::part::{Part, Voice};
use super::rest::rest_glyph;
use super::size::{rest_scale, scale_of};
use super::system::System;
use crate::{Engraver, smufl};

/// A rest for more bars than these is a thick line
pub(super) const MOST_BARS_IN_SIGNS: u32 = 10;
/// All in staff spaces: between two signs, and between the number and what is under it
const SIGN_GAP: f32 = 2.0;
const NUMBER_CLEARANCE: f32 = 0.4;
/// The thick line, with a thin one across each end
const LEAST_LINE: f32 = 5.0;
const LINE_TO_BARLINE: f32 = 1.0;
const LINE_THICKNESS: f32 = 0.66;
const END_THICKNESS: f32 = 0.2;
const END_HEIGHT: f32 = 2.0;
/// The room of a bar without notes for each of the shortest notes that it could have
const ROOM_PER_SHORTEST: f32 = 0.97;
/// The room that a whole note's bar of rest has at least; one more for each time that it is twice
/// as long
const WHOLE_REST_ROOM: f32 = 7.7;

/// Makes one bar of all bars of a rest, where the music asks for that and every staff rests in the
/// same way: whatever a staff has at the start of a bar, or a barline, keeps it apart
pub(super) fn join_rests(parts: &mut [Part], bars: Vec<Bar>) -> Vec<Bar> {
    let mut joined: Vec<Bar> = Vec::new();
    let mut count = 1;
    for bar in bars {
        if let Some(last) = joined.last_mut()
            && goes_on(parts, last.start, bar)
        {
            count += 1;
            last.end = bar.end;
            for part in parts.iter_mut() {
                for voice in &mut part.voices {
                    let events = &mut voice.placed.events;
                    if let Some(rest) = events.remove(&bar.start)
                        && let Some(first) = events.get_mut(&last.start)
                    {
                        first.event = first.event.over_bars(count, &rest.event);
                    }
                }
            }
        } else {
            count = 1;
            joined.push(bar);
        }
    }
    joined
}

/// Whether all voices only have the next bar of the rest that they have had since `start`, and one
/// of them asks for a single bar
fn goes_on(parts: &[Part], start: u32, bar: Bar) -> bool {
    let mut is_compressed = false;
    for part in parts {
        if !part.figure_ticks(start + 1, bar.end).is_empty() {
            return false;
        }
        for voice in &part.voices {
            let events = &voice.placed.events;
            // A syllable that comes while they go on needs a bar of its own
            for (_, placed) in events.range(start..bar.end) {
                if !placed.event.laters().is_empty() {
                    return false;
                }
            }
            // The music of a staff may be over before that of others is
            if events.range(start..bar.end).next().is_none() {
                continue;
            }
            let Some(placed) = events.get(&bar.start) else {
                return false;
            };
            let Some(is_asked) = placed.event.rest_goes_on() else {
                return false;
            };
            let has_lyrics =
                !placed.event.syllables().is_empty() || !placed.event.verse_numbers().is_empty();
            if placed.event.chord_label().is_some() || has_lyrics {
                return false;
            }
            is_compressed |= is_asked;
        }
    }
    is_compressed
}

/// How wide a bar without notes is, in staff spaces: as if it had the short notes that are
/// `shortest` in most of the other bars, when it is not wider anyway
pub(super) fn empty_bar_width(bar: Bar, shortest: u32) -> f32 {
    let ticks = (bar.end - bar.start) as f32;
    let least = WHOLE_REST_ROOM + (ticks / Duration::Whole.ticks() as f32).log2();
    least.max(ticks / shortest as f32 * ROOM_PER_SHORTEST)
}

/// Whether there is nothing but rests for the whole bar in this one
pub(super) fn is_only_rests(parts: &[Part], bar: Bar) -> bool {
    let mut has_rest = false;
    for part in parts {
        for voice in &part.voices {
            for placed in voice.placed.events.range(bar.start..bar.end) {
                let event = &placed.1.event;
                if !event.fills_bar() || event.bar_count() > 1 {
                    return false;
                }
                has_rest = true;
            }
        }
    }
    has_rest
}

/// The length in ticks that is the shortest note or rest in the most bars; that of a quarter when
/// there are none
pub(super) fn usual_shortest(parts: &[Part], bars: &[Bar]) -> u32 {
    let mut counts: BTreeMap<u32, usize> = BTreeMap::new();
    for bar in bars {
        let mut shortest: Option<u32> = None;
        for part in parts {
            for voice in &part.voices {
                for placed in voice.placed.events.range(bar.start..bar.end) {
                    let event = &placed.1.event;
                    if !event.fills_bar() {
                        let ticks = event.ticks().max(1);
                        shortest = Some(shortest.map_or(ticks, |other| other.min(ticks)));
                    }
                }
            }
        }
        if let Some(shortest) = shortest {
            *counts.entry(shortest).or_insert(0) += 1;
        }
    }
    let mut usual = Duration::Quarter.ticks();
    let mut most = 0;
    for (ticks, count) in counts {
        if count > most {
            most = count;
            usual = ticks;
        }
    }
    usual
}

impl Engraver {
    /// How wide a rest for one bar or more is, at least
    pub(super) fn bar_rest_width(&self, lines: LineGroup, rest: &Event) -> Option<f32> {
        let Some(time) = rest.fills_bar_of().filter(|_| rest.bar_count() > 1) else {
            return Some(rest_scale(rest) * self.width(rest_glyph(rest))?);
        };
        if rest.bar_count() > MOST_BARS_IN_SIGNS {
            return Some(LEAST_LINE * lines.space);
        }
        let mut width = -SIGN_GAP * lines.space;
        for sign in smufl::bar_rests(time, rest.bar_count()) {
            width += scale_of(rest) * self.width(sign)? + SIGN_GAP * lines.space;
        }
        Some(width)
    }

    /// A rest for one bar or more, in the middle between `left` and `right`; `start` is where a
    /// note at the start of its bar would be
    pub(super) fn bar_rest(
        &self,
        canvas: &mut Canvas,
        system: &System,
        layout: &Layout,
        start: Spot,
        (left, right): (f32, f32),
        voice: &mut Voice,
    ) -> Option<()> {
        let lines = system.lines_of(layout.placed.staff);
        let rest = &layout.placed.event;
        let mut width = self.bar_rest_width(lines, rest)?;
        if rest.bar_count() > MOST_BARS_IN_SIGNS {
            width = width.max(right - left - 2.0 * LINE_TO_BARLINE * lines.space);
        }
        let at = Spot {
            x: (left + right - width) / 2.0,
            staff: start.staff,
        };
        if rest.bar_count() > 1 {
            let rest_box = self.many_bars(canvas, lines, layout, at, width)?;
            voice.boxes.push(rest_box);
        } else {
            self.event(canvas, system, layout, at, voice)?;
        }
        let rest_box = voice.boxes.last_mut()?;
        rest_box.start = start.x;
        Some(())
    }

    fn many_bars(
        &self,
        canvas: &mut Canvas,
        lines: LineGroup,
        layout: &Layout,
        at: Spot,
        width: f32,
    ) -> Option<EventBox> {
        let space = lines.space;
        let rest = &layout.placed.event;
        let scale = scale_of(rest);
        let mut rest_box = EventBox::new(lines, layout, at, width);
        if lines.is_row() {
            return Some(rest_box);
        }
        let y = lines.y(at.staff, lines.middle_position() + layout.rest_position);
        if rest.bar_count() > MOST_BARS_IN_SIGNS {
            canvas.line(at.x, at.x + width, y, LINE_THICKNESS * space);
            let thickness = END_THICKNESS * space;
            let bottom = y - END_HEIGHT / 2.0 * space;
            for x in [at.x, at.x + width - thickness] {
                canvas.rect(x, bottom, thickness, END_HEIGHT * space);
            }
            rest_box.include(bottom + END_HEIGHT * space);
        } else {
            let mut x = at.x;
            for sign in smufl::bar_rests(rest.fills_bar_of()?, rest.bar_count()) {
                // A whole rest hangs from the line over the others
                let is_whole = sign == smufl::staff_rest(Duration::Whole);
                let sign_y = if is_whole { y + space } else { y };
                x += canvas.scaled_glyph(self, sign, x, sign_y, scale)? + SIGN_GAP * space;
                rest_box.include(sign_y + scale * self.outline(sign)?.bounds.y_max);
            }
        }
        // Another voice of the staff has the same number
        if layout.placed.voice > 0 {
            return Some(rest_box);
        }
        let digits = smufl::time_signature_digits(rest.bar_count());
        let mut digits_width = 0.0;
        let mut low = 0.0_f32;
        let mut high = 0.0_f32;
        for &digit in &digits {
            let bounds = self.outline(digit)?.bounds;
            digits_width += scale * self.width(digit)?;
            low = low.min(scale * bounds.y_min);
            high = high.max(scale * bounds.y_max);
        }
        let under = rest_box.high.max(at.staff + lines.height());
        let base = under + NUMBER_CLEARANCE * space - low;
        let mut x = at.x + (width - digits_width) / 2.0;
        rest_box.left = rest_box.left.min(x);
        for digit in digits {
            x += canvas.scaled_glyph(self, digit, x, base, scale)?;
        }
        rest_box.right = rest_box.right.max(x);
        rest_box.include(base + high);
        Some(rest_box)
    }
}
