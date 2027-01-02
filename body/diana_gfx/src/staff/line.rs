//! The staff lines: where each note sits on them, and the barlines across them

use diana_music::{Clef, Pitch, StaffKind};

use super::canvas::Canvas;

const STEPS_PER_OCTAVE: i32 = 7;
/// The position of the middle line of five, which clefs count from the bottom one of
const MIDDLE_OF_FIVE: i32 = 4;

const MOST_LINES_WITH_LONG_BARLINE: usize = 2;
/// How far the numbers of a time signature reach from the middle line, in staff spaces
const SIGNS_FROM_MIDDLE: f32 = 2.0;

/// How much farther than others the lines of a staff for frets are apart
const TAB_SPREAD: f32 = 1.5;

/// The lines of one staff, in font units
#[derive(Clone, Copy)]
pub(super) struct LineGroup {
    pub(super) space: f32,
    /// How much farther its lines are apart than others: more than 1 when there are numbers on
    /// them, and less on a smaller staff
    pub(super) spread: f32,
    /// How large the staff is next to others, with its signs, stems and beams: 1 for most of them
    pub(super) scale: f32,
    pub(super) thickness: f32,
    /// 0 for a row of signs without lines
    pub(super) count: usize,
}

impl LineGroup {
    /// The same, but as many as a staff of this kind has
    pub(super) fn of_kind(self, kind: StaffKind) -> LineGroup {
        match kind.line_count() {
            Some(count) if kind.string_count().is_some() => LineGroup {
                count: usize::from(count).max(1),
                spread: TAB_SPREAD,
                ..self
            },
            Some(_) if kind == StaffKind::Dynamics => self.without_lines(),
            Some(count) => LineGroup {
                count: usize::from(count).max(1),
                ..self
            },
            None => self,
        }
    }

    /// The same for a staff of this size, where 1 is as large as others
    pub(super) fn scaled(self, scale: f32) -> LineGroup {
        LineGroup {
            spread: scale * self.spread,
            scale: scale * self.scale,
            ..self
        }
    }

    /// What a staff that is only a row of signs has, whose height is 0
    pub(super) fn without_lines(self) -> LineGroup {
        LineGroup { count: 0, ..self }
    }

    pub(super) fn is_row(&self) -> bool {
        self.count == 0
    }

    /// The staff position of the top line: 8 on five lines
    pub(super) fn top_position(&self) -> i32 {
        2 * (self.count.max(1) as i32 - 1)
    }

    /// The staff position of the middle line: 4 on five lines
    pub(super) fn middle_position(&self) -> i32 {
        self.top_position() / 2
    }

    pub(super) fn height(&self) -> f32 {
        (self.count.max(1) - 1) as f32 * self.spread * self.space
    }

    /// The height of a staff position on the staff whose bottom line is at `staff`
    pub(super) fn y(&self, staff: f32, position: i32) -> f32 {
        staff + position as f32 * self.spread * self.space / 2.0
    }

    /// How far a barline goes over the top line and under the bottom one: on one or two lines it
    /// would be too short without that
    pub(super) fn beyond(&self) -> f32 {
        if self.is_row() {
            0.0
        } else if self.count <= MOST_LINES_WITH_LONG_BARLINE {
            self.space
        } else {
            0.0
        }
    }

    /// How far the clef, the time signature and the barlines may reach over and under these lines:
    /// not at all on five of them
    pub(super) fn signs_beyond(&self) -> f32 {
        let digits = SIGNS_FROM_MIDDLE * self.space - self.height() / 2.0;
        digits.max(self.beyond())
    }

    /// A line up from one height to another one
    pub(super) fn barline(&self, canvas: &mut Canvas, x: f32, (from, to): (f32, f32), width: f32) {
        canvas.rect(
            x,
            from - self.thickness / 2.0,
            width * self.space,
            to - from + self.thickness,
        );
    }
}

#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) struct Reading {
    pub(super) clef: Clef,
    /// How many octaves lower than they sound they are written; below 0 they are written higher
    pub(super) octaves: i32,
    /// How far their bracket is from the notes, in hundredths of a staff space; None when it is as
    /// far as usual
    pub(super) octaves_padding: Option<u32>,
    pub(super) place: PlaceOnLines,
}

/// Where the notes of a staff are on its lines
#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum PlaceOnLines {
    /// Where their clef puts them, but as many positions lower as there are fewer lines under the
    /// middle than on five
    ByClef { lowered: i32 },
    /// All at the same position, as only their rhythm counts
    Always(i32),
    /// Each on its string: their pitches say how many steps over the bottom line that is
    Strings { middle: i32 },
    /// There are none, only a row of signs
    Nowhere,
}

impl PlaceOnLines {
    /// `usual` are the lines of all staves that do not have a number of their own
    pub(super) fn on(kind: StaffKind, usual: LineGroup) -> PlaceOnLines {
        let middle = usual.of_kind(kind).middle_position();
        match kind {
            StaffKind::Usual => PlaceOnLines::ByClef { lowered: 0 },
            StaffKind::Lines(_) => PlaceOnLines::ByClef {
                lowered: MIDDLE_OF_FIVE - middle,
            },
            StaffKind::Rhythmic(_) => PlaceOnLines::Always(middle),
            StaffKind::Tab(_) | StaffKind::FullTab(_) => PlaceOnLines::Strings { middle },
            StaffKind::Dynamics => PlaceOnLines::Nowhere,
        }
    }
}

impl Reading {
    /// Whether only the rhythm of its notes can be seen, so that it has no clef
    pub(super) fn is_rhythmic(&self) -> bool {
        matches!(self.place, PlaceOnLines::Always(_) | PlaceOnLines::Nowhere)
    }

    /// Whether it has a key and accidentals
    pub(super) fn has_pitches(&self) -> bool {
        matches!(self.place, PlaceOnLines::ByClef { .. })
    }

    pub(super) fn clef_position(&self) -> i32 {
        match self.place {
            PlaceOnLines::ByClef { lowered } => self.clef.line - lowered,
            PlaceOnLines::Always(position) => position,
            PlaceOnLines::Strings { middle } => middle,
            PlaceOnLines::Nowhere => 0,
        }
    }
}

/// How far a pitch is over the middle line in its clef, also where its note would only show the
/// rhythm: a rest at the height of a note is there
pub(super) fn from_middle(reading: Reading, pitch: Pitch) -> i32 {
    let written = pitch.diatonic_index() - STEPS_PER_OCTAVE * reading.octaves;
    written - reading.clef.bottom_line() - MIDDLE_OF_FIVE
}

/// The staff position of a pitch: how many steps it is above the bottom line,
/// so in the bass clef G2 on that line is 0 and A2 in the space above it is 1; on a staff for only
/// the rhythm all are in the middle
pub(super) fn staff_position(reading: Reading, pitch: Pitch) -> i32 {
    let written = pitch.diatonic_index() - STEPS_PER_OCTAVE * reading.octaves;
    match reading.place {
        PlaceOnLines::ByClef { lowered } => written - reading.clef.bottom_line() - lowered,
        PlaceOnLines::Always(position) => position,
        PlaceOnLines::Strings { .. } => pitch.diatonic_index(),
        PlaceOnLines::Nowhere => 0,
    }
}
