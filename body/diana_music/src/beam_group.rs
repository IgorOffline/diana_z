use crate::{BreathMark, Duration, Event, Meter, Time};

/// Notes that are beamed together, and the rests between them, by their indices in the events
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct BeamGroup {
    pub start: usize,
    /// One past the last note
    pub end: usize,
}

/// Which events are beamed together: two or more notes or chords in a row that are
/// eighths or shorter, grouped by the time signature
///
/// A rest, a longer note, a comma for a breath, a repeat sign or a barline ends a group, and so
/// does a note that starts where the time signature begins a new stretch of the bar; how long the
/// stretches are depends on the shortest note of the group, so in 3/4 six eighths share one beam,
/// but sixteenths go by the beat
///
/// So does a barline that the music asks for itself, inside a bar and in any staff; `barlines` are
/// the positions of those
///
/// In a cadenza there are only the beams that the music asks for
///
/// No beam goes from a single voice into the first one of two, or back
///
/// Where the events say themselves that a beam starts and ends, it is as they say, also over rests
///
/// The events are expected to be cut at barlines already, as split_by_bar leaves them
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
    !event.is_rest() && event.length().duration.beams() > 0
}

#[derive(Clone, Copy)]
struct BeamedNote {
    index: usize,
    /// In its bar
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
        // Also where only the notes before it end their stretch, such as a dotted eighth on its own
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
    place.is_multiple_of(stretch_ticks(time, shortest))
}

/// How much of a bar one beam may span when its shortest note lasts `shortest` ticks, by
/// the usual engraving conventions:
///
/// - most times go one beat at a time
/// - plain eighths share a beam for all of a 3/4 bar, and for half of a 4/4 bar
/// - times such as 6/8, 9/8 and 6/4 go three beats at a time
/// - 3/8, 5/8 and 8/8 go in groups of three eighths, so 5/8 is 3 + 2 and 8/8 is 3 + 3 + 2;
///   only a dotted eighth in 3/8 goes by the eighth until there is a shorter note
/// - 2/8 and 4/8 go a quarter at a time, and so do 4/2 and 6/4 when there are sixteenths
/// - 2/2, 3/2, 9/4 and 12/4 go a quarter at a time only when there are thirty-seconds
fn stretch_ticks(time: Time, shortest: u32) -> u32 {
    let quarter = Duration::Quarter.ticks();
    let eighth = Duration::Eighth.ticks();
    let sixteenth = Duration::Sixteenth.ticks();
    let thirty_second = Duration::ThirtySecond.ticks();
    // An eighth of a triplet is shorter than a plain one, and a dotted one is longer
    let is_plain_eighth = shortest == eighth;
    match (time.beats, time.beat) {
        (3, Duration::Quarter) if is_plain_eighth => 3 * quarter,
        (4, Duration::Quarter) if is_plain_eighth => 2 * quarter,
        (4, Duration::Half) | (6, Duration::Quarter) if shortest <= sixteenth => quarter,
        (2 | 3, Duration::Half) | (9 | 12, Duration::Quarter) if shortest <= thirty_second => {
            quarter
        }
        (2, Duration::Eighth) | (4, Duration::Eighth) => quarter,
        (3, Duration::Eighth) if shortest > eighth => eighth,
        (3, Duration::Eighth) | (5, Duration::Eighth) | (8, Duration::Eighth) => 3 * eighth,
        (beats, beat) if beats > 3 && beats.is_multiple_of(3) => 3 * beat.ticks(),
        (_, beat) => beat.ticks(),
    }
}
