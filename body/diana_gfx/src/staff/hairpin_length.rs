//! Hairpins that the music asks to be longer than usual: the notes under them move apart

use std::collections::BTreeSet;

use super::hairpin_style::HairpinStyle;
use super::part::{Part, Voice};
use super::spacing::Spacing;
use diana_music::Event;

/// About as wide as a notehead, in staff spaces
const HEAD: f32 = 1.3;

/// From the tick where a hairpin starts to the one where it ends, and how far apart they are at
/// least
#[derive(Clone, Copy)]
pub(super) struct HairpinSpan {
    from: u32,
    to: u32,
    /// In staff spaces
    length: f32,
    /// The usual room after all of its columns together, in staff spaces
    gaps: f32,
}

impl HairpinSpan {
    /// Those of all voices that have a length of their own
    pub(super) fn all_of(parts: &[Part], spacing: Spacing) -> Vec<HairpinSpan> {
        let mut spans: Vec<HairpinSpan> = Vec::new();
        for part in parts {
            for voice in &part.voices {
                add_spans(voice, &mut spans);
            }
        }
        for span in &mut spans {
            span.gaps = gaps(parts, (span.from, span.to), spacing);
        }
        spans
    }

    /// The room that a column at `tick` has at least up to the one at `next`, in staff spaces: its
    /// share of the length, as large as its share of the usual room
    pub(super) fn share(&self, tick: u32, next: u32, spacing: Spacing) -> f32 {
        if tick < self.from || tick >= self.to {
            return 0.0;
        }
        self.length * gap_share(next - tick, spacing) / self.gaps
    }
}

/// What a note has with its head, up to the next one
fn gap_share(ticks: u32, spacing: Spacing) -> f32 {
    HEAD + spacing.gap(ticks, ticks)
}

fn add_spans(voice: &Voice, spans: &mut Vec<HairpinSpan>) {
    let mut open: Option<HairpinSpan> = None;
    for (&start, placed) in &voice.placed.events {
        let event = &placed.event;
        if event.grace().is_some_and(|grace| grace.ends_hairpin()) {
            end_at(&mut open, start, spans);
        }
        step(event, start, &mut open, spans);
        for later in event.laters() {
            step(&later.marks, start + later.ticks, &mut open, spans);
        }
        if event
            .after_grace()
            .is_some_and(|grace| grace.ends_hairpin())
        {
            end_at(&mut open, start + event.ticks(), spans);
        }
    }
}

fn step(event: &Event, tick: u32, open: &mut Option<HairpinSpan>, spans: &mut Vec<HairpinSpan>) {
    if event.ends_hairpin() {
        end_at(open, tick, spans);
    }
    let is_wedge = matches!(HairpinStyle::of(event), Some(HairpinStyle::Wedge { .. }));
    if is_wedge && event.hairpin_length() > 0 {
        *open = Some(HairpinSpan {
            from: tick,
            to: tick,
            length: event.hairpin_length() as f32 / 100.0,
            gaps: 0.0,
        });
    }
}

fn end_at(open: &mut Option<HairpinSpan>, tick: u32, spans: &mut Vec<HairpinSpan>) {
    if let Some(mut span) = open.take()
        && tick > span.from
    {
        span.to = tick;
        spans.push(span);
    }
}

fn gaps(parts: &[Part], (from, to): (u32, u32), spacing: Spacing) -> f32 {
    let mut ticks: BTreeSet<u32> = BTreeSet::from([from, to]);
    for part in parts {
        for voice in &part.voices {
            for (&start, placed) in voice.placed.events.range(from..to) {
                ticks.insert(start);
                for later in placed.event.laters() {
                    ticks.insert(to.min(start + later.ticks));
                }
            }
        }
    }
    let ticks = Vec::from_iter(ticks);
    let mut sum = 0.0;
    for pair in ticks.windows(2) {
        sum += gap_share(pair[1] - pair[0], spacing);
    }
    sum
}
