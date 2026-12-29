//! Which notes the ornaments play
//!
//! They start on the beat, and with the written note unless their sign says otherwise, as a turn
//! starts on the note above it

use diana_music::{Event, KeyChange, Meter, Pitch, Technique};

/// How long each fast note of an ornament is, in seconds, when there is time enough: a short note
/// has faster ones
const FAST_NOTE: f64 = 0.1;
/// A trill has at least so many notes, also on a short note
const SHORTEST_TRILL: u32 = 3;

/// What an ornament does, in steps of the scale from the written note: 0 is that note, 1 the one
/// above it, -1 the one below it and -2 the one below that; the same step again makes a note longer
#[derive(Clone, Copy)]
enum Figure {
    /// The note and the one above it in turns until the end, or the one that the music gives it
    Trill,
    /// These fast notes, and then the written one for the rest of its time
    Start(&'static [i32]),
    /// The same with this fast note at the very end
    StartAndEnd(&'static [i32], i32),
}

/// An ornament on one note, or on the highest note of a chord unless it is for another one; a
/// slide is on the lowest one
pub(crate) struct Ornament {
    figure: Figure,
    /// As MIDI note numbers
    pub(crate) note: u8,
    above: u8,
    below: u8,
    /// Two notes below it
    lowest: u8,
}

/// The ornament sounds this note from this tick on
#[derive(Clone, Copy)]
pub(crate) struct OrnamentNote {
    pub(crate) at: f64,
    pub(crate) number: u8,
}

impl Ornament {
    /// Its notes when it has the time from one tick to another, and a second has so many ticks
    ///
    /// A note that a tie holds on ends as itself, without anything at its end
    pub(crate) fn notes(
        &self,
        from: f64,
        to: f64,
        ticks_per_second: f64,
        is_held_on: bool,
    ) -> Vec<OrnamentNote> {
        let time = to - from;
        let fast = FAST_NOTE * ticks_per_second;
        let mut notes: Vec<OrnamentNote> = Vec::new();
        let (start, end) = match self.figure {
            Figure::Trill => {
                let mut count = ((time / fast) as u32).max(SHORTEST_TRILL);
                if count.is_multiple_of(2) {
                    count -= 1;
                }
                for index in 0..count {
                    let at = from + time * f64::from(index) / f64::from(count);
                    self.add(&mut notes, at, index as i32 % 2);
                }
                return notes;
            }
            Figure::Start(start) => (start, None),
            Figure::StartAndEnd(start, _) if is_held_on => (start, None),
            Figure::StartAndEnd(start, end) => (start, Some(end)),
        };
        let least = start.len() + if end.is_some() { 2 } else { 1 };
        let fast = fast.min(time / least as f64);
        let mut at = from;
        for &step in start {
            self.add(&mut notes, at, step);
            at += fast;
        }
        self.add(&mut notes, at, 0);
        if let Some(end) = end {
            self.add(&mut notes, to - fast, end);
        }
        notes
    }

    fn add(&self, notes: &mut Vec<OrnamentNote>, at: f64, step: i32) {
        let number = match step {
            0 => self.note,
            1 => self.above,
            -1 => self.below,
            _ => self.lowest,
        };
        if let Some(last) = notes.last()
            && last.number == number
        {
            return;
        }
        notes.push(OrnamentNote { at, number });
    }
}

/// The ornament of each of these events of one voice, or None
pub(crate) fn ornaments(
    events: &[Event],
    meter: &Meter,
    keys: &[KeyChange],
) -> Vec<Option<Ornament>> {
    let mut starts: Vec<u32> = Vec::new();
    let mut end = 0;
    for event in events {
        starts.push(end);
        end += event.ticks();
    }
    let mut ornaments: Vec<Option<Ornament>> = Vec::new();
    let mut is_in_line = false;
    let mut last_trill: Option<Pitch> = None;
    // The note that a trill starts on, and the one that the music gives it to play in turns with
    let mut pair: Option<(Pitch, Pitch)> = None;
    for (index, event) in events.iter().enumerate() {
        if event.ends_trill_line() {
            is_in_line = false;
        }
        if event.starts_trill_line() {
            is_in_line = true;
            pair = highest(event).zip(event.trill_note().map(|note| note.pitch));
        }
        let own = own_ornament(event);
        let note = match own {
            // A drum has no notes next to it to play an ornament with
            _ if !event.struck_drums().is_empty() => None,
            Some((ornament, _)) => ornament_pitch(event, ornament),
            None => highest(event),
        };
        let Some(note) = note else {
            ornaments.push(None);
            last_trill = None;
            continue;
        };
        let mut figure = own.map(|(_, figure)| figure);
        let is_held = is_trill_held(events, index, last_trill);
        if figure.is_none() && (is_in_line || is_held) {
            figure = Some(Figure::Trill);
        }
        if !is_in_line && !is_held {
            pair = None;
        }
        let mut above = neighbor(events, &starts, index, meter, keys, note.natural_step(1));
        // Only on the same note: it would be a strange one for the others of a long trill
        if let (Some(Figure::Trill), Some((first, second))) = (figure, pair)
            && first == note
        {
            above = second.midi_note_number();
        }
        last_trill = match figure {
            Some(Figure::Trill) => Some(note),
            _ => None,
        };
        ornaments.push(figure.map(|figure| Ornament {
            figure,
            note: note.midi_note_number(),
            above,
            below: neighbor(events, &starts, index, meter, keys, note.natural_step(-1)),
            lowest: neighbor(events, &starts, index, meter, keys, note.natural_step(-2)),
        }));
    }
    ornaments
}

/// Whether the event before this one trills on this note, and is tied to it
fn is_trill_held(events: &[Event], index: usize, last_trill: Option<Pitch>) -> bool {
    match last_trill {
        Some(note) => events[index - 1].held_into(&events[index]).contains(&note),
        None => false,
    }
}

fn lowest(event: &Event) -> Option<Pitch> {
    event
        .pitches()
        .iter()
        .copied()
        .min_by_key(|pitch| pitch.diatonic_index())
}

fn highest(event: &Event) -> Option<Pitch> {
    let mut highest: Option<Pitch> = None;
    for &pitch in event.pitches() {
        if highest.is_none_or(|other| pitch.diatonic_index() > other.diatonic_index()) {
            highest = Some(pitch);
        }
    }
    highest
}

/// The first ornament over the event and what it does; None without any
fn own_ornament(event: &Event) -> Option<(Technique, Figure)> {
    for &technique in event.techniques() {
        if let Some(figure) = figure_of(technique) {
            return Some((technique, figure));
        }
    }
    None
}

/// The note that this ornament of the event is on
fn ornament_pitch(event: &Event, ornament: Technique) -> Option<Pitch> {
    let own = event.technique_pitch(ornament);
    if own.is_some() {
        return own;
    }
    if ornament == Technique::Schleifer {
        lowest(event)
    } else {
        highest(event)
    }
}

/// What an ornament does; None for the signs that are only drawn
fn figure_of(technique: Technique) -> Option<Figure> {
    Some(match technique {
        Technique::Trill => Figure::Trill,
        Technique::ShortTrill => Figure::Start(&[0, 1]),
        Technique::Mordent => Figure::Start(&[0, -1]),
        // The turn suits both of what Haydn used his sign for
        Technique::Turn | Technique::HaydnTurn => Figure::Start(&[1, 0, -1]),
        Technique::InvertedTurn | Technique::SlashedTurn => Figure::Start(&[-1, 0, 1]),
        Technique::LongerTrill => Figure::Start(&[0, 1, 0, 1]),
        Technique::TrillAndMordent => Figure::Start(&[0, 1, 0, 1, 0, -1]),
        Technique::TrillFromBelow => Figure::Start(&[-1, 0, 1, 0, 1]),
        Technique::TrillFromAbove => Figure::Start(&[1, 0, -1, 0, 1, 0, 1]),
        Technique::MordentFromBelow => Figure::Start(&[-1, 0, 1, 0, 1, 0, -1]),
        Technique::MordentFromAbove => Figure::Start(&[1, 0, -1, 0, 1, 0, 1, 0, -1]),
        Technique::TrillThenUp => Figure::StartAndEnd(&[0, 1, 0, 1], 1),
        Technique::TrillThenDown => Figure::StartAndEnd(&[0, 1, 0, 1], -1),
        Technique::TrillAfterLongNote => Figure::Start(&[1, 1, 1, 0, 1, 0, 1]),
        Technique::Schleifer => Figure::Start(&[-2, -1]),
        Technique::Harmonic
        | Technique::Open
        | Technique::LeftHandPizzicato
        | Technique::SnapPizzicato
        | Technique::HalfOpen
        | Technique::Espressivo
        | Technique::Heel
        | Technique::Toe
        | Technique::LeftHeel
        | Technique::LeftToe
        | Technique::RightHeel
        | Technique::RightToe
        | Technique::UpsideDownHeel
        | Technique::UpsideDownToe
        | Technique::RoundHeel
        | Technique::SignumCongruentiae
        | Technique::Segno
        | Technique::Coda
        | Technique::SquareCoda => return None,
    })
}

/// The MIDI note number of a note next to that of the event at `index`: as the last one of its
/// voice on the same line or space in the same bar, or else as the key has it
fn neighbor(
    events: &[Event],
    starts: &[u32],
    index: usize,
    meter: &Meter,
    keys: &[KeyChange],
    natural: Pitch,
) -> u8 {
    let bar_start = meter.bar_at(meter.start() + starts[index]).start;
    for before in (0..index).rev() {
        if meter.start() + starts[before] < bar_start {
            break;
        }
        for pitch in events[before].pitches() {
            if pitch.diatonic_index() == natural.diatonic_index() {
                return pitch.midi_note_number();
            }
        }
        if let Some(trill) = events[before].trill_note()
            && trill.pitch.diatonic_index() == natural.diatonic_index()
        {
            return trill.pitch.midi_note_number();
        }
    }
    let mut alteration = 0;
    for change in keys {
        if change.at <= starts[index] {
            alteration = change.key.alteration(natural.letter);
        }
    }
    (i32::from(natural.midi_note_number()) + alteration).clamp(0, 127) as u8
}
