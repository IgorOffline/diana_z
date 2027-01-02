use crate::chord_name::played_chords;
use crate::passage::passages;
use crate::tempo_change::tempo_changes;
use crate::unfolded::unfolded;
use crate::{
    ChordLabel, Event, FigureLine, Heading, InstrumentName, Meter, NoteSpacing, Passage, Staff,
    StaffKind, TempoChange,
};

/// The staves for the hands of one pianist, or more: a brace joins them, and so do their barlines
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct PianoStaff {
    /// The place of its top staff among those of the score: 0 for the highest one
    pub first: usize,
    pub last: usize,
    /// For all of its staves, which may have names of their own
    pub name: InstrumentName,
    /// Usually a brace
    pub sign: GroupSign,
    /// Whether its staves are only left out of a system together, when all of them are empty: the
    /// two hands of a pianist stay next to each other
    pub stays_together: bool,
}

/// What is in front of the staves of a piano or a group
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum GroupSign {
    Brace,
    Bracket,
    Nothing,
}

/// The staves of a choir or of other players who belong together: a bracket joins them
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct StaffGroup {
    /// The places of its outer staves, as in a [`PianoStaff`]; it may hold pianos and other groups
    pub first: usize,
    pub last: usize,
    pub name: InstrumentName,
    /// Usually a bracket
    pub sign: GroupSign,
    /// Whether its barlines go from staff to staff; those of a choir leave room for its words
    pub joins_barlines: bool,
}

/// How far under a staff the next one is, where the music says so
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct StaffDistance {
    /// The place of the upper staff, from 0, which is in a piano or a group
    pub staff: usize,
    /// Whether the next staff is not in the same piano or group, or is in one inside of it
    pub is_after_group: bool,
    /// From the middle of one staff to that of the other, in hundredths of the distance between two
    /// staff lines; more where they would touch
    pub middles: u32,
    /// At least this much is between what the two staves have around them, in the same hundredths:
    /// usually 100. Lyrics between them do not count
    pub clearance: i32,
}

/// A line of lyrics between two staves that is not at the upper one
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct LyricsPlace {
    /// The place of the staff that it is under, from 0
    pub staff: usize,
    /// Its place among the verses of that staff, from 0
    pub verse: usize,
    pub side: LyricsSide,
}

/// Where a line of lyrics between two staves is when there is more room than it needs
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum LyricsSide {
    Middle,
    /// At the lower staff
    Lower,
}

/// The names of chords over or under a staff, whose chords are played too, or grids that show where
/// the fingers go, which are only drawn
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct ChordLine {
    /// The place of the staff that they are at, from 0
    pub staff: usize,
    pub is_under: bool,
    /// A chord or a rest for each name, from [`Event::with_chord_name`], and skips where there is
    /// none; a skip for each grid, from [`Event::with_fret_diagram`]
    ///
    /// [`Event::with_chord_name`]: crate::Event::with_chord_name
    /// [`Event::with_fret_diagram`]: crate::Event::with_fret_diagram
    pub events: Vec<Event>,
}

impl ChordLine {
    fn has_diagrams(&self) -> bool {
        self.events
            .iter()
            .any(|event| matches!(event.chord_label(), Some(ChordLabel::Diagram(_))))
    }
}

/// Staves played at the same time
#[derive(Clone, PartialEq, Eq, Debug)]
pub struct Score {
    pub heading: Heading,
    pub staves: Vec<Staff>,
    /// From the top down; a staff is in one of them at most
    pub pianos: Vec<PianoStaff>,
    /// From the top down; one that is inside of another one is after it
    pub groups: Vec<StaffGroup>,
    /// From the top down, those of each staff too
    pub chord_lines: Vec<ChordLine>,
    /// From the top down, those of each staff too
    pub figure_lines: Vec<FigureLine>,
    /// Only for the staves that have other distances than usual
    pub staff_distances: Vec<StaffDistance>,
    /// Only for the lyrics that are not where they usually are
    pub lyrics_places: Vec<LyricsPlace>,
    pub spacing: NoteSpacing,
}

impl Score {
    /// The meter of all staves: whichever staff a time signature, partial bar or cadenza is
    /// written in, it is for all of them; None when there are no staves or when they do not agree
    pub fn meter(&self) -> Option<Meter> {
        let mut shared = self.staves.first()?.meter();
        for staff in &self.staves[1..] {
            let meter = staff.meter();
            if meter.time != shared.time || meter.pickup != shared.pickup {
                return None;
            }
            shared.changes.extend(meter.changes);
            for partial in meter.partials {
                if !shared.partials.contains(&partial) {
                    shared.partials.push(partial);
                }
            }
            for cadenza in meter.cadenzas {
                if !shared.cadenzas.contains(&cadenza) {
                    shared.cadenzas.push(cadenza);
                }
            }
        }
        shared.partials.sort_by_key(|partial| partial.position);
        for pair in shared.partials.windows(2) {
            if pair[0].position == pair[1].position {
                return None;
            }
        }
        shared.cadenzas.sort_by_key(|cadenza| cadenza.start);
        for pair in shared.cadenzas.windows(2) {
            if pair[1].start < pair[0].end {
                return None;
            }
        }
        let mut all = shared.changes;
        all.sort_by_key(|change| (change.position, !change.is_written));
        shared.changes = Vec::new();
        let mut time = shared.time;
        for mut change in all {
            if let Some(last) = shared.changes.last()
                && last.position == change.position
            {
                if change.is_written && change.time != last.time {
                    return None;
                }
                continue;
            }
            if !change.is_written {
                change.time = time;
            }
            time = change.time;
            shared.changes.push(change);
        }
        Some(shared)
    }

    /// The score as it is played, which is what musicians need: what is between repeat signs is
    /// written out as often as it is played, in every staff
    pub fn unfolded(&self) -> Score {
        let passages = self.passages();
        let mut staves: Vec<Staff> = Vec::new();
        for staff in &self.staves {
            // One for a part of the music does not have the repeats of the others
            let events = match staff.starts_at {
                Some(_) => played_chords(&staff.events, &passages),
                None => unfolded(&staff.events),
            };
            staves.push(Staff {
                events,
                starts_at: None,
                ..staff.clone()
            });
        }
        let mut chord_lines: Vec<ChordLine> = Vec::new();
        for line in &self.chord_lines {
            if line.has_diagrams() {
                continue;
            }
            chord_lines.push(ChordLine {
                staff: line.staff,
                is_under: line.is_under,
                events: played_chords(&line.events, &passages),
            });
        }
        Score {
            staves,
            chord_lines,
            // Figures are only drawn, never played
            figure_lines: Vec::new(),
            ..self.clone()
        }
    }

    /// Where the music that [`Score::unfolded`] writes out is in this score, one passage after
    /// another as they are played; empty without staves
    pub fn passages(&self) -> Vec<Passage> {
        for staff in &self.staves {
            // A row of dynamics does not need to have the repeats of the others, and a staff for a
            // part of the music has none
            if staff.kind != StaffKind::Dynamics && staff.starts_at.is_none() {
                return passages(&staff.events);
            }
        }
        Vec::new()
    }

    /// Every tempo of the score, in order: whichever staff it is written in, it is for all of them
    pub fn tempo_changes(&self) -> Vec<TempoChange> {
        let mut changes: Vec<TempoChange> = Vec::new();
        for staff in &self.staves {
            changes.extend(tempo_changes(&staff.events));
        }
        changes.sort_by_key(|change| change.at);
        changes
    }
}
