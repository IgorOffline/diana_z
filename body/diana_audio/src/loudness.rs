//! How hard each note is struck
//!
//! Loudness is counted as MIDI does, in velocities up to 127, but with fractions

use diana_music::{Dynamic, Event, Grace, Hairpin, Instrument, InstrumentChange, MidiNote};

use crate::articulation::{extra_velocity, own_articulations};
use crate::staff_change::instrument_at;

const MAX_VELOCITY: u8 = 127;
/// Before the first dynamic
const DEFAULT: f64 = 90.0;
/// The loudest a hairpin can get
const LOUDEST: f64 = 127.0;
const FORTE: f64 = 0.75 * 127.0;
/// The softest a hairpin can get, which is as soft as an n
const SOFTEST: f64 = 0.1 * 127.0;
/// How far a hairpin goes when no dynamic says where to
const HAIRPIN_STEP: f64 = 0.225 * 127.0;
/// A sudden dynamic such as sfz is at least this much louder than what is before it
const SUDDEN_STEP: f64 = HAIRPIN_STEP;
/// When a hairpin and its opposite lead from one loudness to another, how far past the farther of
/// the two they go, at least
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
    /// How loud it is before the event, for its grace notes: its own dynamic does not hold yet
    pub(crate) before: f64,
    /// The same for what is played at its end, before the next event
    pub(crate) at_end: f64,
    /// How loud it is where the event starts, and where what follows it does
    pub(crate) level: f64,
    pub(crate) next_level: f64,
}

/// An event, and the tick it starts at
#[derive(Clone, Copy)]
struct Timed<'a> {
    position: u32,
    event: &'a Event,
}

/// The velocities of each event, when these instruments play them
pub(crate) fn velocities(events: &[Event], instruments: &[InstrumentChange]) -> Vec<Struck> {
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
        for (offset, &each) in group.iter().enumerate() {
            let index = first + offset;
            let before = if index == 0 {
                None
            } else {
                timed[index - 1].event.after_grace()
            };
            let small_level = last_level(each.event.grace()).or(last_level(before));
            let instrument = instrument_at(instruments, each.position);
            velocities.push(struck(each, small_level, &own, &staff, instrument));
        }
        first = index;
    }
    velocities
}

/// How loud the staff is where one of several voices has its first dynamic or hairpin
fn loudness_before_own(voice: &[Timed], staff: &[Ramp]) -> f64 {
    for each in with_small_marks(voice) {
        if each.event.dynamic().is_some() || each.event.hairpin().is_some() {
            return loudness_at(&[], started(staff, each.position, true), each.position);
        }
    }
    DEFAULT
}

/// How hard each of these grace notes is struck, when it is as loud as `before` in front of them
/// and as `after` at the event that follows them; `instrument` plays them, until one of them starts
/// another one
pub(crate) fn grace_velocities(
    notes: &[Event],
    before: f64,
    after: f64,
    mut instrument: Instrument,
) -> Vec<u8> {
    let mut velocities: Vec<u8> = Vec::new();
    let mut loudness = before;
    let mut open: Option<SmallHairpin> = None;
    let mut position = 0;
    for (index, note) in notes.iter().enumerate() {
        if let Some(hairpin) = &open {
            loudness = hairpin.ramp.at(position);
            if hairpin.end == index {
                open = None;
            }
        }
        instrument = note.instrument().unwrap_or(instrument);
        let is_sudden = note.dynamic().is_some_and(Dynamic::is_sudden);
        let own = if is_sudden {
            Some(sudden(loudness))
        } else {
            None
        };
        if let Some(next) = note.dynamic().and_then(loudness_from) {
            loudness = next;
        }
        velocities.push(note_velocity(own.unwrap_or(loudness), note, instrument));
        if note.hairpin().is_some() {
            open = small_hairpin(notes, index, position, loudness, after);
        }
        position += note.ticks();
    }
    velocities
}

/// A hairpin that starts at a grace note
struct SmallHairpin {
    /// In the written time of the grace notes
    ramp: Ramp,
    /// The grace note where it ends, or how many there are when it goes on after them
    end: usize,
}

/// The one that starts at the note at `index`, which is at the tick `from` and as loud as `start`;
/// None without one
fn small_hairpin(
    notes: &[Event],
    index: usize,
    from: u32,
    start: f64,
    after: f64,
) -> Option<SmallHairpin> {
    let hairpin = notes[index].hairpin()?;
    let mut end = index + 1;
    let mut to = from + notes[index].ticks();
    while end < notes.len() && !notes[end].ends_hairpin() {
        to += notes[end].ticks();
        end += 1;
    }
    // Nothing else changes how loud it is until the event after them
    let is_last = notes[end..]
        .iter()
        .all(|note| note.dynamic().is_none() && note.hairpin().is_none());
    let mut target = if is_last { Some(after) } else { None };
    if let Some(note) = notes.get(end)
        && let Some(level) = note.dynamic().and_then(loudness_from)
    {
        target = Some(level);
    }
    let goes_on = end == notes.len() && after == start;
    let end_level = match target {
        Some(target) if goes_on || leads_to(hairpin, start, target) => target,
        _ => turning_point(hairpin, start, start),
    };
    let ramp = Ramp {
        from,
        to,
        start,
        end: end_level,
    };
    Some(SmallHairpin { ramp, end })
}

/// How loud the last dynamic of these grace notes makes what follows; None without any
fn last_level(grace: Option<&Grace>) -> Option<f64> {
    let mut last: Option<f64> = None;
    for note in &grace?.notes {
        last = note.dynamic().and_then(loudness_from).or(last);
    }
    last
}

fn sudden(before: f64) -> f64 {
    (before + SUDDEN_STEP).clamp(FORTE, LOUDEST)
}

fn note_velocity(loudness: f64, event: &Event, instrument: Instrument) -> u8 {
    (velocity(loudness, instrument) + extra_velocity(event.articulations())).min(MAX_VELOCITY)
}

/// How hard this note of `event` is struck, whose notes are struck as hard as `velocity` without
/// articulations of their own
pub(crate) fn own_velocity(event: &Event, note: MidiNote, velocity: u8) -> u8 {
    let own = own_articulations(event, note);
    (velocity + extra_velocity(&own)).min(MAX_VELOCITY)
}

/// `small_level` is how loud a dynamic at the grace notes right before it makes it, if there is any
fn struck(
    each: Timed,
    small_level: Option<f64>,
    own: &[Ramp],
    staff: &[Ramp],
    instrument: Instrument,
) -> Struck {
    let position = each.position;
    let before = loudness_at(
        started(own, position, false),
        started(staff, position, false),
        position,
    );
    let end = position + each.event.ticks();
    let at_end = loudness_at(started(own, end, false), started(staff, end, false), end);
    let level_at =
        |tick: u32| loudness_at(started(own, tick, true), started(staff, tick, true), tick);
    let level = level_at(position);
    let is_sudden = each.event.dynamic().is_some_and(Dynamic::is_sudden);
    let loudness = if is_sudden {
        sudden(small_level.unwrap_or(before))
    } else {
        level
    };
    Struck {
        velocity: note_velocity(loudness, each.event, instrument),
        before,
        at_end,
        level,
        next_level: level_at(end),
    }
}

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

/// As a MIDI velocity, in the part of all loudness that the instrument has
fn velocity(loudness: f64, instrument: Instrument) -> u8 {
    let (softest, loudest) = instrument.loudness();
    let loudness = softest * f64::from(MAX_VELOCITY) + (loudest - softest) * loudness;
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
    for Timed { position, event } in with_small_marks(events) {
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

/// These events, with the grace notes before and after each, which take no time here, and with the
/// dynamics and hairpins that come while it goes on
fn with_small_marks<'a>(events: &[Timed<'a>]) -> Vec<Timed<'a>> {
    let mut all: Vec<Timed> = Vec::new();
    for &each in events {
        let end = each.position + each.event.ticks();
        add_grace_notes(&mut all, each.event.grace(), each.position);
        all.push(each);
        for later in each.event.laters() {
            all.push(Timed {
                position: each.position + later.ticks,
                event: &later.marks,
            });
        }
        add_grace_notes(&mut all, each.event.after_grace(), end);
    }
    all
}

fn add_grace_notes<'a>(all: &mut Vec<Timed<'a>>, grace: Option<&'a Grace>, position: u32) {
    if let Some(grace) = grace {
        for event in &grace.notes {
            all.push(Timed { position, event });
        }
    }
}

/// How loud it is from this dynamic on; None when it stays as it was before
fn loudness_from(dynamic: Dynamic) -> Option<f64> {
    let part = match dynamic {
        Dynamic::Sf | Dynamic::Sff | Dynamic::Sfz | Dynamic::Fz | Dynamic::Rfz => return None,
        Dynamic::N => return Some(SOFTEST),
        Dynamic::Ppppp => 0.25,
        Dynamic::Pppp => 0.34,
        Dynamic::Ppp => 0.42,
        Dynamic::Pp | Dynamic::Spp => 0.49,
        Dynamic::P | Dynamic::Fp | Dynamic::Sfp | Dynamic::Sp => 0.55,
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
    // Those between grace notes take no time, and share it equally
    let least = if total == 0 { 1 } else { 0 };
    total += least * spans.len() as u32;
    let mut ramps: Vec<Ramp> = Vec::new();
    let mut done = 0;
    let mut loudness = start;
    for span in spans {
        done += span.to - span.from + least;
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
