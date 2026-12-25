use crate::{Bar, Duration, Event, Meter, Time};

/// Notes that are beamed together, by their indices in the events
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct BeamGroup {
    pub start: usize,
    /// One past the last note
    pub end: usize,
}

/// Which events are beamed together: two or more notes or chords in a row that are
/// eighths or shorter, grouped by the time signature
///
/// A rest, a longer note, a repeat sign or a barline ends a group, and so does a note that starts
/// where the time signature begins a new stretch of the bar; how long the stretches are depends on
/// the shortest note of the group, so in 3/4 six eighths share one beam, but sixteenths go by the
/// beat
///
/// The events are expected to be cut at barlines already, as split_by_bar leaves them
pub fn beam_groups(events: &[Event], meter: &Meter) -> Vec<BeamGroup> {
    let mut groups: Vec<BeamGroup> = Vec::new();
    let mut open = OpenGroup { notes: Vec::new() };
    let mut position = meter.start();
    for (index, event) in events.iter().enumerate() {
        if event.starts_repeat() {
            open.close(&mut groups);
        }
        if has_beams(event) {
            let bar = meter.bar_at(position);
            let note = BeamedNote {
                index,
                position,
                ticks: event.length().ticks(),
            };
            open.add(note, bar, &mut groups);
        } else {
            open.close(&mut groups);
        }
        if event.repeat_passes().is_some() {
            open.close(&mut groups);
        }
        position += event.length().ticks();
    }
    open.close(&mut groups);
    groups
}

fn has_beams(event: &Event) -> bool {
    !event.is_rest() && event.length().duration.beams() > 0
}

#[derive(Clone, Copy)]
struct BeamedNote {
    index: usize,
    position: u32,
    ticks: u32,
}

/// The notes so far of a group that may still go on
struct OpenGroup {
    notes: Vec<BeamedNote>,
}

impl OpenGroup {
    fn add(&mut self, note: BeamedNote, bar: Bar, groups: &mut Vec<BeamGroup>) {
        let shortest_before = self.shortest();
        let shortest = shortest_before.min(note.ticks);
        if starts_stretch(note.position, bar, shortest) {
            self.close(groups);
        }
        self.notes.push(note);
        if shortest < shortest_before {
            self.cut(bar, shortest, groups);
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
    fn cut(&mut self, bar: Bar, shortest: u32, groups: &mut Vec<BeamGroup>) {
        let notes = self.notes.clone();
        self.notes.clear();
        for note in notes {
            if starts_stretch(note.position, bar, shortest) {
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

fn starts_stretch(position: u32, bar: Bar, shortest: u32) -> bool {
    (position - bar.start).is_multiple_of(stretch_ticks(bar.time, shortest))
}

/// How much of a bar one beam may span when its shortest note lasts `shortest` ticks, by
/// the usual engraving conventions:
///
/// - most times go one beat at a time
/// - plain eighths share a beam for all of a 3/4 bar, and for half of a 4/4 bar
/// - times such as 6/8, 9/8 and 6/4 go three beats at a time
/// - 3/8, 5/8 and 8/8 go in groups of three eighths, so 5/8 is 3 + 2 and 8/8 is 3 + 3 + 2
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
        (3, Duration::Eighth) | (5, Duration::Eighth) | (8, Duration::Eighth) => 3 * eighth,
        (beats, beat) if beats > 3 && beats.is_multiple_of(3) => 3 * beat.ticks(),
        (_, beat) => beat.ticks(),
    }
}
