use std::time::Duration;

use diana_clock_spi::{Job, Waiter};
use diana_music::{Event, KeyChange, Meter, PedalChange, Pitch, TempoChange};
use log::{debug, info};

use crate::MidiPlayer;
use crate::articulation::{own_articulations, sounding_time};
use crate::loudness::{grace_velocities, own_velocity, velocities};
use crate::ornament::{OrnamentNote, ornaments};
use crate::pedal::PedalState;
use crate::slide::slide_steps;
use crate::timeline::Timeline;

/// How much of its written length a grace note sounds
const GRACE_PART: f64 = 9.0 / 40.0;

/// How much, at most, all the grace notes at one place take of the event they take their time from
const MOST_TAKEN: f64 = 0.5;

/// Plays the events of one voice over MIDI, at their places in time
pub struct Musician {
    name: String,
    /// With every stroke of a tremolo as one of its own
    events: Vec<Event>,
    meter: Meter,
    timeline: Timeline,
    pedals: Vec<PedalChange>,
    keys: Vec<KeyChange>,
    player: MidiPlayer,
}

impl Musician {
    /// `events` are played one after another, so repeats must be written out already, as
    /// [`Score::unfolded`] does it, and every other voice needs a musician of its own, see
    /// [`voices`]; `meter` and `tempos` are those of that whole score, as
    /// [`Score::meter`] and [`Score::tempo_changes`] give them, so that all of its musicians stay
    /// together; `pedals` and `keys` are those of the whole staff, from [`pedal_changes`] and
    /// [`Staff::key_changes`]
    ///
    /// [`Score::unfolded`]: diana_music::Score::unfolded
    /// [`voices`]: diana_music::voices
    /// [`pedal_changes`]: diana_music::pedal_changes
    /// [`Staff::key_changes`]: diana_music::Staff::key_changes
    /// [`Score::meter`]: diana_music::Score::meter
    /// [`Score::tempo_changes`]: diana_music::Score::tempo_changes
    pub fn new(
        name: &str,
        events: Vec<Event>,
        meter: Meter,
        tempos: Vec<TempoChange>,
        pedals: Vec<PedalChange>,
        keys: Vec<KeyChange>,
        player: MidiPlayer,
    ) -> Musician {
        let mut strokes: Vec<Event> = Vec::new();
        for event in &events {
            strokes.extend(event.strokes());
        }
        Musician {
            name: name.to_string(),
            events: strokes,
            meter,
            timeline: Timeline::new(tempos),
            pedals,
            keys,
            player: if has_drums(&events) {
                player.for_drums()
            } else {
                player
            },
        }
    }

    pub fn duration(&self) -> Duration {
        self.at(self.ticks())
    }

    fn ticks(&self) -> u32 {
        let mut total: u32 = 0;
        for event in &self.events {
            total += event.ticks();
        }
        total
    }

    /// How many notes are struck: each one of a chord counts, and a tied one only where it starts
    fn note_count(&self) -> usize {
        let mut count = 0;
        for (index, event) in self.events.iter().enumerate() {
            count += event.pitches().len() - self.held_at(index).len();
            if index == 0
                && let Some(grace) = event.grace()
            {
                count += struck(&strokes(&grace.notes));
            }
            count += struck(&self.graces_at_end(index));
            count -= self.held_from_graces(index).len();
        }
        count
    }

    /// The pitches of the event at `index` that a tie of a grace note right before it holds on
    fn held_from_graces(&self, index: usize) -> Vec<Pitch> {
        let event = &self.events[index];
        let mut grace = event.grace();
        if grace.is_none() && index > 0 {
            grace = self.events[index - 1].after_grace();
        }
        match grace.and_then(|grace| grace.notes.last()) {
            Some(last) => last.held_into(event),
            None => Vec::new(),
        }
    }

    /// The pitches of the event at `index` that a tie before it holds on, so they already sound
    fn held_at(&self, index: usize) -> Vec<Pitch> {
        if index == 0 {
            return Vec::new();
        }
        self.events[index - 1].held_into(&self.events[index])
    }

    /// The pitches of the event at `index` that a tie holds on into the next one
    fn held_after(&self, index: usize) -> Vec<Pitch> {
        if index + 1 == self.events.len() {
            return Vec::new();
        }
        self.events[index].held_into(&self.events[index + 1])
    }

    /// The grace notes that are played at the end of the event at `index`: its own ones there, and
    /// then those of the next event, with every stroke of a tremolo as one of its own
    fn graces_at_end(&self, index: usize) -> Vec<Event> {
        let mut notes: Vec<Event> = Vec::new();
        if let Some(grace) = self.events[index].after_grace() {
            notes.extend(strokes(&grace.notes));
        }
        if index + 1 < self.events.len()
            && let Some(grace) = self.events[index + 1].grace()
        {
            notes.extend(strokes(&grace.notes));
        }
        notes
    }

    fn at(&self, ticks: u32) -> Duration {
        self.timeline.at(f64::from(ticks))
    }

    /// How much of its length an event sounds that starts `start` ticks after the music does, but
    /// for the notes that end sooner by articulations of their own: 1 is all of it
    fn sounding_part(&self, event: &Event, start: u32) -> f64 {
        let ticks = f64::from(event.ticks());
        let tempo = self.timeline.tempo(start);
        let full = Duration::from_secs_f64(ticks * tempo.seconds_per_tick());
        sounding_time(event.articulations(), full).div_duration_f64(full)
    }

    /// The notes of the event at `index` that end before `end`, where its other ones do, by
    /// articulations of their own; not those that a tie holds on
    fn early_ends(&self, index: usize, start: u32, end: f64) -> Vec<NoteEnd> {
        let event = &self.events[index];
        let seconds_per_tick = self.timeline.tempo(start).seconds_per_tick();
        let held = note_numbers(event, &self.held_after(index));
        let times = (f64::from(start), f64::from(event.ticks()));
        early_ends(event, &held, times, seconds_per_tick, end)
    }

    /// Plays every event at its place in time: a note or chord sounds until the next event starts,
    /// a tied note is held on into the next one instead of being struck again, a rest is silent;
    /// dynamics, hairpins and accents say how hard each note is struck, and a staccato, for
    /// example, ends it sooner; what the pedal holds rings on;
    /// grace notes are played at the end of the event before them, or of the one that they are
    /// written after, which is as much shorter; the notes of an ornament share the time of theirs,
    /// and so do the half steps of a slide
    pub fn play(&mut self, waiter: &mut dyn Waiter) {
        let start = self.meter.start();
        let pickup_bars = if start == 0 { 0 } else { 1 };
        let bar_count = self.meter.bars(start + self.ticks()).len() - pickup_bars as usize;
        info!("{}: playing {} notes", self.name, self.note_count());

        let mut sounding: Vec<u8> = Vec::new();
        let mut pedals = PedalState::new(self.pedals.clone());
        let velocities = velocities(&self.events);
        let ornaments = ornaments(&self.events, &self.meter, &self.keys);
        let mut position = start;
        let mut last_bar_logged: Option<u32> = None;
        let mut finished = true;
        for (index, event) in self.events.iter().enumerate() {
            let this_bar = self.meter.bar_at(position).index;
            if last_bar_logged != Some(this_bar) {
                if this_bar < pickup_bars {
                    debug!("{}: pickup", self.name);
                } else {
                    let number = this_bar + 1 - pickup_bars;
                    debug!("{}: bar {number} of {bar_count}", self.name);
                }
                last_bar_logged = Some(this_bar);
            }

            if index == 0
                && let Some(grace) = event.grace()
            {
                // There is nothing before it, so it starts later itself
                let times = (0.0, grace_ticks(&grace.notes, event));
                let loudness = (velocities[0].before, velocities[0].level);
                let mut no_pedals = PedalState::new(Vec::new());
                let Some(held_on) = play_grace(
                    &mut self.player,
                    waiter,
                    &self.timeline,
                    &mut no_pedals,
                    (&strokes(&grace.notes), Some(event)),
                    times,
                    loudness,
                ) else {
                    finished = false;
                    break;
                };
                sounding = held_on;
            }

            let event_start = position - start;
            let part = self.sounding_part(event, event_start);
            let end = f64::from(event_start) + part * f64::from(event.ticks());
            let event_end = f64::from(event_start + event.ticks());
            let graces = self.graces_at_end(index);
            let grace_start = event_end - grace_ticks(&graces, event);

            let mut held_pitches = self.held_at(index);
            held_pitches.extend(self.held_from_graces(index));
            let mut held = note_numbers(event, &held_pitches);
            let mut notes = note_numbers(event, event.pitches());
            let ticks_per_second = 1.0 / self.timeline.tempo(event_start).seconds_per_tick();
            let slide_steps = slide_steps(
                event,
                graces.first().or(self.events.get(index + 1)),
                &note_numbers(event, &self.held_after(index)),
                (f64::from(event_start), end.min(grace_start)),
                ticks_per_second,
            );
            let slide_start = match slide_steps.first() {
                Some(step) => step.at,
                None => end.min(grace_start),
            };
            let mut early = self.early_ends(index, event_start, end.min(grace_start));
            let mut ornament_notes: Vec<OrnamentNote> = Vec::new();
            if let Some(ornament) = &ornaments[index] {
                // Its note is as long as the ornament
                early.retain(|each| each.number != ornament.note);
                ornament_notes = ornament.notes(
                    f64::from(event_start),
                    slide_start,
                    ticks_per_second,
                    !self.held_after(index).is_empty(),
                );
                let first = ornament_notes.remove(0).number;
                if first != ornament.note {
                    // It starts on a note next to the written one, which then does not sound, even
                    // where a tie would hold it on
                    held.retain(|&number| number != ornament.note);
                    replace(&mut notes, ornament.note, first);
                }
            }
            for &note_number in &sounding {
                if !held.contains(&note_number) {
                    self.player.note_off(note_number);
                }
            }
            let pedal_change = pedals.before_notes(&mut self.player, position - start);
            for &note_number in &notes {
                if !held.contains(&note_number) {
                    let velocity = own_velocity(event, note_number, velocities[index].velocity);
                    self.player.note_on(note_number, velocity);
                }
            }
            if let Some(change) = pedal_change {
                pedals.after_notes(&mut self.player, &change);
            }
            sounding = notes;

            if let Some(ornament) = &ornaments[index] {
                let mut chord = note_numbers(event, event.pitches());
                let velocity = own_velocity(event, ornament.note, velocities[index].velocity);
                for note in &ornament_notes {
                    while !early.is_empty() && early[0].at <= note.at {
                        let ended = early.remove(0);
                        finished =
                            pedals.wait_until(ended.at, &mut self.player, waiter, &self.timeline);
                        if !finished {
                            break;
                        }
                        self.player.note_off(ended.number);
                        sounding.retain(|&number| number != ended.number);
                        chord.retain(|&number| number != ended.number);
                    }
                    if !finished {
                        break;
                    }
                    if !pedals.wait_until(note.at, &mut self.player, waiter, &self.timeline) {
                        finished = false;
                        break;
                    }
                    let mut next = chord.clone();
                    replace(&mut next, ornament.note, note.number);
                    change_notes(&mut self.player, &sounding, &next, velocity);
                    sounding = next;
                }
                if !finished {
                    break;
                }
            }
            for ended in early {
                if !pedals.wait_until(ended.at, &mut self.player, waiter, &self.timeline) {
                    finished = false;
                    break;
                }
                self.player.note_off(ended.number);
                sounding.retain(|&number| number != ended.number);
            }
            if !finished {
                break;
            }
            for step in slide_steps {
                if !pedals.wait_until(step.at, &mut self.player, waiter, &self.timeline) {
                    finished = false;
                    break;
                }
                let velocity = velocities[index].velocity;
                change_notes(&mut self.player, &sounding, &step.numbers, velocity);
                sounding = step.numbers;
            }
            if !finished {
                break;
            }
            if part < 1.0 && end < grace_start {
                if !pedals.wait_until(end, &mut self.player, waiter, &self.timeline) {
                    finished = false;
                    break;
                }
                // What a tie holds on is as long as the note it is tied to
                let held_on = note_numbers(event, &self.held_after(index));
                for &note_number in &sounding {
                    if !held_on.contains(&note_number) {
                        self.player.note_off(note_number);
                    }
                }
                sounding = held_on;
            }

            position += event.ticks();
            if !graces.is_empty() {
                if !pedals.wait_until(grace_start, &mut self.player, waiter, &self.timeline) {
                    finished = false;
                    break;
                }
                let held_on = note_numbers(event, &self.held_after(index));
                for &note_number in &sounding {
                    if !held_on.contains(&note_number) {
                        self.player.note_off(note_number);
                    }
                }
                sounding = held_on;
                let times = (grace_start, event_end);
                let loudness = (velocities[index].at_end, velocities[index].next_level);
                let Some(held_on) = play_grace(
                    &mut self.player,
                    waiter,
                    &self.timeline,
                    &mut pedals,
                    (&graces, self.events.get(index + 1)),
                    times,
                    loudness,
                ) else {
                    finished = false;
                    break;
                };
                for note_number in held_on {
                    if !sounding.contains(&note_number) {
                        sounding.push(note_number);
                    }
                }
            } else if !pedals.wait_until(event_end, &mut self.player, waiter, &self.timeline) {
                finished = false;
                break;
            }
        }
        for &note_number in &sounding {
            self.player.note_off(note_number);
        }
        pedals.lift_all(&mut self.player);

        if finished {
            info!("{}: finished all {bar_count} bars", self.name);
        } else {
            info!("{}: stopped before the end", self.name);
        }
    }
}

/// Puts another note number in the place of this one, unless it is there already
fn replace(numbers: &mut Vec<u8>, old: u8, new: u8) {
    numbers.retain(|&number| number != old);
    if !numbers.contains(&new) {
        numbers.push(new);
    }
}

/// A note, by its MIDI number, that ends at this tick, before the others of its chord
struct NoteEnd {
    number: u8,
    at: f64,
}

/// Ends the notes that are not among the next ones, and strikes those that are new
fn change_notes(player: &mut MidiPlayer, sounding: &[u8], next: &[u8], velocity: u8) {
    for &note_number in sounding {
        if !next.contains(&note_number) {
            player.note_off(note_number);
        }
    }
    for &note_number in next {
        if !sounding.contains(&note_number) {
            player.note_on(note_number, velocity);
        }
    }
}

/// Plays these notes from tick `from` to tick `to`, where it is as loud as `before` in front of
/// them and as `after` at the event that follows them, and waits until then; returns the note
/// numbers that a tie holds on into `next`, that event, or None when it was stopped
fn play_grace(
    player: &mut MidiPlayer,
    waiter: &mut dyn Waiter,
    timeline: &Timeline,
    pedals: &mut PedalState,
    (notes, next): (&[Event], Option<&Event>),
    (from, to): (f64, f64),
    (before, after): (f64, f64),
) -> Option<Vec<u8>> {
    let total = f64::from(written_ticks(notes));
    let mut done = 0;
    let mut held: Vec<u8> = Vec::new();
    let velocities = grace_velocities(notes, before, after);
    for (index, note) in notes.iter().enumerate() {
        let mut numbers = note_numbers(note, note.pitches());
        for &note_number in &numbers {
            if !held.contains(&note_number) {
                let velocity = own_velocity(note, note_number, velocities[index]);
                player.note_on(note_number, velocity);
            }
        }
        let next = notes.get(index + 1).or(next);
        held = match next {
            Some(next) => note_numbers(note, &note.held_into(next)),
            None => Vec::new(),
        };
        let start = from + (to - from) * f64::from(done) / total;
        done += note.ticks();
        let end = from + (to - from) * f64::from(done) / total;
        let seconds_per_tick = timeline.tempo(start as u32).seconds_per_tick();
        let seconds = (end - start) * seconds_per_tick;
        let full = Duration::from_secs_f64(seconds);
        let part = sounding_time(note.articulations(), full).div_duration_f64(full);
        let sound_end = if part < 1.0 {
            start + part * (end - start)
        } else {
            end
        };
        let mut goes_on = true;
        for ended in early_ends(
            note,
            &held,
            (start, end - start),
            seconds_per_tick,
            sound_end,
        ) {
            goes_on = pedals.wait_until(ended.at, player, waiter, timeline);
            if !goes_on {
                break;
            }
            player.note_off(ended.number);
            numbers.retain(|&number| number != ended.number);
        }
        let times = (start, sound_end);
        for step in slide_steps(note, next, &held, times, 1.0 / seconds_per_tick) {
            goes_on = goes_on && pedals.wait_until(step.at, player, waiter, timeline);
            if !goes_on {
                break;
            }
            change_notes(player, &numbers, &step.numbers, velocities[index]);
            numbers = step.numbers;
        }
        goes_on = goes_on && pedals.wait_until(sound_end, player, waiter, timeline);
        for &note_number in &numbers {
            if !goes_on || !held.contains(&note_number) {
                player.note_off(note_number);
            }
        }
        if goes_on && sound_end < end {
            goes_on = pedals.wait_until(end, player, waiter, timeline);
        }
        if !goes_on {
            for &note_number in &held {
                player.note_off(note_number);
            }
            return None;
        }
    }
    Some(held)
}

/// The notes of `event` that end before `end` by articulations of their own, the soonest first,
/// when it starts at one tick and is so many ticks long; not those in `held`, which a tie holds on
///
/// None where the chord slides, as each of its notes goes on to the next chord there
fn early_ends(
    event: &Event,
    held: &[u8],
    (start, ticks): (f64, f64),
    seconds_per_tick: f64,
    end: f64,
) -> Vec<NoteEnd> {
    let mut early: Vec<NoteEnd> = Vec::new();
    if event.slides() {
        return early;
    }
    let full = Duration::from_secs_f64(ticks * seconds_per_tick);
    for number in note_numbers(event, event.pitches()) {
        let mut articulations = own_articulations(event, number);
        if articulations.is_empty() || held.contains(&number) {
            continue;
        }
        articulations.extend(event.articulations());
        let part = sounding_time(&articulations, full).div_duration_f64(full);
        let at = start + part * ticks;
        if part < 1.0 && at < end {
            let mut place = 0;
            while place < early.len() && early[place].at <= at {
                place += 1;
            }
            early.insert(place, NoteEnd { number, at });
        }
    }
    early
}

/// These grace notes, with every stroke of a tremolo as one of its own
fn strokes(notes: &[Event]) -> Vec<Event> {
    let mut strokes: Vec<Event> = Vec::new();
    for note in notes {
        strokes.extend(note.strokes());
    }
    strokes
}

/// Whether these events are for drums: a voice has either only drums or only notes with a pitch
fn has_drums(events: &[Event]) -> bool {
    for event in events {
        if !event.struck_drums().is_empty() {
            return true;
        }
    }
    false
}

/// How many notes these grace notes strike: not those that a tie between them holds on
fn struck(notes: &[Event]) -> usize {
    let mut count = 0;
    for (index, note) in notes.iter().enumerate() {
        count += note.pitches().len();
        if let Some(after) = notes.get(index + 1) {
            count -= note.held_into(after).len();
        }
    }
    count
}

/// How many ticks these grace notes take from the event `giver`; 0 without any
fn grace_ticks(notes: &[Event], giver: &Event) -> f64 {
    (GRACE_PART * f64::from(written_ticks(notes))).min(MOST_TAKEN * f64::from(giver.ticks()))
}

fn written_ticks(notes: &[Event]) -> u32 {
    let mut ticks = 0;
    for note in notes {
        ticks += note.ticks();
    }
    ticks
}

/// The MIDI note numbers of these pitches of `event`, or of the drums written there, each one once:
/// C sharp and D flat share one, and so do the hi-hat and the closed hi-hat
fn note_numbers(event: &Event, pitches: &[Pitch]) -> Vec<u8> {
    let mut numbers: Vec<u8> = Vec::new();
    for &pitch in pitches {
        let number = event.midi_note_number(pitch);
        if !numbers.contains(&number) {
            numbers.push(number);
        }
    }
    numbers
}

/// On a thread of its own a musician plays the whole part
impl Job for Musician {
    fn run(&mut self, waiter: &mut dyn Waiter) {
        self.play(waiter);
    }
}
