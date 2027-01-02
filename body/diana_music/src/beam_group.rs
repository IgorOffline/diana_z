use crate::{BeamRule, BreathMark, Duration, Event, Meter, Time, TremoloPlace};

/// Notes that are beamed together, and the rests between them, by their indices in the events
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct BeamGroup {
    pub start: usize,
    /// One past the last of them
    pub end: usize,
}

/// Which events are beamed together: two or more notes or chords in a row that are
/// eighths or shorter, grouped by the time signature, or the two of a tremolo; a group that could
/// still go on where its voice or the music ends is none, so its notes have flags
pub fn beam_groups(events: &[Event], meter: &Meter, barlines: &[u32]) -> Vec<BeamGroup> {
    let mut events = events.to_vec();
    if let Some(last) = events.pop() {
        events.push(last.with_voice_end());
    }
    beam_groups_from(&events, meter.start(), meter, barlines)
}

/// The same for events that start at `start`, such as those of another voice, which only ends where
/// one of them says so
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
            || meter.bar_at(last_position) != meter.bar_at(position)
            || event.starts_beam()
            || event.starts_voice()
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
        if is_in_voices && !was_in_voices && !event.goes_on_in_voices() {
            open.close(&mut groups);
        }
        was_in_voices = is_in_voices;
        if event.starts_beam() {
            own_start = Some(index);
        }
        if let Some(start) = own_start {
            if event.ends_beam() {
                groups.push(without_skips(events, start, index + 1));
                own_start = None;
            }
        } else if has_beams(event) && !event.has_no_beam() && !meter.is_free(position) {
            let time = meter.bar_at(position).time;
            let note = BeamedNote {
                index,
                place: meter.place_as_before(position),
                ticks: event.ticks(),
                rule: event.beam_rule(),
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
        if event.ends_voice() {
            let is_over = has_barline(barlines, last_position, position)
                || meter.bar_at(last_position) != meter.bar_at(position);
            open.end_voice(meter.bar_at(last_position).time, is_over, &mut groups);
        }
    }
    open.close(&mut groups);
    groups
}

/// A beam from `start` to `end` that only goes as far as there is something to see
fn without_skips(events: &[Event], mut start: usize, mut end: usize) -> BeamGroup {
    while start + 1 < end && events[start].is_skip() {
        start += 1;
    }
    while start + 1 < end && events[end - 1].is_skip() {
        end -= 1;
    }
    BeamGroup { start, end }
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
    rule: BeamRule,
}

/// The notes so far of a group that may still go on
struct OpenGroup {
    notes: Vec<BeamedNote>,
}

impl OpenGroup {
    fn add(&mut self, note: BeamedNote, time: Time, groups: &mut Vec<BeamGroup>) {
        let shortest_before = self.shortest();
        let shortest = shortest_before.min(note.ticks);
        let ends_before = !self.notes.is_empty() && starts_stretch(note, time, shortest_before);
        if ends_before || starts_stretch(note, time, shortest) {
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

    /// Ends the group with its voice, when a beam ends there anyway or `is_over` says so; otherwise
    /// it is none
    fn end_voice(&mut self, time: Time, is_over: bool, groups: &mut Vec<BeamGroup>) {
        if let Some(&last) = self.notes.last() {
            let next = BeamedNote {
                place: last.place + last.ticks,
                ..last
            };
            if !is_over && !starts_stretch(next, time, self.shortest()) {
                self.notes.clear();
            }
        }
        self.close(groups);
    }

    /// A shorter note may make shorter stretches, which the notes before it are cut into as well
    fn cut(&mut self, time: Time, shortest: u32, groups: &mut Vec<BeamGroup>) {
        let notes = self.notes.clone();
        self.notes.clear();
        for note in notes {
            if starts_stretch(note, time, shortest) {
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

/// Whether a new beam starts at this note, when the shortest one under the beam lasts `shortest`
/// ticks
fn starts_stretch(note: BeamedNote, time: Time, shortest: u32) -> bool {
    let is_shared = !note.rule.is_only_by_beat && shares_beam(time, shortest);
    let beats = beats(time, note.rule);
    let place = place_in_beats(note.place, beats);
    if is_shared {
        return place.is_multiple_of(stretch_ticks(time, shortest));
    }
    starts_group(place, time, beats)
}

/// Whether one of the beats of a bar starts at this place in it, which are three times as long in
/// 6/8, or go by the groups of the time signature or by this rule
pub(crate) fn starts_beat(place: u32, time: Time, rule: BeamRule) -> bool {
    let beats = beats(time, rule);
    place == time.bar_ticks() || starts_group(place_in_beats(place, beats), time, beats)
}

/// The beats of a time signature that does not say how they are grouped
static SINGLE_BEATS: [u32; 64] = [1; 64];
static TRIPLE_BEATS: [u32; 64] = [3; 64];

/// How many beats each beam goes over, and how long a beat is
#[derive(Clone, Copy)]
struct Beats {
    /// Empty for the usual ones
    counts: &'static [u32],
    ticks: u32,
}

fn beats(time: Time, rule: BeamRule) -> Beats {
    let counts = match rule.beat {
        _ if !rule.beats.is_empty() => rule.beats,
        Some(_) => usual_counts(time),
        None => time.groups,
    };
    Beats {
        counts,
        ticks: rule.beat.unwrap_or(time.beat).ticks(),
    }
}

/// How many beats each beam goes over by the time signature alone: in 6/8 it is three and three,
/// however long the music says that they are
fn usual_counts(time: Time) -> &'static [u32] {
    if !time.groups.is_empty() {
        return time.groups;
    }
    let count = time.beats as usize;
    match (time.beats, time.beat) {
        (4, Duration::Eighth) => &[2, 2],
        (5, Duration::Eighth) => &[3, 2],
        (8, Duration::Eighth) => &[3, 3, 2],
        (beats, _) if beats > 3 && beats.is_multiple_of(3) => {
            &TRIPLE_BEATS[..(count / 3).min(TRIPLE_BEATS.len())]
        }
        _ => &SINGLE_BEATS[..count.min(SINGLE_BEATS.len())],
    }
}

/// The beats start again after the last one, also inside a bar
fn place_in_beats(place: u32, beats: Beats) -> u32 {
    match beats.counts.iter().sum::<u32>() {
        0 => place,
        all => place % (all * beats.ticks),
    }
}

fn starts_group(place: u32, time: Time, beats: Beats) -> bool {
    if beats.counts.is_empty() {
        return place.is_multiple_of(stretch_ticks(time, u32::MAX));
    }
    let mut start = 0;
    for &count in beats.counts {
        if place == start {
            return true;
        }
        start += count * beats.ticks;
    }
    place == start
}

/// Whether notes as short as this do not go by the beats of the time signature: eighths share a
/// beam for several beats, and long beats are cut into quarters
fn shares_beam(time: Time, shortest: u32) -> bool {
    let is_eighth = shortest <= Duration::Eighth.ticks();
    match (time.beats, time.beat) {
        (3 | 4, Duration::Quarter) | (2 | 3, Duration::Eighth) => is_eighth,
        _ => goes_by_quarter(time, shortest),
    }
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
        (2 | 3, Duration::Eighth) if shortest > eighth => eighth,
        (2, Duration::Eighth) | (4, Duration::Eighth) => quarter,
        (3, Duration::Eighth) | (5, Duration::Eighth) | (8, Duration::Eighth) => 3 * eighth,
        (beats, beat) if beats > 3 && beats.is_multiple_of(3) => 3 * beat.ticks(),
        (_, beat) => beat.ticks(),
    }
}
