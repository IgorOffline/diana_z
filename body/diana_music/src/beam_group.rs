use crate::{BreathMark, Duration, Event, Meter, Time, TremoloPlace};

/// Notes that are beamed together, and the rests between them, by their indices in the events
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct BeamGroup {
    pub start: usize,
    /// One past the last note
    pub end: usize,
}

/// Which events are beamed together: two or more notes or chords in a row that are
/// eighths or shorter, grouped by the time signature, or the two of a tremolo
pub fn beam_groups(events: &[Event], meter: &Meter, barlines: &[u32]) -> Vec<BeamGroup> {
    beam_groups_from(events, meter.start(), meter, barlines)
}

/// The same for events that start at `start`, such as those of another voice
pub fn beam_groups_from(
    events: &[Event],
    start: u32,
    meter: &Meter,
    barlines: &[u32],
) -> Vec<BeamGroup> {
    let mut groups: Vec<BeamGroup> = Vec::new();
    let mut open = OpenGroup { notes: Vec::new() };
    let mut own_start: Option<usize> = None;
    let mut position = start;
    let mut voices_end = start;
    let mut was_in_voices = false;
    let mut last_position = position;
    for (index, event) in events.iter().enumerate() {
        let is_after_barline = has_barline(barlines, last_position, position);
        if is_after_barline
            || event.repeat_starts() > 0
            || meter.starts_bar(position)
            || event.starts_beam()
            || event.has_no_beam()
        {
            open.close(&mut groups);
        }
        if event.tremolo_place() == Some(TremoloPlace::Start) && index + 1 < events.len() {
            open.close(&mut groups);
            groups.push(BeamGroup {
                start: index,
                end: index + 2,
            });
        }
        if !event.other_voices().is_empty() {
            voices_end = position + event.other_voices_ticks();
        }
        let is_in_voices = position < voices_end;
        if is_in_voices != was_in_voices {
            open.close(&mut groups);
        }
        was_in_voices = is_in_voices;
        if event.starts_beam() {
            own_start = Some(index);
        }
        if let Some(start) = own_start {
            if event.ends_beam() {
                groups.push(BeamGroup {
                    start,
                    end: index + 1,
                });
                own_start = None;
            }
        } else if has_beams(event) && !event.has_no_beam() && !meter.is_free(position) {
            let time = meter.bar_at(position).time;
            let note = BeamedNote {
                index,
                place: meter.place_as_before(position),
                ticks: event.ticks(),
            };
            open.add(note, time, &mut groups);
        } else {
            open.close(&mut groups);
        }
        if !event.repeat_passes().is_empty() || event.breath() == Some(BreathMark::Comma) {
            open.close(&mut groups);
        }
        last_position = position;
        position += event.ticks();
    }
    open.close(&mut groups);
    groups
}

/// Whether one of them is after `start`, and at `end` or before it
fn has_barline(barlines: &[u32], start: u32, end: u32) -> bool {
    for &barline in barlines {
        if barline > start && barline <= end {
            return true;
        }
    }
    false
}

fn has_beams(event: &Event) -> bool {
    !event.is_rest() && event.tremolo_place().is_none() && event.length().duration.beams() > 0
}

#[derive(Clone, Copy)]
struct BeamedNote {
    index: usize,
    place: u32,
    ticks: u32,
}

/// The notes so far of a group that may still go on
struct OpenGroup {
    notes: Vec<BeamedNote>,
}

impl OpenGroup {
    fn add(&mut self, note: BeamedNote, time: Time, groups: &mut Vec<BeamGroup>) {
        let shortest_before = self.shortest();
        let shortest = shortest_before.min(note.ticks);
        let ends_before =
            !self.notes.is_empty() && starts_stretch(note.place, time, shortest_before);
        if ends_before || starts_stretch(note.place, time, shortest) {
            self.close(groups);
        }
        self.notes.push(note);
        if shortest < shortest_before {
            self.cut(time, shortest, groups);
        }
    }

    /// Ends the group; a single note is none
    fn close(&mut self, groups: &mut Vec<BeamGroup>) {
        if self.notes.len() >= 2 {
            groups.push(BeamGroup {
                start: self.notes[0].index,
                end: self.notes[self.notes.len() - 1].index + 1,
            });
        }
        self.notes.clear();
    }

    /// A shorter note may make shorter stretches, which the notes before it are cut into as well
    fn cut(&mut self, time: Time, shortest: u32, groups: &mut Vec<BeamGroup>) {
        let notes = self.notes.clone();
        self.notes.clear();
        for note in notes {
            if starts_stretch(note.place, time, shortest) {
                self.close(groups);
            }
            self.notes.push(note);
        }
    }

    /// In ticks; more than any note when there are none yet
    fn shortest(&self) -> u32 {
        let mut shortest = u32::MAX;
        for note in &self.notes {
            shortest = shortest.min(note.ticks);
        }
        shortest
    }
}

fn starts_stretch(place: u32, time: Time, shortest: u32) -> bool {
    if time.groups.is_empty() || goes_by_quarter(time, shortest) {
        return place.is_multiple_of(stretch_ticks(time, shortest));
    }
    let mut start = 0;
    for &beats in time.groups {
        if place == start {
            return true;
        }
        start += beats * time.beat.ticks();
    }
    place == start
}

/// Whether these notes are so short that long beats, and groups of them, are cut into quarters:
/// sixteenths in 4/2 and 6/4, and thirty-seconds in 2/2, 3/2, 9/4 and 12/4
fn goes_by_quarter(time: Time, shortest: u32) -> bool {
    match (time.beats, time.beat) {
        (4, Duration::Half) | (6, Duration::Quarter) => shortest <= Duration::Sixteenth.ticks(),
        (2 | 3, Duration::Half) | (9 | 12, Duration::Quarter) => {
            shortest <= Duration::ThirtySecond.ticks()
        }
        _ => false,
    }
}

/// How much of a bar one beam may span when its shortest note lasts `shortest` ticks, by
/// the usual engraving conventions:
///
/// - most times go one beat at a time
/// - plain eighths share a beam for all of a 3/4 bar, and for half of a 4/4 bar
/// - times such as 6/8, 9/8 and 6/4 go three beats at a time
/// - 3/8, 5/8 and 8/8 go in groups of three eighths, so 5/8 is 3 + 2 and 8/8 is 3 + 3 + 2;
///   only a dotted eighth in 3/8 goes by the eighth until there is a shorter note
/// - 2/8 and 4/8 go a quarter at a time
fn stretch_ticks(time: Time, shortest: u32) -> u32 {
    let quarter = Duration::Quarter.ticks();
    let eighth = Duration::Eighth.ticks();
    let is_plain_eighth = shortest == eighth;
    match (time.beats, time.beat) {
        (3, Duration::Quarter) if is_plain_eighth => 3 * quarter,
        (4, Duration::Quarter) if is_plain_eighth => 2 * quarter,
        _ if goes_by_quarter(time, shortest) => quarter,
        (2, Duration::Eighth) | (4, Duration::Eighth) => quarter,
        (3, Duration::Eighth) if shortest > eighth => eighth,
        (3, Duration::Eighth) | (5, Duration::Eighth) | (8, Duration::Eighth) => 3 * eighth,
        (beats, beat) if beats > 3 && beats.is_multiple_of(3) => 3 * beat.ticks(),
        (_, beat) => beat.ticks(),
    }
}
