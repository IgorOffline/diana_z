use crate::beam_group::starts_beat;
use crate::{BeamGroup, BeamRule, Duration, Event, Grace, Meter};

/// How the beams at a note go on to its neighbors in a [`BeamGroup`]
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct BeamPlace {
    /// How many beams go on to the next note at most, however many both of them have
    pub most_after: u32,
    /// The short beams of a note that has more than its neighbors are before its stem, not after it
    pub points_back: bool,
}

impl BeamPlace {
    /// That of something without a beam, or of one whose beams all go on
    pub const ALONE: BeamPlace = BeamPlace {
        most_after: u32::MAX,
        points_back: false,
    };
}

/// The places in each of these groups; `events` start at `start`, as in
/// [`beam_groups_from`](crate::beam_groups_from)
pub fn beam_places(
    events: &[Event],
    start: u32,
    groups: &[BeamGroup],
    meter: &Meter,
) -> Vec<Vec<BeamPlace>> {
    let notes = placed_notes(events, start);
    let mut places: Vec<Vec<BeamPlace>> = Vec::new();
    for group in groups {
        let mut of_group: Vec<BeamPlace> = Vec::new();
        for index in group.start..group.end {
            let is_last = index + 1 == group.end;
            let is_divided = events[group.start].beam_rule().is_divided;
            of_group.push(BeamPlace {
                most_after: if is_divided && !is_last {
                    beams_over(&notes[index + 1], meter)
                } else {
                    u32::MAX
                },
                points_back: is_last || index > group.start && points_back(&notes, index, meter),
            });
        }
        places.push(of_group);
    }
    places
}

impl Grace {
    /// The same for these notes, whose places are counted back from the note they belong to
    pub fn beam_places(&self, group: &BeamGroup) -> Vec<BeamPlace> {
        let mut places: Vec<BeamPlace> = Vec::new();
        for index in group.start..group.end {
            let is_last = index + 1 == group.end;
            let mut left = 0;
            for note in &self.notes[index + 1..] {
                left += note.ticks();
            }
            let points_back = index > group.start && !is_last && {
                let before = self.notes[index - 1].length().duration.beams();
                before >= self.notes[index + 1].length().duration.beams()
            };
            let is_divided = self.notes[group.start].beam_rule().is_divided;
            places.push(BeamPlace {
                most_after: if is_divided && !is_last {
                    beams_at(left)
                } else {
                    u32::MAX
                },
                points_back: is_last || points_back,
            });
        }
        places
    }
}

/// A tuplet around a note, or the part of it that a voice has
#[derive(Clone, Copy)]
struct TupletSpan {
    start: u32,
    end: u32,
    notes: u32,
    normal: u32,
}

impl TupletSpan {
    fn has(&self, note: &PlacedNote) -> bool {
        note.start >= self.start && note.end <= self.end
    }

    /// How long something that lasts so many ticks in it is written; as a tuplet of many notes has
    /// no whole ticks, that is the nearest number of 256ths
    fn written(&self, ticks: u32) -> u32 {
        let shortest = u64::from(Duration::TwoHundredFiftySixth.ticks());
        let around = u64::from(self.normal) * shortest;
        let written = u64::from(ticks) * u64::from(self.notes);
        ((written + around / 2) / around * shortest) as u32
    }
}

struct PlacedNote {
    start: u32,
    end: u32,
    beams: u32,
    rule: BeamRule,
    /// The outer tuplet and the inner one
    tuplets: Vec<TupletSpan>,
}

fn placed_notes(events: &[Event], start: u32) -> Vec<PlacedNote> {
    let mut notes: Vec<PlacedNote> = Vec::new();
    let mut position = start;
    // Where the tuplets begin that are open here
    let mut outer_from = 0;
    let mut inner_from = 0;
    for (index, event) in events.iter().enumerate() {
        let length = event.length();
        let end = position + event.ticks();
        notes.push(PlacedNote {
            start: position,
            end,
            beams: length.duration.beams(),
            rule: event.beam_rule(),
            tuplets: Vec::new(),
        });
        let Some(outer) = length.tuplet else {
            outer_from = index + 1;
            inner_from = index + 1;
            position = end;
            continue;
        };
        if let Some(inner) = length.inner_tuplet {
            if inner.is_last {
                let span = TupletSpan {
                    start: notes[inner_from].start,
                    end,
                    notes: inner.notes * outer.notes,
                    normal: inner.normal * outer.normal,
                };
                for note in &mut notes[inner_from..] {
                    note.tuplets.push(span);
                }
                inner_from = index + 1;
            }
        } else {
            inner_from = index + 1;
        }
        if outer.is_last {
            let span = TupletSpan {
                start: notes[outer_from].start,
                end,
                notes: outer.notes,
                normal: outer.normal,
            };
            for note in &mut notes[outer_from..] {
                note.tuplets.insert(0, span);
            }
            outer_from = index + 1;
        }
        position = end;
    }
    notes
}

/// How many beams go over the place in front of this note
fn beams_over(note: &PlacedNote, meter: &Meter) -> u32 {
    for tuplet in note.tuplets.iter().rev() {
        if note.start > tuplet.start {
            return beams_in_tuplet(tuplet, note.start - tuplet.start);
        }
    }
    let place = meter.place_in_bar(note.start);
    let left = meter.bar_at(note.start).end - note.start;
    let mut part = Duration::Eighth.ticks();
    let mut beams = 1;
    // What is left of the bar must be as long as the part that starts here
    while beams < Duration::TwoHundredFiftySixth.beams()
        && (!place.is_multiple_of(part) || left < part)
    {
        part /= 2;
        beams += 1;
    }
    beams
}

/// A sextuplet is as two triplets, so its middle is as that of plain notes, and inside of each
/// triplet the places go by its own notes
fn beams_in_tuplet(tuplet: &TupletSpan, place: u32) -> u32 {
    let odd = tuplet.notes >> tuplet.notes.trailing_zeros();
    let parts = if odd == 1 { 1 } else { tuplet.notes / odd };
    let part = tuplet.written(tuplet.end - tuplet.start) / parts;
    let into_part = tuplet.written(place) % part.max(1);
    if into_part == 0 {
        beams_at(place)
    } else {
        beams_at(common_divisor(into_part, part))
    }
}

/// How many beams go over a place that is so many ticks after a stronger one: one where eighths
/// would start, two where only sixteenths do, and so on
fn beams_at(place: u32) -> u32 {
    let mut part = Duration::Eighth.ticks();
    let mut beams = 1;
    while beams < Duration::TwoHundredFiftySixth.beams() && !place.is_multiple_of(part) {
        part /= 2;
        beams += 1;
    }
    beams
}

/// Whether the short beams of a note inside a group are before its stem: at the edge of a tuplet
/// they stay in it, otherwise they point to the neighbor that has more beams, and when both have as
/// many, to the one that the note belongs with
fn points_back(notes: &[PlacedNote], index: usize, meter: &Meter) -> bool {
    let note = &notes[index];
    let before = &notes[index - 1];
    let after = &notes[index + 1];
    if let Some(tuplet) = note.tuplets.last()
        && tuplet.has(before) != tuplet.has(after)
    {
        return tuplet.has(before);
    }
    if before.beams != after.beams {
        return before.beams > after.beams;
    }
    belongs_with_before(note, meter)
}

/// Whether a note does not start on a stronger part of the beat than it ends on, so that it
/// belongs with what is before it: the second sixteenth of an eighth does, and the first one does
/// not
fn belongs_with_before(note: &PlacedNote, meter: &Meter) -> bool {
    let start = meter.place_in_bar(note.start);
    let end = start + note.end - note.start;
    let time = meter.bar_at(note.start).time;
    if starts_beat(end, time, note.rule) && !starts_beat(start, time, note.rule) {
        return true;
    }
    if let Some(tuplet) = note.tuplets.last() {
        let total = tuplet.written(tuplet.end - tuplet.start);
        let from = tuplet.written(note.start - tuplet.start);
        let to = tuplet.written(note.end - tuplet.start);
        // The start and the end of the tuplet are stronger than any place inside
        return to == total || from > 0 && strength(to, total) >= strength(from, total);
    }
    let quarter = Duration::Quarter.ticks();
    strength(end, quarter) >= strength(start, quarter)
}

/// How strong a place is that comes so many ticks after the start of its bar or tuplet: the length
/// of the longest part of `whole` whose notes, one after another, would start there too
fn strength(place: u32, whole: u32) -> u32 {
    common_divisor(whole, place)
}

fn common_divisor(one: u32, other: u32) -> u32 {
    let mut part = one;
    let mut left = other;
    while left > 0 {
        let rest = part % left;
        part = left;
        left = rest;
    }
    part
}
