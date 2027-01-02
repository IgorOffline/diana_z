//! Free music without bars: only its own barlines and line breaks divide it, so that a long one can
//! go on in the next system; a line that breaks at a barline inside a bar divides that bar too

use std::collections::{BTreeMap, BTreeSet};

use diana_music::{Bar, Barline, Meter};

use super::Part;
use super::part::all_events;

/// The bars, with those that have a cadenza cut where the cadenza has a barline or a line break,
/// but at a barline not under a beam or inside a tuplet, and any bar where a line breaks at its own
/// barline, as after \bar "", or at a repeat sign, both of which are in `ends`; the last one ends
/// with the music when it has one
pub(super) fn bar_parts(
    meter: &Meter,
    parts: &[Part],
    barlines: &BTreeMap<u32, Barline>,
    ends: &BTreeSet<u32>,
    line_breaks: &BTreeSet<u32>,
    music_end: u32,
) -> Vec<Bar> {
    let mut cuts: BTreeSet<u32> = BTreeSet::new();
    for &tick in barlines.keys().chain(line_breaks) {
        for cadenza in &meter.cadenzas {
            let is_inside = tick > cadenza.start && tick <= cadenza.end;
            let can_cut = line_breaks.contains(&tick) || !is_joined(parts, tick);
            if is_inside && tick < music_end && can_cut {
                cuts.insert(tick);
            }
        }
    }
    for &tick in line_breaks {
        if ends.contains(&tick) && tick < music_end {
            cuts.insert(tick);
        }
    }
    let mut cut_bars: Vec<Bar> = Vec::new();
    for mut bar in meter.bars(music_end) {
        let has_cadenza = meter.counted_ticks(&bar) < bar.end - bar.start;
        if has_cadenza {
            bar.end = bar.end.min(music_end);
        }
        for &cut in cuts.range(bar.start + 1..bar.end) {
            cut_bars.push(Bar { end: cut, ..bar });
            bar.start = cut;
        }
        cut_bars.push(bar);
    }
    cut_bars
}

fn is_joined(parts: &[Part], tick: u32) -> bool {
    for (start, placed) in all_events(parts) {
        let end = start + placed.event.ticks();
        if start >= tick || end < tick {
            continue;
        }
        let ends_beam = placed.beam.is_none_or(|beam| beam.last && end == tick);
        let tuplet = placed.event.length().tuplet;
        let ends_tuplet = tuplet.is_none_or(|tuplet| tuplet.is_last && end == tick);
        if !ends_beam || !ends_tuplet {
            return true;
        }
    }
    false
}
