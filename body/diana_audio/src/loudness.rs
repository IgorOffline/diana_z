//! How hard each note is struck
//!
//! Loudness is counted as MIDI does, in velocities up to 127, but with fractions

use diana_music::{Dynamic, Event, Hairpin};

use crate::articulation::extra_velocity;

const MAX_VELOCITY: u8 = 127;
/// Before the first dynamic
const DEFAULT: f64 = 90.0;
/// The loudest a hairpin can get
const LOUDEST: f64 = 127.0;
/// An f
const FORTE: f64 = 0.75 * 127.0;
/// The softest a hairpin can get
const SOFTEST: f64 = 0.1 * 127.0;
/// How far a hairpin goes when no dynamic says where to
const HAIRPIN_STEP: f64 = 0.225 * 127.0;
/// A sudden dynamic such as sfz is at least this much louder than what is before it
const SUDDEN_STEP: f64 = HAIRPIN_STEP;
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

/// How hard an event is struck, and the grace notes around it
pub(crate) struct Struck {
    pub(crate) velocity: u8,
    /// A dynamic of the event itself does not hold for them yet
    pub(crate) grace_velocity: u8,
    /// For what is played at its end, before the next event
    pub(crate) end_velocity: u8,
}

/// An event, and the tick it starts at
#[derive(Clone, Copy)]
struct Timed<'a> {
    position: u32,
    event: &'a Event,
}

/// The velocities of each event
///
/// A sudden dynamic such as sfz is for its own event only: it is at least as loud as an f there
///
/// One of several voices is as loud as the staff, until it has a dynamic or a hairpin of its own;
/// the staff does not hear of those, and goes on after them as if they were not there
pub(crate) fn velocities(events: &[Event]) -> Vec<Struck> {
    let mut timed: Vec<Timed> = Vec::new();
    let mut of_staff: Vec<Timed> = Vec::new();
    let mut position = 0;
    for event in events {
        let each = Timed { position, event };
        timed.push(each);
        if !event.is_in_voices() {
            of_staff.push(each);
        }
        position += event.ticks();
    }
    let staff = ramps(&of_staff, DEFAULT);

    let mut velocities: Vec<Struck> = Vec::new();
    let mut first = 0;
    for index in 1..=timed.len() {
        let is_in_voices = timed[first].event.is_in_voices();
        if index < timed.len() && timed[index].event.is_in_voices() == is_in_voices {
            continue;
        }
        let group = &timed[first..index];
        let own = if is_in_voices {
            ramps(group, loudness_before_own(group, &staff))
        } else {
            Vec::new()
        };
        for &each in group {
            velocities.push(struck(each, &own, &staff));
        }
        first = index;
    }
    velocities
}

/// How loud the staff is where one of several voices has its first dynamic or hairpin
fn loudness_before_own(voice: &[Timed], staff: &[Ramp]) -> f64 {
    for each in voice {
        if each.event.dynamic().is_some() || each.event.hairpin().is_some() {
            return loudness_at(&[], started(staff, each.position, true), each.position);
        }
    }
    DEFAULT
}

fn struck(each: Timed, own: &[Ramp], staff: &[Ramp]) -> Struck {
    let position = each.position;
    let before = loudness_at(
        started(own, position, false),
        started(staff, position, false),
        position,
    );
    let end = position + each.event.ticks();
    let at_end = loudness_at(started(own, end, false), started(staff, end, false), end);
    let is_sudden = each.event.dynamic().is_some_and(Dynamic::is_sudden);
    let loudness = if is_sudden {
        (before + SUDDEN_STEP).clamp(FORTE, LOUDEST)
    } else {
        loudness_at(
            started(own, position, true),
            started(staff, position, true),
            position,
        )
    };
    Struck {
        velocity: (velocity(loudness) + extra_velocity(each.event.articulations()))
            .min(MAX_VELOCITY),
        grace_velocity: velocity(before),
        end_velocity: velocity(at_end),
    }
}

/// Those of the ramps that started before this tick, or also at it
fn started(ramps: &[Ramp], tick: u32, or_at: bool) -> &[Ramp] {
    let count = ramps.partition_point(|ramp| ramp.from < tick || or_at && ramp.from == tick);
    &ramps[..count]
}

/// How loud it is at this tick, where the last ramp is the one that holds: that of the voice when
/// it has started any, and else that of the staff
fn loudness_at(own: &[Ramp], staff: &[Ramp], tick: u32) -> f64 {
    match own.last().or(staff.last()) {
        Some(ramp) => ramp.at(tick),
        None => DEFAULT,
    }
}

fn velocity(loudness: f64) -> u8 {
    // The fraction is dropped; a tiny bit more keeps 94.9999999 from becoming 94
    (loudness + 1e-6) as u8
}

/// All dynamics and hairpins, in order, when it is as loud as `start` before the first one;
/// a dynamic is a ramp that takes no time
fn ramps(events: &[Timed], start: f64) -> Vec<Ramp> {
    let mut ramps: Vec<Ramp> = Vec::new();
    let mut loudness = start;
    // The hairpins since the last dynamic: how far they go depends on the next one
    let mut waiting: Vec<Span> = Vec::new();
    let mut open: Option<(u32, Hairpin)> = None;
    for &Timed { position, event } in events {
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
        if let Some(next) = event.dynamic().and_then(loudness_from) {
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
    }
    ramps.extend(between_dynamics(&waiting, loudness, None));
    ramps
}

/// How loud it is from this dynamic on; None when it stays as it was before
fn loudness_from(dynamic: Dynamic) -> Option<f64> {
    let part = match dynamic {
        Dynamic::Sf | Dynamic::Sfz | Dynamic::Fz | Dynamic::Rfz => return None,
        Dynamic::Ppppp => 0.25,
        Dynamic::Pppp => 0.34,
        Dynamic::Ppp => 0.42,
        Dynamic::Pp => 0.49,
        Dynamic::P | Dynamic::Fp | Dynamic::Sfp => 0.55,
        Dynamic::Mp => 0.61,
        Dynamic::Mf => 0.68,
        Dynamic::F => return Some(FORTE),
        Dynamic::Ff => 0.80,
        Dynamic::Fff => 0.85,
        Dynamic::Ffff => 0.92,
        Dynamic::Fffff => 0.95,
    };
    Some(part * LOUDEST)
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
