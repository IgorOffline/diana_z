//! How hard each note is struck, the same as in LilyPond's MIDI files
//!
//! Loudness is counted as MIDI does, in velocities up to 127, but with fractions

use diana_music::{Dynamic, Event, Hairpin};

use crate::articulation::extra_velocity;

const MAX_VELOCITY: u8 = 127;
/// Before the first dynamic
const DEFAULT: f64 = 90.0;
/// How loud and how soft a hairpin can get
const LOUDEST: f64 = 127.0;
const SOFTEST: f64 = 0.1 * 127.0;
/// How far a hairpin goes when no dynamic says where to
const HAIRPIN_STEP: f64 = 0.225 * 127.0;
/// When a hairpin and its opposite lead from one loudness to another, how far they go past the
/// farther one of the two at least
const PAST_BOTH_ENDS: f64 = 0.063 * 127.0;

/// One hairpin, from tick to tick
struct Span {
    from: u32,
    to: u32,
    hairpin: Hairpin,
}

/// Going evenly from one loudness to another; it stays there until the next ramp
struct Ramp {
    from: u32,
    to: u32,
    start: f64,
    end: f64,
}

impl Ramp {
    fn at(&self, tick: u32) -> f64 {
        if tick >= self.to {
            return self.end;
        }
        let part = f64::from(tick - self.from) / f64::from(self.to - self.from);
        self.start + (self.end - self.start) * part
    }
}

/// The velocity of each event
pub(crate) fn velocities(events: &[Event]) -> Vec<u8> {
    let ramps = ramps(events);
    let mut velocities: Vec<u8> = Vec::new();
    // How many of the ramps have started
    let mut started = 0;
    let mut position = 0;
    for event in events {
        while started < ramps.len() && ramps[started].from <= position {
            started += 1;
        }
        let loudness = if started == 0 {
            DEFAULT
        } else {
            ramps[started - 1].at(position)
        };
        // LilyPond drops the fraction; a tiny bit more keeps 94.9999999 from becoming 94
        let velocity = (loudness + 1e-6) as u8;
        velocities.push((velocity + extra_velocity(event.articulations())).min(MAX_VELOCITY));
        position += event.length().ticks();
    }
    velocities
}

/// All dynamics and hairpins, in order; a dynamic is a ramp that takes no time
fn ramps(events: &[Event]) -> Vec<Ramp> {
    let mut ramps: Vec<Ramp> = Vec::new();
    let mut loudness = DEFAULT;
    // The hairpins since the last dynamic: how far they go depends on the next one
    let mut waiting: Vec<Span> = Vec::new();
    let mut open: Option<(u32, Hairpin)> = None;
    let mut position = 0;
    for event in events {
        if let Some((from, hairpin)) = open
            && event.ends_hairpin()
        {
            waiting.push(Span {
                from,
                to: position,
                hairpin,
            });
            open = None;
        }
        if let Some(dynamic) = event.dynamic() {
            let next = loudness_of(dynamic);
            ramps.extend(between_dynamics(&waiting, loudness, Some(next)));
            waiting.clear();
            ramps.push(Ramp {
                from: position,
                to: position,
                start: next,
                end: next,
            });
            loudness = next;
        }
        if let Some(hairpin) = event.hairpin() {
            open = Some((position, hairpin));
        }
        position += event.length().ticks();
    }
    ramps.extend(between_dynamics(&waiting, loudness, None));
    ramps
}

fn loudness_of(dynamic: Dynamic) -> f64 {
    let part = match dynamic {
        Dynamic::Ppp => 0.42,
        Dynamic::Pp => 0.49,
        Dynamic::P => 0.55,
        Dynamic::Mp => 0.61,
        Dynamic::Mf => 0.68,
        Dynamic::F => 0.75,
        Dynamic::Ff => 0.80,
        Dynamic::Fff => 0.85,
    };
    part * LOUDEST
}

/// The hairpins between two dynamics, `start` and `next`, which is None at the end of the music
///
/// Those that go one way, and then those that go back, belong together: they lead to `next` when
/// they are the last ones, and back to where they started when more follow
fn between_dynamics(spans: &[Span], start: f64, next: Option<f64>) -> Vec<Ramp> {
    let runs = runs(spans);
    let mut ramps: Vec<Ramp> = Vec::new();
    let mut loudness = start;
    let mut index = 0;
    while index < runs.len() {
        let there = runs[index];
        let hairpin = there[0].hairpin;
        let is_end = index + 2 >= runs.len();
        let target = if is_end { next } else { None };
        if index + 1 < runs.len() {
            let end = target.unwrap_or(loudness);
            let turn = turning_point(hairpin, loudness, end);
            ramps.extend(spread(there, loudness, turn));
            ramps.extend(spread(runs[index + 1], turn, end));
            loudness = end;
        } else {
            let end = match target {
                Some(target) if leads_to(hairpin, loudness, target) => target,
                _ => turning_point(hairpin, loudness, loudness),
            };
            ramps.extend(spread(there, loudness, end));
            loudness = end;
        }
        index += 2;
    }
    ramps
}

/// The hairpins in groups: one after another that go the same way are together
fn runs(spans: &[Span]) -> Vec<&[Span]> {
    let mut runs: Vec<&[Span]> = Vec::new();
    let mut first = 0;
    for index in 1..=spans.len() {
        if index == spans.len() || spans[index].hairpin != spans[first].hairpin {
            runs.push(&spans[first..index]);
            first = index;
        }
    }
    runs
}

/// Whether the hairpin goes from `start` toward `target`
fn leads_to(hairpin: Hairpin, start: f64, target: f64) -> bool {
    match hairpin {
        Hairpin::Crescendo => target > start,
        Hairpin::Decrescendo => target < start,
    }
}

/// How far the hairpin goes when it starts at one of these and what comes after leads to the other
fn turning_point(hairpin: Hairpin, start: f64, end: f64) -> f64 {
    let softer = start.min(end);
    let louder = start.max(end);
    let turn = match hairpin {
        Hairpin::Crescendo => (louder + PAST_BOTH_ENDS).max(softer + HAIRPIN_STEP),
        Hairpin::Decrescendo => (softer - PAST_BOTH_ENDS).min(louder - HAIRPIN_STEP),
    };
    turn.clamp(SOFTEST, LOUDEST)
}

/// From `start` to `end` over all of these hairpins: the longer one is, the more of it it gets
fn spread(spans: &[Span], start: f64, end: f64) -> Vec<Ramp> {
    let mut total = 0;
    for span in spans {
        total += span.to - span.from;
    }
    let mut ramps: Vec<Ramp> = Vec::new();
    let mut done = 0;
    let mut loudness = start;
    for span in spans {
        done += span.to - span.from;
        let next = start + (end - start) * f64::from(done) / f64::from(total);
        ramps.push(Ramp {
            from: span.from,
            to: span.to,
            start: loudness,
            end: next,
        });
        loudness = next;
    }
    ramps
}
